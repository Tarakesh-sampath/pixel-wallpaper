using System;

namespace PixelDesk
{
    /// <summary>Inside a sleeper train at night: moonlit hills and village lights slide past the window.</summary>
    sealed class NightTrain : Scene
    {
        const int L = 104, R = 1336, T = -226, B = 180, Round = 116; // one wide window with round corners
        const int MoonX = 764, MoonY = 23;
        const byte Outside = 1, Room = 10;
        static readonly int[] sky = { 0x060A20, 0x080E28, 0x0C1434, 0x16224C, 0x263866, 0x405884, 0x6480A0 };

        public override string Name { get { return "Night train"; } }
        public override bool Large { get { return true; } }

        /// <summary>The right edge of the last window. Everything outside is drawn up to there; the walls hide the rest.</summary>
        static int End(Canvas c) { return R; }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = Outside;
            c.Down = 0; Kit.Sky(c, sky, 420, 1.5); c.Down = Canvas.H;
            c.Glow(MoonX, MoonY, 84, 0x7C9CD0, 0.45); c.Disc(MoonX, MoonY, 17, 0xF0F0D8); c.Disc(MoonX + 4, MoonY - 3, 13, 0xF8F8E8); c.Disc(MoonX - 6, MoonY + 4, 3, 0xDCDCC4); c.Disc(MoonX + 5, MoonY + 7, 2, 0xDCDCC4);
            c.Layer = Room;
            for (int y = -Canvas.H; y < Canvas.H; y++)
                for (int x = c.From; x < c.To; x++)
                {
                    int at = x % Canvas.W, dx = Math.Max(L + Round - x, x - R + Round), round = y > -30 ? 60 : Round, dy = Math.Max(T + Round - y, y - B + 60); if (round == 60) dx = Math.Max(L + 60 - x, x - R + 60);
                    double out_ = dx > 0 && dy > 0 ? Math.Sqrt(dx * dx + dy * dy) - round : Math.Max(dx, dy) - round;
                    if (out_ < 0) continue;
                    int wood = Canvas.Tone(new[] { 0x3A2230, 0x54303A, 0x744444, 0x986050 }, 0.62 - Math.Abs(at - 240) * 0.0016 + (Canvas.Noise(x * 0.02, y * 0.4) - 0.5) * 0.35, x, y);
                    c.Set(x, y, out_ < 2 ? 0x1C1424 : out_ < 6 ? (y < -100 && out_ < 4 ? 0xE0BC84 : 0xC09868) : out_ < 10 ? 0x7C5444 : out_ < 12 ? 0x2C1A28 : y > 186 && y < 190 ? 0xA87454 : x % 96 == 0 ? 0x2C1A28 : wood);
                }
            c.Box(0, -270, c.Width, 11, 0x2C1A28); c.Box(0, -260, c.Width, 2, 0xA87454);
            foreach (int x in new[] { 60, 1352 }) Curtain(c, x, 46); c.Box(40, -252, 1360, 3, 0xC09868); foreach (int x in new[] { 40, 1400 }) c.Disc(x, -251, 4, 0xE0BC84);
            foreach (int x in new[] { 30, 1410 }) { c.Box(x - 2, 72, 5, 9, 0xC09868); for (int j = 0; j < 13; j++) c.Box(x - 5 - j / 3, 58 + j, 11 + j / 3 * 2, 1, j < 3 ? 0xFFF0C0 : 0xF8CC80); } // wall lamps
            for (int x = 240; x < 1300; x += 240) { c.Box(x - 6, -243, 13, 4, 0xC09868); c.Box(x - 4, -239, 9, 2, 0xFFF0C0); } // small lights over the window
            for (int s = 0; s < screens; s++) Compartment(c, s * Canvas.W);
            OtherTable(c, Canvas.W, true, false); OtherTable(c, 2 * Canvas.W, false, true); c.Box(746, 197, 13, 10, 0xE8E0D8); c.Box(746, 197, 3, 10, 0xFFFFFF); c.Box(759, 199, 3, 5, 0xC8C0C8); c.Box(748, 197, 9, 1, 0x7C4838); c.Box(742, 206, 21, 2, 0xC8C0C8); // a cup beside the cat
            c.Box(276, 194, 14, 14, 0xD8E0D8); c.Box(276, 194, 3, 14, 0xFFFFF4); c.Box(277, 197, 12, 10, 0xB06C3C); c.Box(278, 197, 3, 10, 0xD89058); c.Box(272, 206, 22, 2, 0xA8B0B0); // glass of tea
            c.Box(176, 203, 34, 5, 0x3C6C80); c.Box(176, 203, 34, 1, 0x70A4B0); c.Box(179, 199, 30, 4, 0xC05850); c.Box(179, 199, 30, 1, 0xE88878); c.Box(177, 206, 32, 1, 0xE8E0D0); // books
            c.Box(316, 199, 9, 9, 0x5C8C60); c.Disc(320, 197, 5, 0xE89848); c.Disc(319, 195, 3, 0xF8B868); // orange on a small box
            c.Box(0, 262, c.Width, 8, 0x20141E);
        }

