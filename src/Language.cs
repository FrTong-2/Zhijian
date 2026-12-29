using System;
using System.Globalization;
using System.Windows.Media;

namespace Zhijian
{
    // One process hosts one notebook. Its UI language is independent of input language.
    internal static class L
    {
        internal static readonly string[] Codes={"zh","ja","en"};
        internal static readonly string[] Names={"简体中文","日本語","English"};
        internal static int Index { get; private set; }
        internal static string Code { get { return Codes[Index]; } }
        internal static CultureInfo Culture { get; private set; }
        internal static FontFamily UserInterface { get; private set; }
        internal static FontFamily Paper { get; private set; }

        static L() { Use(null); }
        internal static void Use(string code)
        {
            Index=Array.IndexOf(Codes,code);
            if(Index<0) Index=Array.IndexOf(Codes,CultureInfo.CurrentUICulture.TwoLetterISOLanguageName);
            if(Index<0) Index=2;
            Culture=CultureInfo.GetCultureInfo(T("zh-CN","ja-JP","en-US"));
            UserInterface=new FontFamily(T("Microsoft YaHei UI, Microsoft YaHei, Segoe UI, Yu Gothic UI",
                "Yu Gothic UI, Meiryo UI, Segoe UI, Microsoft YaHei UI","Segoe UI, Microsoft YaHei UI, Yu Gothic UI"));
            Paper=new FontFamily(T("Microsoft YaHei, Microsoft YaHei UI, Segoe UI, Yu Gothic UI",
                "Yu Gothic UI, Meiryo, Segoe UI, Microsoft YaHei UI","Segoe UI, Microsoft YaHei UI, Yu Gothic UI"));
        }
        internal static string T(string zh,string ja,string en) { return Index==0?zh:Index==1?ja:en; }
        internal static string Brand { get { return T("纸间","紙間","Zhijian"); } }
        internal static string Size { get { return T("便签板尺寸","ボードのサイズ","Board size"); } }
        internal static string NewBoard { get { return T("新建便签板","新しいボード","New board"); } }
        internal static string Rename { get { return T("重命名便签板","ボード名を変更","Rename board"); } }
        internal static string DeleteBoard { get { return T("删除便签板","ボードを削除","Delete board"); } }
        internal static string Fit { get { return T("显示整块便签板","ボード全体を表示","Fit board to window"); } }
        internal static string Help { get { return T("使用帮助","使い方","Help"); } }
        internal static string BoardName(int i) { return T("便签板 ","ボード ","Board ")+i; }
        internal static string DefaultName { get { return T("我的便签板","マイボード","My board"); } }
        internal static string ColorName(int i)
        {
            switch(i)
            {
                case 0:return T("柠檬黄","レモン","Lemon");
                case 1:return T("晴空蓝","空色","Sky blue");
                case 2:return T("蜜桃粉","ピーチ","Peach");
                case 3:return T("薄荷绿","ミント","Mint");
                case 4:return T("丁香紫","ライラック","Lilac");
                default:return T("象牙白","アイボリー","Ivory");
            }
        }

        static readonly string[,] examples={
            {"撕一张便签\r\n从左边拖出一张新纸，\r\n随手记下你的想法。",
             "付箋を貼る\r\n左の束から１枚ドラッグ。\r\n思いついたことをメモ。",
             "Take a note\r\nDrag a note from the left\r\nand jot down an idea."},
            {"用红线连接\r\n拉住上方的大头钉，\r\n拖到另一张便签上。",
             "赤い糸でつなぐ\r\n上の赤いピンをつかみ、\r\n別の付箋へドラッグ。",
             "Connect ideas\r\nDrag the red pin onto\r\nanother note."},
            {"试着移动我\r\n双击纸面就能改字，\r\n拖到废纸篓即可丢弃。",
             "動かしてみよう\r\nダブルクリックで編集。\r\nゴミ箱にドラッグで削除。",
             "Move me\r\nDouble-click to edit.\r\nDrag to Trash to delete."}
        };
        internal static string Example(int sketch) { return examples[sketch-1,Index]; }
        internal static string DisplayText(Note n)
        {
            // Only translate the unedited built-in examples, including pre-language versions.
            if(n.Sketch>0 && n.Sketch<=examples.GetLength(0))
                for(int i=0;i<Codes.Length;i++)
                    if(n.Text==examples[n.Sketch-1,i])return Example(n.Sketch);
            return n.Text;
        }
    }
}
