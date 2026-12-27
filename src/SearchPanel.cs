using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace PixelDesk
{
    /// <summary>Our own search: apps from the Start list at once, files from Windows' index a moment later, and a web search as the last choice.</summary>
    sealed class SearchPanel : Flyout
    {
        const int WmKeyDown = 0x100, WmChar = 0x102, WmClose = 0x10, Enter = 13, Escape = 27, Backspace = 8, Up = 0x26, Down = 0x28, MostTyped = 60;
        const string WebSearch = "https://www.bing.com/search?q=";

        readonly AppList apps;
        SearchView view;
        List<SearchRow> rows = new List<SearchRow>();
        List<FoundFile> files = new List<FoundFile>();
        string typed = "", message = "";
        IntPtr finder;
        int chosen;

        public SearchPanel(AppList apps) : base("PixelDesk search") { this.apps = apps; }

        protected override PanelView Begin()
        {
            typed = ""; files.Clear(); chosen = 0; finder = IntPtr.Zero;
            view = new SearchView();
            apps.Load();
            Build();
            return view;
        }

        protected override void Opened() { FileFinder.StartFor(Handle); }
        protected override void Closing() { if (finder != IntPtr.Zero) Native.PostMessage(finder, WmClose, IntPtr.Zero, IntPtr.Zero); }

        void Build()
        {
            rows = new List<SearchRow>();
            message = typed == "" ? "Apps, files and folders on this PC" : "";
            if (typed != "")
            {
                foreach (StartApp a in apps.Matching(typed))
                {
                    if (rows.Count == SearchView.MostApps) break;
                    string path = a.Launch;
                    rows.Add(new SearchRow { Name = a.Name, Note = "App", Icon = a.Icon != null && a.Icon.Length > 0 ? a.Icon : null, Open = delegate { Open(path); } });
                }
                foreach (FoundFile f in files)
                {
                    string path = f.Path;
                    rows.Add(new SearchRow { Name = f.Name, Note = Path.GetFileName(Path.GetDirectoryName(path) ?? "") ?? "", Sign = f.IsFolder ? SearchView.FolderSign : SearchView.FileSign, Open = delegate { Open(path); } });
                }
                string web = WebSearch + Uri.EscapeDataString(typed);
                rows.Add(new SearchRow { Name = "Search the web for \"" + typed + "\"", Sign = SearchView.WebSign, Open = delegate { Open(web); } }); // nothing is sent until the user picks this line
            }
            chosen = Math.Max(0, Math.Min(rows.Count - 1, chosen));
            view.Draw(typed, rows, chosen, message);
        }

        void Open(string what) { DockApps.Start(what, null); Close(false); }

        void AskForFiles() { if (finder != IntPtr.Zero && typed != "") FileFinder.Send(finder, Encoding.Unicode.GetBytes(typed)); }

        protected override void MouseAt(int x, int y)
        {
            int over = SearchView.RowAt(x, y, rows.Count);
            if (over >= 0 && over != chosen) { chosen = over; Build(); Show(); }
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            switch (msg)
            {
                case FileFinder.Ready: finder = w; AskForFiles(); return true;
                case FileFinder.WmCopyData:
                    string text;
                    List<FoundFile> found = FileFinder.Unpack(FileFinder.Receive(l), out text);
                    if (text != typed) return true; // the user has typed more since
                    files = found ?? new List<FoundFile>();
                    Build(); Show();
                    return true;
                case WmKeyDown:
                    if ((int)w != Up && (int)w != Down) return false;
                    chosen += (int)w == Up ? -1 : 1;
                    Build(); Show();
                    return true;
                case WmChar: Type((char)w); return true;
                default: return base.Handled(msg, w, l, ref result);
            }
        }

        void Type(char c)
        {
            if (c == Escape) { Close(true); return; }
            if (c == Enter) { if (rows.Count > 0) rows[chosen].Open(); return; }
            if (c == Backspace) { if (typed != "") typed = typed.Substring(0, typed.Length - 1); }
            else if (c >= ' ' && typed.Length < MostTyped) typed += c;
            else return;
            chosen = 0;
            if (typed == "") files.Clear();
            Build(); Show();
            AskForFiles();
        }
    }
}