        static void Compartment(Canvas c, int o)
        {
            Seat(c, o, true); Seat(c, o + 408, false);
            c.Box(o + 140, 208, 200, 5, 0xB07C58); c.Box(o + 140, 208, 200, 1, 0xE0B084); c.Box(o + 144, 213, 192, 3, 0x4C2C34); c.Box(o + 232, 216, 16, 54, 0x3A2230); c.Box(o + 232, 216, 4, 54, 0x744444); // table
        }

        /// <summary>What lies on the table by the next windows: a sleeping cat, a flask with its cup, and a lantern.</summary>
        static void OtherTable(Canvas c, int o, bool cat, bool rest)
        {
            if (cat) {
            for (int i = -17; i <= 17; i++) for (int j = 0; j < 11; j++) if (i * i / 289.0 + j * j / 110.0 <= 1) c.Set(o + 196 + i, 207 - j, (i + j / 2 + 60) % 8 < 2 && j > 4 ? 0x6C6478 : j < 2 ? 0x8C8494 : 0xB0A8B4);
            c.Disc(o + 182, 202, 5, 0xB8B0BC); c.Box(o + 178, 195, 2, 3, 0xB0A8B4); c.Box(o + 184, 195, 2, 3, 0xB0A8B4); c.Box(o + 179, 202, 2, 1, 0x3A2C3C); c.Box(o + 183, 202, 2, 1, 0x3A2C3C); c.Set(o + 181, 204, 0xE07080);
            }
            if (!rest) return;
            c.Box(o + 262, 186, 9, 22, 0x3C6C80); c.Box(o + 262, 186, 2, 22, 0x70A4B0); c.Box(o + 262, 194, 9, 2, 0xC05850); c.Box(o + 263, 182, 7, 4, 0xD8D8E0); c.Box(o + 278, 201, 8, 7, 0xD8D8E0); c.Box(o + 278, 201, 2, 7, 0xFFFFFF); c.Box(o + 279, 202, 6, 1, 0x7C4838);
            c.Box(o + 306, 204, 14, 4, 0x7C5444); c.Box(o + 308, 190, 10, 14, 0xFFD890); c.Box(o + 311, 193, 4, 9, 0xFFF4C8); foreach (int i in new[] { 307, 318 }) c.Box(o + i, 190, 1, 14, 0xC09868); c.Box(o + 307, 187, 12, 3, 0xA87454); c.Box(o + 311, 184, 4, 3, 0xC09868);
        }

        static void Curtain(Canvas c, int x, int w)
        {
            for (int i = 0; i < w; i++)
                for (int y = -249; y < 188; y++)
                {
                    double pinch = Math.Exp(-Math.Pow((y - 132) / 17.0, 2)) * 0.45, u = (i - w / 2.0) / (w / 2.0), fold = Math.Sin(u * 9 / (1 - pinch));
                    if (Math.Abs(u) < 1 - pinch) c.Set(x + i, y, Math.Abs(y - 132) < 3 ? 0xE8BC68 : fold > 0.45 ? 0xB04858 : fold > -0.3 ? 0x84304C : 0x561E3C);
                }
        }

