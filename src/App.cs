using System;
using System.Globalization;
using System.IO;
using System.Reflection;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Markup;

[assembly: AssemblyTitle("DishGuide")]
[assembly: AssemblyProduct("DishGuide")]
[assembly: AssemblyDescription("Satellite dish pointing for Sri Lanka")]
[assembly: AssemblyVersion("3.2.0.0")]
[assembly: AssemblyFileVersion("3.2.0.0")]
[assembly: System.Runtime.CompilerServices.InternalsVisibleTo("Tests")]

namespace DishGuide
{
    internal sealed class App
    {
        internal readonly Window Window;
        readonly ListBox view;
        readonly TextBox lat, lon;
        readonly Button copy, play;
        readonly DateTime now;
        bool changing;

        internal string Summary {get; private set;}
        double rotation;
        internal const double South=5.8, North=10.1, West=79.4, East=82.1;
        internal static bool InRange(double a, double b)
        {
            return a>=South && a<=North && b>=West && b<=East;
        }
        T Get<T>(string name) where T:class {return (T)Window.FindName(name);}
        void Label(string id, string value) {Get<TextBlock>(id).Text=value;}
        void Notice(string message, bool problem)
        {
            Label("Hint",message);
            Get<TextBlock>("Hint").Foreground=Graphics.Color(problem?"#AC331F":"#173D50");
        }

        [STAThread]
        public static void Main()
        {
            Thread.CurrentThread.CurrentCulture=CultureInfo.InvariantCulture;
            try
            {
                var application=new Application();
                var instance=new App(DateTime.UtcNow,true);
                application.Run(instance.Window);
            }
            catch(Exception e)
            {
                MessageBox.Show(e.GetBaseException().Message,"DishGuide",MessageBoxButton.OK,MessageBoxImage.Error);
            }
        }

        internal App(DateTime date,bool rememberLanguage=false)
        {
            now=date;
            using(var stream=Assets.Open("Main.xaml")) Window=(Window)XamlReader.Load(stream);
            Window.Width=Math.Min(Window.Width,SystemParameters.WorkArea.Width);
            Window.Height=Math.Min(Window.Height,SystemParameters.WorkArea.Height);
            view=Get<ListBox>("View");
            lat=Get<TextBox>("Lat"); lon=Get<TextBox>("Lon");
            copy=Get<Button>("Copy"); play=Get<Button>("Play");
            var languages=Get<ListBox>("Languages");
            languages.SelectedIndex=rememberLanguage && Ui.SavedSinhala()?1:0;
            Action updateLanguage=delegate {
                Ui.Select(Window,languages.SelectedIndex==1,rememberLanguage && Window.IsLoaded);
                lat.ToolTip=lon.ToolTip=Ui.T("PasteHint");
                if(now.Year<2025 || now.Year>=2030)Label("Status",Ui.T("DateWarning"));
            };
            updateLanguage();
            languages.SelectionChanged+=delegate {updateLanguage();Refresh();};
            lat.TextChanged+=delegate {if(!changing){Refresh();}};
            lon.TextChanged+=delegate {if(!changing){Refresh();}};
            DataObject.AddPastingHandler(lat,PasteCoordinates);
            DataObject.AddPastingHandler(lon,PasteCoordinates);

            view.SelectionChanged+=delegate {Refresh();};
            play.Click+=delegate {Graphics.Ring(Get<Canvas>("Ring"),rotation,true);};
            copy.Click+=delegate {
                try {Clipboard.SetText(Summary); copy.Content=Ui.T("Copied"); }
                catch(System.Runtime.InteropServices.ExternalException) {copy.Content=Ui.T("CopyRetry");}
            };
            Get<Button>("Clear").Click+=delegate {
                changing=true;
                lat.Clear(); lon.Clear();
                changing=false;
                Refresh(); lat.Focus();
            };
            Get<Button>("Help").Click+=delegate {Guide();};
            Get<Button>("Choose").Click+=delegate {
                double a,b;
                bool valid=Position(out a,out b);
                var picker=new MapPicker(Window,valid,a,b);
                if(picker.Window.ShowDialog()==true) SetPoint(picker.Lat,picker.Lon);
                else Refresh();
            };

            Refresh();
        }

