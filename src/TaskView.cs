using System;
using System.Collections.Generic;

namespace PixelDesk
{
    sealed class TaskCard
    {
        public AppWindow Window;
        public int[] Icon;
        public bool Minimized;
        /// <summary>Where the live picture goes, in our pixels.</summary>
        public Rect Preview;
    }

    /// <summary>Lays out and draws the overview: a card per window, with room for its live picture.</summary>
    sealed class TaskView : PanelView
    {
        public const int Most = 20;
        const int MostW = 900, MostH = 440, Pad = 10, Gap = 8, HeadH = 24, WidestCard = 300, NarrowestCard = 60, Icon = DockView.Icon, Light = 0xF6EAD2, Dim = 0xA79DBB, Marked = 0x37325A;
        static readonly string[] cross = { "#.....#", ".#...#.", "..#.#..", "...#...", "..#.#..", ".#...#.", "#.....#" };

        public Action<TaskCard> OnOpen, OnClose;
        public int Columns = 1;

        public TaskView() : base(MostW, MostH) { }

        /// <summary>Finds the number of columns that gives the largest cards.</summary>
        public void Arrange(List<TaskCard> cards)
        {
            int best = 0, n = Math.Max(1, cards.Count);
            for (int columns = 1; columns <= n; columns++)
            {
                int rows = (n + columns - 1) / columns;
                int byWidth = (MostW - 2 * Pad + Gap) / columns - Gap, byHeight = ((MostH - 2 * Pad + Gap) / rows - Gap - HeadH) * 16 / 9;
                int w = Math.Max(NarrowestCard, Math.Min(WidestCard, Math.Min(byWidth, byHeight)));
                if (w >= best) { best = w; Columns = columns; } // side by side when both ways are equally large
            }
            int tall = best * 9 / 16, lines = (n + Columns - 1) / Columns;
            W = cards.Count == 0 ? 200 : 2 * Pad + Columns * (best + Gap) - Gap;
            H = cards.Count == 0 ? 2 * Pad + HeadH : 2 * Pad + lines * (HeadH + tall + Gap) - Gap;
            for (int i = 0; i < cards.Count; i++) cards[i].Preview = Rect.At(Pad + i % Columns * (best + Gap), Pad + i / Columns * (HeadH + tall + Gap) + HeadH, best, tall);
        }

        public void Draw(List<TaskCard> cards, int chosen)
        {
            Hits.Clear();
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            if (cards.Count == 0) { Sheet.Text("No open windows", Pad + 4, Pad, W - 2 * Pad, HeadH - 1, Dim); return; }
            for (int i = 0; i < cards.Count; i++)
            {
                TaskCard c = cards[i];
                Rect p = c.Preview;
                int top = p.Top - HeadH;
                if (i == chosen) Sheet.Box(p.Left - 3, top - 3, p.Width + 6, p.Height + HeadH + 6, Accent);
                Sheet.Box(p.Left, top, p.Width, HeadH, Marked);
                Sheet.Box(p.Left, p.Top, p.Width, p.Height, Back);
                DrawIcon(c.Icon, p.Left + 2, top + 2);
                Sheet.Text(c.Window.Title, p.Left + 26, top, p.Width - 46, HeadH - 1, Light);
                Sheet.Icon(p.Right - 14, top + 8, cross, Dim);
                Click(p.Right - 20, top, 20, HeadH, delegate { OnClose(c); });
                Click(p.Left, top, p.Width, HeadH + p.Height, delegate { OnOpen(c); });
                if (!c.Minimized) continue; // Windows keeps no live picture of a minimized window
                DrawIcon(c.Icon, p.Left + (p.Width - Icon) / 2, p.Top + p.Height / 2 - Icon);
                int w = Sheet.WidthOf("Minimized");
                Sheet.Text("Minimized", p.Left + (p.Width - w) / 2, p.Top + p.Height / 2 + 2, w + 1, 16, Dim);
            }
        }

        void DrawIcon(int[] icon, int x, int y)
        {
            if (icon != null) for (int i = 0; i < icon.Length; i++) if (icon[i] != Clear) Sheet.Set(x + i % Icon, y + i / Icon, icon[i]);
        }

        public static int CardAt(int x, int y, List<TaskCard> cards) { return cards.FindIndex(delegate(TaskCard c) { return x >= c.Preview.Left && x < c.Preview.Right && y >= c.Preview.Top - HeadH && y < c.Preview.Bottom; }); }
    }
}
