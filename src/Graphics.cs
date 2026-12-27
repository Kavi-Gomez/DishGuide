using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DishGuide
{
    internal static class Graphics
    {
        internal static Brush Color(string code)
        {
            var b = (Brush)new BrushConverter().ConvertFromString(code);
            b.Freeze();
            return b;
        }
        static readonly Brush Amber = Color("#FFBF54"), Mint = Color("#73E4D1"),
            Faint = Color("#46657A"), Light = Color("#ACC5D3"), Teal = Color("#096D68"),
            Ink = Color("#466175"), Dark = Color("#102D41");

        static void Add(Canvas parent, FrameworkElement item, double x, double y)
        {
            Canvas.SetLeft(item, x);
            Canvas.SetTop(item, y);
            parent.Children.Add(item);
        }

        static void Caption(Canvas c, string text, double x, double y, double size, Brush brush, bool bold)
        {
            var label = new TextBlock { Text = text, Foreground = brush, FontSize = size,
                FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal };
            // Measure after the caption inherits the embedded font from the window.
            c.Children.Add(label);
            label.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            Canvas.SetLeft(label,x-label.DesiredSize.Width/2);
            Canvas.SetTop(label,y-label.DesiredSize.Height/2);
        }

        static void Circle(Canvas c, double x, double y, double r, Brush stroke, Brush fill)
        {
            Add(c, new Ellipse {Width=2*r,Height=2*r,Stroke=stroke,Fill=fill}, x-r, y-r);
        }

        static void Segment(Canvas c, Point a, Point b, Brush brush, double width, bool dotted)
        {
            var l = new Line {X1=a.X,Y1=a.Y,X2=b.X,Y2=b.Y,Stroke=brush,StrokeThickness=width};
            if (dotted) l.StrokeDashArray = new DoubleCollection {3,2};
            Add(c,l,0,0);
        }

        static Point Polar(double degrees, double r)
        {
            double t = degrees*Pointing.Rad;
            return new Point(171 + r*Math.Sin(t),171 - r*Math.Cos(t));
        }

        internal static void Compass(Canvas c, double target, bool expired=false)
        {
            c.Children.Clear();
            Circle(c,171,171,141,Faint,Color("#30102539"));
            for(int bearing=0;bearing<360;bearing+=45)
                Segment(c,Polar(bearing,82),Polar(bearing,113),Color("#3F596F"),1,true);
            Circle(c,171,171,115,Faint,null);
            string[] directions = {"N","NE","E","SE","S","SW","W","NW"};
            for (int i=0; i<360; i+=3)
            {
                bool major = i%15==0;
                Segment(c,Polar(i,140),Polar(i,major?127:134),major?Light:Faint,major?2:1,false);
                if (i%45==0)
                {
                    Point t = Polar(i,157);
                    Caption(c,directions[i/45],t.X,t.Y,i%90==0?18:13,i==0?Mint:(i%90==0?Brushes.White:Light),true);
                }
            }
            if (expired)
            {
                Caption(c,Ui.T("Unavailable"),171,171,Ui.Sinhala?13:17,Light,true);
                return;
            }
            if (double.IsNaN(target))
            {
                Circle(c,171,171,80,Faint,Dark);
                var pin=new Path {Data=Geometry.Parse("M16,34 C12,29 3,20 3,14 A13,13 0 1 1 29,14 C29,20 20,29 16,34Z"),
                    Stroke=Mint,StrokeThickness=2.4,StrokeLineJoin=PenLineJoin.Round};
                Add(c,pin,155,126);
                Circle(c,171,140,4,Mint,Mint);
                Caption(c,Ui.T("ChoosePoint"),171,184,Ui.Sinhala?15:16,Brushes.White,true);
                Caption(c,Ui.T("ForBearing"),171,207,13,Light,false);
                return;
            }
            Segment(c,Polar(target,75),Polar(target,129),Amber,5,false);
            Add(c,new Polygon {Fill=Amber,Points=new PointCollection {
                Polar(target,146),Polar(target-5.4,119),Polar(target,124),Polar(target+5.4,119)}},0,0);
            Circle(c,171,171,76,Faint,Dark);
            Caption(c,Ui.T("Bearing"),171,139,11,Light,true);
            Caption(c,target.ToString("F1")+"°",171,169,34,Amber,true);
            string direction=target==270?"West":Math.Abs(270-target).ToString("F1")+(target>270?"° N of W":"° S of W");
            if(Ui.Sinhala)direction=target==270?"බටහිර":
                (target>270?"බටහිරින් උතුරට ":"බටහිරින් දකුණට ")+Math.Abs(270-target).ToString("F1")+"°";
            Caption(c,direction,171,205,Ui.Sinhala?11:13,Brushes.White,false);
        }

        internal static void Ring(Canvas c, double angle, bool animate)
        {
            c.Children.Clear();
            var hub=Color("#E1EAEF");
            Circle(c,95,93,72,Light,hub);
            Circle(c,95,93,54,Faint,Dark);
            Func<double,double,Point> at=(a,r)=>new Point(95+r*Math.Sin(a*Pointing.Rad),93-r*Math.Cos(a*Pointing.Rad));
            for(int n=-180;n<180;n+=5)
                Segment(c,at(n,70),at(n,n%15==0?59:65),Ink,n%15==0?1.7:1,false);
            Caption(c,"0°",95,9,12,Ink,true);
            Caption(c,"90°",10,93,12,Ink,false);
            Caption(c,"90°",180,93,12,Ink,false);
            if(double.IsNaN(angle)){Circle(c,95,93,39,Faint,null);Caption(c,"LNB",95,93,17,Light,true);return;}
            var path=new Polyline {Stroke=Teal,StrokeThickness=4};
            for(int i=0;i<=64;i++) path.Points.Add(at(angle*i/64,73));
            Add(c,path,0,0);
            double sign=Math.Sign(angle);
            Add(c,new Polygon{Fill=Teal,Points=new PointCollection {
                at(angle,73),at(angle-sign*10,80),at(angle-sign*10,66)}},0,0);
            var wheel=new Canvas{Width=190,Height=182};
            var rotation=new RotateTransform(angle,95,93);
            wheel.RenderTransform=rotation;
            Add(c,wheel,0,0);
            Circle(wheel,95,93,40,Faint,null);
            Segment(wheel,at(0,3),at(0,45),Amber,5,false);
            Add(wheel,new Polygon{Fill=Amber,Points=new PointCollection {
                at(0,59),at(-10,40),at(10,40)}},0,0);
            Circle(wheel,95,93,9,null,Amber);
            Circle(wheel,95,93,4,null,Dark);
            if(animate)
            {
                var motion=new System.Windows.Media.Animation.DoubleAnimation(0,angle,TimeSpan.FromSeconds(1.6));
                motion.AccelerationRatio=.2;
                motion.DecelerationRatio=.3;
                motion.FillBehavior=System.Windows.Media.Animation.FillBehavior.Stop;
                rotation.BeginAnimation(RotateTransform.AngleProperty,motion);
            }
        }

        internal static void Elevation(Canvas c, double angle)
        {
            c.Children.Clear();
            bool empty=double.IsNaN(angle);
            Func<double,double,Point> ray = (a,r)=>new Point(14+r*Math.Cos(a*Pointing.Rad),111-r*Math.Sin(a*Pointing.Rad));
            for(int n=0;n<=90;n+=3)
                Segment(c,ray(n,n%15==0?91:97),ray(n,101),n%15==0?Ink:Light,1.5,false);
            Segment(c,ray(0,0),ray(0,182),Ink,1.4,false);
            Segment(c,ray(0,0),ray(90,104),Ink,1,true);
            Caption(c,"90°",-3,12,13,Ink,true);
            Caption(c,"0°",187,124,13,Ink,true);
            if(empty)Caption(c,"45°",99,26,12,Ink,false);
            if(empty)
            {
                Circle(c,14,111,5,null,Ink);
                Caption(c,Ui.T("Horizon"),157,95,13,Ink,false);
                return;
            }
            var sector = new Polygon {Fill=Color("#D5F4ED")};
            sector.Points.Add(ray(0,0));
            for(int i=0;i<=50;i++) sector.Points.Add(ray(angle*i/50,78));
            Add(c,sector,0,0);
            Segment(c,ray(0,0),ray(angle,127),Teal,3.5,false);
            Point tip=ray(angle,127);
            Circle(c,tip.X,tip.Y,6,null,Teal);
            Circle(c,14,111,4,null,Teal);
            Caption(c,Ui.T("PathLabel"),162,39,12,Teal,true);
        }
    }
}
