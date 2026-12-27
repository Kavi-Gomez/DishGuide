using System;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using Path = System.IO.Path;

namespace DishGuide
{
    // XYZ raster tiles, spherical Web Mercator. Only request the visible viewport.
    internal static class Tiles
    {
        static readonly HttpClient Client=CreateClient();
        static readonly SemaphoreSlim Slots=new SemaphoreSlim(2);
        static HttpClient CreateClient()
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var c=new HttpClient();
            c.DefaultRequestHeaders.UserAgent.ParseAdd("DishGuide-SriLanka/3.2 (Windows desktop satellite pointing)");
            c.Timeout=TimeSpan.FromSeconds(12);
            c.MaxResponseContentBufferSize=2097152;
            return c;
        }

        internal static Point Project(double lat, double lon, int zoom)
        {
            double scale=256.0*(1<<zoom);
            return new Point((lon+180)/360*scale,
                (1-Math.Log(Math.Tan(Math.PI/4+lat*Math.PI/360))/Math.PI)*scale/2);
        }
        internal static Point Inverse(Point pixel,int zoom)
        {
            double scale=256.0*(1<<zoom);
            return new Point(pixel.X*360/scale-180,
                Math.Atan(Math.Sinh(Math.PI*(1-2*pixel.Y/scale)))*180/Math.PI);
        }
        static BitmapImage Decode(byte[] bytes)
        {
            using(var stream=new MemoryStream(bytes))
            {
                var image=new BitmapImage();
                image.BeginInit();
                image.CacheOption=BitmapCacheOption.OnLoad;
                image.StreamSource=stream;
                image.DecodePixelWidth=256;
                image.EndInit();
                if(image.PixelHeight!=256) throw new InvalidDataException();
                image.Freeze();
                return image;
            }
        }
        internal static async Task<BitmapImage> Load(int zoom,int x,int y,CancellationToken stop,string cache)
        {
            string name=zoom+"-"+x+"-"+y+".png";
            string path=Path.Combine(cache,name);
            await Slots.WaitAsync(stop).ConfigureAwait(false);
            try
            {
                BitmapImage old=null;
                try
                {
                    if(File.Exists(path))
                    {
                        old=Decode(File.ReadAllBytes(path));
                        if(DateTime.UtcNow-File.GetLastWriteTimeUtc(path)<TimeSpan.FromDays(7))return old;
                    }
                }
                catch(Exception) {old=null;}
                try
                {
                    string url="https://tile.openstreetmap.org/"+zoom+"/"+x+"/"+y+".png";
                    using(var response=await Client.GetAsync(url,stop).ConfigureAwait(false))
                    {
                        response.EnsureSuccessStatusCode();
                        byte[] bytes=await response.Content.ReadAsByteArrayAsync().ConfigureAwait(false);
                        var image=Decode(bytes);
                        try
                        {
                            Directory.CreateDirectory(cache);
                            File.WriteAllBytes(path,bytes);
                        }
                        catch(IOException) {}
                        catch(UnauthorizedAccessException) {}
                        return image;
                    }
                }
                catch(Exception)
                {
                    if(old!=null && !stop.IsCancellationRequested)return old;
                    throw;
                }
            }
            finally {Slots.Release();}
        }
    }

    internal sealed class MapPicker
    {
        internal readonly Window Window;
        internal double Lat,Lon;
        internal bool HasPin {get{return selected;}}
        int zoom,failed,pending;
        Point center,down,original;
        bool moving,dragged,selected,ready;
        readonly Canvas surface;
        readonly DispatcherTimer pause=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(240)};
        readonly string cache=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "DishGuide","osm-tiles");
        CancellationTokenSource active=new CancellationTokenSource();
        readonly Canvas overlay=new Canvas{IsHitTestVisible=false};
        T Get<T>(string id) where T:class {return (T)Window.FindName(id);}
        Point Middle {get{return new Point(surface.ActualWidth/2,surface.ActualHeight/2);}}

        internal MapPicker(Window owner,bool valid,double lat,double lon,string testCache=null)
        {
            if(testCache!=null) cache=testCache;
            using(var stream=Assets.Open("Map.xaml")) Window=(Window)XamlReader.Load(stream);
            Ui.Apply(Window);
            if(owner!=null) Window.Owner=owner;
            Window.Width=Math.Min(Window.Width,SystemParameters.WorkArea.Width);
            Window.Height=Math.Min(Window.Height,SystemParameters.WorkArea.Height);
            surface=Get<Canvas>("Surface");
            selected=valid;
            Lat=lat; Lon=lon;
            Get<Button>("Use").Click+=delegate {if(selected)Window.DialogResult=true;};
            Get<Button>("Retry").Click+=delegate {Schedule();};
            Get<Button>("Plus").Click+=delegate {
                if(selected && zoom<19) center=Tiles.Project(Lat,Lon,zoom);
                Zoom(1,Middle);
            };
            Get<Button>("Minus").Click+=delegate {Zoom(-1,Middle);};
            Get<Button>("Home").Click+=delegate {Fit();};
            Get<System.Windows.Documents.Hyperlink>("Credit").Click+=delegate {
                try {Process.Start("https://www.openstreetmap.org/copyright");}
                catch(Exception){MessageBox.Show(Window,"https://www.openstreetmap.org/copyright");}
            };
            Window.Loaded+=delegate {
                ready=true;
                if(selected){zoom=17; center=Tiles.Project(Lat,Lon,zoom); Schedule();}
                else Fit();
                surface.Focus();
            };
            Window.Closed+=delegate {ready=false; pause.Stop(); active.Cancel();};
            surface.SizeChanged+=delegate {if(ready) Schedule();};
            pause.Tick+=delegate {pause.Stop(); Render();};
            surface.MouseWheel+=(sender,e)=>{if(!moving)Zoom(Math.Sign(e.Delta),e.GetPosition(surface));};
            surface.MouseLeftButtonDown+=(sender,e)=>{
                surface.Focus();
                down=e.GetPosition(surface);
                original=center; dragged=false; moving=true;
                surface.CaptureMouse();
            };
            surface.MouseMove+=(sender,e)=>{
                if(!moving)return;
                var shift=e.GetPosition(surface)-down;
                if(!dragged && shift.Length<4)return;
                dragged=true;
                pause.Stop();
                surface.Cursor=Cursors.Hand;
                center=original-shift;
                Clamp();
                var delta=original-center;
                foreach(UIElement item in surface.Children)
                    item.RenderTransform=new TranslateTransform(delta.X,delta.Y);
            };
            surface.MouseLeftButtonUp+=(sender,e)=>{
                if(!moving)return;
                moving=false;
                surface.ReleaseMouseCapture();
                surface.Cursor=Cursors.Cross;
                if(dragged){Schedule();return;}
                Point cursor=e.GetPosition(surface);
                var geo=Tiles.Inverse(center+(cursor-Middle),zoom);
                Pick(geo.Y,geo.X);
            };
            surface.LostMouseCapture+=delegate {if(moving){moving=false;surface.Cursor=Cursors.Cross;Schedule();}};
            surface.KeyDown+=(sender,e)=>{
                if(e.Key==Key.Space){Point geo=Tiles.Inverse(center,zoom);Pick(geo.Y,geo.X);}
                else if(e.Key==Key.Add || e.Key==Key.OemPlus)Zoom(1,Middle);
                else if(e.Key==Key.Subtract || e.Key==Key.OemMinus)Zoom(-1,Middle);
                else
                {
                    if(e.Key==Key.Left)center.X-=64;
                    else if(e.Key==Key.Right)center.X+=64;
                    else if(e.Key==Key.Up)center.Y-=64;
                    else if(e.Key==Key.Down)center.Y+=64;
                    else return;
                    Clamp();Schedule();
                }
                e.Handled=true;
            };
        }

        void Fit()
        {
            zoom=8;
            while(zoom>5 && (Tiles.Project(App.South,App.East,zoom).Y-Tiles.Project(App.North,App.West,zoom).Y>
                surface.ActualHeight-36))zoom--;
            center=Tiles.Project((App.South+App.North)/2,(App.West+App.East)/2,zoom);
            Schedule();
        }
        void Clamp()
        {
            var nw=Tiles.Project(App.North,App.West,zoom);
            var se=Tiles.Project(App.South,App.East,zoom);
            center.X=Math.Max(nw.X,Math.Min(se.X,center.X));
            center.Y=Math.Max(nw.Y,Math.Min(se.Y,center.Y));
        }
        void Zoom(int step,Point cursor)
        {
            int next=Math.Min(19,Math.Max(5,zoom+step));
            if(next==zoom)return;
            // Scale the world pixel beneath the cursor, then restore its screen offset.
            Vector offset=cursor-Middle;
            double ratio=Math.Pow(2,next-zoom);
            Point anchor=center+offset;
            center=new Point(anchor.X*ratio,anchor.Y*ratio)-offset;
            zoom=next;
            Clamp(); Schedule();
        }
        internal void Pick(double lat,double lon)
        {
            if(!App.InRange(lat,lon))
            {
                selected=false;
                DrawPin();
                Get<TextBlock>("Selection").Text=Ui.T("OutOfRange");
                return;
            }
            Lat=lat; Lon=lon; selected=true; DrawPin();
        }
        void DrawPin()
        {
            overlay.Children.Clear();
            Get<Button>("Use").IsEnabled=selected;
            Get<TextBlock>("Selection").Text=selected?
                string.Format("{0:F7}° N,  {1:F7}° E",Lat,Lon)+(zoom<15?Ui.T("ZoomHint"):""):
                Ui.T("NoPin");
            if(!selected)return;
            Point p=Middle+(Tiles.Project(Lat,Lon,zoom)-center);
            // Map pixels follow geographic directions. Magnetic correction belongs on the compass only.
            double az=new Pointing(Lat,Lon,Pointing.Year(DateTime.UtcNow)).MapAzimuth*Pointing.Rad;
            foreach(var color in new[]{Brushes.DarkSlateGray,Brushes.Gold})
                overlay.Children.Add(new Line{X1=p.X,Y1=p.Y,X2=p.X+Math.Sin(az)*2000,Y2=p.Y-Math.Cos(az)*2000,
                    Stroke=color,StrokeThickness=color==Brushes.Gold?3:6});
            var pin=new Ellipse{Width=19,Height=19,Stroke=Brushes.White,StrokeThickness=3,Fill=Graphics.Color("#B72933")};
            Canvas.SetLeft(pin,p.X-9.5);Canvas.SetTop(pin,p.Y-9.5);
            overlay.Children.Add(pin);
        }
        void Schedule()
        {
            if(!ready)return;
            active.Cancel();
            active=new CancellationTokenSource();
            pause.Stop();
            surface.Children.Clear();
            overlay.RenderTransform=Transform.Identity;
            surface.Children.Add(overlay);
            Get<TextBlock>("Level").Text=Ui.T("Level")+zoom;
            Get<Border>("Banner").Visibility=Visibility.Visible;
            Get<TextBlock>("MapState").Text=Ui.T("Loading");
            Get<Button>("Retry").Visibility=Visibility.Collapsed;
            DrawPin();
            pause.Start();
        }
        void Render()
        {
            if(!ready)return;
            double left=center.X-Middle.X,top=center.Y-Middle.Y;
            failed=0;pending=0;
            for(int x=(int)Math.Floor(left/256); x*256<left+surface.ActualWidth;x++)
            for(int y=(int)Math.Floor(top/256); y*256<top+surface.ActualHeight;y++)
            {
                if(x<0 || y<0 || x>=(1<<zoom) || y>=(1<<zoom))continue;
                var image=new Image{Width=256,Height=256,Stretch=Stretch.Fill,IsHitTestVisible=false};
                Canvas.SetLeft(image,Math.Round(x*256-left));Canvas.SetTop(image,Math.Round(y*256-top));
                surface.Children.Insert(0,image);
                pending++;
                Paint(image,zoom,x,y,active.Token);
            }
        }
        async void Paint(Image image,int level,int x,int y,CancellationToken token)
        {
            try
            {
                var src=await Task.Run(()=>Tiles.Load(level,x,y,token,cache),token);
                if(!token.IsCancellationRequested)image.Source=src;
            }
            catch(Exception){if(!token.IsCancellationRequested)failed++;}
            // A previous viewport may finish late. Only count tiles from the active request.
            if(token.IsCancellationRequested || --pending>0)return;
            Get<Border>("Banner").Visibility=failed==0?Visibility.Collapsed:Visibility.Visible;
            Get<TextBlock>("MapState").Text=Ui.T("MapError");
            Get<Button>("Retry").Visibility=Visibility.Visible;
        }
    }
}
