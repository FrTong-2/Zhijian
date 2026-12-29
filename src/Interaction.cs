using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;

namespace Zhijian
{
    internal sealed partial class Shell
    {
        enum Gesture { None, Peel, Move, Link, Pan, Resize }
        Gesture gesture;
        Board beforeDrag, beforeEdit;
        Note held;
        TextBox editor;
        Point origin, initial;
        Vector initialOffset;
        bool moved, trashHot;
        const double threshold=4;

        void BindTray()
        {
            tear.PreviewMouseLeftButtonDown+=delegate(object s, MouseButtonEventArgs e)
            {
                if(gesture!=Gesture.None)return;
                board.FinishSlide();EndEdit();board.Selected=null;
                StartGesture(Gesture.Peel,null,e.GetPosition(board));e.Handled=true;
            };
            bin.Click+=delegate { EndEdit();Message(L.T("把便签拖到这里丢弃，按 Ctrl+Z 可以撤销","ここに付箋をドラッグして削除。Ctrl+Z で元に戻せます。","Drag a note here to delete it. Press Ctrl+Z to undo.")); };
        }
        void BindInput()
        {
            board.PreviewMouseDown+=Down;
            board.MouseMove+=Move;
            board.PreviewMouseUp+=Up;
            board.MouseLeave+=delegate { if(gesture==Gesture.None && board.HoverPin!=null) { board.HoverPin=null;board.InvalidateVisual(); } };
            board.LostMouseCapture+=delegate { if(!board.IsMouseCaptured && gesture!=Gesture.None) CancelGesture(); };
            board.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e)
            {
                if(gesture!=Gesture.None || (editor!=null && editor.IsMouseOver))return;
                EndEdit();
                board.ZoomAt(e.GetPosition(board),board.Scale*Math.Pow(1.12,e.Delta/120.0));e.Handled=true;
            };
            PreviewKeyDown+=HandleKeys;
        }
        void StartGesture(Gesture kind,Note n,Point p)
        {
            board.Focus();gesture=kind;held=n;origin=p;moved=false;
            initialOffset=board.Offset;
            if (n!=null) initial=kind==Gesture.Resize?new Point(n.W,n.H):new Point(n.X,n.Y);
            if (kind!=Gesture.Pan && kind!=Gesture.Link)beforeDrag=current.Snapshot();
            board.CaptureMouse();
            board.Cursor=kind==Gesture.Pan?Cursors.ScrollAll:kind==Gesture.Resize?Cursors.SizeNWSE:kind==Gesture.Link?Cursors.Cross:Cursors.Hand;
        }
        void Down(object sender,MouseButtonEventArgs e)
        {
            if (gesture!=Gesture.None || (editor!=null && editor.IsMouseOver))return;
            board.FinishSlide();
            Point pos=e.GetPosition(board), p=board.ToBoard(pos);
            EndEdit();board.Focus();
            Note n=board.HitNote(p);
            e.Handled=true;
            if(e.ChangedButton==MouseButton.Right)
            {
                board.Selected=n;board.InvalidateVisual();
                if (n!=null)NoteMenu(n);
                else
                {
                    ThreadLink l=board.HitString(p);
                    if(l!=null) ThreadMenu(l);
                    else BlankMenu(p);
                }
                return;
            }
            if (e.ChangedButton==MouseButton.Middle || Keyboard.IsKeyDown(Key.Space))
            {
                StartGesture(Gesture.Pan,null,pos);return;
            }
            if (e.ChangedButton!=MouseButton.Left) return;
            board.Selected=n;board.InvalidateVisual();
            if (n==null)
            {
                if (e.ClickCount==2)CreateAt(p);
                else StartGesture(Gesture.Pan,null,pos);
            }
            else if(board.HitPin(n,p)) StartGesture(Gesture.Link,n,pos);
            else if(board.HitCorner(n,p)) StartGesture(Gesture.Resize,n,pos);
            else if(e.ClickCount==2) BeginEdit(n);
            else StartGesture(Gesture.Move,n,pos);
        }
        bool Inside(FrameworkElement control,Point pos,double pad)
        {
            Point pt=board.TranslatePoint(pos,control);
            return pt.X>=-pad && pt.Y>=-pad && pt.X<control.ActualWidth+pad && pt.Y<control.ActualHeight+pad;
        }
        void MarkTrash(bool hot)
        {
            if(hot==trashHot)return;
            trashHot=hot;
            bin.Background=Art.B(hot?"#FFD9C6":"#00000000");
            bin.RenderTransformOrigin=new Point(.5,.5);
            bin.RenderTransform=new ScaleTransform(hot?1.08:1,hot?1.08:1);
        }
        void Move(object sender,MouseEventArgs e)
        {
            Point pos=e.GetPosition(board), p=board.ToBoard(pos);
            if (gesture==Gesture.None)
            {
                if(editor!=null && editor.IsMouseOver)return;
                Note here=board.HitNote(p);
                bool pin=here!=null && board.HitPin(here,p);
                Note highlight=pin?here:null;
                if(board.HoverPin!=highlight) { board.HoverPin=highlight; board.InvalidateVisual(); }
                board.Cursor=pin?Cursors.Cross:here==null?Cursors.Arrow:board.HitCorner(here,p)?Cursors.SizeNWSE:Cursors.Hand;
                return;
            }
            UpdateGesture(pos);
        }
        void UpdateGesture(Point pos)
        {
            Point p=board.ToBoard(pos);
            Vector delta=pos-origin;
            if(!moved)
            {
                if(delta.Length<threshold)return;
                moved=true;board.HoverPin=null;
                if(gesture==Gesture.Peel)
                {
                    held=NewNote();
                    board.Selected=held;current.Notes.Add(held);Play("peel");
                }
                if(gesture==Gesture.Move || gesture==Gesture.Peel || gesture==Gesture.Resize)
                {
                    Raise(held);
                    if(gesture!=Gesture.Resize)board.Floating=held;
                    board.Refresh(held);
                }
            }
            switch (gesture)
            {
                case Gesture.Move:
                case Gesture.Peel:
                    held.X=gesture==Gesture.Move?initial.X+delta.X/board.Scale:p.X-held.W/2;
                    held.Y=gesture==Gesture.Move?initial.Y+delta.Y/board.Scale:p.Y-held.H/2;
                    MarkTrash(Inside(bin,pos,10));
                    break;
                case Gesture.Link:
                    board.StringSource=held;board.StringEnd=p;
                    board.Target=board.HitNote(p,held);break;
                case Gesture.Resize:
                    Vector v=held.Local(p)-held.Local(board.ToBoard(origin));
                    held.W=Math.Max(160,Math.Min(2000,initial.X+v.X));
                    held.H=Math.Max(135,Math.Min(2000,initial.Y+v.Y));
                    if(!current.AutoSize)
                    {
                        held.W=Math.Min(current.Width-held.X-12,held.W);
                        held.H=Math.Min(current.Height-held.Y-16,held.H);
                    }
                    board.Refresh(held);break;
                case Gesture.Pan:
                    board.FitMode=false;board.Offset=initialOffset+delta;break;
            }
            board.InvalidateVisual();
        }
        void Up(object sender,MouseButtonEventArgs e)
        {
            if (gesture==Gesture.None || (e.ChangedButton!=MouseButton.Left && e.ChangedButton!=MouseButton.Middle))return;
            e.Handled=true;
            DropGesture(e.GetPosition(board));
        }
        void DropGesture(Point pos)
        {
            UpdateGesture(pos);
            Note n=held, target=board.Target;
            Gesture kind=gesture;
            Board snapshot=beforeDrag;
            bool drop=trashHot;
            if(kind==Gesture.Peel && moved && (drop || Inside(tear,pos,7) || !new Rect(board.RenderSize).Contains(pos)))
            { CancelGesture();return; }
            ReleaseGesture();
            if(!moved)
            {
                if(kind==Gesture.Peel)CreateAt(FreePoint());
                if(kind==Gesture.Link)Message(L.T("按住大头钉，拖到另一张便签上","ピンを別の付箋へドラッグしてください","Drag the pin onto another note"));
                if(kind==Gesture.Move && current.Notes.Last()!=n) { Raise(n); Dirty(); }
                return;
            }
            if(kind==Gesture.Link && target!=null)
            {
                snapshot=current.Snapshot();
                bool connected=current.Toggle(n,target);
                Changed(snapshot);Play("tack");
                if(!connected)Message(L.T("已解开红线","糸を外しました","Thread removed"));
            }
            if(kind==Gesture.Move || kind==Gesture.Peel || kind==Gesture.Resize)
            {
                if (drop) { Discard(n,snapshot);return; }
                KeepVisible(n);
                current.Constrain(n);
                board.Refresh(n);
                Changed(snapshot);
                if (kind==Gesture.Peel)BeginEdit(n);else if (kind==Gesture.Move)Play("tack");
            }
        }
        void KeepVisible(Note n)
        {
            Rect r=board.Viewport;
            double margin=Math.Min(52,Math.Min(r.Width,r.Height)*.25);
            n.X=Math.Max(r.Left+margin-n.W,Math.Min(n.X,r.Right-margin));
            n.Y=Math.Max(r.Top-3,Math.Min(n.Y,r.Bottom-margin));
        }
        void ReleaseGesture()
        {
            gesture=Gesture.None;
            board.Floating=board.Target=board.StringSource=null;
            beforeDrag=null;held=null;MarkTrash(false);
            if(board.IsMouseCaptured)board.ReleaseMouseCapture();
            board.Cursor=Cursors.Arrow;
            board.InvalidateVisual();
        }
        void CancelGesture()
        {
            if(gesture==Gesture.None)return;
            if (moved && beforeDrag!=null) { current.Restore(beforeDrag); board.ClearCache(); }
            if (gesture==Gesture.Pan)board.Offset=initialOffset;
            ReleaseGesture();
        }
        Note NewNote()
        {
            int i=current.Notes.Count;
            return new Note { Angle=new double[]{-2.5,1.7,-1.2,2.9,-1.9,.9}[i%6], Color=new[]{0,1,2,0,3,4}[i%6] };
        }
        Point FreePoint()
        {
            Rect r=board.Viewport;
            if (!current.AutoSize)r.Intersect(new Rect(0,0,current.Width,current.Height));
            if(r.IsEmpty || (r.Width<160 && board.Scale<1)) { board.Fit();r=board.Viewport; }
            Point mid=new Point(r.X+r.Width/2,r.Y+r.Height/2);
            Point answer=mid;
            double best=Double.PositiveInfinity;
            for (int i=-5;i<=5;i++)for(int j=-5;j<=5;j++)
            {
                Point p=mid+new Vector(i*r.Width/11,j*r.Height/11);
                var rect=new Rect(p.X-122,p.Y-111,244,222);
                if(!r.Contains(rect) || board.ToScreen(rect.TopLeft).X<108)continue;
                double cost=(p-mid).Length*.12;
                foreach(Note n in current.Notes)
                {
                    Rect overlap=Rect.Intersect(n.Bounds,rect);
                    if(!overlap.IsEmpty)cost+=overlap.Width*overlap.Height;
                }
                if(cost<best) { best=cost;answer=p; }
            }
            return answer;
        }
        void CreateAt(Point center)
        {
            EndEdit();
            Board before=current.Snapshot();
            Note n=NewNote();n.X=center.X-n.W/2;n.Y=center.Y-n.H/2;
            KeepVisible(n);current.Constrain(n);current.Notes.Add(n);
            board.Selected=n;Changed(before);Play("peel");BeginEdit(n);
        }
        void Raise(Note n) { current.Notes.Remove(n);current.Notes.Add(n); }
        void Discard(Note n,Board snapshot)
        {
            current.Discard(n);board.Selected=null;board.Refresh(n);
            Changed(snapshot);Play("bin");Message(L.T("已丢弃便签    Ctrl+Z 撤销","付箋を削除しました    Ctrl+Z で元に戻す","Note deleted    Ctrl+Z to undo"));
        }
        void BeginEdit(Note n)
        {
            board.FinishSlide();
            EndEdit();
            board.Selected=n;board.Editing=n;
            beforeEdit=current.Snapshot();
            Raise(n);
            double maxScale=Math.Max(.1,Math.Min((board.ActualWidth-145)/n.W,(board.ActualHeight-50)/n.H));
            if (board.Scale<.68 || board.Scale>maxScale)
                board.ZoomAt(board.ToScreen(n.Pin),Math.Min(maxScale,board.Scale<.68?1:board.Scale));
            Point top=board.ToScreen(new Point(n.X,n.Y));
            double x=Math.Max(112,Math.Min(top.X,board.ActualWidth-n.W*board.Scale-14));
            double y=Math.Max(14,Math.Min(top.Y,board.ActualHeight-n.H*board.Scale-14));
            if (Math.Abs(x-top.X)+Math.Abs(y-top.Y)>1)
            {
                board.Offset+=new Vector(x-top.X,y-top.Y);
                board.FitMode=false;
            }
            editor=new TextBox {
                Text=L.DisplayText(n), FontSize=17.5,FontFamily=Art.PaperFont,TextWrapping=TextWrapping.Wrap,
                Background=Brushes.Transparent,BorderThickness=new Thickness(0),Padding=new Thickness(0),AcceptsReturn=true,
                Foreground=Art.B("#322D25"),SelectionBrush=Art.B("#DB6737"),CaretBrush=Art.B("#442B1B"),
                VerticalScrollBarVisibility=ScrollBarVisibility.Auto, HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
                FocusVisualStyle=null,Cursor=Cursors.IBeam,UndoLimit=120
            };
            TextBlock.SetLineHeight(editor,28);
            editor.TextChanged+=delegate
            {
                if (editor==null)return;
                Note original=beforeEdit.Notes.Find(t=>t.Id==n.Id);
                bool unedited=editor.Text==L.DisplayText(original);
                n.Text=unedited?original.Text:editor.Text;
                n.Sketch=unedited?original.Sketch:0;
                board.Refresh(n);Dirty();SetUndo();
            };
            board.Children.Add(editor);AlignEditor();board.InvalidateVisual();
            editor.Focus();editor.CaretIndex=editor.Text.Length;
            editor.ScrollToEnd();
        }
        void AlignEditor()
        {
            if(editor==null)return;
            Note n=board.Editing;
            Point q=board.ToScreen(new Point(n.X,n.Y));
            editor.Width=n.W-38;editor.Height=n.H-59;
            Canvas.SetLeft(editor,q.X);Canvas.SetTop(editor,q.Y);
            Matrix m=Matrix.Identity;m.Translate(19,39);m.RotateAt(n.Angle,n.W/2,13);m.Scale(board.Scale,board.Scale);
            editor.RenderTransform=new MatrixTransform(m);
        }
        void EndEdit()
        {
            if(editor==null)return;
            Note n=board.Editing;
            board.Children.Remove(editor); editor=null;
            board.Editing=null;board.Focus();
            if(beforeEdit.Notes.Find(t=>t.Id==n.Id).Text!=n.Text) Changed(beforeEdit);
            beforeEdit=null;board.Refresh(n);SetUndo();
        }
        void ZoomCenter(double scale)
        {
            EndEdit();board.ZoomAt(new Point(board.ActualWidth/2,board.ActualHeight/2),scale);
        }
        void Fit() { EndEdit();board.Fit(); }
        void HandleKeys(object sender,KeyEventArgs e)
        {
            if(dialog!=null)
            {
                if(e.Key==Key.Escape) { CloseDialog();e.Handled=true; }
                else if(e.Key==Key.Enter && acceptDialog!=null) { acceptDialog();e.Handled=true; }
                return;
            }
            bool ctrl=(Keyboard.Modifiers&ModifierKeys.Control)!=0;
            bool shift=(Keyboard.Modifiers&ModifierKeys.Shift)!=0;
            if(e.Key==Key.Escape)
            {
                if(gesture!=Gesture.None)CancelGesture();
                else { EndEdit();board.Selected=null;board.InvalidateVisual(); }
                e.Handled=true;return;
            }
            if(gesture!=Gesture.None)return;
            if(ctrl && e.Key==Key.S) { dirty=true;if(Save(false))Message(L.T("已保存到本机","このパソコンに保存しました","Saved on this PC")); }
            else if(ctrl && e.Key==Key.N) NewBoardDialog();
            else if(ctrl && e.Key==Key.T) CreateAt(FreePoint());
            else if(ctrl && e.Key==Key.Tab) Switch(book.Boards[(book.Active+(shift?-1:1)+book.Boards.Count)%book.Boards.Count]);
            else if(ctrl && (e.Key==Key.D0 || e.Key==Key.NumPad0)) Fit();
            else if(ctrl && e.Key==Key.Enter)EndEdit();
            else if(editor!=null)return;
            else if(ctrl && (e.Key==Key.Z || e.Key==Key.Y))Step(shift || e.Key==Key.Y);
            else if(e.Key==Key.F1)Help();
            else if(board.Selected!=null && e.Key==Key.Delete)Discard(board.Selected,current.Snapshot());
            else if(board.Selected!=null && (e.Key==Key.Enter || e.Key==Key.F2))BeginEdit(board.Selected);
            else return;
            e.Handled=true;
        }
    }
}
