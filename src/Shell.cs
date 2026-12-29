using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Media;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shell;
using System.Windows.Threading;

namespace Zhijian
{
    internal sealed partial class Shell : Window
    {
        readonly Storage storage;
        readonly Notebook book;
        readonly Dictionary<Board,History> histories = new Dictionary<Board,History>();
        readonly Dictionary<Board,Tuple<double,Vector>> views = new Dictionary<Board,Tuple<double,Vector>>();
        internal readonly BoardView board = new BoardView();
        readonly Grid root=new Grid(), body=new Grid(), stage=new Grid();
        DockPanel header;
        StackPanel tabs;
        ScrollViewer scroller;
        readonly DispatcherTimer saveTimer = new DispatcherTimer { Interval=TimeSpan.FromMilliseconds(400) };
        readonly DispatcherTimer toastTimer = new DispatcherTimer { Interval=TimeSpan.FromSeconds(2.1) };
        readonly Border toast=new Border();
        TextBlock zoom;
        readonly Dictionary<string,SoundPlayer> sounds=new Dictionary<string,SoundPlayer>();
        Button tear,bin,sound,undo,redo,maximize;
        bool dirty;
        Board current { get { return book.Current; } }
        History history
        {
            get
            {
                if (!histories.ContainsKey(current)) histories[current]=new History();
                return histories[current];
            }
        }

        internal Shell(Notebook data,Storage store)
        {
            book=data;storage=store;
            L.Use(book.Language);
            book.Language=L.Code;
            Icon=Art.Image("app.ico");
            UseLayoutRounding=true; Background=Art.B("#FFFCF6");
            WindowStartupLocation=WindowStartupLocation.CenterScreen;
            Rect area=SystemParameters.WorkArea;
            MinWidth=Math.Min(720,area.Width);MinHeight=Math.Min(485,area.Height);
            Width=Math.Min(area.Width,book.WindowWidth>0?book.WindowWidth:Math.Min(1280,area.Width*.91));
            Height=Math.Min(area.Height,book.WindowHeight>0?book.WindowHeight:Math.Min(802,area.Height*.92));
            WindowChrome.SetWindowChrome(this,new WindowChrome { CaptionHeight=0,ResizeBorderThickness=new Thickness(6),GlassFrameThickness=new Thickness(0),CornerRadius=new CornerRadius(0),UseAeroCaptionButtons=false });
            Content=root;
            body.RowDefinitions.Add(new RowDefinition { Height=new GridLength(62) });
            body.RowDefinitions.Add(new RowDefinition());
            root.Children.Add(body);
            board.Model=current;
            Grid.SetRow(stage,1);
            stage.ClipToBounds=true;
            body.Children.Add(stage);
            stage.Children.Add(board);
            RebuildChrome(); BindInput();
            board.ZoomChanged=delegate { zoom.Text=(board.Scale*100).ToString(board.Scale<.1?"0.#":"0")+"%"; AlignEditor(); };
            toastTimer.Tick+=delegate { toast.Visibility=Visibility.Collapsed;toastTimer.Stop(); };
            saveTimer.Tick+=delegate { Save(false); };
            StateChanged+=delegate { FrameState(); };
            if (book.Maximized) WindowState=WindowState.Maximized;
            FrameState();
            Loaded+=delegate { board.Focus(); };
            Deactivated+=delegate { CancelGesture(); };
            Closing+=delegate(object sender,System.ComponentModel.CancelEventArgs e)
            {
                CancelGesture(); EndEdit();
                if (WindowState==WindowState.Normal) { book.WindowWidth=ActualWidth; book.WindowHeight=ActualHeight; }
                else if (!RestoreBounds.IsEmpty) { book.WindowWidth=RestoreBounds.Width;book.WindowHeight=RestoreBounds.Height; }
                if (WindowState!=WindowState.Minimized) book.Maximized=WindowState==WindowState.Maximized;
                dirty=true;
                if(!Save(true))e.Cancel=true;
            };
        }

