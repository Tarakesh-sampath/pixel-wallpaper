using System;

namespace PixelDesk
{
    /// <summary>A harbour at night: moonlit water, bobbing boats, and lamp reflections.</summary>
    sealed class NightHarbour : Scene
    {
        const int Water = 152, MoonX = 128, MoonY = 48;
        const byte Sky = 1, Shore = 4, Sea = 5, Boats = 8, Pier = 12;
        static readonly int[] sky = { 0x080C26, 0x0B1030, 0x101A42, 0x182858, 0x243C70, 0x365688, 0x4E759C };
        static readonly int[] stone = { 0x10142C, 0x1C2340, 0x2C3654, 0x46536E, 0x6C7C92 };
        static readonly int[] walls = { 0x3A4468, 0x4B3F62, 0x34506A, 0x5A4A5E, 0x2E3F62 };
        static readonly int[] roofs = { 0x2A2146, 0x3B2440, 0x1E2C4C, 0x402B3C };
        const int QuayStart = 206, FirstLamp = 238, LampGap = 68;
        static readonly CloudStrip clouds = new CloudStrip(60, 84, 0.46, 31), high = new CloudStrip(80, 90, 0.42, 77);

        public override string Name { get { return "Night harbour"; } }
        public override bool Large { get { return true; } }

        /// <summary>On one screen the quay runs out of the picture. Across several it ends at a lighthouse.</summary>
        static int QuayEnd(Canvas c) { return c.Width == Canvas.W ? c.Width : c.Width - 150; }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c), end = QuayEnd(c);
            c.Down = Canvas.H;
            c.Layer = Sky;
            for (int y = -Canvas.H; y < Canvas.H; y++) for (int x = c.From; x < c.To; x++) c.Set(x, y, Canvas.Tone(sky, Math.Pow((y + Canvas.H) / 422.0, 2.3), x, y + Canvas.H));
            for (int i = 0; i < 420 * screens; i++)
            {
                int x = (int)(Canvas.Hash(i, 71) * c.Width), y = (int)(Canvas.Hash(i, 72) * 388) - Canvas.H;
                c.Blend(x, y, 0xC8DCFF, (0.2 + 0.5 * Canvas.Hash(i, 73)) * Math.Min(1, 1 - y / 130.0));
                if (i % 37 == 0 && y < 60) { c.Blend(x + 1, y, 0xC8DCFF, 0.35); c.Blend(x - 1, y, 0xC8DCFF, 0.35); c.Blend(x, y + 1, 0xC8DCFF, 0.35); c.Blend(x, y - 1, 0xC8DCFF, 0.35); }
            }
            c.Glow(MoonX, MoonY, 62, 0x6C94C8, 0.42);
            c.Disc(MoonX, MoonY, 16, 0xE8EED8);
            for (int y = -16; y <= 16; y++)
                for (int x = -16; x <= 16; x++)
                    if (x * x + y * y <= 250 && Canvas.Rough(x * 0.13 + 4, y * 0.13 + 9) + (x + y) * 0.002 > 0.56) c.Set(MoonX + x, MoonY + y, 0xC4CEC8);

            c.Layer = 2;
            Hills(c, 122, 120, 58, 0x34507E, 15);
            Hills(c, 130, 70, 38, 0x2C4570, 5);
            Hills(c, 142, 46, 24, 0x1C2F56, 9);
            for (int i = 0; i < 40; i++) c.Set((int)(Canvas.Hash(i, 81) * 330), 140 + (int)(Canvas.Hash(i, 82) * 9), Canvas.Hash(i, 83) > 0.3 ? 0xFFC66E : 0xFFE9B0);

            if (screens > 1) for (int i = 0; i < 16; i++) c.Set(end + (int)(Canvas.Hash(i, 84) * 150), 140 + (int)(Canvas.Hash(i, 85) * 9), Canvas.Hash(i, 86) > 0.3 ? 0xFFC66E : 0xFFE9B0);

