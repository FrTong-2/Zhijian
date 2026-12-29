using System;
using System.IO;
using System.Threading;
using System.Windows;

namespace Zhijian
{
    internal static class Program
    {
        [STAThread]
        static void Main()
        {
            bool first;
            using (var gate=new Mutex(true,@"Local\ZhijianNotes.Desktop",out first))
            {
                if (!first)
                {
                    MessageBox.Show(L.T("纸间已经打开，可从任务栏切换到便签板。","紙間は起動中です。タスクバーから開いてください。","Zhijian is already running. Open it from the taskbar."),L.Brand);
                    return;
                }
#if PREVIEW
                var store=new Storage(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"preview-data"));
#else
                var store=new Storage(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"ZhijianNotes"));
#endif
                try
                {
                    bool recovered;
                    var book=store.Load(out recovered);
                    var app=new Application();
                    var shell=new Shell(book,store);
#if PREVIEW
                    shell.Title=L.Brand+" · Preview";
#endif
                    if(recovered)shell.Message(L.T("已从上次备份恢复便签","前回のバックアップから復元しました","Restored notes from the last backup"));
                    app.Run(shell);
                }
                catch(Exception ex)
                {
                    MessageBox.Show(L.T("无法正常运行纸间。","紙間を起動できません。","Zhijian could not start.")+"\n"+ex.Message+"\n\n"+L.T("便签数据目录","データの保存先","Notes folder")+"\n"+store.Folder,L.Brand,MessageBoxButton.OK,MessageBoxImage.Error);
                }
            }
        }
    }
}