        static void Seat(Canvas c, int x0, bool left)
        {
            int x1 = x0 + 72;
            for (int y = 146; y < 262; y++)
                for (int x = x0; x < x1; x++)
                {
                    int fromEdge = left ? x1 - x : x - x0;
                    if (y < 214 && fromEdge < 26 || y < 150 && fromEdge < 30) continue;
                    c.Set(x, y, y < 149 || y >= 214 && y < 217 ? 0x70A098 : fromEdge < 3 || y == 217 ? 0x1C3C48 : (x + y) % 12 == 0 && (x - y + 600) % 12 == 0 ? 0xD8B068 : Canvas.Tone(new[] { 0x1C3C48, 0x2C585C, 0x3E7470 }, 0.6 - (y > 217 ? (y - 217) * 0.012 : 0), x, y));
                }
            int px = x0 + (left ? 8 : 28); // pillow
            for (int j = 0; j < 20; j++) c.Box(px - (j > 2 && j < 17 ? 2 : 0), 194 + j, 32 + (j > 2 && j < 17 ? 4 : 0), 1, j < 3 ? 0xF8F0E0 : j > 15 ? 0xA8A0B0 : 0xDCD4D4);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Outside;
            c.Down = 0; Kit.Stars(c, 170, 701, 380, t, 1); Kit.ShootingStar(c, t, 61); clouds.Draw(c, 60, t * 0.10, 0x4C6494, 0x141F44, 0.6); clouds.Draw(c, 190, 400 + t * 0.14, 0x5C78A8, 0x1C2C58, 0.55); c.Down = Canvas.H; still.Down = Canvas.H;
            double go = t * 1.0;
            int start = Math.Max(L, c.From), end = Math.Min(R, c.To), more = Kit.Screens(c);
            Peaks(c, go * 0.05);
            Slope(c, go * 0.10, 128, 60, 34, 0x2C4470, 0x5C7CA0, 1);
            Slope(c, go * 0.34, 146, 44, 30, 0x1C3058, 0x44648C, 2);
            Village(c, go * 0.34, 7, 134, 60);
            for (int k = 0; k < 9 * more; k++) Tree(c, Loop(k * 71 + Canvas.Hash(k, 3) * 40 - go * 0.9, 640 * more), 156, 20 + (int)(Canvas.Hash(k, 4) * 14));
            Slope(c, go * 0.9, 162, 30, 12, 0x12203C, 0x34507C, 3);
            Village(c, go * 0.9, 21, 156, 110);
            for (int y = 168; y < B; y++) // blurred trackside
            {
                var blur = new NoiseRow(y * 0.8);
                for (int x = start; x < end; x++) c.Set(x, y, blur.At((x + go * 4) * 0.12) > 0.55 ? 0x1A2A48 : 0x0C1630);
            }
            for (int k = 0; k < 2 * more; k++) // poles close to the track
            {
                double x = Loop(k * 420 - go * 4.2, 840 * more);
                c.Box((int)x, 10, 4, 160, 0x080E20); c.Box((int)x - 12, 24, 28, 2, 0x080E20); c.Box((int)x, 10, 1, 160, 0x2C4064);
            }
            for (int x = start; x < end; x++) { double u = Loop(x + go * 4.2, 420) / 420; c.Set(x, 26 + (int)(Math.Sin(u * Math.PI) * 9), 0x080E20); c.Set(x, 32 + (int)(Math.Sin(u * Math.PI) * 10), 0x080E20); }
            foreach (int at in new[] { 210, 980 }) for (int y = T; y < B; y++) for (int band = 0; band < 46; band++) if (band < 26 || band > 35) c.Add(at + band - y * 3 / 4, y, 0xA8C0E0, 0.055); // glass shine
            foreach (int x in new[] { 176, 1264 }) c.Glow(x, 66, 20, 0xFFC878, 0.13); // lamps reflected in the glass

            c.Layer = Room;
            double sway = Math.Sin(t * 0.09) * 0.06;
            foreach (int x in new[] { 30, 1410 }) c.Glow(x, 66, 62, 0xFFB860, 0.36 + sway * 0.3); for (int x = 240; x < 1300; x += 240) c.Glow(x, -237, 26, 0xFFB860, 0.34 + sway * 0.3);
            c.Glow(2 * Canvas.W + 313, 197, 30, 0xFFC060, 0.4 + 0.05 * Math.Sin(t * 0.13));
            Kit.Smoke(c, 283, 190, t, 5, 0.42, 0, 0xE8E8F0, 0.3); Kit.Smoke(c, 752, 194, t + 31, 5, 0.42, 0, 0xE8E8F0, 0.3);
            c.Box(278, 197 + (t / 11 % 2), 10, 1, 0xD89058); // the tea shakes a little
            for (int j = 0; j < 26; j++) c.Set(1424 + (int)Math.Round(Math.Sin(t * 0.09) * j * 0.13), 92 + j, 0xC09868); // hanging luggage tag
            c.Box(1421, 90, 7, 3, 0xC09868); int hx = 1424 + (int)Math.Round(Math.Sin(t * 0.09) * 3.5); c.Box(hx - 3, 118, 7, 10, 0xE8D8B0); c.Box(hx - 1, 121, 4, 1, 0x7C5444); c.Box(hx - 1, 124, 3, 1, 0x7C5444);
        }

