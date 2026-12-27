using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>A row without a Click is a dividing line.</summary>
    struct MenuRow { public string Text; public bool Checked; public Action Click; }

    /// <summary>Lays out and draws a menu.</summary>
    sealed class MenuView : PanelView
    {
        const int MostW = 250, RowH = 18, LineH = 7, Pad = 5, TextX = 24, Light = 0xF6EAD2, Marked = 0x37325A;
        static readonly string[] tick = { ".......#", "......##", "#....##.", "##..##..", ".####...", "..##...." };
        readonly List<MenuRow> rows;

        public MenuView(List<MenuRow> rows) : base(MostW, HeightOf(rows))
        {
            this.rows = rows;
            int widest = 0;
            foreach (MenuRow r in rows) if (r.Click != null) widest = Math.Max(widest, Sheet.WidthOf(r.Text));
            W = Math.Min(MostW, TextX + widest + 1 + 12 + Pad);
            H = Sheet.H;
        }

        static int HeightOf(List<MenuRow> rows)
        {
            int h = 2 * Pad;
            foreach (MenuRow r in rows) h += r.Click == null ? LineH : RowH;
            return h;
        }

        /// <param name="chosen">The highlighted row, or -1.</param>
        public void Draw(int chosen)
        {
            Hits.Clear();
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            int y = Pad;
            for (int i = 0; i < rows.Count; i++)
            {
                MenuRow r = rows[i];
                if (r.Click == null) { Sheet.Box(Pad + 4, y + LineH / 2, W - 2 * Pad - 8, 1, Edge); y += LineH; continue; }
                if (i == chosen) Sheet.Box(Pad, y, W - 2 * Pad, RowH, Marked);
                if (r.Checked) Sheet.Icon(Pad + 6, y + 6, tick, Accent);
                Sheet.Text(r.Text, TextX, y, W - TextX - Pad - 4, RowH - 1, Light);
                Click(Pad, y, W - 2 * Pad, RowH, r.Click);
                y += RowH;
            }
        }

        /// <summary>The row at this height, or -1 on a dividing line or outside.</summary>
        public int RowAt(int x, int y)
        {
            if (x < Pad || x >= W - Pad) return -1;
            int top = Pad;
            for (int i = 0; i < rows.Count; i++)
            {
                int h = rows[i].Click == null ? LineH : RowH;
                if (y >= top && y < top + h) return rows[i].Click == null ? -1 : i;
                top += h;
            }
            return -1;
        }
    }

    /// <summary>Our own right-click menu. It opens at the cursor.</summary>
    sealed class PixelMenu : Flyout
    {
        const int WmKeyDown = 0x100, WmChar = 0x102, Enter = 13, Escape = 27, Up = 0x26, Down = 0x28;
        List<MenuRow> rows;
        MenuView view;
        Pt at;
        int chosen;

        public PixelMenu() : base("PixelDesk menu") { }

        public void Open(List<MenuRow> list)
        {
            Close(false);
            rows = list;
            Native.GetCursorPos(out at);
            Toggle(-1);
        }

        protected override PanelView Begin()
        {
            chosen = -1;
            view = new MenuView(rows);
            view.Draw(chosen);
            return view;
        }

        /// <summary>Below the cursor if there is room, otherwise above it.</summary>
        protected override Rect Place(int w, int h)
        {
            Rect area = Native.WorkArea;
            int y = at.Y + h <= area.Bottom ? at.Y : at.Y - h;
            return Rect.At(Math.Max(area.Left, Math.Min(area.Right - w, at.X)), Math.Max(area.Top, y), w, h);
        }

        void Choose(int row)
        {
            if (row == chosen) return;
            chosen = row;
            view.Draw(chosen);
            Show();
        }

        void Step(int by)
        {
            int row = chosen < 0 && by < 0 ? 0 : chosen;
            for (int i = 0; i < rows.Count; i++)
            {
                row = (row + by + rows.Count) % rows.Count;
                if (rows[row].Click != null) { Choose(row); return; }
            }
        }

        /// <summary>Gives the keyboard back first, because the choice may open a window that should then be in front.</summary>
        void Run(int row)
        {
            Action click = rows[row].Click;
            Close(true);
            click();
        }

        protected override void MouseAt(int x, int y) { Choose(view.RowAt(x, y)); }

        protected override bool Clicked(int x, int y)
        {
            int row = view.RowAt(x, y);
            if (row >= 0) Run(row);
            return true;
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            if (msg == WmKeyDown && ((int)w == Up || (int)w == Down)) { Step((int)w == Up ? -1 : 1); return true; }
            if (msg != WmChar) return base.Handled(msg, w, l, ref result);
            if ((int)w == Escape) Close(true);
            else if ((int)w == Enter && chosen >= 0) Run(chosen);
            return true;
        }
    }
}
