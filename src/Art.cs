using System;
using System.Collections.Generic;
using System.Globalization;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;

namespace Zhijian
{
    internal static class Art
    {
        internal static FontFamily UI { get { return L.UserInterface; } }
        internal static FontFamily PaperFont { get { return L.Paper; } }
        internal static readonly string[] Tops = {"#FFF5A9","#C6E9FF","#FFD5C6","#C8F1CF","#E7DAFF","#FFFEF6"};
        internal static readonly string[] Bottoms = {"#FFEA7B","#A9D9FA","#FFBCA8","#ADE7BC","#D5C1F8","#F9F3DC"};
        internal static readonly string[] Swatches = {"#FFDF5C","#8FCBF5","#FFAF99","#91D8A4","#C6A6F7","#F6EFD9"};
        static readonly Dictionary<string,SolidColorBrush> brushes = new Dictionary<string,SolidColorBrush>();
        static readonly Dictionary<string,Geometry> paths = new Dictionary<string,Geometry>();
        internal static Color C(string color) { return (Color)ColorConverter.ConvertFromString(color); }
        internal static SolidColorBrush B(string color)
        {
            SolidColorBrush b;
            if(!brushes.TryGetValue(color,out b))
            {
                b = new SolidColorBrush(C(color)); b.Freeze(); brushes.Add(color,b);
            }
            return b;
        }
        internal static LinearGradientBrush Gradient(string top,string bottom,double x = 0, double y = 1)
        {
            var b = new LinearGradientBrush(C(top),C(bottom),new Point(),new Point(x,y));
            b.Freeze();
            return b;
        }
        internal static Pen P(string color,double thickness)
        {
            var p = new Pen(B(color),thickness) { StartLineCap=PenLineCap.Round, EndLineCap=PenLineCap.Round, LineJoin=PenLineJoin.Round };
            p.Freeze();
            return p;
        }
        static Geometry Shape(string path)
        {
            Geometry g;
            if (!paths.TryGetValue(path,out g))
            {
                g=Geometry.Parse(path); g.Freeze(); paths.Add(path,g);
            }
            return g;
        }
        internal static void Draw(DrawingContext dc,string path,Brush fill,Pen pen=null) { dc.DrawGeometry(fill,pen,Shape(path)); }
        internal static ImageSource Image(string name)
        {
            using (var s=Assembly.GetExecutingAssembly().GetManifestResourceStream(name))
            {
                if (name=="app.ico")
                {
                    var icon=new IconBitmapDecoder(s, BitmapCreateOptions.PreservePixelFormat,BitmapCacheOption.OnLoad);
                    foreach(var frame in icon.Frames) if(frame.PixelWidth==48)return frame;
                }
                BitmapImage bmp = new BitmapImage();
                bmp.BeginInit(); bmp.StreamSource = s; bmp.CacheOption=BitmapCacheOption.OnLoad; bmp.EndInit(); bmp.Freeze();
                return bmp;
            }
        }
        internal static ImageBrush Tile(string name, double size, double opacity)
        {
            var b = new ImageBrush(Image(name)) { TileMode=TileMode.Tile, ViewportUnits=BrushMappingMode.Absolute,
                Viewport=new Rect(0,0,size,size),Opacity=opacity, Stretch=Stretch.Fill };
            b.Freeze();
            return b;
        }

        internal const string Plus = "M5,12 H19 M12,5 V19";
        internal const string Globe = "M12,2.5 A9.5,9.5 0 1 1 11.99,2.5 Z M2.5,12 H21.5 M12,2.5 C6.5,7 6.5,17 12,21.5 C17.5,17 17.5,7 12,2.5 Z";
        internal const string Minus = "M5,12 H19";
        internal const string Fit = "M4,9 V5 Q4,4 5,4 H9 M15,4 H19 Q20,4 20,5 V9 M20,15 V19 Q20,20 19,20 H15 M9,20 H5 Q4,20 4,19 V15 M9,9 H15 V15 H9 Z";
        internal const string Layout = "M5,4 H19 Q21,4 21,6 V18 Q21,20 19,20 H5 Q3,20 3,18 V6 Q3,4 5,4 Z M9,4 V20 M9,11 H21";
        internal const string Down = "M7,10 L12,15 17,10";
        internal const string Undo = "M8,5 L3,10 8,15 M4,10 H13 C19,10 21,14 21,19";
        internal const string Redo = "M16,5 L21,10 16,15 M20,10 H11 C5,10 3,14 3,19";
        internal const string Sound = "M3,9 H7 L12,5 V19 L7,15 H3 Z M16,9 Q18.8,12 16,15 M19,5.8 Q24.6,12 19,18.2";
        internal const string Muted = "M3,9 H7 L12,5 V19 L7,15 H3 Z M16,9 L22,15 M22,9 L16,15";
        internal const string More = "M5,12 h0.1 M12,12 h0.1 M19,12 h0.1";
        internal const string Resize = "M4,8 V4 H8 M16,4 H20 V8 M20,16 V20 H16 M8,20 H4 V16 M8,16 L16,8 M11,8 H16 V13";
        internal const string Close = "M5,5 L19,19 M19,5 L5,19";
        internal static FrameworkElement Icon(string path,double size=19,string color="#504A42",double thickness=1.8)
        {
            var canvas=new Canvas { Width=24,Height=24 };
            canvas.Children.Add(new Path { Data=Shape(path), Stroke=B(color), StrokeThickness=thickness,
                StrokeLineJoin=PenLineJoin.Round, StrokeStartLineCap=PenLineCap.Round, StrokeEndLineCap=PenLineCap.Round });
            return new Viewbox { Width=size,Height=size,Child=canvas };
        }

