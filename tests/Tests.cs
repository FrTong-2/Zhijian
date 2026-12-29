using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Media.Animation;

namespace Zhijian
{
    internal static class Tests
    {
        [STAThread]
        static int Main()
        {
            try
            {
                var app=new Application();
                var store=new Storage(Path.Combine(".work","test-"+Guid.NewGuid().ToString("N")));
                bool recovered;
                var data=store.Load(out recovered);
                var shell=new Shell(data,store);
                shell.RunChecks();
                var languageStore=new Storage(Path.Combine(store.Folder,"languages"));
                var localized=new Shell(new Notebook { Language="zh",Boards={Board.Welcome()} },languageStore);
                localized.TestLanguages();
                if(Environment.GetEnvironmentVariable("PAPER_PREVIEW")=="1")
                {
                    var sample=new Shell(new Notebook {Boards={Board.Welcome()}},store);
                    sample.Demo();
                }
                Console.WriteLine("PASS");
                GC.KeepAlive(app);
                return 0;
            }
            catch(Exception ex) { Console.WriteLine(ex);return 1; }
        }
    }
    internal sealed partial class Shell
    {
        void Verify(bool ok,string name)
        {
            if(!ok)throw new Exception("FAIL "+name);
            Console.WriteLine("OK "+name);
        }
        internal void TestLanguages()
        {
            bool recovered;
            foreach(string code in new []{"zh","ja","en"})
            {
                ChangeLanguage(code);
                Preview(1152,728,"app-"+code);
                Preview(720,485,"compact-"+code);
                Help();Preview(720,485,"help-"+code);CloseDialog();
                Verify(L.Code==code && book.Language==code && L.DisplayText(current.Notes[0])==L.Example(1),"UI and tutorial "+code);
            }
            current.Name="手写 · 企画 2026";current.DefaultTitle=false;
            var first=current.Notes[0];
            BeginEdit(first);
            Verify(editor.Text.StartsWith("Take a note"),"editor opens translated example");
            editor.Text="自分のメモ · My notes · 计划";
            ChangeLanguage("ja");
            ChangeLanguage("zh");
            ChangeLanguage("en");
            var saved=storage.Load(out recovered);
            Verify(!recovered && saved.Language=="en" && saved.Current.DisplayName=="手写 · 企画 2026" &&
                saved.Current.Notes.Last().Text=="自分のメモ · My notes · 计划" && saved.Current.Links.Count==2,"locale persistence without translating user content");
            Step(false);
            Verify(L.DisplayText(current.Notes[0])==L.Example(1),"undo works across language changes");
            ChangeLanguage("zh");
        }
        void Preview(int width,int height,string name)
        {
            var size=new Size(width,height);
            root.Measure(size);root.Arrange(new Rect(size));root.UpdateLayout();
            var bmp=new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
            bmp.Render(root);
            var png=new PngBitmapEncoder();
            png.Frames.Add(BitmapFrame.Create(bmp));
            using(var f=File.Create(".work/"+name+".png"))png.Save(f);
        }
        internal void Demo()
        {
            const int w=1000,h=640;
            var plan=new Board {Name="周末计划",CorkOffset=498};
            var a=new Note {X=210,Y=158,Color=3,Angle=2,Text="星期六 · 徒步\r\n8 点在地铁口集合\r\n带上水和相机"};
            var b=new Note {X=562,Y=304,Color=0,Angle=-3,Text="野餐清单\r\n□  三明治和水果\r\n□  气泡水\r\n□  野餐垫"};
            var c=new Note {X=922,Y=174,Color=4,Angle=3,Text="星期日 · 洗照片\r\n选几张喜欢的照片，\r\n寄给朋友。"};
            plan.Notes.AddRange(new[]{a,b,c});plan.Toggle(a,b);plan.Toggle(b,c);
            book.Boards.Add(plan);BuildTabs();
            Preview(w,h,"slide00");
            for(int j=0;j<2;j++)
            {
                Switch(book.Boards[1-j]);
                var clock=board.SlideClock;
                clock.Controller.Pause();
                for(int i=1;i<20;i++)
                {
                    clock.Controller.SeekAlignedToLastTick(TimeSpan.FromMilliseconds(i*BoardView.SlideDuration/20.0),TimeSeekOrigin.BeginTime);
                    Preview(w,h,"slide"+(j*20+i).ToString("00"));
                }
                board.FinishSlide();Preview(w,h,"slide"+((j+1)*20).ToString("00"));
            }
        }
        internal void RunChecks()
        {
            Preview(1280,802,"board");
            book.Sound=false;SoundIcon();
            Preview(760,500,"small");
            Preview(1280,802,"normal");
            var a=current.Notes[0];var b=current.Notes[1];var c=current.Notes[2];
            Verify(board.HitNote(a.Pin)==a && board.HitNote(b.Pin)==b,"pin hit tests");
            Point start=board.ToScreen(a.Pin);
            StartGesture(Gesture.Link,a,start);
            DropGesture(board.ToScreen(c.Pin));
            Verify(current.Links.Count==3,"drag pin creates a third edge");
            StartGesture(Gesture.Link,c,board.ToScreen(c.Pin));
            DropGesture(start);
            Verify(current.Links.Count==2,"reverse drag unlinks");
            Point body=board.ToScreen(new Point(a.X+80,a.Y+80));
            Vector delta=new Vector(22.727,14.125);
            double oldX=a.X;
            StartGesture(Gesture.Move,a,body);
            DropGesture(body+delta);
            Verify(Math.Abs(a.X-oldX-delta.X/board.Scale)<.001,"fractional movement");
            StartGesture(Gesture.Move,a,body+delta);
            DropGesture(bin.TranslatePoint(new Point(22,33),board));
            Verify(current.Links.Count==1 && current.Links[0].Has(b) && current.Links[0].Has(c) && current.Notes.Count==2,"bin preserves unrelated edge");
            Step(false);Verify(current.Notes.Count==3 && current.Links.Count==2,"undo restores note with links");
            Step(true);Verify(current.Notes.Count==2 && current.Links.Count==1,"redo");
            Point tool=tear.TranslatePoint(new Point(31,23),board);
            StartGesture(Gesture.Peel,null,tool);
            DropGesture(new Point(365,411));
            Verify(editor!=null && board.Editing!=null,"tear to edit");
            editor.Text="工作清单\r\n周末 写计划 ✏\r\n检查 123";
            Preview(1280,802,"edit");
            EndEdit();
            Verify(current.Notes.Last().Text.Contains("周末"),"multiline text");
            var note=current.Notes.Last();
            StartGesture(Gesture.Resize,note,board.ToScreen(note.Bounds.BottomRight));
            DropGesture(board.ToScreen(note.Bounds.BottomRight)+new Vector(55,25));
            Verify(note.W>290 && note.H>236,"resize");
            board.ZoomAt(new Point(433,112),1.62);
            Point precise=new Point(145.5,273.235);
            Verify((board.ToBoard(board.ToScreen(precise))-precise).Length<.0001,"zoom conversion");
            var first=current;
            NewBoardDialog();acceptDialog();
            Verify(current!=first && current.Notes.Count==0,"new board");
            Verify(board.SlideClock!=null,"full panel transition starts");
            CreateAt(FreePoint());editor.Text="隔离的内容";EndEdit();
            Verify(current.Notes.Count==1 && first.Notes.Count==3,"independent state");
            Switch(first);
            board.FinishSlide();
            Verify(current.Notes.Last().Text.StartsWith("工作清单") && board.Scale==1.62,"switch back restores view");
            Fit();SizeDialog();Preview(1280,802,"size");CloseDialog();
            Verify(Save(false),"initial save");
            bool recovered;var copy=storage.Load(out recovered);
            Verify(!recovered && copy.Boards.Count==2 && copy.Current.Links.Count==1 && copy.Current.Notes.Last().Text.Contains("周末"),"round trip JSON");
            storage.Write(copy);
            File.WriteAllText(Path.Combine(storage.Folder,"boards.json"),"broken test file");
            var restored=storage.Load(out recovered);
            Verify(recovered && restored.Current.Notes.Count==3,"recover backup after damage");
            DeleteBoard();acceptDialog();
            Verify(book.Boards.Count==1 && current!=first,"remove board");
            var x=current.Notes.First();
            var y=new Note { X=x.X+20,Y=x.Y-6 };
            current.Notes.Add(y);
            Verify(board.HitNote(x.Pin)==x && board.HitNote(y.Pin)==y,"overlapping pins");
            var pos=board.ToScreen(new Point(x.X+8,x.Y+40));
            StartGesture(Gesture.Move,x,pos);DropGesture(pos);
            Verify(current.Notes.Last()==x,"raise by exposed paper");
            var saved=x.X;
            StartGesture(Gesture.Move,x,pos);UpdateGesture(pos+new Vector(53,21));CancelGesture();
            Verify(current.Notes.Last().X==saved,"cancel unfinished movement");
            var resized=current.Snapshot();
            current.AutoSize=false;current.Width=360;current.Height=300;
            foreach(Note n in current.Notes)current.Constrain(n);
            Changed(resized);Fit();
            Verify(current.Notes.All(n=>new Rect(0,0,360,300).Contains(n.Bounds)),"shrink board");
            Step(false);
            Verify(current.AutoSize && current.Notes.Last().X==saved,"undo board resize");
            var large=new Board { Name="wide",AutoSize=false,Width=30000,Height=30000 };
            for(int i=0;i<300;i++)
            {
                var n=new Note { X=100+(i%20)*1440, Y=100+(i/20)*1830,Color=i%6,Text="项目 "+i+"\r\n便签测试" };
                large.Notes.Add(n);
                if(i>0)large.Toggle(large.Notes[i-1],n);
            }
            book.Boards.Add(large);Switch(large);
            board.FinishSlide();
            Preview(1280,802,"large");
            board.ZoomAt(new Point(640,370),1);
            Preview(1280,802,"zoom");
            storage.Write(book);
            var big=storage.Load(out recovered).Current;
            Verify(big.Links.Count==299 && big.Notes.Count==300 && big.Height==30000,"300 notes and 299 links on 30000 px board");
        }
    }
}
