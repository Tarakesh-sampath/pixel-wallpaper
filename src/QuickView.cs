using System;

namespace PixelDesk
{
    sealed class QuickState
    {
        /// <summary>0 to 100, or -1 if the PC does not have it.</summary>
        public int Volume = -1, Light = -1, Battery = -1;
        public bool Muted, Charging, ShowNetworks;
        public int SecondsLeft = -1;
        public RadioState Radios;
    }

    /// <summary>Lays out and draws quick settings: two sliders, two switches, the networks, and the battery.</summary>
    sealed class QuickView : PanelView
    {
        public const int MostNetworks = 6;
        const int Width = 220, Pad = 8, RowH = 22, TileH = 26, SliderX = 34, SliderW = 134, Light = 0xF6EAD2, Dim = 0xA79DBB, Marked = 0x37325A, Dark = 0x1D1B30;
        static readonly string[] speaker = { "....#......", "...##...#..", "..###....#.", "#####.#..#.", "#####..#.#.", "#####..#.#.", "#####.#..#.", "..###....#.", "...##...#..", "....#......" };
        static readonly string[] silent = { "....#......", "...##......", "..###......", "#####.#...#", "#####..#.#.", "#####...#..", "#####..#.#.", "..###.#...#", "...##......", "....#......" };
        static readonly string[] sun = { ".....#.....", ".#...#...#.", "..#.....#..", "....###....", "...#####...", "##.#####.##", "...#####...", "....###....", "..#.....#..", ".#...#...#.", ".....#....." };
        static readonly string[] waves = { "..#######..", ".#.......#.", "#..#####..#", "..#.....#..", "....###....", "...#...#...", ".....#.....", "....###....", ".....#....." };
        static readonly string[] tooth = { "...#...", "...##..", "#..#.#.", ".#.#.#.", "..###..", "..###..", ".#.#.#.", "#..#.#.", "...##..", "...#..." };

        public Action OnMute, OnWifi, OnBluetooth, OnNetworks, OnPower, OnSettings;
        public Action<WifiNetwork> OnNetwork;
        int volumeY, lightY;

        public QuickView() : base(Width, 2 * Pad + 2 * RowH + TileH + 6 + MostNetworks * RowH + 4 + RowH + 4) { }

        public void Draw(QuickState s)
        {
            Hits.Clear();
            RadioState r = s.Radios;
            int networks = s.ShowNetworks && r != null && r.Wifi == true ? Math.Max(1, Math.Min(MostNetworks, r.Networks.Count)) : 0;
            W = Width;
            H = 2 * Pad + (s.Volume >= 0 ? RowH : 0) + (s.Light >= 0 ? RowH : 0) + 2 + TileH + (networks > 0 ? 4 + networks * RowH : 0) + 4 + RowH;
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            int y = Pad;
            volumeY = lightY = -1;
            if (s.Volume >= 0) { volumeY = y; Slider(ref y, s.Muted ? silent : speaker, s.Volume, s.Muted, OnMute); }
            if (s.Light >= 0) { lightY = y; Slider(ref y, sun, s.Light, false, null); }
            y += 2;
            string wifi = r == null ? "..." : r.Wifi == null ? "No Wi-Fi" : r.Wifi == false ? "Off" : r.Networks.Count > 0 && r.Networks[0].Connected ? r.Networks[0].Name : "Not connected";
            string blue = r == null ? "..." : r.Bluetooth == null ? "None" : r.Bluetooth == true ? "On" : "Off";
            int half = (W - 2 * Pad - 4) / 2;
            Tile(Pad, y, half + 14, waves, wifi, r != null && r.Wifi == true, OnWifi, OnNetworks, s.ShowNetworks);
            Tile(Pad + half + 18, y, half - 14, tooth, blue, r != null && r.Bluetooth == true, OnBluetooth, null, false);
            y += TileH;
            if (networks > 0)
            {
                y += 4;
                if (r.Networks.Count == 0) { Sheet.Text("Looking for networks...", Pad + 6, y, W - 2 * Pad - 6, RowH - 1, Dim); y += RowH; }
                for (int i = 0; i < Math.Min(MostNetworks, r.Networks.Count); i++) Network(r.Networks[i], ref y);
            }
            y += 4;
            Sheet.Box(Pad, y - 2, W - 2 * Pad, 1, Edge);
            string power = s.Battery < 0 ? "On mains power" : s.Battery + "%" + (s.Charging ? ", plugged in" : s.SecondsLeft > 0 ? ", " + s.SecondsLeft / 3600 + " h " + s.SecondsLeft / 60 % 60 + " min left" : "");
            int all = Sheet.WidthOf("All settings");
            Sheet.Text(power, Pad + 4, y, W - 2 * Pad - all - 16, RowH - 1, s.Battery >= 0 && s.Battery <= 20 && !s.Charging ? 0xF0706A : Dim);
            Click(Pad, y, W - 2 * Pad - all - 12, RowH, OnPower);
            Sheet.Text("All settings", W - Pad - all - 4, y, all + 1, RowH - 1, Accent);
            Click(W - Pad - all - 8, y, all + 8, RowH, OnSettings);
        }