        internal static Image Illustration(bool bin)
        {
            var group=new DrawingGroup();
            using (var d=group.Open())
            {
                d.DrawRectangle(Brushes.Transparent,null,new Rect(0,0,58,54));
                if (bin)
                {
                    var steel=new LinearGradientBrush();
                    steel.StartPoint=new Point(0,.5); steel.EndPoint=new Point(1,.5);
                    steel.GradientStops.Add(new GradientStop(C("#8C8E91"),0));
                    steel.GradientStops.Add(new GradientStop(C("#E9E9E9"),.2));
                    steel.GradientStops.Add(new GradientStop(C("#D3D5D6"),.52));
                    steel.GradientStops.Add(new GradientStop(C("#94989A"),1));
                    d.DrawEllipse(B("#22191410"),null,new Point(30,47),15,2.8);
                    Draw(d,"M12,16 L16,44 Q29,50 42,44 L46,16 Z",steel,P("#64676A",1.35));
                    Draw(d,"M17,40 Q29,44 41,40 M15,21 Q29,25 43,21",null,P("#FBFFFFFF",1.35));
                    Draw(d,"M19,24 L21,39 M25.5,25 L26,40 M32.5,25 L32,40 M39,24 L37,39",null,P("#797C7D",2.3));
                    d.DrawEllipse(B("#626467"),P("#4B4B4B",1.2),new Point(29,16),17,4.5);
                    Draw(d,"M15,14 L17,7 L25,8 L28,12 L33,5 L41,8 L40,16 Q30,21 16,16 Z",B("#FAF8EF"),P("#93908B",1.2));
                    Draw(d,"M22,14 L25,9 L29,13 L34,10 L37,16",null,P("#CBC8C0",1.6));
                    Draw(d,"M12,16 Q27,24 46,16",null,P("#6C7071",3));
                    Draw(d,"M12,15.5 Q27,23 46,15.5",null,P("#EEEEEF",1.7));
                }
                else
                {
                    d.PushTransform(new RotateTransform(-9,28,28));
                    Draw(d,"M8,12 H47 V46 H8 Z",B("#B89A40"),P("#987533",1.2));
                    Draw(d,"M8,9 H47 V43 H8 Z",B("#FFF7C4"),P("#C5A14B",1));
                    Draw(d,"M8,6 H47 V41 H8 Z",Gradient("#FFF6A2","#FFDF63"),P("#BC8F26",1.25));
                    Draw(d,"M9,8 H46",null,P("#FFFDD5",2));
                    d.Pop();
                    d.DrawEllipse(B("#E65937"),P("#FFFBF2",1.6),new Point(43,39),11,11);
                    Draw(d,"M38,39 H48 M43,34 V44",null,P("#FFFFFF",2.2));
                }
            }
            group.Freeze();
            return new Image { Source=new DrawingImage(group),Width=51,Height=47 };
        }