        internal static bool ParsePair(string input,out double a,out double b)
        {
            a=b=0;
            if(input==null || input.Length>120)return false;
            string[] parts=input.Trim(' ','\n','\r','\t','(',')').Split(new[]{',',';',' ','\t','\r','\n'},StringSplitOptions.RemoveEmptyEntries);
            return parts.Length==2 && Parse(parts[0],South,North,out a) && Parse(parts[1],West,East,out b);
        }
        void PasteCoordinates(object sender,DataObjectPastingEventArgs e)
        {
            var input=e.DataObject.GetData(DataFormats.UnicodeText) as string;
            double a,b;
            if(input==null)return;
            // Distinguish a single decimal-comma value from a coordinate pair.
            double single;
            if(Parse(input,sender==lat?South:West,sender==lat?North:East,out single) &&
               input.IndexOf('.')<0 && !input.Contains(" "))return;
            if(ParsePair(input,out a,out b))
            {
                e.CancelCommand();
                SetPoint(a,b);
                Notice(Ui.T("Pasted"),false);
            }
            else if(input.Contains(",") && input.Contains("."))
            {
                e.CancelCommand();
                Notice(Ui.T("WrongPair"),true);
            }
        }
        internal static bool Parse(string input, double min, double max, out double value)
        {
            return double.TryParse(input.Trim().Replace(',','.'),NumberStyles.AllowDecimalPoint |
                NumberStyles.AllowLeadingSign,CultureInfo.InvariantCulture,out value) && value>=min && value<=max;
        }
        bool Position(out double a,out double b)
        {
            b=0;
            return Parse(lat.Text,South,North,out a) && Parse(lon.Text,West,East,out b);
        }
        internal void SetPoint(double a,double b)
        {
            changing=true;
            lat.Text=a.ToString("F7"); lon.Text=b.ToString("F7");
            changing=false;
            Refresh();
        }
        void Refresh()
        {
            double a,b;
            bool front=view.SelectedIndex==0;
            copy.Content=Ui.T("CopyButton");
            Get<Button>("Clear").IsEnabled=lat.Text.Length+lon.Text.Length>0;
            copy.IsEnabled=play.IsEnabled=false;
            Label("SkewNote",front?Ui.T("Face"):Ui.T("Behind"));
            if(!Position(out a,out b))
            {
                bool blank=lat.Text.Length==0 && lon.Text.Length==0;
                Notice(blank?Ui.T("StartHint"):
                    Ui.T("BadSite"),!blank);
                Label("Elevation","—"); Label("Skew","—"); Label("Rotation",Ui.T("Zero"));
                Graphics.Compass(Get<Canvas>("Dial"),double.NaN);
                Graphics.Elevation(Get<Canvas>("Tilt"),double.NaN);
                Graphics.Ring(Get<Canvas>("Ring"),double.NaN,false);
                return;
            }
            var result=new Pointing(a,b,Pointing.Year(now));
            Graphics.Compass(Get<Canvas>("Dial"),result.Magnetic,!result.HasMagnetic);
            Graphics.Elevation(Get<Canvas>("Tilt"),result.Elevation);
            Label("Elevation",result.Elevation.ToString("F1")+"°");
            rotation=front?-result.RearSkew:result.RearSkew;
            Graphics.Ring(Get<Canvas>("Ring"),rotation,false);
            play.IsEnabled=true;
            string direction=rotation<0?Ui.T("CCW"):Ui.T("CW");
            Label("Skew",Math.Abs(rotation).ToString("F1")+"°");
            Label("Rotation",string.Format(Ui.T("RotationFormat"),direction));
            if(result.HasMagnetic)
                Notice(Ui.T("ReadyHint"),false);
            else
                Notice(Ui.T("ExpiredHint"),true);
            Summary=string.Format(Ui.T("Summary"),
                a,b,result.HasMagnetic?result.Magnetic.ToString("F1")+"°":Ui.T("Unavailable"),
                result.Elevation,Math.Abs(rotation),direction.ToLowerInvariant(),front?Ui.T("Face"):Ui.T("Behind"));
            copy.IsEnabled=true;
        }

        void Guide()
        {
            Window guide;
            using(var stream=Assets.Open("Guide.xaml"))guide=(Window)XamlReader.Load(stream);
            Ui.Apply(guide);
            guide.Owner=Window;
            guide.MaxHeight=SystemParameters.WorkArea.Height;
            guide.MaxWidth=SystemParameters.WorkArea.Width;
            ((Button)guide.FindName("Done")).Style=Get<Button>("Choose").Style;
            guide.ShowDialog();
        }
    }
}