        void Slider(ref int y, string[] icon, int value, bool off, Action click)
        {
            Sheet.Icon(Pad + 6, y + 6, icon, off ? Dim : Accent);
            if (click != null) Click(Pad, y, SliderX - Pad - 4, RowH, click);
            Sheet.Box(SliderX, y + 9, SliderW, 4, Marked);
            Sheet.Box(SliderX, y + 9, SliderW * value / 100, 4, off ? Dim : Accent);
            Sheet.Box(SliderX + (SliderW - 5) * value / 100, y + 6, 5, 10, Light);
            Sheet.Text(value + "%", SliderX + SliderW + 8, y, 36, RowH - 1, Light);
            y += RowH;
        }

        void Tile(int x, int y, int w, string[] icon, string text, bool on, Action click, Action more, bool open)
        {
            int arrow = more != null && on ? 16 : 0;
            Sheet.Box(x, y, w, TileH, on ? Accent : Marked);
            Sheet.Icon(x + 7, y + (TileH - icon.Length) / 2, icon, on ? Dark : Light);
            Sheet.Text(text, x + 23, y, w - 26 - arrow, TileH - 1, on ? Dark : Light);
            Click(x, y, w - arrow, TileH, click);
            if (arrow == 0) return;
            Sheet.Box(x + w - arrow, y + 5, 1, TileH - 10, Dark);
            for (int i = 0; i < 4; i++) Sheet.Box(x + w - 12 + i, y + (open ? 14 - i : 11 + i), 7 - 2 * i, 1, Dark);
            Click(x + w - arrow, y, arrow, TileH, more);
        }

        void Network(WifiNetwork n, ref int y)
        {
            if (n.Connected) Sheet.Box(Pad, y, W - 2 * Pad, RowH, Marked);
            for (int i = 0; i < 4; i++) Sheet.Box(Pad + 6 + i * 3, y + 14 - i * 2, 2, 2 + i * 2, n.Strength > i * 25 ? Accent : Edge);
            string note = n.Connected ? "Connected" : n.Profile != "" ? "Saved" : "";
            int noteW = note == "" ? 0 : Sheet.WidthOf(note) + 6;
            Sheet.Text(n.Name, Pad + 24, y, W - 2 * Pad - 30 - noteW, RowH - 1, Light);
            if (note != "") Sheet.Text(note, W - Pad - noteW, y, noteW, RowH - 1, Dim);
            Click(Pad, y, W - 2 * Pad, RowH, delegate { OnNetwork(n); });
            y += RowH;
        }

        /// <summary>0: the point is on no slider; 1: volume; 2: brightness.</summary>
        public int SliderAt(int x, int y)
        {
            if (x < SliderX - 3 || x > SliderX + SliderW + 3) return 0;
            return volumeY >= 0 && y >= volumeY && y < volumeY + RowH ? 1 : lightY >= 0 && y >= lightY && y < lightY + RowH ? 2 : 0;
        }

        public static int ValueAt(int x) { return Math.Max(0, Math.Min(100, (x - SliderX - 2) * 100 / (SliderW - 5))); }
    }
}
