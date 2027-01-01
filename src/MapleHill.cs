using System;

namespace PixelDesk
{
    /// <summary>A swordsman under a maple tree at sunset, with leaves falling in the wind.</summary>
    sealed class MapleHill : Scene
    {
        public override string Name { get { return "Maple hill"; } }
        public override bool Large { get { return true; } }
        const int ManX = 720, SunX = 1092, SunY = 88, TreeX = 176;
        const double Tree = 1.1; // its size
        static double Top(double x) { x -= ManX - 236; return 214 - 26 * Math.Exp(-Math.Pow((x - 170) / 150, 2)) + 5 * Math.Sin(x * 0.02) + Math.Max(-4, x * 0.02) - 12 * Math.Exp(-Math.Pow((x + 310) / 170, 2)); }
        public override void DrawStill(Canvas c)
        {
            c.Down = 0; c.Layer = 1;
            Kit.Sky(c, new[] { 0x1C1034, 0x281540, 0x3A1E4E, 0x6A2C5C, 0xA83E58, 0xDC5E48, 0xF48C48, 0xFCBC64, 0xFEE09A }, 446, 1.55);
            c.Glow(SunX, 272 + SunY, 190, 0xFF9850, 0.38);
            c.Disc(SunX, 271 + SunY, 37, 0xFF6A40); c.Disc(SunX, 270 + SunY, 35, 0xFF8850); c.Disc(SunX - 3, 266 + SunY, 28, 0xFFA868);
            for (int k = 0; k < 46; k++) { int y = 24 + (k * 37 % 46) * 8, at = (int)(Canvas.Hash(k, 3) * 1400) - 60, w = 80 + (int)(Canvas.Hash(k, 4) * 210); for (int i = 0; i < w; i++) { double h = Math.Sin(i * Math.PI / w) * (2.5 + Canvas.Hash(k, 5) * 6) * (0.5 + Canvas.Noise((at + i) * 0.07, k * 3)); for (int j = 0; j < h; j++) c.Blend(at + i, y + j - i / 9, j > h - 2 ? (y < 200 ? 0xF08068 : 0xFFC890) : y < 200 ? 0x8C3058 : 0xC85870, 0.62); } }
            c.Down = Canvas.H; c.Layer = 2;
            Kit.Range(c, 21, 152, 170, 40, 230, 0xC8647A, 0xF8B078); Kit.Range(c, 4, 168, 82, 52, 230, 0xB0506A, 0xF09868); Kit.Range(c, 9, 184, 56, 40, 230, 0x7C3A62, 0xD07060); Kit.Range(c, 13, 200, 40, 30, 240, 0x4E2A54, 0x9C4E5C);
            // pagoda, far away
            c.Layer = 3; c.Right = 936;
            for (int s = 0; s < 4; s++) { int w = 17 - s * 3, y = 178 - s * 11; c.Box(410 - w / 2 + 2, y - 7, w - 4, 8, 0x3C2048); c.Box(408, y - 5, 2, 4, 0xFFC868); c.Box(412, y - 5, 2, 4, 0xFFC868); for (int j = 0; j < 4; j++) c.Box(410 - w / 2 - 4 + j * 2, y - 8 - j, w + 8 - j * 4, 1, j == 0 ? 0xE87850 : 0x4C2850); }
            c.Box(410, 128, 1, 10, 0x3C2048);
            for (int x = 300; x < 504; x++) { int t = 182 - (int)(Canvas.Noise(x * 0.2, 4) * 7) + (int)(Math.Pow(Math.Abs(x - 411) / 34.0, 2) * 5); for (int y = t; y < 250; y++) c.Set(x, y, y < t + 2 ? 0x8C4458 : 0x46264E); }
            c.Right = 0;
            c.Layer = 5;
            for (int x = c.From; x < c.To; x++) for (int y = (int)Top(x); y < Canvas.H; y++)
            {
                double d = y - Top(x), blade = Canvas.Noise(x * 0.5, y * 0.16) - 0.5;
                c.Set(x, y, Canvas.Tone(new[] { 0x1C1230, 0x34203C, 0x5A3440, 0x8C5040, 0xD08848 }, 0.62 - d * 0.013 + blade * 0.42 + (d < 2 ? 0.35 : 0) + Math.Max(0, 1 - Math.Abs(x - SunX) / 260.0) * 0.16 * Math.Max(0, 1 - d / 26), x, y));
            }
            for (int x = c.From; x < c.To; x += 2) { double h = 2.2 + Canvas.Hash(x, 7) * 5.5; for (int j = 0; j < h; j++) c.Set(x + (int)(j * 0.3), (int)Top(x) - j, j > h - 2 ? 0xF0A858 : 0x5A3440); }
            for (int k = 0; k < 900; k++) { double r = Canvas.Hash(k, 60); int x = (int)(Canvas.Hash(k, 61) * (k % 5 == 0 ? 1430 : 620)), y = (int)(Top(x) + 2 + r * r * 62); int rgb = new[] { 0xE8402C, 0xC02430, 0xF87838, 0x981C34 }[k % 4]; c.Box(x, y, 2, 1, rgb); if (k % 3 == 0) c.Set(x + 1, y - 1, rgb); }
            c.Layer = 7;
            for (int j = 0; j < 44; j++) { int w = (int)(18.7 + Math.Pow((44 - j) / 44.0, 3) * 33), y = (int)Top(TreeX) + 9 - j; c.Box(TreeX - w, y, w * 2, 1, 0x3A1E34); c.Box(TreeX - w, y, w / 2, 1, 0x24122A); c.Box(TreeX + w / 2, y, w / 2, 1, 0x9C5048); for (int i = -w; i < w; i += 7) c.Set(TreeX + i + (int)(Math.Sin(j * 0.3 + i) * 2), y, 0x24122A); } // wide foot with roots
            Limb(c, TreeX, Top(TreeX) - 27, -1.36, 104 * Tree, 18.7, 2, 5, 0x3A1E34, 0x9C5048); Limb(c, TreeX + 24, Top(TreeX) - 123, -0.62, 128 * Tree, 9.9, 0, 8, 0x3A1E34, 0x9C5048);
            for (int k = 0; k < 7; k++) { int rx = TreeX - 66 + k * 22; c.Line(TreeX - 20 + k * 7, Top(TreeX) - 2, rx, Top(rx) + 5, 0x3A1E34); c.Line(TreeX - 20 + k * 7, Top(TreeX) - 1, rx, Top(rx) + 6, 0x24122A); }
            c.Layer = 8;
            double[] crown = new double[] { 46,-52,66,0, 128,-104,76,8, 222,-118,74,10, 312,-88,62,6, 92,10,48,14, 188,-34,62,24, 278,-22,52,18, 364,-46,42,4, 10,10,38,2, 338,12,32,12, 130,48,28,20, -12,-60,50,-4, 404,-2,26,4, 430,-54,28,0, 470,-30,20,2, 30,62,24,8, -6,-150,58,6, 84,-176,56,16, 176,-186,50,4, 250,-204,34,10, 40,-236,50,2, 130,-256,44,14, 208,-252,30,0, 290,-160,32,14, 72,-108,44,26, 168,-76,40,30 };
            for (int i = 0; i < crown.Length; i += 4) { crown[i] = TreeX + (crown[i] - TreeX) * Tree; crown[i + 1] = Top(TreeX) + (crown[i + 1] - Top(TreeX)) * Tree; crown[i + 2] *= Tree; crown[i + 3] *= Tree; }
            Puff(c, crown, new[] { 0x4C1030, 0x841C30, 0xBC2C2C, 0xE84C2C, 0xFC7C34, 0xFFB858 }, 0.75, -0.35, 30, 7, 8);
            for (int k = 0; k < 150; k++) { double a = Canvas.Hash(k, 70) * 6.28; int x = (int)(235 + Math.Cos(a) * (165 + Canvas.Hash(k, 71) * 121)), y = (int)(-86 + Math.Sin(a) * (88 + Canvas.Hash(k, 71) * 66)); c.Set(x, y, 0xE84C2C); c.Set(x + 1, y, 0xFC7C34); c.Set(x, y + 1, 0xBC2C2C); }
        }
        /// <summary>From behind, looking at the sun: long tied hair, wide coat, a sword at the side.</summary>
        static void Man(Canvas c, int x, int f, int t, double gust)
        {
            c.Layer = 9; const int Rim = 0xFFC070;
            double wind = Math.Sin(t * 0.085) + gust * 1.2;
            for (int i = 0; i < 29; i++) for (int w = 0; w < 2; w++) c.Set(x - 2 - i, f - 19 + (int)(i * 0.36) + w, w == 0 ? 0xA06858 : 0x1C1020);
            for (int u = 0; u < 17; u++) { int h = 6 - u / 6; for (int i = -h; i <= h; i++) c.Set(x + i, f - u, i == h ? Rim : i == 0 ? 0x100A1C : 0x2A1A34); }
            for (int u = 10; u < 37; u++) { double sway = u < 22 ? (22 - u) * (0.45 + wind * 0.22) : 0, l = 7.1 + sway * 1.5 - (u > 33 ? (u - 33) * 1.3 : 0), r = 7.1 + sway * 0.4 - (u > 33 ? (u - 33) * 1.3 : 0); for (int i = (int)-l; i <= r; i++) c.Set(x + i, f - u, i >= (int)r - 1 ? Rim : (i * 2 + u) % 9 == 0 ? 0x6C1428 : i > 2 ? 0xC83038 : i < -3 ? 0x7C1830 : 0xA4202E); }
            c.Box(x - 7, f - 22, 14, 2, 0xE8DCD0);
            for (int i = 0; i < 9; i++) c.Box(x + 6 + i, f - 21 - i / 3, 1, 2, i == 1 ? 0xF0C860 : i % 2 == 0 ? 0x2A1A34 : 0xD8D0D0);
            for (int j = -4; j <= 5; j++) for (int i = -4; i <= 4; i++) if (i * i + j * j < 20) c.Set(x + i, f - 42 + j, i > 2 ? Rim : 0x241020);
            for (int i = 0; i < 33; i++) { double u = i / 33.0; int w = 1 + (int)(4.4 * Math.Sin(u * 2.6 + 0.4)); for (int k = 0; k < w; k++) c.Set((int)(x - 3 - i * 0.85), (int)(f - 44 + u * (14 - wind * 5.5) + Math.Sin(u * 6 - t * 0.17) * (1 + u * 3.7) + k), u > 0.6 ? (k == 0 ? 0xF05838 : 0xB02434) : k == 0 ? 0x8C3040 : 0x2A1224); }
            c.Box(x - 4, f - 46, 3, 3, 0xE8DCD0);
        }
        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Down = Canvas.H; still.Down = Canvas.H;
            int held = t / 3 * 3; // the man and the grass change three times slower than the leaves
            double gust = Math.Pow(Math.Max(0, Math.Sin(t * 0.021)), 6); // now and then the wind rises
            c.Layer = 6;
            for (int x = c.From - 8; x < c.To + 8; x += 2) { double h = 3.3 + Canvas.Hash(x, 7) * 5.5, w = Math.Sin(held * 0.09 - x * 0.045) * (2 + gust * 2); for (int j = 0; j < h; j++) c.Set(x + (int)Math.Round(j * w / h), (int)Top(x) - j, j > h - 2 ? 0xF8B868 : 0x6C3C44); }
            c.Layer = 8;
            for (int k = 0; k < 420; k++) { int turn = (t / 3 + k * 5) / 9; double a = Canvas.Hash(k, turn) * 6.28, r = Math.Sqrt(Canvas.Hash(turn, k)); int x = (int)(224 + Math.Cos(a) * 275 * r), y = (int)(-97 + Math.Sin(a) * 176 * r); if (c.Shows(x, y) && y < 84) { int p = c.Get(x, y); if ((p >> 16) > 150 && (p & 255) < 90) { c.Set(x, y, 0xFFC868); c.Set(x + 1, y, 0xF88840); } } } // light in the leaves
            Man(c, ManX, (int)Top(ManX) + 3, held, gust);
            c.Layer = 255; c.Down = 0;
            for (int k = 0; k < 170; k++) // leaves; the last ten fly only when the wind rises
            {
                if (k >= 125 && gust < 0.15 + (k - 125) * 0.015) continue;
                double go = t * (0.55 + Canvas.Hash(k, 3) * 0.5), x = (Canvas.Hash(k, 1) * 1500 + go) % 1500 - 30, y = (Canvas.Hash(k, 2) * 520 + t * (0.42 + Canvas.Hash(k, 4) * 0.3)) % 520 + Math.Sin(t * 0.07 + k) * 6;
                int pose = (t / 4 + k) % 4, rgb = k % 3 == 0 ? 0xFFA048 : k % 3 == 1 ? 0xE8402C : 0xC82834, px = (int)x, py = (int)y;
                c.Box(px, py, 2, 1, rgb); if (pose == 0) { c.Set(px + 2, py - 1, rgb); c.Set(px, py + 1, 0x901C30); } else if (pose == 1) { c.Set(px + 1, py - 1, rgb); c.Set(px - 1, py, 0x901C30); } else if (pose == 2) c.Set(px + 1, py + 1, 0x901C30); else { c.Set(px - 1, py - 1, rgb); c.Set(px + 2, py, 0x901C30); }
            }
        }