        static readonly ImageBrush Grain = Tile("grain.png",160,.046);
        static readonly Brush edge = Gradient("#00F8E4B5","#38643B0C");
        static readonly Brush shine = Gradient("#46FFFFFF","#00FFFFFF",.16,.98);
        internal static DrawingGroup Paper(Note n,bool lifted)
        {
            double w=n.W,h=n.H;
            var g = new DrawingGroup();
            var shape=new RectangleGeometry(new Rect(0,0,w,h),1.15,1.15);
            using (DrawingContext d = g.Open())
            {
                d.PushTransform(new TranslateTransform(lifted?6:2,lifted?14:5));
                for (int i=6;i>=0;i--)
                {
                    double blur=(lifted?3:1.55)*i;
                    d.DrawRoundedRectangle(B(lifted?"#0B40240F":"#09371B08"),null,
                        new Rect(-blur+1,-blur*.7+1,w+blur*2-2,h+blur*1.85-3),blur+2,blur+3);
                }
                d.Pop();
                d.PushTransform(new TranslateTransform(0,1.2));
                d.DrawGeometry(B("#580F0600"),null,shape);
                d.Pop();
                var paper = Gradient(Tops[n.Color],Bottoms[n.Color],.13,1);
                d.DrawGeometry(paper,null,shape);
                d.DrawGeometry(shine,null,shape);
                d.DrawGeometry(Grain,null,shape);
                d.PushClip(shape);
                d.DrawRectangle(Gradient("#12A98836","#00C5A647"),null,new Rect(0,0,w,30));
                d.DrawLine(P("#88FFFFFF",1.2),new Point(1,1),new Point(w-1,1));
                d.DrawRectangle(Gradient("#00FFFFFF","#37FFFFFF"),null,new Rect(0,h-40,w,40));
                d.DrawRectangle(Gradient("#1DFFFFFF","#00FFFFFF",1,0),null,new Rect(0,0,13,h));
                d.Pop();
                d.DrawGeometry(null,new Pen(edge,.65),shape);
            }
            g.Freeze();return g;
        }

        static readonly RadialGradientBrush head = Ball();
        static RadialGradientBrush Ball()
        {
            var r = new RadialGradientBrush { Center=new Point(.46,.42),GradientOrigin=new Point(.27,.18),RadiusX=.56,RadiusY=.60 };
            r.GradientStops.Add(new GradientStop(C("#FF9875"),0));
            r.GradientStops.Add(new GradientStop(C("#FF5033"),.26));
            r.GradientStops.Add(new GradientStop(C("#E71A0C"),.56));
            r.GradientStops.Add(new GradientStop(C("#A00704"),.87));
            r.GradientStops.Add(new GradientStop(C("#730703"),1));
            r.Freeze();return r;
        }
        static readonly DrawingGroup[] caps=new DrawingGroup[2];
        internal static void Pin(DrawingContext d,Point p,bool hot)
        {
            int key=hot?1:0;
            if (caps[key]==null)
            {
                var cap=new DrawingGroup();
                using(var g=cap.Open())DrawPin(g,hot);
                cap.Freeze();caps[key]=cap;
            }
            d.PushTransform(new TranslateTransform(p.X,p.Y));
            d.DrawDrawing(caps[key]);d.Pop();
        }
        static void DrawPin(DrawingContext d,bool hot)
        {
            if(hot)
            {
                d.DrawEllipse(B("#64FFF8DC"),P("#FFFBEC",1.5),new Point(),17,17);
                d.PushTransform(new ScaleTransform(1.14,1.14));
            }
            for(int i=0;i<5;i++)
                d.DrawEllipse(B("#18381005"),null,new Point(4,6),8+i*1.3,6+i*1.35);
            d.DrawEllipse(B("#80402011"),null,new Point(0,1),4,3.4);
            d.DrawLine(P("#4D291E",3.2),new Point(),new Point(-2,-6));
            d.DrawEllipse(B("#98130A"),P("#7F1007",.65),new Point(-1,-3),10.3,9.8);
            d.DrawEllipse(head,P("#A52A12",.55),new Point(-1.7,-5),10.5,10);
            Draw(d,"M-9,-8 Q-6,-14 -1,-13",null,P("#9CFFF8E1",1.3));
            d.DrawEllipse(B("#F2FFF7DB"),null,new Point(-5.3,-10),2.1,1.4);
            d.DrawEllipse(B("#7BFFECC5"),null,new Point(-1.1,-10.6),.92,.7);
            Draw(d,"M0,3 Q5,2 6,0",null,P("#66FF8656",1.1));
            if(hot) d.Pop();
        }

