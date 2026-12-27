using System;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DishGuide;

internal static class Tests
{
    static int count;
    static void Check(bool ok, string message)
    {
        if(!ok) throw new Exception(message);
        count++;
    }
    static void Near(double expected,double actual)
    {
        Check(Math.Abs(expected-actual)<0.006,"Expected "+expected+", got "+actual);
    }
    static void CheckButton(Grid sheet,Button button)
    {
        foreach(double fraction in new[]{0.12,0.5,0.88})
        foreach(double height in new[]{0.2,0.5,0.8})
        {
            Point point=button.TranslatePoint(new Point(button.ActualWidth*fraction,button.ActualHeight*height),sheet);
            var hit=VisualTreeHelper.HitTest(sheet,point).VisualHit;
            var node=hit;
            while(node!=null && node!=button)node=VisualTreeHelper.GetParent(node);
            Check(node==button,button.Name+" blocked at "+point+" by "+hit);
        }
    }
    static bool LabelsFit(ListBox selector)
    {
        foreach(ListBoxItem item in selector.Items)
        {
            if(item.ActualWidth<48 || item.ActualHeight<21)return false;
        }
        return true;
    }
    static void Snapshot(Grid ui,string path)
    {
        var size=new Size(ui.Width,ui.Height);
        ui.Measure(size);
        ui.Arrange(new Rect(size));
        ui.UpdateLayout();
        var image=new RenderTargetBitmap((int)size.Width,(int)size.Height,96,96,PixelFormats.Pbgra32);
        image.Render(ui);
        var encoder=new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(image));
        using(var file=File.Create(path))encoder.Save(file);
    }
    [STAThread]
    public static int Main(string[] args)
    {
        Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
        try
        {
            // Sea-level reference points from the WMM2025 test values.
            Near(1.28,new Pointing(80,0,2025).Declination);
            Near(-0.16,new Pointing(0,120,2025).Declination);
            Near(68.49,new Pointing(-80,240,2027.5).Declination);
            double v;
            Check(!App.Parse("NaN",0,360,out v) && !App.Parse("",0,360,out v),"invalid input");
            Check(App.Parse("8,123",5.8,10.1,out v),"decimal comma");
            var app=new App(new DateTime(2026,12,27));
            var w=app.Window;
            GlyphTypeface embedded;
            Check(new Typeface(w.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal)
                .TryGetGlyphTypeface(out embedded) && embedded.FamilyNames.Values.Contains("Cinzel"),"Cinzel typeface loaded");
            using(var license=Assets.Open("Cinzel-OFL.txt"))Check(license.Length>1000,"font license");
            Check(w.FindName("Start")==null && w.FindName("Turn")==null && w.FindName("Mode")==null,"magnetic only");
            var copy=(Button)w.FindName("Copy");
            var view=(ListBox)w.FindName("View");
            var lat=(TextBox)w.FindName("Lat");
            var lon=(TextBox)w.FindName("Lon");
            var skew=(TextBlock)w.FindName("Skew");
            var sense=(TextBlock)w.FindName("Rotation");

            var sheet=(Grid)w.FindName("Sheet");
            Check(lat.Text=="" && lon.Text=="" && !copy.IsEnabled,"blank launch");
            Check(w.FindName("Manual")==null && w.FindName("Place")==null,"no presets");
            using(var stream=Assets.Open("Guide.xaml"))
            {
                var guide=(Window)System.Windows.Markup.XamlReader.Load(stream);
                Check(guide.FindName("Done") is Button,"guide loads");
            }
            var layout=new Size(sheet.Width,sheet.Height);
            sheet.Measure(layout);
            sheet.Arrange(new Rect(layout));
            sheet.UpdateLayout();
            CheckButton(sheet,(Button)w.FindName("Choose"));
            Check(w.FindName("Locate")==null,"location service removed");
            CheckButton(sheet,(Button)w.FindName("Help"));
            if(args.Length==1 && args[0].Length>0)Snapshot(sheet,args[0]);
            var languages=(ListBox)w.FindName("Languages");
            languages.SelectedIndex=1;
            sheet.UpdateLayout();
            Check(Ui.Sinhala && w.Title.Contains("චන්ද්‍රිකා"),"Sinhala interface");
            Check(new Typeface(w.FontFamily,FontStyles.Normal,FontWeights.Normal,FontStretches.Normal)
                .TryGetGlyphTypeface(out embedded) && embedded.FamilyNames.Values.Contains("Noto Serif Sinhala"),"Sinhala font");
            Check(embedded.CharacterToGlyphMap.ContainsKey('ස'),"Sinhala glyph");
            using(var license=Assets.Open("NotoSerifSinhala-OFL.txt"))Check(license.Length>1000,"Sinhala license");
            CheckButton(sheet,(Button)w.FindName("Choose"));
            CheckButton(sheet,(Button)w.FindName("Help"));
            Check(LabelsFit(languages),"language buttons fit");
            if(args.Length>1 && args[1]=="sinhala")Snapshot(sheet,args[0]);
            var map=new MapPicker(null,false,0,0);
            var confirm=(Button)map.Window.FindName("Use");
            Check(confirm.Content.ToString()==Ui.T("UseButton"),"Sinhala map actions");
            using(var stream=Assets.Open("Guide.xaml"))
            {
                var translated=(Window)System.Windows.Markup.XamlReader.Load(stream);
                Ui.Apply(translated);
                Check(((Button)translated.FindName("Done")).Content.ToString()=="වසන්න","Sinhala guide");
                if(args.Length>1 && args[1]=="guide")
                {
                    var container=new Grid{Width=608,Height=805,Background=Brushes.White};
                    var original=(UIElement)translated.Content;
                    translated.Content=null;
                    container.Resources=translated.Resources;
                    container.Children.Add(original);
                    Snapshot(container,args[0]);
                }
            }
            languages.SelectedIndex=0;
            Check(!confirm.IsEnabled,"no initial map pin");
            map.Pick(0,0);
            Check(!confirm.IsEnabled,"reject outside bounds");
            double a=(App.South+App.North)/2,b=(App.East+App.West)/2;
            for(int level=5;level<=19;level++)
            {
                var q=Tiles.Inverse(Tiles.Project(a,b,level),level);
                Check(Math.Abs(q.X-b)<1e-9 && Math.Abs(q.Y-a)<1e-9,"map projection "+level);
            }
            map.Pick(a,b);
            Check(confirm.IsEnabled && map.Lat==a && map.Lon==b,"pin selection");
            var sample=new Pointing(a,b,2026.99);
            Check(sample.Magnetic>260.7 && sample.Magnetic<260.9,"azimuth");
            // Independent Earth-centred vector calculation at the centre of the map bounds.
            Near(259.09865,sample.MapAzimuth);
            Near(47.75360,sample.Elevation);
            Near(76.52553,sample.RearSkew);
            Near(sample.MapAzimuth,sample.Magnetic+sample.Declination);
            Check(!new Pointing(a,b,2024.999).HasMagnetic,"before WMM epoch");
            Check(new Pointing(a,b,2025).HasMagnetic,"WMM start");
            Check(new Pointing(a,b,2029.999).HasMagnetic,"last WMM year");
            var expired=new Pointing(a,b,2030);
            Check(!expired.HasMagnetic && double.IsNaN(expired.Magnetic),"expired compass");
            Near(sample.Elevation,expired.Elevation);
            Near(sample.MapAzimuth,expired.MapAzimuth);
            app.SetPoint(map.Lat,map.Lon);
            Check(copy.IsEnabled && skew.Text==sample.RearSkew.ToString("F1")+"°","selected skew");
            Check(sense.Text=="Counterclockwise from 0°","front");
            if(args.Length>1 && args[1]=="filled")Snapshot(sheet,args[0]);
            var before=lat.Text+" "+lon.Text;
            languages.SelectedIndex=1;
            Check(app.Summary.Contains("චුම්බක") && sense.Text.Contains("වාමාවර්තව"),"Sinhala settings");
            Check(lat.Text+" "+lon.Text==before && copy.IsEnabled,"language change preserves position");
            if(args.Length>1 && args[1]=="sifilled")Snapshot(sheet,args[0]);
            view.SelectedIndex=1;
            Check(sense.Text.Contains("දක්ෂිණාවර්තව"),"Sinhala rotation");
            languages.SelectedIndex=0;
            Check(app.Summary.Contains("Magnetic bearing") && view.SelectedIndex==1,"restored English");
            Check(sense.Text=="Clockwise from 0°","rear");
            ((Button)w.FindName("Play")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(((Canvas)w.FindName("Ring")).Children.Count>70,"rotation drawing");
            lat.Text="54";
            Check(!copy.IsEnabled,"invalid location");
            double first,second;
            Check(App.ParsePair("("+a.ToString("F7")+", "+b.ToString("F7")+")",out first,out second) &&
                Math.Abs(first-a)<0.000001 && Math.Abs(second-b)<0.000001,"phone pair");
            Check(!App.ParsePair(b+", "+a,out first,out second),"detect reversed pair");
            var data=new DataObject(DataFormats.UnicodeText,a.ToString("F7")+", "+b.ToString("F7"));
            lat.RaiseEvent(new DataObjectPastingEventArgs(data,false,DataFormats.UnicodeText));
            Check(lat.Text==a.ToString("F7") && lon.Text==b.ToString("F7"),"paste into both fields");
            sheet.UpdateLayout();
            CheckButton(sheet,copy);
            CheckButton(sheet,(Button)w.FindName("Play"));
            CheckButton(sheet,(Button)w.FindName("Clear"));
            ((Button)w.FindName("Clear")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(lat.Text=="" && lon.Text=="" && !copy.IsEnabled,"clear readings");
            var future=new App(new DateTime(2030,1,1));
            future.SetPoint(a,b);
            Check(((TextBlock)future.Window.FindName("Hint")).Text.Contains("unavailable"),"WMM expiry");
            if(args.Length>1 && args[1]=="map")
            {
                languages.SelectedIndex=1;
                var picker=new MapPicker(null,false,0,0,args[0]);
                var grid=(Grid)picker.Window.Content;
                grid.Width=810;grid.Height=621;
                grid.Margin=new Thickness(0);
                grid.Background=picker.Window.Background;
                grid.Measure(new Size(810,621));
                grid.Arrange(new Rect(0,0,810,621));
                grid.UpdateLayout();
                picker.Window.RaiseEvent(new RoutedEventArgs(FrameworkElement.LoadedEvent));
                Check(!picker.HasPin,"map requires pin selection");
                ((Button)picker.Window.FindName("Home")).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                picker.Pick(a-0.3,b-0.2);
                var frame=new System.Windows.Threading.DispatcherFrame();
                var timer=new System.Windows.Threading.DispatcherTimer();
                var limit=DateTime.UtcNow.AddSeconds(24);
                timer.Interval=TimeSpan.FromMilliseconds(250);
                var banner=(Border)picker.Window.FindName("Banner");
                timer.Tick+=delegate {
                    if(banner.Visibility==Visibility.Collapsed || DateTime.UtcNow>limit)
                        frame.Continue=false;
                };
                timer.Start();
                System.Windows.Threading.Dispatcher.PushFrame(frame);
                timer.Stop();
                Snapshot(grid,Path.Combine(args[0],"viewport.png"));
                Check(banner.Visibility==Visibility.Collapsed,"visible map loaded");
            }
            if(args.Length>1 && args[1]=="tile")
            {
                var p=Tiles.Project(a,b,7);
                var image=Tiles.Load(7,(int)(p.X/256),(int)(p.Y/256),CancellationToken.None,args[0]).GetAwaiter().GetResult();
                Check(image.PixelWidth==256 && image.PixelHeight==256,"visible map tile");
            }
            Console.WriteLine("{0} checks passed.",count);
            return 0;
        }
        catch(Exception e) { Console.Error.WriteLine(e); return 1; }
    }
}
