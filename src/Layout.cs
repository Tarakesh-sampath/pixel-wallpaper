using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>Where one screen looks at the large picture: column 0 to 2 from the left, row 0 (upper) or 1 (lower).</summary>
    struct Cell
    {
        public int Column, Row;
        public int X { get { return Column * Canvas.W; } }
        public int Y { get { return Row * Canvas.H; } }
    }

    /// <summary>A large scene is 3 screens wide and 2 high, and its main thing stands in the lower middle. This finds the part for each screen from how the screens stand.</summary>
    static class Layout
    {
        public const int Columns = 3, Rows = 2;

        public static Cell[] Of(List<Display> screens) { return Of(screens.ConvertAll(d => d.Screen), Math.Max(0, screens.FindIndex(d => d.Main))); }

        public static Cell[] Of(List<Rect> screens, int main)
        {
            var cells = new Cell[screens.Count];
            int lowest = 0;
            for (int i = 1; i < screens.Count; i++) if (Middle(screens[i]) > Middle(screens[lowest])) lowest = i;
            var below = new List<int>();
            for (int i = 0; i < screens.Count; i++) if (Middle(screens[i]) > screens[lowest].Top) below.Add(i);
            below.Sort((a, b) => screens[a].Left.CompareTo(screens[b].Left));
            // The middle column goes to the main screen, or to the one below it. With three in a row it is the middle one.
            int hero = 0;
            for (int i = 1; i < below.Count; i++) if (Apart(screens[below[i]], screens[main]) < Apart(screens[below[hero]], screens[main])) hero = i;
            int first = below.Count >= Columns ? 0 : 1 - hero;
            for (int i = 0; i < below.Count; i++) cells[below[i]] = new Cell { Column = Math.Min(first + i, Columns - 1), Row = 1 };
            for (int i = 0; i < cells.Length; i++)
            {
                if (below.Contains(i)) continue;
                int under = below[0];
                foreach (int b in below) if (Apart(screens[b], screens[i]) < Apart(screens[under], screens[i])) under = b;
                cells[i] = new Cell { Column = cells[under].Column, Row = 0 };
            }
            return cells;
        }

        static int Middle(Rect r) { return (r.Top + r.Bottom) / 2; }
        static int Apart(Rect a, Rect b) { return Math.Abs(a.Left + a.Right - b.Left - b.Right); }
    }
}