        internal static Geometry StringPath(Point a,Point b)
        {
            Vector delta = b-a;
            double slack = Math.Min(64,delta.Length*.097);
            var g = new StreamGeometry();
            using(var c=g.Open())
            {
                c.BeginFigure(a,false,false);
                // Blend continuously between a hanging span and a near-vertical thread.
                double wide=Math.Min(1,Math.Abs(delta.X)/210);
                double down=wide*Math.Min(1,Math.Max(delta.Y/105,0));
                double up=wide*Math.Min(1,Math.Max(-delta.Y/105,0));
                double f=.333+.287*down-.133*up, k=.667-.287*up+.133*down;
                double drift=(1-wide)*Math.Min(19,delta.Length*.06);
                double sag=slack*wide;
                double slope=delta.Y*(1-wide)/3;
                c.BezierTo(new Point(a.X+f*delta.X+drift,a.Y+slope+sag*(1.08-.72*down)),
                    new Point(a.X+k*delta.X+drift,b.Y-slope+sag*(1.08-.72*up)),b,true,true);
            }
            g.Freeze();return g;
        }
        static readonly Pen braid = Twine();
        static Pen Twine()
        {
            var p = new Pen(B("#92FF9473"),1.4);
            p.DashStyle = new DashStyle(new double[]{.7,2.3},0);
            p.Freeze();return p;
        }
        internal static void Thread(DrawingContext d,Geometry g)
        {
            d.PushTransform(new TranslateTransform(1.8,4.2));
            d.DrawGeometry(null,P("#242D1006",6),g);
            d.DrawGeometry(null,P("#4435190F",3.6),g);
            d.Pop();
            d.DrawGeometry(null,P("#881004",3.85),g);
            d.DrawGeometry(null,P("#D12112",3.05),g);
            d.PushTransform(new TranslateTransform(-.4,-.76));
            d.DrawGeometry(null,P("#F34326",1.24),g);
            d.DrawGeometry(null,braid,g); d.Pop();
        }

        static FormattedText Text(string s,double font,bool bold,Brush color)
        {
            return new FormattedText(s,L.Culture,FlowDirection.LeftToRight,
                new Typeface(PaperFont,FontStyles.Normal,bold?FontWeights.Bold:FontWeights.Normal, FontStretches.Normal),font,color,1.0);
        }

        internal static DrawingGroup Lettering(Note n)
        {
            var group=new DrawingGroup();
            using(var d=group.Open())
            {
                double w=n.W-44;
                if(String.IsNullOrEmpty(n.Text))
                {
                    d.DrawText(Text(L.T("双击写字…","ダブルクリックで入力…","Double-click to write…"),17,false,B("#86615038")),new Point(22,43));
                }
                else
                {
                    var s=L.DisplayText(n).Replace("\r\n","\n").Replace('\r','\n');
                    int wrap=s.IndexOf('\n');
                    bool title=wrap>0 && wrap<=18 && Text(s.Substring(0,wrap),21,true,B("#29251F")).Width<=w;
                    double y = title ? 82 : 41;
                    if(title)
                    {
                        var heading=Text(s.Substring(0,wrap),21,true,B("#302B23"));
                        d.DrawText(heading,new Point(22,39));
                        s=s.Substring(wrap+1);
                    }
                    double maxHeight=n.H-y-22;
                    if(s.Length>0 && maxHeight>12)
                    {
                        var body=Text(s,17.5,false,B("#403830"));
                        body.MaxTextWidth=w; body.LineHeight=29; body.MaxTextHeight=maxHeight;
                        body.Trimming=TextTrimming.CharacterEllipsis;
                        d.DrawText(body,new Point(22,y));
                    }
                    if(n.Sketch!=0 && n.H>=213 && n.W>=231)
                    {
                        d.PushTransform(new TranslateTransform(n.W*.5-100,n.H-96));
                        Sketch(d,n.Sketch); d.Pop();
                    }
                }
            }
            group.Freeze();return group;
        }

        static void Sketch(DrawingContext d,int i)
        {
            var ink=P("#494232",2.1);
            if(i==1)
            {
                var dots=P("#655338",1.6).Clone();
                dots.DashStyle=new DashStyle(new double[]{2.4,3},0);
                Draw(d,"M10,53 C28,30 66,34 65,53 C64,69 40,63 50,45 Q64,21 122,42",null,dots);
                Draw(d,"M119,35 Q155,27 188,14 L166,60 L147,46 L139,54 L137,42 Z",B("#46FFFFFF"),ink);
                Draw(d,"M137,42 L184,16 L144,45 L140,53 M144,45 L149,48",null,P("#494232",1.6));
            }
            if(i==2)
            {
                Draw(d,"M25,45 C66,90 133,10 90,16 C57,19 88,88 173,33 M151,33 Q166,33 176,30 L169,49",null,P("#CE4027",3.15));
                Draw(d,"M27,23 L20,14 M16,33 L7,29 M39,19 L38,10",null,ink);
            }
            if(i==3)
            {
                Draw(d,"M111,19 C75,4 59,64 107,69 C141,69 144,21 111,19",null,P("#46392D",2.5));
                Draw(d,"M95,34 L94,39 M113,34 L112,39 M90,48 C97,62 116,58 120,46",null,P("#46392D",2.9));
                Draw(d,"M57,21 Q57,34 45,35 Q56,35 56,47 Q58,36 67,35 Q58,34 57,21 Z M155,10 Q155,22 145,23 Q156,24 155,35 Q157,24 166,23 Q156,23 155,10 Z",B("#FFF5C4"),ink);
            }
        }
    }
}