        /// <summary>Round shapes joined into one, lit from one side: the crown of the tree. Four numbers each: x, y, radius, how near.</summary>
        static void Puff(Canvas c, double[] p, int[] ramp, double lx, double ly, double rough, double grain, int seed)
        {
            for (int y = -Canvas.H; y < 100; y++) for (int x = 0; x < 560; x++)
            {
                double best = -1e9, nx = 0, ny = 0;
                double wob = (Canvas.Rough(x * 0.09 + seed, y * 0.09) - 0.5) * rough + (Canvas.Hash(x, y + seed) - 0.5) * grain;
                for (int k = 0; k < p.Length; k += 4)
                {
                    double dx = x - p[k], dy = y - p[k + 1], r = p[k + 2] + wob, d = dx * dx + dy * dy;
                    if (d > r * r) continue;
                    double z = Math.Sqrt(r * r - d) + p[k + 3];
                    if (z > best) { best = z; nx = dx / r; ny = dy / r; }
                }
                if (best < -1e8) continue;
                double v = 0.46 + 0.5 * (nx * lx + ny * ly) + (Canvas.Rough(x * 0.13 + seed, y * 0.13) - 0.5) * 0.35 + (Canvas.Hash(x + seed, y) - 0.5) * grain * 0.09;
                int rgb = Canvas.Tone(ramp, v, x, y);
                c.Set(x, y, rgb);
            }
        }

        static void Limb(Canvas c, double x, double y, double a, double len, double w, int depth, int seed, int dark, int light)
        {
            for (double i = 0; i < len; i += 0.5) { double u = i / len, b = a + Math.Sin(u * 3 + seed) * 0.18, q = w * (1 - u * 0.35); x += Math.Cos(b) * 0.5; y += Math.Sin(b) * 0.5; for (double k = -q; k <= q; k += 0.5) c.Set((int)(x + k), (int)y, k > q * 0.35 ? light : k < -q * 0.5 ? Canvas.Mix(dark, 0, 0.4) : dark); }
            if (depth == 0) return;
            for (int k = 0; k < 2 + depth % 2; k++) Limb(c, x, y, a + (k - 0.5 - depth % 2 * 0.5) * 0.85 + (Canvas.Hash(seed, k + depth) - 0.5) * 0.4, len * 0.72, w * 0.6, depth - 1, seed * 3 + k, dark, light);
        }
    }
}
