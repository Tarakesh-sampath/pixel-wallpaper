using System;
using System.Collections.Generic;

namespace PixelDesk
{
    struct Hit { public Rect Area; public Action Click; }

    /// <summary>The picture of a floating panel, and what can be clicked on it: the bar, or a menu.</summary>
    abstract class PanelView
    {
        public const int Clear = 0xFF00FF; // the window makes this colour see-through
        protected const int Back = 0x1D1B30, Edge = 0x4C466C, Accent = 0xFFBC66;
        protected const int DotsW = 34, DotsH = 12;
        static readonly string[] dots = { "##..##..##", "##..##..##" };

        public readonly Sheet Sheet;
        public readonly List<Hit> Hits = new List<Hit>();
        public int W, H;

        protected PanelView(int mostW, int mostH) { Sheet = new Sheet(mostW, mostH); }

        /// <summary>The small tab that brings a collapsed panel back.</summary>
        public void DrawDots()
        {
            Hits.Clear();
            W = DotsW; H = DotsH;
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            Sheet.Icon(12, 5, dots, Accent);
        }

        protected void Panel(int x, int y, int w, int h)
        {
            Sheet.Box(x + 2, y, w - 4, h, Edge); Sheet.Box(x, y + 2, w, h - 4, Edge); Sheet.Box(x + 1, y + 1, w - 2, h - 2, Edge);
            Sheet.Box(x + 2, y + 1, w - 4, h - 2, Back); Sheet.Box(x + 1, y + 2, w - 2, h - 4, Back);
        }

        protected void Click(int x, int y, int w, int h, Action click) { Hits.Add(new Hit { Area = Rect.At(x, y, w, h), Click = click }); }
    }
}