        void FrameState()
        {
            bool full=WindowState==WindowState.Maximized;
            Thickness t = SystemParameters.WindowResizeBorderThickness;
            root.Margin=full?new Thickness(t.Left+4,t.Top+4,t.Right+4,t.Bottom+4):new Thickness(0);
            maximize.Content=Art.Icon(full?"M8,8 V5 H19 V16 H16 M5,8 H16 V19 H5 Z":"M5,5 H19 V19 H5 Z",16,"#453F38",1.5);
            maximize.ToolTip=full?L.T("还原","元に戻す","Restore"):L.T("最大化","最大化","Maximize");
        }
        internal static TextBlock Label(string s,double size=14,bool bold=false,string color="#39352E")
        {
            return new TextBlock { Text=s, FontSize=size,FontFamily=Art.UI,FontWeight=bold?FontWeights.Bold:FontWeights.Normal,
                VerticalAlignment=VerticalAlignment.Center, Foreground=Art.B(color) };
        }
        static Border Card(UIElement content,int radius)
        {
            return new Border { Background=Art.B("#FFFCF6"), CornerRadius=new CornerRadius(radius), Child=content,
                BorderBrush=Art.B("#36A2794B"),BorderThickness=new Thickness(1),
                Effect=new DropShadowEffect { Color=Art.C("#452207"),Direction=273,ShadowDepth=4,BlurRadius=14,Opacity=.22 } };
        }
        static ControlTemplate ButtonStyle(double radius)
        {
            var border=new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty,new CornerRadius(radius));
            border.SetValue(Border.BackgroundProperty,new TemplateBindingExtension(Button.BackgroundProperty));
            border.SetValue(Border.PaddingProperty,new TemplateBindingExtension(Button.PaddingProperty));
            var content=new FrameworkElementFactory(typeof(ContentPresenter));
            content.SetValue(ContentPresenter.HorizontalAlignmentProperty,new TemplateBindingExtension(Button.HorizontalContentAlignmentProperty));
            content.SetValue(ContentPresenter.VerticalAlignmentProperty,VerticalAlignment.Center);
            border.AppendChild(content);
            return new ControlTemplate(typeof(Button)) { VisualTree=border };
        }
        static Button Btn(object content,string tip, Action click,double width=36,double height=36,string hover="#11000000",string normal="#00000000",double radius=7)
        {
            var b=new Button { Content=content,Height=height,Width=width,Cursor=Cursors.Hand,Focusable=false,Padding=new Thickness(0),
                Background=Art.B(normal),Template=ButtonStyle(radius),HorizontalContentAlignment=HorizontalAlignment.Center };
            if(!String.IsNullOrEmpty(tip))
            {
                b.ToolTip=tip;
                System.Windows.Automation.AutomationProperties.SetName(b,tip);
            }
            ToolTipService.SetInitialShowDelay(b,450);
            b.MouseEnter+=delegate { b.Background=Art.B(hover); };
            b.MouseLeave+=delegate { b.Background=Art.B(normal); };
            b.IsEnabledChanged+=delegate { b.Opacity=b.IsEnabled?1:.34; };
            if(click!=null) b.Click+=delegate { click(); };
            return b;
        }
        static Border Rule(int height=20)
        {
            return new Border { Background=Art.B("#E2DDD4"),Width=1,Height=height,VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(9,0,9,0) };
        }
        static StackPanel Row(params UIElement[] items)
        {
            var r=new StackPanel { Orientation=Orientation.Horizontal,VerticalAlignment=VerticalAlignment.Center };
            foreach (var item in items) r.Children.Add(item);
            return r;
        }
        static void AddDock(DockPanel panel,UIElement item,Dock dock)
        {
            DockPanel.SetDock(item,dock);panel.Children.Add(item);
        }
        void ChangeLanguage(string code)
        {
            if(code==book.Language)return;
            CancelGesture();EndEdit();board.FinishSlide();
            L.Use(code);book.Language=L.Code;
            board.ClearCache();
            RebuildChrome();FrameState();
            board.Focus();Dirty();Save(false);
        }
        void RebuildChrome()
        {
            Title=L.Brand+L.T(" · 便签板"," · 付箋ボード"," · Sticky notes");
            FontFamily=Art.UI;
            Language=System.Windows.Markup.XmlLanguage.GetLanguage(L.Culture.IetfLanguageTag);
            if(header!=null)body.Children.Remove(header);
            while(stage.Children.Count>1)stage.Children.RemoveAt(stage.Children.Count-1);
            toast.Visibility=Visibility.Collapsed;
            tabs=new StackPanel { Orientation=Orientation.Horizontal };
            scroller=new ScrollViewer {HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
            zoom=Label((board.Scale*100).ToString(board.Scale<.1?"0.#":"0")+"%",13,true);
            BuildHeader();BuildTools();BuildTabs();BindTray();
        }
        void BuildHeader()
        {
            var bar=new DockPanel { Background=Art.B("#FFFCF7"), LastChildFill=true };
            header=bar;body.Children.Add(bar);
            var brand=Row(new Image { Source=Icon,Width=34,Height=34,Margin=new Thickness(16,0,8,0) },Label(L.Brand,20,true),new Border { Width=5 },Rule(23));
            AddDock(bar,brand,Dock.Left);
            undo=Btn(Art.Icon(Art.Undo),L.T("撤销","元に戻す","Undo")+"  Ctrl+Z",()=>Step(false));
            redo=Btn(Art.Icon(Art.Redo),L.T("重做","やり直す","Redo")+"  Ctrl+Y",()=>Step(true));
            sound=Btn(null,null,()=>{ book.Sound=!book.Sound;SoundIcon();Dirty();if(book.Sound)Play("tack");});
            SoundIcon();
            var size=Btn(Art.Icon(Art.Resize,20),L.Size,SizeDialog);
            var lang=Btn(Row(Art.Icon(Art.Globe,18),new Border {Width=5},Label(L.T("中","日","EN"),12,true)),L.T("切换语言","言語を切り替える","Change language"),null,52);
            lang.Click+=delegate { LanguageMenu(lang); };
            var more=Btn(Art.Icon(Art.More,19,"#544D42",3.7),L.T("更多","その他","More"),null);
            more.Click+=delegate { BoardMenu(more); };
            var min=Btn(Art.Icon("M5,12 H19",16),L.T("最小化","最小化","Minimize"),()=>WindowState=WindowState.Minimized,42,40);
            maximize=Btn(null,null,ToggleWindow,42,40);
            var close=Btn(Art.Icon(Art.Close,16),L.T("关闭","閉じる","Close"),Close,42,40,"#FFD6CA");
            var actions=Row(undo,redo,Rule(),size,sound,lang,more,Rule(),min,maximize,close);
            actions.Margin=new Thickness(0,0,6,0);
            AddDock(bar,actions,Dock.Right);
            var wrap=new DockPanel { LastChildFill=false };
            scroller.Content=tabs;
            scroller.PreviewMouseWheel+=delegate(object sender,MouseWheelEventArgs e) { scroller.ScrollToHorizontalOffset(scroller.HorizontalOffset-e.Delta);e.Handled=true; };
            var add=Btn(Art.Icon(Art.Plus,20),L.NewBoard+"  Ctrl+N",NewBoardDialog);
            add.Margin=new Thickness(4,0,4,0);
            wrap.SizeChanged+=delegate { scroller.MaxWidth=Math.Max(55,wrap.ActualWidth-44); };
            AddDock(wrap,scroller,Dock.Left); AddDock(wrap,add,Dock.Left);
            bar.Children.Add(wrap);
            bar.MouseLeftButtonDown+=delegate(object sender,MouseButtonEventArgs e)
            {
                if(e.ClickCount>=2)ToggleWindow();
                else if (e.LeftButton==MouseButtonState.Pressed) DragMove();
            };
            SetUndo();
        }
        void ToggleWindow() { WindowState=WindowState==WindowState.Maximized?WindowState.Normal:WindowState.Maximized; }
        void BuildTabs()
        {
            tabs.Children.Clear();
            foreach (Board b in book.Boards)
            {
                bool active=b==current;
                var name=Label(b.DisplayName,14,active,active?"#352F27":"#706B60");
                name.MaxWidth=142;name.TextTrimming=TextTrimming.CharacterEllipsis;
                name.Margin=new Thickness(8,0,6,0);
                var row=Row(Art.Icon(Art.Layout,18,active?"#DD5730":"#8D8579"),name);
                if(active)row.Children.Add(Art.Icon(Art.Down,14));
                Button tab=Btn(row,b.DisplayName,null,double.NaN,40);
                tab.Padding=new Thickness(12,0,12,0);
                tab.Click+=delegate { if (b!=current) Switch(b); else BoardMenu(tab); };
                tab.PreviewMouseRightButtonUp+=delegate(object sender,MouseButtonEventArgs e)
                {
                    if(b!=current) Switch(b);
                    BoardMenu(null);e.Handled=true;
                };
                var box=new Grid { Margin=new Thickness(2,0,2,0) };
                box.Children.Add(tab);
                if(active)
                {
                    box.Children.Add(new Border { Height=3,Background=Art.B("#E86238"),VerticalAlignment=VerticalAlignment.Bottom,Margin=new Thickness(9,0,9,0),CornerRadius=new CornerRadius(2,2,0,0) });
                    Dispatcher.BeginInvoke(DispatcherPriority.Loaded,new Action(()=>tab.BringIntoView()));
                }
                tabs.Children.Add(box);
            }
        }
        Button Tool(bool trash)
        {
            var stack=new StackPanel();
            stack.Children.Add(Art.Illustration(trash));
            var txt=Label(trash?L.T("废纸篓","ゴミ箱","Trash"):L.T("撕一张","新規付箋","New note"),12.5,true,"#514839");
            txt.HorizontalAlignment=HorizontalAlignment.Center;txt.Margin=new Thickness(0,4,0,0);
            stack.Children.Add(txt);
            return Btn(stack,trash?L.T("拖入便签丢弃 · Ctrl+Z 可撤销","ここにドラッグして削除 · Ctrl+Z で元に戻す","Drag here to delete · Ctrl+Z to undo"):
                L.T("点击或拖出一张便签","クリックまたはドラッグで付箋を追加","Click or drag to add a note")+"  Ctrl+T",null,68,86,trash?"#FFF0E9":"#FFF5D1");
        }
        void BuildTools()
        {
            tear=Tool(false); bin=Tool(true);
            var tools=new StackPanel { Margin=new Thickness(5) };
            tools.Children.Add(tear);
            tools.Children.Add(new Border { Height=1,Width=48,Margin=new Thickness(0,4,0,4),Background=Art.B("#E6DFD2") });
            tools.Children.Add(bin);
            var tray=Card(tools,17);
            tray.HorizontalAlignment=HorizontalAlignment.Left;tray.VerticalAlignment=VerticalAlignment.Center;tray.Margin=new Thickness(22,0,0,0);
            stage.Children.Add(tray);
            var buttons=Row(Btn(Art.Icon(Art.Minus,17),L.T("缩小","縮小","Zoom out"),()=>ZoomCenter(board.Scale/1.2),33,32),
                Btn(zoom,L.T("恢复到 100%","100% に戻す","Reset to 100%"),()=>ZoomCenter(1),58,32),
                Btn(Art.Icon(Art.Plus,17),L.T("放大","拡大","Zoom in"),()=>ZoomCenter(board.Scale*1.2),33,32),
                new Border { Width=1,Height=16,Background=Art.B("#D9D3C8"),Margin=new Thickness(5,0,5,0) },
                Btn(Art.Icon(Art.Fit,18),L.Fit+"  Ctrl+0",Fit,33,32));
            buttons.Margin=new Thickness(4);
            var controls=Card(buttons,12);
            controls.VerticalAlignment=VerticalAlignment.Bottom;controls.HorizontalAlignment=HorizontalAlignment.Right;controls.Margin=new Thickness(0,0,22,20);
            stage.Children.Add(controls);
            toast.Padding=new Thickness(17,10,17,10);toast.CornerRadius=new CornerRadius(10);
            toast.Background=Art.B("#F2312E2A");toast.Visibility=Visibility.Collapsed;toast.IsHitTestVisible=false;
            toast.HorizontalAlignment=HorizontalAlignment.Center;toast.VerticalAlignment=VerticalAlignment.Bottom;toast.Margin=new Thickness(0,0,0,23);
            stage.Children.Add(toast);
        }

        internal void Message(string text)
        {
            toast.Child=Label(text,13,false,"#FFFFFF");toast.Visibility=Visibility.Visible;
            toastTimer.Stop();toastTimer.Start();
        }
        void SoundIcon()
        {
            sound.Content=Art.Icon(book.Sound?Art.Sound:Art.Muted);
            sound.ToolTip=book.Sound?L.T("关闭音效","効果音をオフにする","Mute sounds"):L.T("开启音效","効果音をオンにする","Enable sounds");
        }
        void Play(string key)
        {
            if (!book.Sound) return;
            try
            {
                SoundPlayer player;
                if (!sounds.TryGetValue(key,out player))
                {
                    player=new SoundPlayer(Assembly.GetExecutingAssembly().GetManifestResourceStream(key+".wav"));
                    player.Load();
                    sounds.Add(key,player);
                }
                player.Play();
            }
            catch (Exception) { book.Sound=false; SoundIcon(); Message(L.T("音效设备不可用，已静音","音声デバイスがないため、消音しました","Audio unavailable. Sounds muted.")); }
        }
        void SetUndo()
        {
            undo.IsEnabled=history.CanUndo || (editor!=null && editor.CanUndo);
            redo.IsEnabled=history.CanRedo || (editor!=null && editor.CanRedo);
        }
        void Changed(Board before)
        {
            history.Record(before);
            Dirty();SetUndo();board.InvalidateVisual();
        }
        void Dirty()
        {
            dirty=true;
            saveTimer.Stop();saveTimer.Start();
        }
        bool Save(bool closing)
        {
            saveTimer.Stop();
            if (!dirty)return true;
            if (gesture!=Gesture.None) { saveTimer.Start();return false; }
            try { storage.Write(book);dirty=false;return true; }
            catch(Exception e)
            {
                if(closing)return MessageBox.Show(this,L.T("未能保存便签。","付箋を保存できません。","Failed to save notes.")+"\n"+e.Message+"\n"+L.T("仍要退出吗？","保存せずに終了しますか？","Exit without saving?"),L.Brand,MessageBoxButton.YesNo,MessageBoxImage.Warning,MessageBoxResult.No)==MessageBoxResult.Yes;
                Message(L.T("保存失败，请检查本地磁盘空间和权限","保存できません。空き容量とアクセス権を確認してください。","Could not save. Check disk space and permissions."));
                return false;
            }
        }
        void Step(bool forward)
        {
            if (editor!=null && (forward?editor.CanRedo:editor.CanUndo))
            {
                if (forward)editor.Redo();else editor.Undo();
                SetUndo();return;
            }
            EndEdit();
            bool auto=current.AutoSize;double w=current.Width,h=current.Height;
            if (!history.Step(current,forward))return;
            board.ClearCache();Dirty();SetUndo();
            if (auto!=current.AutoSize || w!=current.Width || h!=current.Height)board.Fit();
        }
        void Switch(Board b)
        {
            CancelGesture(); EndEdit();
            if (board.Model==b)return;
            int next=book.Boards.IndexOf(b);
            int direction=next<book.Active?-1:1;
            if (book.Boards.Contains(board.Model))
            {
                if(board.FitMode) views.Remove(board.Model);else views[board.Model]=Tuple.Create(board.Scale,board.Offset);
            }
            board.Slide(direction);
            book.Active=next;board.Model=b;
            board.ClearCache();BuildTabs();SetUndo();Dirty();
            if(views.ContainsKey(b))
            {
                board.FitMode=false; board.Scale=views[b].Item1;board.Offset=views[b].Item2; board.ViewChanged();
            }
            else board.Fit();
            toast.Visibility=Visibility.Collapsed;
            board.Focus();
        }
    }
}
