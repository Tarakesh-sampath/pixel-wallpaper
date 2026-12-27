using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>Lays out and draws the Start menu: search line, two columns of apps, power buttons.</summary>
    sealed class StartView : PanelView
    {
        public const int Icon = 20, Columns = 2, Rows = 9;
        const int Width = 330, Pad = 8, SearchH = 20, RowH = 24, FootH = 22, ListTop = Pad + SearchH + 6, FootTop = ListTop + Rows * RowH + 6, ColumnW = (Width - 2 * Pad - 6) / Columns;
        const int Light = 0xF6EAD2, Dim = 0xA79DBB, Low = 0xF0706A, Marked = 0x37325A;
        public static readonly string[] Lens = { "..###...", ".#...#..", "#.....#.", "#.....#.", "#.....#.", ".#...#..", "..####..", "......##" };

        public static readonly string[] Power = { "Lock", "Sleep", "Sign out", "Restart", "Shut down" };
        public Action<StartApp> OnApp;
        public Action<int> OnPower;

        public StartView() : base(Width, FootTop + FootH + 4) { }

        /// <param name="first">The app at the top left; scrolling moves whole rows.</param>
        /// <param name="sure">The power button that waits for a second click, or -1.</param>
        public void Draw(List<StartApp> shown, string typed, int first, int chosen, int sure, bool loading)
        {
            Hits.Clear();
            W = Sheet.W; H = Sheet.H;
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            Sheet.Box(Pad, Pad, W - 2 * Pad, SearchH, Marked);
            Sheet.Icon(Pad + 6, Pad + 6, Lens, Accent);
            Sheet.Text(typed == "" ? "Type to search your apps" : typed + "_", Pad + 20, Pad, W - 2 * Pad - 26, SearchH - 1, typed == "" ? Dim : Light);
            if (shown.Count == 0) Sheet.Text(loading ? "Reading your apps..." : "No app found", Pad + 4, ListTop, W - 2 * Pad, RowH, Dim);
            for (int i = first; i < shown.Count && i < first + Rows * Columns; i++)
            {
                StartApp app = shown[i];
                int x = Pad + (i - first) % Columns * ColumnW, y = ListTop + (i - first) / Columns * RowH;
                if (i == chosen) Sheet.Box(x, y, ColumnW - 2, RowH, Marked);
                int[] icon = app.Icon;
                if (icon == null || icon.Length == 0) Sheet.Box(x + 8, y + 8, 8, 8, Edge);
                else for (int p = 0; p < icon.Length; p++) if (icon[p] != Clear) Sheet.Set(x + 2 + p % Icon, y + 2 + p / Icon, icon[p]);
                Sheet.Text(app.Name, x + 28, y, ColumnW - 32, RowH - 1, Light);
                Click(x, y, ColumnW - 2, RowH, delegate { OnApp(app); });
            }
            Scroll(shown.Count, first);
            Sheet.Box(Pad, FootTop - 3, W - 2 * Pad, 1, Edge);
            int right = W - Pad;
            for (int i = Power.Length - 1; i >= 0; i--)
            {
                int n = i;
                string text = i == sure ? "Click again" : Power[i];
                int w = Sheet.WidthOf(text) + 12;
                right -= w;
                Sheet.Text(text, right + 6, FootTop, w, FootH - 1, i == sure ? Low : Light);
                Click(right, FootTop - 2, w, FootH + 2, delegate { OnPower(n); });
            }
        }

        void Scroll(int count, int first)
        {
            int all = (count + Columns - 1) / Columns;
            if (all <= Rows) return;
            int track = Rows * RowH, size = Math.Max(10, track * Rows / all);
            Sheet.Box(W - Pad - 2, ListTop + (track - size) * (first / Columns) / (all - Rows), 2, size, Accent);
        }

        /// <summary>The app at this point, or -1.</summary>
        public int AppAt(int x, int y, int first, int count)
        {
            int column = (x - Pad) / ColumnW, row = (y - ListTop) / RowH;
            if (x < Pad || y < ListTop || column >= Columns || row >= Rows) return -1;
            int i = first + row * Columns + column;
            return i < count ? i : -1;
        }
    }
}