        static readonly CloudStrip clouds = new CloudStrip(84, 88, 0.46, 19);

        /// <summary>High mountains with snow on top; they hardly seem to move.</summary>
        static void Peaks(Canvas c, double go)
        {
            for (int x = Math.Max(L, c.From); x < Math.Min(R, c.To); x++)
            {
                double at = x + go, high = 0, left = 0;
                for (int k = (int)(at / 190) - 2; k <= at / 190 + 2; k++) { double px = (k + 0.5 + (Canvas.Hash(k, 5) - 0.5) * 0.5) * 190, tall = 62 + Canvas.Hash(k, 6) * 84, h = tall - Math.Abs(at - px) * (0.46 + Canvas.Hash(k, 8) * 0.2); if (h > high) { high = h; left = px - at; } }
                double rough = (Canvas.Rough(at * 0.06, 3) - 0.5) * 14; int top = (int)(132 - high - rough * Math.Min(1, high / 30));
                double snow = 26 + (Canvas.Rough(at * 0.11, 9) - 0.5) * 34 + Math.Max(0, high - 60) * 0.1;
                for (int y = top; y < 150; y++) { bool lit = left + (Canvas.Noise(at * 0.1, y * 0.1) - 0.5) * 12 < 0; c.Set(x, y, 132 - y > 62 - snow * 0.3 && y - top < snow ? (lit ? 0xB4C8E4 : 0x6480B0) : lit ? 0x3A5486 : 0x263C6C); }
            }
        }

        static double Loop(double v, double length) { v %= length; return v < 0 ? v + length : v; }

        static void Slope(Canvas c, double go, int baseY, double size, double height, int rgb, int rim, int seed)
        {
            for (int x = Math.Max(L, c.From), end = Math.Min(R, c.To); x < end; x++)
            {
                int top = (int)(baseY - Canvas.Rough((x + go) / size + seed * 11, seed) * height);
                for (int y = top; y < B; y++) c.Set(x, y, y == top ? rim : rgb);
            }
        }

        static void Village(Canvas c, double go, int seed, int y, int spacing)
        {
            for (int k = (int)((go + L) / spacing); k <= (go + End(c)) / spacing; k++)
            {
                if (Canvas.Hash(k, seed) < 0.4) continue;
                double x = k * spacing - go;
                for (int i = 0; i < 5; i++)
                {
                    int lx = (int)(x + Canvas.Hash(k * 9 + i, seed + 1) * spacing * 0.6), ly = y + (int)(Canvas.Hash(k * 9 + i, seed + 2) * 9);
                    c.Box(lx, ly, spacing > 80 ? 2 : 1, spacing > 80 ? 2 : 1, i % 2 == 0 ? 0xFFC868 : 0xFFE8B0);
                    if (i == 0) c.Glow(lx, ly, spacing > 80 ? 9 : 5, 0xFFB050, 0.45);
                }
            }
        }

        static void Tree(Canvas c, double x, int foot, int h)
        {
            c.Box((int)x, foot - h / 2, 2, h / 2 + 8, 0x0E1A34);
            foreach (int lift in new[] { 1, 0 }) // moonlit edge first, then the dark crown
            {
                int rgb = lift == 1 ? 0x3C5880 : 0x0E1A34;
                c.Disc(x, foot - h * 0.68 - lift, h * 0.28, rgb); c.Disc(x - h * 0.22, foot - h * 0.5 - lift, h * 0.24, rgb); c.Disc(x + h * 0.24, foot - h * 0.5 - lift, h * 0.24, rgb);
            }
        }
    }
}
