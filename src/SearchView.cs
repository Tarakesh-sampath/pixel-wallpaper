using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>One line of search results.</summary>
    sealed class SearchRow
    {
        public string Name, Note = "";
        /// <summary>An app's icon, or null: then Sign is drawn.</summary>
        public int[] Icon;
        public string[] Sign;
        public Action Open;
    }

    /// <summary>Lays out and draws the search panel: the typed text, then apps, files, and the web.</summary>
    sealed class SearchView : PanelView
    {
        const int Width = 330, Pad = 8, SearchH = 20, RowH = 24, Icon = StartView.Icon, ListTop = Pad + SearchH + 6, Light = 0xF6EAD2, Dim = 0xA79DBB, Marked = 0x37325A;
        public const int MostApps = 4, MostRows = MostApps + FileFinder.Most + 1;
        public static readonly string[] FileSign = { "#######...", "#.....##..", "#.....###.", "#.......#.", "#.####..#.", "#.......#.", "#.####..#.", "#.......#.", "#.####..#.", "#.......#.", "#########." };
        public static readonly string[] FolderSign = { ".####......", "#....#.....", "#.....#####", "#.........#", "#.........#", "#.........#", "#.........#", "#.........#", "###########" };
        public static readonly string[] WebSign = { "...#####...", ".##..#..##.", ".#...#...#.", "#....#....#", "###########", "#....#....#", ".#...#...#.", ".##..#..##.", "...#####..." };

        public SearchView() : base(Width, ListTop + MostRows * RowH + Pad) { }

        public void Draw(string typed, List<SearchRow> rows, int chosen, string message)
        {
            Hits.Clear();
            W = Width; H = ListTop + Math.Max(1, rows.Count) * RowH + Pad;
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            Sheet.Box(Pad, Pad, W - 2 * Pad, SearchH, Marked);
            Sheet.Icon(Pad + 6, Pad + 6, StartView.Lens, Accent);
            Sheet.Text(typed == "" ? "Type to search apps and files" : typed + "_", Pad + 20, Pad, W - 2 * Pad - 26, SearchH - 1, typed == "" ? Dim : Light);
            if (rows.Count == 0) { Sheet.Text(message, Pad + 4, ListTop, W - 2 * Pad, RowH, Dim); return; }
            for (int i = 0; i < rows.Count; i++)
            {
                SearchRow r = rows[i];
                int y = ListTop + i * RowH;
                if (i == chosen) Sheet.Box(Pad, y, W - 2 * Pad, RowH, Marked);
                if (r.Icon != null) { for (int p = 0; p < r.Icon.Length; p++) if (r.Icon[p] != Clear) Sheet.Set(Pad + 2 + p % Icon, y + 2 + p / Icon, r.Icon[p]); }
                else if (r.Sign != null) Sheet.Icon(Pad + 7, y + (RowH - r.Sign.Length) / 2, r.Sign, Accent);
                int nameW = Math.Min(r.Note == "" ? W - 2 * Pad - 34 : 170, Sheet.WidthOf(r.Name) + 1);
                Sheet.Text(r.Name, Pad + 28, y, nameW, RowH - 1, Light);
                if (r.Note != "") Sheet.Text(r.Note, Pad + 28 + nameW + 8, y, W - 2 * Pad - 40 - nameW, RowH - 1, Dim);
                Click(Pad, y, W - 2 * Pad, RowH, r.Open);
            }
        }

        public static int RowAt(int x, int y, int count) { return x >= Pad && x < Width - Pad && y >= ListTop && (y - ListTop) / RowH < count ? (y - ListTop) / RowH : -1; }
    }
}
