using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>An icon that another program put in the Windows tray.</summary>
    sealed class TrayItem
    {
        public string Name;
        /// <summary>Null if Windows has no picture of it.</summary>
        public int[] Icon;
    }

    /// <summary>Lays out and draws the hidden apps, one per line.</summary>
    sealed class TrayView : PanelView
    {
        public const int Icon = 16, Most = 16;
        const int Width = 180, Pad = 6, RowH = 22, Light = 0xF6EAD2, Dim = 0xA79DBB, Marked = 0x37325A;

        /// <summary>The number of the icon, and whether it was the right button.</summary>
        public Action<int, bool> OnItem;

        public TrayView() : base(Width, 2 * Pad + Most * RowH) { }

        /// <param name="items">Null while they are being read.</param>
        public void Draw(List<TrayItem> items, int chosen)
        {
            Hits.Clear();
            int rows = items == null ? 1 : Math.Max(1, Math.Min(Most, items.Count));
            W = Width; H = 2 * Pad + rows * RowH;
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            if (items == null || items.Count == 0) { Sheet.Text(items == null ? "Reading hidden apps..." : "No hidden apps", Pad + 6, Pad, W - 2 * Pad - 6, RowH - 1, Dim); return; }
            for (int i = 0; i < rows; i++)
            {
                int n = i, y = Pad + i * RowH;
                TrayItem item = items[i];
                if (i == chosen) Sheet.Box(Pad, y, W - 2 * Pad, RowH, Marked);
                if (item.Icon != null) { for (int p = 0; p < item.Icon.Length; p++) if (item.Icon[p] != Clear) Sheet.Set(Pad + 4 + p % Icon, y + 3 + p / Icon, item.Icon[p]); }
                else
                {
                    Sheet.Box(Pad + 4, y + 3, Icon, Icon, Edge);
                    string letter = item.Name.Substring(0, 1);
                    Sheet.Text(letter, Pad + 4 + (Icon - Sheet.WidthOf(letter)) / 2, y + 3, Icon, Icon - 1, Accent);
                }
                Sheet.Text(item.Name, Pad + 27, y, W - 2 * Pad - 31, RowH - 1, Light);
                Click(Pad, y, W - 2 * Pad, RowH, delegate { OnItem(n, false); }, delegate { OnItem(n, true); });
            }
        }

        public int ItemAt(int x, int y, int count) { return x >= Pad && x < W - Pad && y >= Pad && (y - Pad) / RowH < Math.Min(Most, count) ? (y - Pad) / RowH : -1; }
    }
}
