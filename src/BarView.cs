using System;
using System.Collections.Generic;
using System.Globalization;

namespace PixelDesk
{
    struct Hit { public Rect Area; public Action Click; }

    /// <summary>Everything the bar shows at one moment.</summary>
    sealed class BarState
    {
        public NowPlaying Song;
        public DateTime Time;
        /// <summary>0 to 100, or -1 without a battery.</summary>
        public int Battery = -1;
        public bool Charging, ListOpen, Typing;
        /// <summary>Shows the three dots that hide the bar.</summary>
        public bool CanHide;
        public string Draft = "";
        public TodoList Todo;
    }

    /// <summary>Lays out and draws the bar on a Sheet, and lists what can be clicked.</summary>
    sealed class BarView
    {
        public const int Clear = 0xFF00FF; // the window makes this colour see-through
        const int BarH = 24, RowH = 15, SongW = 150, ListW = 190, Pad = 7;
        const int Back = 0x1D1B30, Edge = 0x4C466C, Light = 0xF6EAD2, Dim = 0xA79DBB, Accent = 0xFFBC66, Low = 0xF0706A;
        static readonly string[] previous = { "#.....#", "#...###", "#.#####", "#######", "#.#####", "#...###", "#.....#" };
        static readonly string[] next = { "#.....#", "###...#", "#####.#", "#######", "#####.#", "###...#", "#.....#" };
        static readonly string[] play = { "##.....", "####...", "######.", "#######", "######.", "####...", "##....." };
        static readonly string[] pause = { "##...##", "##...##", "##...##", "##...##", "##...##", "##...##", "##...##" };
        static readonly string[] note = { "...######", "...######", "...#....#", "...#....#", "...#....#", ".###..###", "####.####", ".##...##." };
        static readonly string[] tick = { ".......#", "......##", "#....##.", "##..##..", ".####...", "..##...." };
        static readonly string[] cross = { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" };
        static readonly string[] dots = { "##..##..##", "##..##..##" };
        static readonly string[] bolt = { "..##", ".##.", "####", ".##.", "##.." };

        public readonly Sheet Sheet = new Sheet(480, BarH + 3 + (TodoList.Most + 1) * RowH + 8);
        public readonly List<Hit> Hits = new List<Hit>();
        public int W, H;

        public Action OnPrevious, OnToggle, OnNext, OnList, OnType, OnHide;
        public Action<TodoItem> OnFlip, OnRemove;

        public void Draw(BarState s)
        {
            Hits.Clear();
            string time = s.Time.ToString("h:mm tt", CultureInfo.InvariantCulture), date = s.Time.ToString("ddd d MMM", CultureInfo.InvariantCulture);
            string charge = s.Battery + "%", open = s.Todo.Open.ToString();
            int timeW = Sheet.WidthOf(time), dateW = Sheet.WidthOf(date), chargeW = Sheet.WidthOf(charge), openW = Sheet.WidthOf(open);
            string song = s.Song == null ? "" : s.Song.Artist == "" ? s.Song.Title : s.Song.Title + "  -  " + s.Song.Artist;
            int songW = s.Song == null ? 0 : Math.Min(SongW, Sheet.WidthOf(song) + 1);
            int music = s.Song == null ? 0 : MediaLink.CoverSide + 6 + songW + 6 + 3 * 15 + Pad;
            int battery = s.Battery < 0 ? 0 : Pad + 17 + 4 + chargeW + Pad;
            int todo = Pad + 9 + 4 + openW;
            int hide = s.CanHide ? Pad + 10 + Pad : 0;
            int bar = Pad + music + (music > 0 ? Pad : 0) + timeW + 6 + dateW + Pad + battery + todo + Pad + hide;
            W = s.ListOpen ? Math.Max(bar, ListW) : bar;
            int rows = s.Todo.Items.Count + (s.Todo.Items.Count < TodoList.Most ? 1 : 0);
            H = s.ListOpen ? BarH + 3 + rows * RowH + 8 : BarH;
            Sheet.Box(0, 0, W, H, Clear);
            int x = (W - bar) / 2;
            Panel(x, 0, bar, BarH);
            x += Pad;
            if (music > 0)
            {
                x = Music(s.Song, song, songW, x - 3) + 3;
                Divide(x); x += Pad;
            }
            Sheet.Text(time, x, 0, timeW + 1, BarH - 1, Light); x += timeW + 6;
            Sheet.Text(date, x, 0, dateW + 1, BarH - 1, Dim); x += dateW + Pad;
            if (battery > 0) { Divide(x); Charge(s, charge, x + Pad); x += battery; }
            Divide(x);
            Sheet.Icon(x + Pad, 9, tick, s.Todo.Open > 0 ? Accent : Dim);
            Sheet.Text(open, x + Pad + 13, 0, openW + 1, BarH - 1, Light);
            Click(x, 0, todo + Pad, BarH, OnList);
            x += todo + Pad;
            if (hide > 0) { Divide(x); Sheet.Icon(x + Pad, 11, dots, Light); Click(x, 0, hide, BarH, OnHide); }
            if (s.ListOpen) List(s, rows);
        }

        int Music(NowPlaying p, string song, int songW, int x)
        {
            const int side = MediaLink.CoverSide;
            Sheet.Box(x, 3, side, side, Edge);
            if (p.Cover == null) Sheet.Icon(x + 4, 8, note, Accent);
            else for (int i = 0; i < p.Cover.Length; i++) Sheet.Set(x + i % side, 3 + i / side, p.Cover[i] == Clear ? Clear - 1 : p.Cover[i]);
            x += side + 6;
            Sheet.Text(song, x, 0, songW, BarH - 1, p.Playing ? Light : Dim);
            x += songW + 6;
            Button(ref x, previous, OnPrevious);
            Button(ref x, p.Playing ? pause : play, OnToggle);
            Button(ref x, next, OnNext);
            return x;
        }

        void Button(ref int x, string[] icon, Action click)
        {
            Sheet.Icon(x + 4, 8, icon, Accent);
            Click(x, 0, 15, BarH, click);
            x += 15;
        }

        void Charge(BarState s, string text, int x)
        {
            int colour = s.Charging ? Accent : s.Battery <= 20 ? Low : Light;
            Sheet.Box(x, 8, 15, 8, Dim); Sheet.Box(x + 1, 9, 13, 6, Back); Sheet.Box(x + 15, 10, 1, 4, Dim);
            Sheet.Box(x + 2, 10, Math.Max(1, 11 * s.Battery / 100), 4, colour);
            if (s.Charging) { Sheet.Box(x + 5, 9, 5, 6, Back); Sheet.Icon(x + 5, 9, bolt, Accent); }
            Sheet.Text(text, x + 21, 0, Sheet.WidthOf(text) + 1, BarH - 1, Light);
        }

        void List(BarState s, int rows)
        {
            int left = W - ListW, y = BarH + 3;
            Panel(left, y, ListW, H - y);
            y += 4;
            foreach (TodoItem i in s.Todo.Items)
            {
                TodoItem item = i;
                Tick(left + 7, y + 3, item.Done);
                Sheet.Text(item.Text, left + 22, y, ListW - 42, RowH, item.Done ? Dim : Light);
                if (item.Done) Sheet.Box(left + 22, y + 8, Math.Min(ListW - 42, Sheet.WidthOf(item.Text)), 1, Dim);
                Sheet.Icon(left + ListW - 13, y + 5, cross, Dim);
                Click(left, y, ListW - 20, RowH, delegate { OnFlip(item); });
                Click(left + ListW - 20, y, 20, RowH, delegate { OnRemove(item); });
                y += RowH;
            }
            if (rows == s.Todo.Items.Count) return;
            Sheet.Box(left + 9, y + 7, 5, 1, Accent); Sheet.Box(left + 11, y + 5, 1, 5, Accent);
            string draft = s.Draft;
            while (Sheet.WidthOf(draft + "_") > ListW - 30) draft = draft.Substring(1); // keep the end in view while typing
            Sheet.Text(s.Typing ? draft + "_" : draft == "" ? "Click here to add" : draft, left + 22, y, ListW - 28, RowH, s.Typing || draft != "" ? Light : Dim);
            Click(left, y, ListW, RowH, OnType);
        }

        void Tick(int x, int y, bool on)
        {
            Sheet.Box(x, y, 9, 9, on ? Accent : Dim); Sheet.Box(x + 1, y + 1, 7, 7, Back);
            if (on) Sheet.Box(x + 2, y + 2, 5, 5, Accent);
        }

        void Divide(int x) { Sheet.Box(x, 6, 1, BarH - 12, Edge); }

        void Panel(int x, int y, int w, int h)
        {
            Sheet.Box(x + 2, y, w - 4, h, Edge); Sheet.Box(x, y + 2, w, h - 4, Edge); Sheet.Box(x + 1, y + 1, w - 2, h - 2, Edge);
            Sheet.Box(x + 2, y + 1, w - 4, h - 2, Back); Sheet.Box(x + 1, y + 2, w - 2, h - 4, Back);
        }

        void Click(int x, int y, int w, int h, Action click) { Hits.Add(new Hit { Area = Rect.At(x, y, w, h), Click = click }); }
    }
}
