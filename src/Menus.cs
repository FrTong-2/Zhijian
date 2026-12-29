using System;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;

namespace Zhijian
{
    internal sealed partial class Shell
    {
        Popup menu;
        Border dialog;
        Action acceptDialog;
        StackPanel OpenMenu(FrameworkElement anchor=null)
        {
            EndEdit();
            if(menu!=null)menu.IsOpen=false;
            var items=new StackPanel { Margin=new Thickness(6),MinWidth=168 };
            var panel=Card(items,12);panel.Margin=new Thickness(12);
            panel.Effect=null;
            menu=new Popup { AllowsTransparency=true,StaysOpen=false,Child=panel,
                PlacementTarget=anchor??board, Placement=anchor==null?PlacementMode.MousePoint:PlacementMode.Bottom,
                HorizontalOffset=-12, VerticalOffset=-8 };
            menu.IsOpen=true;
            return items;
        }
        void Item(StackPanel items,string name,Action click,bool danger=false)
        {
            var txt=Label(name,13,false,danger?"#C14327":"#39352E");
            var b=Btn(txt,null,()=>{ menu.IsOpen=false;click(); },double.NaN,36,danger?"#FFEDE5":"#F1EBE1");
            b.HorizontalContentAlignment=HorizontalAlignment.Left;
            b.Padding=new Thickness(13,0,13,0);
            items.Children.Add(b);
        }
        static void Separator(StackPanel items)
        {
            items.Children.Add(new Border { Height=1,Margin=new Thickness(9,5,9,5),Background=Art.B("#E7E0D6") });
        }
        void LanguageMenu(FrameworkElement anchor)
        {
            var items=OpenMenu(anchor);
            for(int i=0;i<L.Codes.Length;i++)
            {
                string code=L.Codes[i];
                Item(items,(code==L.Code?"✓  ":"    ")+L.Names[i],()=>ChangeLanguage(code));
            }
        }
        void NoteMenu(Note n)
        {
            var items=OpenMenu();
            var colors=Row();colors.Margin=new Thickness(6,4,6,4);
            for(int i=0;i<Art.Swatches.Length;i++)
            {
                int c=i;
                var chip=new Border { Background=Art.B(Art.Swatches[i]),Width=22,Height=22,CornerRadius=new CornerRadius(11),
                    BorderBrush=Art.B("#30996D47"),BorderThickness=new Thickness(1) };
                if(i==n.Color)chip.Child=Art.Icon("M6,12 L10,16 18,8",16,"#574733",2.35);
                colors.Children.Add(Btn(chip,L.ColorName(i),delegate
                {
                    menu.IsOpen=false;if(n.Color==c)return;
                    Board before=current.Snapshot();n.Color=c;board.Refresh(n);Changed(before);
                },31,32));
            }
            items.Children.Add(colors); Separator(items);
            Item(items,L.T("编辑便签","付箋を編集","Edit note"),()=>BeginEdit(n));
            Item(items,n.Angle==0?L.T("微微倾斜","少し傾ける","Tilt note"):L.T("摆正便签","傾きを戻す","Straighten note"),delegate
            {
                Board snapshot=current.Snapshot();n.Angle=n.Angle==0?-2.5:0;Changed(snapshot);
            });
            if(current.Links.Any(t=>t.Has(n)))Item(items,L.T("解开这张便签的红线","この付箋の糸をすべて外す","Unlink this note"),delegate
            {
                Board snapshot=current.Snapshot();current.Links.RemoveAll(t=>t.Has(n));Changed(snapshot);Play("tack");
            });
            Separator(items);Item(items,L.T("丢进废纸篓","ゴミ箱に入れる","Move to Trash"),()=>Discard(n,current.Snapshot()),true);
        }
        void ThreadMenu(ThreadLink link)
        {
            Item(OpenMenu(),L.T("解开这根红线","この糸を外す","Remove thread"),delegate
            {
                Board snapshot=current.Snapshot();current.Links.Remove(link);Changed(snapshot);Play("tack");
            });
        }
        void BlankMenu(Point p)
        {
            var menuPanel=OpenMenu();
            Item(menuPanel,L.T("在这里贴一张","ここに付箋を貼る","Add note here"),()=>CreateAt(p));
            Item(menuPanel,L.Fit,Fit);
            Item(menuPanel,L.Size,SizeDialog);
        }
        void BoardMenu(FrameworkElement anchor)
        {
            var items=OpenMenu(anchor);
            Item(items,L.NewBoard,NewBoardDialog);
            Item(items,L.Rename,()=>NameDialog(false));
            Item(items,L.Size,SizeDialog);
            Separator(items);
            Item(items,L.T("所有便签板","すべてのボード","All boards")+"  ·  "+book.Boards.Count,BoardList);
            Item(items,L.Help+"    F1",Help);
            if(book.Boards.Count>1)
            {
                Separator(items);Item(items,L.DeleteBoard,DeleteBoard,true);
            }
        }
        void BoardList()
        {
            var items=OpenMenu(null);
            var list=new StackPanel();
            items.Children.Add(new ScrollViewer { Content=list,MaxHeight=340,VerticalScrollBarVisibility=ScrollBarVisibility.Auto });
            foreach (Board b in book.Boards)Item(list,(b==current?"✓  ":"    ")+b.DisplayName,()=>Switch(b));
        }
        void CloseDialog()
        {
            if(dialog==null)return;
            root.Children.Remove(dialog);dialog=null;acceptDialog=null;body.IsEnabled=true;board.Focus();
        }
        void ShowDialogBox(string title,UIElement content,string submit,Action accept,TextBox focus=null,bool warning=false,double width=360)
        {
            EndEdit(); CloseDialog();
            var panel=new StackPanel { Width=width,Margin=new Thickness(26,23,26,22) };
            var heading=Label(title,19,true);heading.Margin=new Thickness(0,0,0,18);panel.Children.Add(heading);
            panel.Children.Add(content);
            var buttons=Row();buttons.HorizontalAlignment=HorizontalAlignment.Right;buttons.Margin=new Thickness(0,24,0,0);
            if(accept!=null)buttons.Children.Add(Btn(Label(L.T("取消","キャンセル","Cancel"),14),null,CloseDialog,90,38));
            var primary=Btn(Label(submit,14,true,"#FFFFFF"),null,accept??CloseDialog,96,38,warning?"#B33823":"#C74A28",warning?"#CE4229":"#DD542E",9);
            primary.Margin=new Thickness(9,0,0,0);buttons.Children.Add(primary);panel.Children.Add(buttons);
            var card=Card(panel,18);
            card.VerticalAlignment=VerticalAlignment.Center;card.HorizontalAlignment=HorizontalAlignment.Center;
            dialog=new Border { Child=card,Background=Art.B("#5423140B") };
            dialog.MouseLeftButtonDown+=delegate(object s,MouseButtonEventArgs e) { if(e.OriginalSource==dialog)CloseDialog(); };
            acceptDialog=accept??CloseDialog;
            root.Children.Add(dialog);
            body.IsEnabled=false;
            if(focus!=null) { focus.Focus();focus.SelectAll(); }
            else { dialog.Focusable=true;dialog.Focus(); }
        }
        static TextBox Field(string text,int length)
        {
            return new TextBox { Text=text,MaxLength=length,FontFamily=Art.UI,FontSize=15,Height=41,BorderBrush=Art.B("#D4CABE"),
                Foreground=Art.B("#332B23"), BorderThickness=new Thickness(1),Padding=new Thickness(8,2,6,2),VerticalContentAlignment=VerticalAlignment.Center };
        }
        void NewBoardDialog() { NameDialog(true); }
        void NameDialog(bool add)
        {
            int index=book.Boards.Count+1;
            while(book.Boards.Any(b=>b.DisplayName==L.BoardName(index)))index++;
            var name=Field(add?L.BoardName(index):current.DisplayName,32);
            var content=new StackPanel();content.Children.Add(name);
            var error=Label("",12,false,"#AC3214");error.Visibility=Visibility.Collapsed;content.Children.Add(error);
            ShowDialogBox(add?L.NewBoard:L.Rename,content,add?L.T("创建","作成","Create"):L.T("保存","保存","Save"),delegate
            {
                var s=name.Text.Trim();
                if(s.Length==0 || book.Boards.Any(b=>(add || b!=current) && b.DisplayName==s))
                {
                    error.Text=s.Length==0?L.T("请输入名称","名前を入力してください","Enter a name"):L.T("这个名称已经使用了","この名前は使用中です","This name is already in use");error.Visibility=Visibility.Visible;return;
                }
                CloseDialog();
                if(add)
                {
                    var b=new Board { Name=s };book.Boards.Add(b);Switch(b);
                }
                else { current.Name=s;current.DefaultTitle=false;BuildTabs();Dirty(); }
            },name);
        }
        void DeleteBoard()
        {
            string msg=String.Format(L.T("删除“{0}”及其中的 {1} 张便签？此操作无法撤销。","「{0}」と中の付箋 {1} 枚を削除しますか？この操作は取り消せません。","Delete “{0}” and all its notes ({1})? This cannot be undone."),current.DisplayName,current.Notes.Count);
            var text=Label(msg);text.TextWrapping=TextWrapping.Wrap;
            ShowDialogBox(L.DeleteBoard,text,L.T("删除","削除","Delete"),delegate
            {
                CloseDialog();
                var old=current;
                int index=book.Active;
                views.Remove(old);histories.Remove(old);book.Boards.Remove(old);
                Switch(book.Boards[Math.Min(index,book.Boards.Count-1)]);
            },null,true);
        }
        void SizeDialog()
        {
            var wrap=new StackPanel();
            var auto=new CheckBox { Content=L.T("自动扩展，随便签调整范围","付箋に合わせてボードを自動拡張","Expand automatically to fit notes"),IsChecked=current.AutoSize,FontSize=14,Foreground=Art.B("#463E35") };
            wrap.Children.Add(auto);
            var w=Field(current.Width.ToString("0"),5);var h=Field(current.Height.ToString("0"),5);
            w.Width=128;h.Width=128;
            var fields=Row(w,Label("  ×  "),h,Label("  px"));
            fields.Margin=new Thickness(0,18,0,11);wrap.Children.Add(fields);
            Action toggle=()=>fields.IsEnabled=auto.IsChecked!=true;
            auto.Click+=delegate {toggle();};toggle();
            var tip=Label(L.T("缩小时，超出的便签会移回板内。可按 Ctrl+Z 撤销。","縮小時にはみ出した付箋はボード内に移動します。Ctrl+Z で元に戻せます。","Shrinking the board moves outlying notes inside. Press Ctrl+Z to undo."),12,false,"#71685F");
            tip.TextWrapping=TextWrapping.Wrap;wrap.Children.Add(tip);
            ShowDialogBox(L.Size,wrap,L.T("应用","適用","Apply"),delegate
            {
                int width=1280,height=740;
                if(auto.IsChecked!=true && (!Int32.TryParse(w.Text,out width) || !Int32.TryParse(h.Text,out height) ||
                    width<360 || height<300 || width>30000 || height>30000))
                {
                    tip.Text=L.T("宽度请输入 360–30000，高度请输入 300–30000。","幅は 360～30000、高さは 300～30000 で指定してください。","Enter a width of 360–30000 and a height of 300–30000.");tip.Foreground=Art.B("#B3311B");return;
                }
                CloseDialog();
                Board prev=current.Snapshot();current.AutoSize=auto.IsChecked==true;
                current.Width=width;current.Height=height;
                foreach(Note n in current.Notes)current.Constrain(n);
                board.ClearCache();Changed(prev);board.Fit();
            });
        }
        void Help()
        {
            var panel=new StackPanel();
            string[] rows={
                L.T("点击或拖出左侧纸叠，也可双击空白处新建。","左の束をクリックまたはドラッグ。空白をダブルクリックしても追加できます。","Click or drag from the stack, or double-click empty space to add a note."),
                L.T("双击便签编辑，点纸外或按 Ctrl+Enter 收笔。","付箋をダブルクリックして編集。外側をクリックするか Ctrl+Enter で終了。","Double-click to edit. Click outside or press Ctrl+Enter to finish."),
                L.T("拖纸面移动，拉右下角调整大小，右键换色。","付箋をドラッグして移動。右下を引いてサイズ変更、右クリックで色を変更。","Drag a note to move it, pull its lower-right corner to resize, or right-click for colors."),
                L.T("拖大头钉连线，再连一次或右键红线解开。","ピンを別の付箋へドラッグして接続。もう一度つなぐか、糸を右クリックで解除。","Drag a pin to another note to link. Repeat or right-click the thread to unlink."),
                L.T("拖到废纸篓丢弃，Ctrl+Z 撤销，Ctrl+Y 重做。","ゴミ箱にドラッグして削除。Ctrl+Z で元に戻す、Ctrl+Y でやり直し。","Drag to Trash to delete. Ctrl+Z undoes and Ctrl+Y redoes."),
                L.T("滚轮缩放，拖空白处平移，Ctrl+0 查看全板。","ホイールで拡大・縮小。空白をドラッグして移動。Ctrl+0 で全体を表示。","Scroll to zoom. Drag empty space to pan. Ctrl+0 fits the board."),
                L.T("Ctrl+N 新建板，Ctrl+Tab 切换，Ctrl+T 贴便签。","Ctrl+N で新規ボード、Ctrl+Tab でボード切替、Ctrl+T で新規付箋。","Ctrl+N creates a board. Ctrl+Tab switches boards. Ctrl+T adds a note.")
            };
            foreach(string s in rows)
            {
                var line=Label(s,13);line.TextWrapping=TextWrapping.Wrap;line.Margin=new Thickness(0,0,0,10);panel.Children.Add(line);
            }
            panel.Children.Add(Label(L.T("自动保存在 ","自動保存先  ","Saved automatically in ")+"%LOCALAPPDATA%\\ZhijianNotes",12,false,"#817769"));
            ShowDialogBox(L.Brand+" · "+L.Help,panel,L.T("知道了","閉じる","Got it"),null,width:490);
        }
    }
}
