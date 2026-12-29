using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Zhijian
{
    internal sealed class BoardView : Canvas
    {
        internal Board Model;
        internal Note Selected, HoverPin, Target, Floating, Editing;
        internal Note StringSource;
        internal Point StringEnd;
        internal double Scale=1;
        internal Vector Offset;
        internal bool FitMode=true;
        internal Action ZoomChanged;
        DrawingGroup previous;
        TranslateTransform track;
        double distance;
        const int Seam=18;
        internal const int SlideDuration=360;
        internal AnimationClock SlideClock { get; private set; }
        readonly ImageBrush texture=Art.Tile("cork.jpg",850,1);
        ImageBrush cork;
        int corkOffset;
        readonly Dictionary<Note,DrawingGroup> papers=new Dictionary<Note,DrawingGroup>();
        readonly Dictionary<Note,DrawingGroup> lettering=new Dictionary<Note,DrawingGroup>();
        readonly Brush light=Art.Gradient("#2BFFF1CE","#100F0300",.34,1);
        readonly Brush shade=Art.Gradient("#360E0200","#000E0200");
        internal BoardView()
        {
            ClipToBounds=true; Focusable=true; Background=Brushes.Transparent;
            FocusVisualStyle=null;
            RenderOptions.SetBitmapScalingMode(this,BitmapScalingMode.LowQuality);
        }
        internal void ClearCache()
        {
            papers.Clear();lettering.Clear();
            HoverPin=Target=Selected=Floating=Editing=StringSource=null;
            InvalidateVisual();
        }
        internal void Refresh(Note n)
        {
            if (n!=null) { papers.Remove(n);lettering.Remove(n); }
            InvalidateVisual();
        }
        internal Point ToBoard(Point p) { return new Point((p.X-Offset.X)/Scale,(p.Y-Offset.Y)/Scale); }
        internal Point ToScreen(Point p) { return new Point(p.X*Scale+Offset.X,p.Y*Scale+Offset.Y); }
        internal Rect Viewport { get { return new Rect(ToBoard(new Point()), ToBoard(new Point(ActualWidth,ActualHeight))); } }
        internal double FitScale
        {
            get
            {
                Rect r=Model.Extent();
                return Math.Max(.005,Math.Min(Model.AutoSize?1.25:1.5,Math.Min(ActualWidth/r.Width,ActualHeight/r.Height)));
            }
        }
        internal void Fit()
        {
            if (Model==null || ActualWidth<=0 || ActualHeight<=0) return;
            FitMode=true;
            Rect r=Model.Extent();
            Scale=FitScale;
            Offset=new Vector((ActualWidth-r.Width*Scale)/2-r.X*Scale,(ActualHeight-r.Height*Scale)/2-r.Y*Scale);
            ViewChanged();
        }
        internal void ZoomAt(Point screen, double s)
        {
            Point center=ToBoard(screen);
            Scale=Math.Max(Math.Min(.18,FitScale),Math.Min(3.2,s));
            Offset=new Vector(screen.X-center.X*Scale,screen.Y-center.Y*Scale);
            FitMode=false; ViewChanged();
        }
        internal void ViewChanged()
        {
            if (ZoomChanged!=null) ZoomChanged();
            InvalidateVisual();
        }
        protected override void OnRenderSizeChanged(SizeChangedInfo info)
        {
            base.OnRenderSizeChanged(info);
            FinishSlide();
            if (FitMode) Fit(); else ViewChanged();
        }
        internal Note HitNote(Point p, Note except=null)
        {
            // Pins are always drawn above the sheets, including in a stack.
            for(int i=Model.Notes.Count-1;i>=0;--i)
            {
                Note n=Model.Notes[i];
                if(n!=except && HitPin(n,p))return n;
            }
            for(int i=Model.Notes.Count-1;i>=0;--i)
            {
                Note n=Model.Notes[i];
                if(n==except)continue;
                Point local=n.Local(p);
                if(new Rect(0,0,n.W,n.H).Contains(local))return n;
            }
            return null;
        }
        internal bool HitPin(Note n,Point p)
        {
            return (n.Pin-p-new Vector(1.5,4)).Length<=Math.Max(17,10/Scale);
        }
        internal bool HitCorner(Note n,Point p)
        {
            var q=n.Local(p);
            return q.X>n.W-24 && q.Y>n.H-24;
        }
        internal ThreadLink HitString(Point p)
        {
            var byId=Model.Notes.ToDictionary(n=>n.Id);
            var pen=Art.P("#000000",Math.Max(12,12/Scale));
            foreach(ThreadLink l in Model.Links)
                if (Art.StringPath(byId[l.A].Pin,byId[l.B].Pin).StrokeContains(pen,p)) return l;
            return null;
        }
        void DrawPaper(DrawingContext d,Note n)
        {
            d.PushTransform(new TranslateTransform(n.X,n.Y));
            d.PushTransform(new RotateTransform(n.Angle,n.W/2,13));
            DrawingGroup paper, text;
            if (!papers.TryGetValue(n,out paper)) papers[n]=paper=Art.Paper(n,n==Floating);
            d.DrawDrawing(paper);
            if (n==Selected || n==Target)
            {
                d.DrawRoundedRectangle(null, Art.P(n==Target?"#FCFFF9":"#A4FFFFFF",(n==Target?3:1.4)/Scale),
                    new Rect(-2,-2,n.W+4,n.H+4),4,4);
            }
            if (n!=Editing)
            {
                if (!lettering.TryGetValue(n,out text)) lettering[n]=text=Art.Lettering(n);
                d.DrawDrawing(text);
            }
            if(n==Selected && n!=Floating)
            {
                d.PushTransform(new TranslateTransform(n.W-11,n.H-11));
                Art.Draw(d,"M-2,0 L9,-11 M3,0 L8,-5",null,Art.P("#755B451E",1.3));
                d.Pop();
            }
            d.Pop(); d.Pop();
        }

        internal void Slide(int direction)
        {
            FinishSlide();
            if(ActualWidth<=0 || ActualHeight<=0)return;
            // Keep a complete, clipped panel. Both panels share one transform so
            // their edges, cork, pins and paper always travel the same distance.
            Selected=HoverPin=null;
            previous=new DrawingGroup();
            using(var old=previous.Open())DrawPanel(old);
            distance=direction*(ActualWidth+Seam);
            var motion=new DoubleAnimation(0,-distance,TimeSpan.FromMilliseconds(SlideDuration))
            {
                EasingFunction=new SineEase { EasingMode=EasingMode.EaseInOut }
            };
            var clock=motion.CreateClock();
            clock.Completed+=delegate { if(clock==SlideClock)FinishSlide(); };
            track=new TranslateTransform();
            track.ApplyAnimationClock(TranslateTransform.XProperty,clock);
            SlideClock=clock;
            InvalidateVisual();
        }
        internal void FinishSlide()
        {
            if(SlideClock==null)return;
            SlideClock=null;previous=null;track=null;
            InvalidateVisual();
        }
        protected override void OnRender(DrawingContext d)
        {
            base.OnRender(d);
            if(Model==null || ActualWidth==0 || ActualHeight==0) return;
            if(previous==null) { DrawPanel(d); return; }
            d.DrawRectangle(Art.B("#482F21"),null,new Rect(RenderSize));
            d.PushTransform(track);
            d.DrawDrawing(previous);
            d.PushTransform(new TranslateTransform(distance,0));
            DrawPanel(d);
            d.Pop();
            // Beveled edges separate the two physical boards while passing.
            double x=distance>0?ActualWidth:-Seam;
            d.DrawRectangle(Art.Gradient("#452511","#291E17",1,0),null,new Rect(x,0,Seam,ActualHeight));
            d.DrawRectangle(Art.Gradient("#B87742","#764221",1,0),null,new Rect(x-1,0,4,ActualHeight));
            d.DrawRectangle(Art.Gradient("#85502F","#DC9F62",1,0),null,new Rect(x+Seam-3,0,4,ActualHeight));
            d.DrawRectangle(Art.B("#91FFF4C7"),null,new Rect(x-2,0,1,ActualHeight));
            d.DrawRectangle(Art.B("#91FFF4C7"),null,new Rect(x+Seam,0,1,ActualHeight));
            d.Pop();
        }
        void DrawPanel(DrawingContext d)
        {
            Rect screen = new Rect(0,0,ActualWidth,ActualHeight);
            d.PushClip(new RectangleGeometry(screen));
            var board = new Rect(Offset.X,Offset.Y,Model.Width*Scale,Model.Height*Scale);
            if (!Model.AutoSize)
            {
                d.DrawRectangle(Art.B("#EDE9E2"),null,screen);
                for(int i=1;i<=8;i++)
                    d.DrawRoundedRectangle(Art.B("#092A1905"),null,new Rect(board.X-i,board.Y-i+3,board.Width+i*2,board.Height+i*2),i,i);
                d.PushClip(new RectangleGeometry(board));
            }
            // Only paint the visible viewport, even for very large projects.
            if(cork==null || corkOffset!=Model.CorkOffset)
            {
                corkOffset=Model.CorkOffset;
                cork=texture.Clone();
                cork.Viewport=new Rect(-(corkOffset%850),-(corkOffset*31%850),850,850);
                cork.Freeze();
            }
            d.DrawRectangle(cork,null,screen);
            d.DrawRectangle(light,null,screen);
            d.DrawRectangle(shade,null,new Rect(0,0,ActualWidth,12));
            if (!Model.AutoSize) d.Pop();
            DrawItems(d);
            d.Pop();
        }
        void DrawItems(DrawingContext d)
        {
            d.PushTransform(new MatrixTransform(Scale,0,0,Scale,Offset.X,Offset.Y));
            Rect view=Viewport;
            view.Inflate(48,48);
            var byId=new Dictionary<string,Note>();
            var visible=new List<Note>();
            foreach (Note n in Model.Notes)
            {
                byId[n.Id]=n;
                if (view.IntersectsWith(n.Bounds)) visible.Add(n);
            }
            var wires=new List<Geometry>();
            foreach (ThreadLink l in Model.Links)
            {
                Point a=byId[l.A].Pin, b=byId[l.B].Pin;
                var area=new Rect(a,b); area.Inflate(30,70);
                if (view.IntersectsWith(area)) wires.Add(Art.StringPath(a,b));
            }
            // During writing the paper sits above loose threads, keeping the text legible.
            foreach (Note n in visible) if(n!=Editing) DrawPaper(d,n);
            foreach (var g in wires) Art.Thread(d,g);
            if(Editing!=null && visible.Contains(Editing)) DrawPaper(d,Editing);
            if (StringSource!=null) Art.Thread(d,Art.StringPath(StringSource.Pin,Target==null?StringEnd:Target.Pin));
            foreach (Note n in visible) Art.Pin(d,n.Pin,n==Target||n==HoverPin||n==StringSource);
            d.Pop();
        }
    }
}