            c.Layer = Shore;
            Houses(c, screens > 1 ? end - 30 : c.Width);
            for (int x = QuayStart; x < end; x++)
                for (int y = 145; y < Water + 3; y++)
                    c.Set(x, y, Canvas.Tone(stone, y == 145 ? 0.85 : 0.5 - (y - 145) * 0.05 - ((x + y / 3 % 2 * 5) % 10 == 0 || y % 3 == 0 ? 0.16 : 0), x, y));
            for (int x = FirstLamp; x < end - 10; x += LampGap) Lamp(c, x, 145, 17);
            if (screens > 1) { Rocks(c, end + 34, 96, 40); Lighthouse(c, end + 34); }

            c.Layer = Sea; // the water itself is redrawn every frame; this marks where it is
            for (int y = Water; y < Canvas.H; y++) for (int x = c.From; x < c.To; x++) if (y >= Water + 3 || x < QuayStart || x >= end) c.Set(x, y, 0x16284C);
            c.Layer = Pier;
            Rocks(c, 8, 42, 22, 262); DrawPier(c);
        }

        /// <summary>A heap of round rocks that stands in the water.</summary>
        static void Rocks(Canvas c, int x, int wide, int high, int foot = 160)
        {
            for (int k = 0; k < 44; k++)
            {
                double u = Canvas.Hash(k, 41) * 2 - 1, up = k / 44.0; int r = 7 + (int)(Canvas.Hash(k, 42) * 7); double px = x + u * wide * (1 - up * 0.1) * (0.55 + 0.45 * (1 - up)), py = foot - (1 - Math.Abs(u)) * high * (1 - up) - r * 0.4;
                Stone(c, (int)px, (int)py, r + 2, k);
            }
            for (int i = -wide - 6; i < wide + 6; i++) if (Canvas.Hash(i / 3, 43) > 0.35) c.Set(x + i, foot + 3 + (int)(Canvas.Hash(i / 5, 44) * 2), 0x8CA8C8); // foam
        }

        static void Hills(Canvas c, int baseY, double size, double height, int rgb, int seed)
        {
            for (int x = c.From; x < c.To; x++)
            {
                double top = baseY - Canvas.Rough(x / size + seed, seed) * height;
                for (int y = (int)top; y < Water; y++) c.Set(x, y, y == (int)top && x > MoonX - 60 && x < MoonX + 150 ? Canvas.Mix(rgb, 0x86A8CC, 0.35) : rgb);
            }
        }

        static void Houses(Canvas c, int end)
        {
            int x = 214;
            for (int k = 0; x < end; k++)
            {
                double size = c.Width == Canvas.W ? 1 : 0.62 + 0.95 * Math.Pow((x - 214.0) / (end - 214), 1.4); // the town grows towards the lighthouse
                int w = (int)((22 + Canvas.Hash(k, 91) * 16) * (0.8 + size * 0.3)), h = (int)Math.Min(62, (26 + Canvas.Hash(k, 92) * 26) * size), top = 145 - h;
                int wall = walls[k % walls.Length], roof = roofs[(k * 3 + 1) % roofs.Length], peak = w / 2;
                for (int i = 0; i < w; i++)
                {
                    int rise = Math.Min(i, w - 1 - i);
                    for (int y = top - rise * 3 / 4; y < top; y++) c.Set(x + i, y, i < peak ? (y % 3 == 0 ? roof : Canvas.Mix(roof, 0x7A9AC4, 0.3)) : y % 3 == 0 ? Canvas.Mix(roof, 0, 0.35) : roof);
                    for (int y = top; y < 145; y++) c.Set(x + i, y, i < 2 ? Canvas.Mix(wall, 0x9AB8D8, 0.4) : i > w - 4 ? Canvas.Mix(wall, 0x080C20, 0.45) : (y - top) % 6 == 5 ? Canvas.Mix(wall, 0x080C20, 0.18) : wall);
                }
                c.Box(x + w - 8, top - peak / 2 - 7, 4, 9, 0x241C38);
                for (int y = top + 4; y < 134; y += 11)
                    for (int i = 5; i < w - 7; i += 8)
                    {
                        bool lit = Canvas.Hash(k * 50 + i, y) > 0.42;
                        c.Box(x + i - 1, y - 1, 6, 7, 0x1A1A34);
                        c.Box(x + i, y, 4, 5, lit ? (Canvas.Hash(k + i, y) > 0.5 ? 0xFFC865 : 0xF2A04E) : 0x243356);
                        c.Box(x + i + 2, y, 1, 5, 0x1A1A34); c.Box(x + i, y + 2, 4, 1, 0x1A1A34);
                    }
                c.Box(x + w / 2 - 2, 137, 5, 8, 0x1C1630); c.Box(x + w / 2 - 1, 138, 3, 2, 0xE8A050);
                x += w + (Canvas.Hash(k, 94) > 0.7 ? 5 : 0);
            }
        }

        /// <summary>One rock with corners: lit from the upper left, where the moon is.</summary>
        static void Stone(Canvas c, int x, int y, int r, int seed)
        {
            for (int j = -r; j <= r; j++)
                for (int i = -r * 3 / 2; i <= r * 3 / 2; i++)
                {
                    double tilt = Canvas.Hash(seed, 45) - 0.5, a = Math.Abs(i) * 0.62 + Math.Abs(j + i * tilt) * 0.55, b = Math.Max(Math.Abs(i) * 0.66, Math.Abs(j + i * tilt)); // cut corners
                    if (Math.Max(a, b) > r * 0.86) continue;
                    c.Set(x + i, y + j, j + i * tilt < -r * 0.42 ? 0x4E5E80 : i < -r * 0.2 + j * 0.5 ? 0x36435F : (i + j) % 7 == 0 && Canvas.Hash(i, seed) > 0.5 ? 0x1C2442 : 0x232D4A);
                }
        }

        static void Lighthouse(Canvas c, int x)
        {
            for (int j = 0; j < 88; j++)
            {
                int half = 12 - j / 15;
                for (int i = -half; i <= half; i++) c.Set(x + i, 126 - j, i < -half + 2 ? 0xC8D0DC : i > half / 2 ? 0x4A4664 : j / 16 % 2 == 0 ? 0x8C98AC : 0x9A4650);
            }
            c.Box(x - 9, 36, 19, 3, 0x2C2A44); c.Box(x - 5, 26, 11, 10, 0xFFE2A0); c.Box(x - 5, 26, 1, 10, 0x2C2A44); c.Box(x + 5, 26, 1, 10, 0x2C2A44); c.Box(x, 26, 1, 10, 0xC89A60);
            for (int j = 0; j < 6; j++) c.Box(x - 7 + j, 25 - j, 15 - j * 2, 1, 0x9A4650);
            c.Box(x, 17, 1, 3, 0x9A4650); c.Box(x - 2, 114, 6, 12, 0x1C1630); c.Box(x - 1, 84, 3, 5, 0xFFC865); c.Box(x - 1, 58, 3, 4, 0xFFC865);
            c.Box(x - 36, 112, 24, 16, 0x5A6484); c.Box(x - 36, 112, 2, 16, 0x8C9AB4); for (int j = 0; j < 8; j++) c.Box(x - 38 + j, 111 - j, 28 - j * 2, 1, j % 3 == 0 ? 0x6E3440 : 0x8A4450); c.Box(x - 30, 117, 5, 5, 0xFFC865); c.Box(x - 21, 117, 5, 11, 0x1C1630); // keeper's house
        }

        static void Lamp(Canvas c, int x, int foot, int height)
        {
            c.Box(x, foot - height, 1, height, 0x0E1226); c.Box(x - 1, foot - 2, 3, 2, 0x0E1226);
            c.Box(x - 1, foot - height - 4, 3, 4, 0xFFE2A0); c.Box(x - 2, foot - height - 5, 5, 1, 0x0E1226);
        }

        static void DrawPier(Canvas c)
        {
            foreach (int x in new[] { 10, 52, 94, 134 })
                for (int y = 232; y < 262 - x / 14; y++) { c.Box(x, y, 5, 1, 0x1C1A30); c.Set(x, y, 0x3A3A58); if (y > 246) c.Set(x + 2, y, 0x243A44); }
            for (int x = 0; x < 146; x++)
                for (int y = 224; y < 233; y++)
                {
                    int rgb = y == 224 ? 0x7C7A92 : y < 228 ? 0x4A4662 : 0x2A2640;
                    c.Set(x, y, x % 9 == 0 && y < 228 ? 0x2A2640 : rgb);
                }
            Lamp(c, 118, 224, 34);
            Crate(c, 12, 224, 17); Crate(c, 31, 224, 13); Crate(c, 17, 207, 12);
            for (int y = 0; y < 8; y++) c.Box(138, 217 + y, 4, 1, y < 2 ? 0x6A6A86 : 0x2C2A44); // mooring post
            for (int i = -6; i <= 6; i++) for (int j = 0; j < 4; j++) if (i * i / 9 + j * j / 4 <= 3) c.Set(80 + i, 223 - j, (i + j) % 2 == 0 ? 0xA88C6C : 0x6E5A50); // rope
            Cat(c, 58, 223);
        }

        static void Crate(Canvas c, int x, int foot, int s)
        {
            c.Box(x, foot - s, s, s, 0x54445A);
            for (int i = 0; i < s; i++) { c.Set(x + i, foot - s, 0x8A7480); c.Set(x + i, foot - 1, 0x2C2238); c.Set(x, foot - 1 - i, 0x8A7480); c.Set(x + s - 1, foot - 1 - i, 0x2C2238); c.Set(x + i, foot - 1 - i, 0x3A2E44); }
        }

        static void Cat(Canvas c, int x, int foot)
        {
            string[] cat = { "..#...#", "..#####", "..#####", "...####", "..####.", ".#####.", "######.", "######.", "######." };
            for (int j = 0; j < cat.Length; j++) for (int i = 0; i < 7; i++) if (cat[j][i] == '#') c.Set(x + i, foot - 8 + j, i == 6 || j == 0 || i == 5 && j > 3 ? 0xC09068 : 0x4A3E56);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Sky; c.Down = 0; Kit.ShootingStar(c, t, 51); high.Draw(c, 70, t * 0.05, 0x3C568A, 0x141F48, 0.5); high.Draw(c, 190, 500 + t * 0.06, 0x4A689A, 0x1A2A58, 0.5); c.Down = Canvas.H; still.Down = Canvas.H;
            for (int i = 0; i < 60 * Kit.Screens(c); i++)
            {
                int x = (int)(Canvas.Hash(i, 71) * c.Width), y = (int)(Canvas.Hash(i, 72) * 388) - Canvas.H;
                if ((x - MoonX) * (x - MoonX) + (y - MoonY) * (y - MoonY) > 300) c.Add(x, y, 0xD8E8FF, 0.4 + 0.4 * Math.Sin(t * 0.08 + i * 1.7));
            }
            clouds.Draw(c, 24, t * 0.07, 0x5A7CAA, 0x24386A, 0.55);
            c.Layer = Shore;
            for (int x = FirstLamp; x < QuayEnd(c) - 10; x += LampGap) c.Glow(x, 126, 19, 0xFFB860, 0.42 + 0.03 * Math.Sin(t * 0.17 + x));
            DrawSea(c, still, t);
            c.Layer = Boats;
            Sailboat(c, 196, 171, t);
            FishingBoat(c, 306, 206, t);
            Rowboat(c, 196, 238, t);
            for (int s = 1; s < Kit.Screens(c); s++) FishingBoat(c, s * Canvas.W + 236, 212, t + s * 53);
            if (Kit.Screens(c) > 1) // one boat sails across all screens, and the lighthouse turns
            {
                Sailboat(c, (int)(t * 0.2 % (c.Width + 80)) - 40, 184, t + 90);
                c.Layer = Shore;
                Beam(c, t); c.Glow(QuayEnd(c) + 34, 31, 26 + 16 * Math.Max(0, Math.Sin(t * 0.05)), 0xFFE2A0, 0.35 + 0.4 * Math.Max(0, Math.Sin(t * 0.05)));
            }
            c.Layer = Pier;
            c.Glow(118, 188, 34, 0xFFB860, 0.46 + 0.03 * Math.Sin(t * 0.21));
        }

        /// <summary>The light of the lighthouse sweeps over the sky, long when it points to the side.</summary>
        static void Beam(Canvas c, int t)
        {
            double a = t * 0.025, side = Math.Cos(a); int x0 = QuayEnd(c) + 34, far = (int)(Math.Abs(side) * 420); byte was = c.Layer;
            c.Layer = Sky;
            for (int i = 8; i < far; i++) { int w = 2 + i / 14; for (int j = -w; j <= w; j++) c.Add(x0 + (side < 0 ? -i : i), 31 - i / 9 + j, 0xFFE2A0, Canvas.Steps((1 - i / (double)far) * (1 - Math.Abs(j) / (w + 1.0)) * 0.6, 5, x0 + i, j + 99) * 0.5); }
            c.Layer = was;
        }

        /// <summary>Each water pixel mirrors the shore, shifted sideways by waves, then darkened; moonlight sits on top.</summary>
        static void DrawSea(Canvas c, Canvas still, int t)
        {
            c.Layer = Sea;
            int lastLamp = (QuayEnd(c) - 11 - FirstLamp) / LampGap;
            for (int y = Water; y < Canvas.H; y++)
            {
                double near = (y - Water) / 118.0;
                int from = Math.Max(0, Water - 1 - (int)((y - Water) * 1.18));
                double row = Math.Sin(y * 0.8 - t * 0.09) * (1 + near * 4), fade = 0.34 + near * 0.34;
                double path = 9 + near * 44, down = y - Water, v = down * 0.62 - down * down * 0.0015; // waves get taller towards the viewer
                var waveRow = new NoiseRow(v - t * 0.045);
                for (int x = c.From; x < c.To; x++)
                {
                    if (!c.Shows(x, y)) continue;
                    double wave = waveRow.At(x * 0.052 + t * 0.012);
                    int sx = Math.Max(0, Math.Min(c.Width - 1, (int)(x + row + (wave - 0.5) * (5 + near * 14))));
                    int rgb = Canvas.Mix(still.Get(sx, from), 0x0C1A3C, fade);
                    if (wave > 0.7) rgb = Canvas.Mix(rgb, 0x5C86B4, 0.32);
                    else if (wave < 0.24) rgb = Canvas.Mix(rgb, 0x060C24, 0.35);
                    double moon = 1 - Math.Abs(x - MoonX - row) / path;
                    if (moon > 0 && wave * 0.75 + moon * 0.36 > 0.62) rgb = Canvas.Mix(rgb, 0xDCE8E0, wave > 0.62 ? 0.85 : 0.42);
                    int lamp = FirstLamp + LampGap * Math.Max(0, Math.Min(lastLamp, (int)Math.Round((x - row * 1.3 - FirstLamp) / LampGap))); // reflections are far narrower than the gap, so only the nearest lamp counts
                    double d = 1 - Math.Abs(x - lamp - row * 1.3) / (3 + near * 9);
                    if (d > 0 && y < 232 && wave + d * 0.3 > 0.66) rgb = Canvas.Mix(rgb, 0xFFC070, 0.62 * (1 - near));
                    c.Put((y + c.Down) * c.Width + x, rgb);
                }
            }
        }

        /// <summary>Plots a boat pixel and its broken-up reflection below the waterline.</summary>
        static void Plot(Canvas c, int x, int line, int dx, int up, int rgb, int t)
        {
            c.Set(x + dx, line - up, rgb);
            int y = line + 1 + up * 2 / 3;
            if ((y + t / 6) % 3 != 0) c.Blend(x + dx + (int)Math.Round(Math.Sin(y * 0.9 - t * 0.1) * (1 + up * 0.03)), y, Canvas.Mix(rgb, 0x0C1A3C, 0.35), 0.62);
        }

        static void Hull(Canvas c, int x, int line, int half, int height, int body, int stripe, int t)
        {
            for (int u = height; u >= 0; u--)
            {
                int l = half - (height - u) * 2 / 3, r = half - (height - u) / 2;
                for (int i = -l; i <= r; i++) Plot(c, x, line, i, u, u == height ? 0xC8CCD4 : u == height - 2 ? stripe : i < -l + 3 ? Canvas.Mix(body, 0x9AB8D8, 0.4) : u < 2 ? Canvas.Mix(body, 0x060A1C, 0.5) : body, t);
            }
        }

        static void FishingBoat(Canvas c, int x, int y, int t)
        {
            int line = y + (int)Math.Round(Math.Sin(t * 0.045) * 1.6);
            Hull(c, x, line, 36, 11, 0x23405E, 0xC45A4C, t);
            for (int u = 12; u < 27; u++) for (int i = -20; i < 0; i++) Plot(c, x, line, i, u, u == 26 || u == 25 ? 0x7A3C44 : i < -17 ? 0xB8C4D0 : 0x8494A8, t);
            for (int u = 17; u < 23; u++) for (int i = -17; i < -2; i++) if ((i + 17) % 6 != 5) Plot(c, x, line, i, u, 0xFFD68A, t);
            for (int u = 12; u < 52; u++) Plot(c, x, line, 9, u, 0x5A5264, t);
            for (int i = 0; i < 24; i++) Plot(c, x, line, 9 + i, 50 - i * 38 / 24, 0x3C4058, t);
            for (int i = 0; i < 26; i++) Plot(c, x, line, 9 - i, 50 - i * 23 / 26, 0x3C4058, t);
            for (int i = 14; i < 28; i++) for (int u = 12; u < 16 - Math.Abs(i - 20) / 3; u++) Plot(c, x, line, i, u, (i + u) % 3 == 0 ? 0x4E7A70 : 0x2C4C54, t); // nets
            Plot(c, x, line, 9, 52, 0xFFE2A0, t); Plot(c, x, line, 10, 52, 0xFFE2A0, t);
            c.Glow(x + 9, line - 52, 14, 0xFFC070, 0.5);
            c.Glow(x - 9, line - 20, 17, 0xFFB860, 0.3);
        }

        static void Sailboat(Canvas c, int x, int y, int t)
        {
            int line = y + (int)Math.Round(Math.Sin(t * 0.038 + 2));
            Hull(c, x, line, 15, 5, 0x4A4664, 0x8494A8, t);
            for (int u = 6; u < 42; u++)
            {
                Plot(c, x, line, 0, u, 0x3C4058, t);
                for (int i = 1; i < (42 - u) * 13 / 36; i++) if (u > 8) Plot(c, x, line, i + 1, u, u % 9 == 0 ? 0x7A8CAC : 0x9CB0C8, t);
                for (int i = 1; i < (38 - u) * 9 / 32; i++) if (u > 8) Plot(c, x, line, -i - 1, u, 0xBCCCDC, t);
            }
        }

        static void Rowboat(Canvas c, int x, int y, int t)
        {
            int line = y + (int)Math.Round(Math.Sin(t * 0.055 + 4) * 1.3);
            Hull(c, x, line, 21, 7, 0x5E3F48, 0xD8A868, t);
            for (int i = -13; i < 14; i++) if (i % 9 < 3 && i % 9 > -3) Plot(c, x, line, i, 8, 0x8A6A5C, t);
            for (int i = 0; i < 54; i++) c.Set(x - 22 - i * 35 / 54, line - 7 - i * 13 / 54 + (int)(Math.Sin(i * Math.PI / 54) * 7), 0x8A7A70); // rope to the pier
        }
    }
}
