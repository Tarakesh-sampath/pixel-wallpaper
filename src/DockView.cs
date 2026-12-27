using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>Lays out and draws the dock: one icon per app, with a dot under the running ones.</summary>
    sealed class DockView : PanelView
    {
        public const int Icon = 20;
        const int Slot = 24, Button = 20, Line = 7, Pad = 4, DockH = 29, Light = 0xF6EAD2;
        static readonly string[] start = { "###.###.###", "###.###.###", "###.###.###", "...........", "###.###.###", "###.###.###", "###.###.###", "...........", "###.###.###", "###.###.###", "###.###.###" };
        static readonly string[] sliders = { "...##......", "######.####", "...##......", "...........", ".......##..", "######.####", ".......##..", "...........", "..##.......", "###..######", "..##......." };
        static readonly string[] bell = { ".....#.....", "...#####...", "..#######..", "..#######..", "..#######..", "..#######..", ".#########.", "###########", "...........", "....###....", ".....#....." };

        static readonly string[] arrow = { "...........", "...........", "...........", ".....#.....", "....###....", "...##.##...", "..##...##..", ".##.....##.", "...........", "...........", "..........." };

        static readonly string[] lens = { "..#####....", ".##...##...", "##.....##..", "#.......#..", "#.......#..", "#.......#..", "##.....##..", ".##...##...", "..#######..", ".......###.", "........##." };
        static readonly string[] windows = { "########...", "#......#...", "#......#...", "#..########", "#..#......#", "#..#......#", "####......#", "...#......#", "...#......#", "...########", "..........." };

        public Action<DockApp> OnApp, OnAppMenu;
        public Action OnStart, OnSearch, OnWindows, OnTray, OnSettings, OnNotices;

        public DockView() : base(DockApps.Most * Slot + 6 * Button + 3 * Line + 2 * Pad, DockH) { }

        /// <param name="whole">The dock replaces the taskbar, so it needs everything the taskbar has.</param>
        public void Draw(List<DockApp> pinned, List<DockApp> others, bool whole)
        {
            Hits.Clear();
            W = 2 * Pad + pinned.Count * Slot + (whole ? 6 * Button + 2 * Line + (others.Count > 0 ? Line + others.Count * Slot : 0) : 0); H = DockH;
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            int x = Pad;
            if (whole) { Press(ref x, start, Accent, OnStart); Press(ref x, lens, Light, OnSearch); Press(ref x, windows, Light, OnWindows); Divide(ref x); }
            foreach (DockApp a in pinned) App(ref x, a);
            if (!whole) return;
            if (others.Count > 0) { Divide(ref x); foreach (DockApp a in others) App(ref x, a); }
            Divide(ref x);
            Press(ref x, arrow, Light, OnTray);
            Press(ref x, sliders, Light, OnSettings);
            Press(ref x, bell, Light, OnNotices);
        }

        void App(ref int x, DockApp app)
        {
            int left = x + (Slot - Icon) / 2;
            for (int p = 0; p < app.Icon.Length; p++)
                if (app.Icon[p] != Clear) Sheet.Set(left + p % Icon, 3 + p / Icon, app.Icon[p]);
            if (app.Running) Sheet.Box(x + Slot / 2 - 2, 25, 4, 2, Accent);
            Click(x, 0, Slot, H, delegate { OnApp(app); }, delegate { OnAppMenu(app); });
            x += Slot;
        }

        void Press(ref int x, string[] icon, int colour, Action click)
        {
            Sheet.Icon(x + (Button - 11) / 2, 9, icon, colour);
            Click(x, 0, Button, H, click);
            x += Button;
        }

        void Divide(ref int x) { Sheet.Box(x + Line / 2, 6, 1, DockH - 12, Edge); x += Line; }
    }
}
