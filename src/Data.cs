using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Runtime.Serialization.Json;
using System.Windows;

namespace Zhijian
{
    public class Note
    {
        public string Id = Guid.NewGuid().ToString("N");
        public string Text = "";
        public double X, Y, Angle;
        public double W = 244, H = 222;
        public int Color, Sketch;

        internal Point Pin { get { return new Point(X + W / 2, Y + 13); } }
        internal Rect Bounds { get { return new Rect(X, Y, W, H); } }
        internal Note Copy() { return (Note)MemberwiseClone(); }
        internal Point Local(Point p)
        {
            var a = -Angle * Math.PI / 180;
            Vector v = p - Pin;
            return new Point(W/2 + v.X*Math.Cos(a) - v.Y*Math.Sin(a), 13 + v.Y*Math.Cos(a) + v.X*Math.Sin(a));
        }
    }

    public class ThreadLink
    {
        public string A, B;
        internal bool Has(Note n) { return A == n.Id || B == n.Id; }
    }

    public class Board
    {
        public string Name;
        public bool DefaultTitle;
        internal string DisplayName { get { return DefaultTitle?L.DefaultName:Name; } }
        public int CorkOffset = Guid.NewGuid().GetHashCode() & 0xffff;
        public double Width = 1280, Height = 740;
        public bool AutoSize = true;
        public List<Note> Notes = new List<Note>();
        public List<ThreadLink> Links = new List<ThreadLink>();

        internal Board Snapshot()
        {
            Board result = (Board)MemberwiseClone();
            result.Notes = Notes.Select(n => n.Copy()).ToList();
            // Endpoints never change once a link is created.
            result.Links = new List<ThreadLink>(Links);
            return result;
        }

        internal void Restore(Board b)
        {
            Width = b.Width; Height = b.Height; AutoSize = b.AutoSize;
            Notes = b.Notes; Links = b.Links;
        }

        internal bool Toggle(Note a, Note b)
        {
            if (a == b || a == null || b == null || !Notes.Contains(a) || !Notes.Contains(b)) return false;
            if (Links.RemoveAll(l => l.Has(a) && l.Has(b)) > 0) return false;
            Links.Add(new ThreadLink { A = a.Id, B = b.Id });
            return true;
        }

        internal void Discard(Note n)
        {
            Notes.Remove(n);
            Links.RemoveAll(l => l.Has(n));
        }

        internal void Constrain(Note n)
        {
            if (AutoSize) return;
            n.W = Math.Min(Width - 24, n.W);
            n.H = Math.Min(Height - 32, n.H);
            n.X = Math.Max(12, Math.Min(Width - n.W - 12, n.X));
            n.Y = Math.Max(16, Math.Min(Height - n.H - 16, n.Y));
        }

        internal Rect Extent()
        {
            var r = new Rect(0,0,Width,Height);
            if (AutoSize)
                foreach (Note n in Notes) r.Union(new Rect(n.X-28,n.Y-28,n.W+56,n.H+56));
            return r;
        }

        internal void Validate()
        {
            if (String.IsNullOrWhiteSpace(Name) || !(Width >= 360 && Height >= 300 && Width <= 30000 && Height <= 30000))
                throw new InvalidDataException();
            var ids = new HashSet<string>();
            foreach (Note n in Notes)
                if (String.IsNullOrEmpty(n.Id) || !ids.Add(n.Id) || n.Text == null || n.Color < 0 || n.Color > 5 ||
                    !(n.W >= 160 && n.H >= 135 && n.W <= 2000 && n.H <= 2000 &&
                    Math.Abs(n.Angle) <= 10 && Math.Abs(n.X) < 1e8 && Math.Abs(n.Y) < 1e8)) throw new InvalidDataException();
            if (Links.Any(t => !ids.Contains(t.A) || !ids.Contains(t.B) || t.A == t.B))
                throw new InvalidDataException();
        }

        internal static Board Welcome()
        {
            Board board = new Board { Name = L.DefaultName,DefaultTitle=true,CorkOffset=0 };
            Note a = new Note { X = 193, Y = 253, Angle = -4.3, W=258, H=238, Color = 0, Sketch = 1,
                Text = L.Example(1) };
            Note b = new Note { X = 544, Y = 144, Angle = 2.3, W=258, H=238, Color = 1, Sketch = 2,
                Text = L.Example(2) };
            Note c = new Note { X = 888, Y = 295, Angle = -2.8, W=258, H=238, Color = 2, Sketch = 3,
                Text = L.Example(3) };
            board.Notes.AddRange(new[] { a,b,c });
            board.Toggle(a,b); board.Toggle(b,c);
            return board;
        }
    }

    internal class History
    {
        private readonly List<Board> past = new List<Board>(), future = new List<Board>();
        internal bool CanUndo { get { return past.Count > 0; } }
        internal bool CanRedo { get { return future.Count > 0; } }
        internal void Record(Board snapshot)
        {
            past.Add(snapshot);
            if (past.Count > 60) past.RemoveAt(0);
            future.Clear();
        }
        internal bool Step(Board current, bool redo)
        {
            List<Board> from = redo ? future : past;
            if (from.Count == 0) return false;
            (redo ? past : future).Add(current.Snapshot());
            current.Restore(from[from.Count-1]);
            from.RemoveAt(from.Count - 1);
            return true;
        }
    }

    public class Notebook
    {
        public List<Board> Boards = new List<Board>();
        public int Active;
        public bool Sound = true;
        public string Language;
        public double WindowWidth, WindowHeight;
        public bool Maximized;
        internal Board Current { get { return Boards[Active]; } }
    }

    internal sealed class Storage
    {
        [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
        static extern bool MoveFileEx(string oldPath,string newPath,int flags);
        const int ReplaceExisting=1, WriteThrough=8;
        internal readonly string Folder;
        internal Storage(string folder) { Folder = folder; }
        private string FileName { get { return Path.Combine(Folder,"boards.json"); } }
        private static Notebook Read(string path)
        {
            using (FileStream f = File.OpenRead(path))
            {
                Notebook data = (Notebook)new DataContractJsonSerializer(typeof(Notebook)).ReadObject(f);
                if (data.Boards.Count == 0 || data.Active < 0 || data.Active >= data.Boards.Count) throw new InvalidDataException();
                foreach (Board b in data.Boards) b.Validate();
                return data;
            }
        }

        internal Notebook Load(out bool recovered)
        {
            recovered = false;
            if (!File.Exists(FileName) && !File.Exists(FileName + ".bak"))
                return new Notebook { Boards = { Board.Welcome() } };
            try { return Read(FileName); }
            catch
            {
                var data = Read(FileName + ".bak");
                if (File.Exists(FileName))
                    File.Move(FileName,FileName + ".bad-" + DateTime.UtcNow.Ticks);
                recovered = true;
                return data;
            }
        }

        internal void Write(Notebook data)
        {
            Directory.CreateDirectory(Folder);
            string temp = FileName + ".tmp";
            using (FileStream file = new FileStream(temp,FileMode.Create,FileAccess.Write,FileShare.None))
            {
                new DataContractJsonSerializer(typeof(Notebook)).WriteObject(file,data);
                file.Flush(true);
            }
            // Keep the previous version intact until the new file has been flushed.
            if (File.Exists(FileName)) File.Copy(FileName, FileName+".bak",true);
            if (!MoveFileEx(temp,FileName,ReplaceExisting|WriteThrough))
                throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        }
    }
}
