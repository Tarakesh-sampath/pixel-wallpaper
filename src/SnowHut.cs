using System;

namespace PixelDesk
{
    /// <summary>A log hut in the mountains at blue hour, with falling snow and chimney smoke.</summary>
    sealed class SnowHut : Scene
    {
        const int HutX = 690, HutY = 214, TreeX = 236, TreeFoot = 236, TreeHeight = 78;
        const byte Sky = 1, Peaks = 2, Forest = 4, Hill = 6, Front = 10;
        static readonly int[] sky = { 0x0A1438, 0x101E48, 0x1C2C5C, 0x2C4478, 0x486494, 0x7488B0, 0xA8A8C4, 0xE0BEC0 };
        static readonly int[] snow = { 0x4A6494, 0x6884B0, 0x90A8CC, 0xBCCCE4, 0xE8F0F8 };

        public override string Name { get { return "Snowy hut"; } }
        public override bool Large { get { return true; } }

        static double HillTop(double x) { return 206 - 16 * Math.Exp(-Math.Pow((x - 90) / 90, 2)) + 5 * Math.Sin(x * 0.016) - 8 * Math.Exp(-Math.Pow((x - 440) / 60, 2)); }
        static double FrontTop(double x) { return 250 - 18 * Math.Exp(-Math.Pow((x - 30) / 90, 2)) - 22 * Math.Exp(-Math.Pow((x - 470) / 90, 2)); }

        static double HillAt(Canvas c, double x) { return HillTop(Kit.Fold(c, x)); }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = Sky;
            c.Down = 0; Kit.Sky(c, sky, 428, 1.9); for (int i = 0; i < 900; i++) { int y = (int)(Canvas.Hash(i, 62) * 360); c.Blend((int)(Canvas.Hash(i, 61) * c.Width), y, 0xD0DCFF, (0.2 + 0.6 * Canvas.Hash(i, 63)) * (1 - y / 380.0)); } c.Down = Canvas.H;
            c.Layer = Peaks;
            Peak(c, 372, 72, 1.2, 0); Peak(c, 120, 64, 1.3, 1); Peak(c, 236, 92, 1.5, 2); Peak(c, 474, 92, 1.3, 3); Peak(c, 12, 88, 1.4, 4);
            Peak(c, 590, 66, 1.3, 5); Peak(c, 700, 84, 1.5, 6); // low ones on the left, and a great mountain on the right
            Peak(c, 1440, -78, 0.95, 12, 2.2); Peak(c, 1268, -176, 0.86, 10, 2.6); Peak(c, 1096, -58, 0.95, 11, 2); Peak(c, 956, 14, 1.05, 13, 1.5); Peak(c, 1380, 30, 1.1, 15, 1.5); Peak(c, 1180, 44, 1.2, 14, 1.4); Peak(c, 836, 62, 1.2, 16, 1.2); Peak(c, 1040, 74, 1.3, 17);
            c.Layer = 3;
            for (int k = 0; k < 64 * screens; k++) Pine(c, k * 7.7 + Canvas.Hash(k, 1) * 5, 192 + (int)(Canvas.Hash(k, 2) * 6), 24 + (int)(Canvas.Hash(k, 3) * 18), 0x3C5888, 0x7C94BC);
            c.Layer = Forest;
            for (int k = 0; k < 24 * screens; k++) if (k < 30 || k > 38) Pine(c, k * 20.5 + Canvas.Hash(k, 4) * 9, 208, 44 + (int)(Canvas.Hash(k, 5) * 24), 0x1E3860, 0x90A8CC);
            c.Layer = Hill;
            Snow(c, x => HillAt(c, x), 1);
            Hut(c);
            for (int k = 0; k < 13; k++) { int x = 488 + k * 12, y = (int)HillAt(c, x) + 9; c.Box(x, y - 9, 3, 11, 0x4A3A50); c.Box(x, y - 11, 3, 2, 0xE8F0F8); if (k < 12) c.Line(x + 3, y - 5, x + 12, (int)HillAt(c, x + 12) + 4, 0x5C485C); }
            Pine(c, 662, 226, 96, 0x1E3860, 0xBCCCE4); Pine(c, 790, 224, 70, 0x1E3860, 0xBCCCE4); Snowman(c, 642, 240);
            for (int s = 0; s < screens; s += 2) // a clearing with deer and a lit tree
            {
                int o = s * Canvas.W;
                Pine(c, o + TreeX, TreeFoot, TreeHeight, 0x1E4850, 0xD0DCEC);
                Deer(c, o + 128, 226, false); Deer(c, o + 154, 233, true); Deer(c, o + 338, 230, true);
                for (int k = 0; k < 4; k++) { c.Disc(o + 282 + k * 7, 236, 3, 0x6E4A4A); c.Disc(o + 282 + k * 7, 236, 1.5, 0xB8907C); if (k < 3) { c.Disc(o + 285 + k * 7, 230, 3, 0x5C4048); c.Disc(o + 285 + k * 7, 230, 1.5, 0xA8806C); } }
                c.Box(o + 281, 226, 21, 2, 0xE8F0F8);
            }
            for (int y = 216; y < 262; y++) { double w = 4 + (y - 214) * 0.24, mid = 706 - (y - 214) * 0.5 + Math.Sin(y * 0.09) * 7; for (int i = (int)-w; i <= w; i++) c.Blend((int)mid + i, y, 0x7C94BC, Math.Abs(i) > w - 2 ? 0.25 : (y + (int)(i * 0.5)) % 6 < 2 ? 0.75 : 0.45); } // trodden path
            c.Layer = Front;
            Snow(c, x => FrontTop(Kit.Fold(c, x)), 2);
            for (int s = 0; s < screens; s++)
            {
                Pine(c, Kit.Place(s, 28), 262, 128, 0x142848, 0xBCCCE4); Pine(c, Kit.Place(s, 66), 268, 92 - s * 8, 0x142848, 0xBCCCE4);
                Pine(c, Kit.Place(s, 446), 266, 140 - s * 26, 0x142848, 0xBCCCE4); Pine(c, Kit.Place(s, 410), 270, 82 + s * 9, 0x142848, 0xBCCCE4);
            }
        }

        static void Peak(Canvas c, int px, int py, double steep, int seed, double big = 1)
        {
            for (int y = py; y < 216; y++)
            {
                double half = (y - py) * steep;
                for (int i = (int)(-half - 8 * big); i <= half + 8 * big; i++)
                {
                    double rough = (Canvas.Rough((px + i) * 0.05 / big + seed * 9, y * 0.05 / big) - 0.5) * 22 * big;
                    if (Math.Abs(i) > half + rough * 0.4) continue;
                    double split = i + rough * 1.1 - (y - py) * 0.12, haze = Math.Max(0, (y - 120) / 90.0);
                    bool rock = Canvas.Rough((px + i) * 0.09 / big, y * 0.16 / big + seed) > 0.62 && y > py + (14 + 16 * Canvas.Noise((px + i) * 0.11, seed)) * big;
                    int rgb = split < 0 ? (rock ? 0x8C88AC : 0xF0D8DC) : rock ? 0x445C88 : 0x7890BC;
                    c.Set(px + i, y, Canvas.Mix(rgb, 0x90A0C4, Canvas.Steps(Math.Min(1, haze), 5, px + i, y)));
                }
            }
        }

        static void Snow(Canvas c, Func<double, double> top, int seed)
        {
            for (int x = c.From; x < c.To; x++)
            {
                double edge = top(x), slope = top(x + 4) - top(x - 4);
                for (int y = (int)edge; y < Canvas.H; y++) c.Set(x, y, Canvas.Tone(snow, 0.74 - slope * 0.045 - (y - edge) * 0.005 + (Canvas.Rough(x * 0.03 + seed * 4, y * 0.09) - 0.5) * 0.5 + (y - edge < 2 ? 0.2 : 0), x, y));
            }
        }

        static void Pine(Canvas c, double x, int foot, int height, int dark, int frost)
        {
            for (int j = 0; j < height; j++)
            {
                double u = (double)j / height, tier = (u * (4 + height / 30)) % 1, reach = (1 - u) * height * 0.27 * (1 - tier * 0.55) + 0.6;
                if (u < 0.07) { c.Box((int)x - 1, foot - j, 2, 1, 0x2C2438); continue; }
                for (int i = (int)-reach; i <= reach; i++)
                {
                    double edge = Math.Abs(i) / (reach + 0.5);
                    bool white = tier > 0.45 - edge * 0.2 && Canvas.Hash((int)x + i, j) > 0.3 && i < reach * 0.55;
                    c.Set((int)x + i, foot - j, white ? frost : i > reach * 0.2 ? Canvas.Mix(dark, 0x0C1838, 0.35) : dark);
                }
            }
        }

        static void Hut(Canvas c)
        {
            c.Box(HutX + 46, HutY - 62, 9, 24, 0x6C5C70); c.Box(HutX + 46, HutY - 62, 3, 24, 0x9484A0); c.Box(HutX + 45, HutY - 65, 11, 3, 0xF0F4FA);
            for (int j = 0; j < 27; j++) c.Box(HutX, HutY - j, 72, 1, j % 5 == 0 ? 0x2E2034 : j % 5 == 4 ? 0x9A6C5C : 0x6E4A4A);
            for (int j = 0; j < 27; j += 5) { c.Box(HutX - 2, HutY - j - 3, 3, 3, 0xA8806C); c.Box(HutX + 71, HutY - j - 3, 3, 3, 0x5C4048); }
            for (int j = 0; j < 23; j++) // snow on the roof, wood at the edge
                for (int i = -7 + j / 2; i < 79 - j / 2; i++) c.Set(HutX + i, HutY - 27 - j, j < 2 ? 0x4A3444 : Canvas.Tone(snow, 0.86 - (i > 52 ? 0.25 : 0) - (Canvas.Noise(i * 0.12, j * 0.3) - 0.5) * 0.3, i, j));
            for (int i = -5; i < 77; i += 4) for (int k = 0; k < 1 + Canvas.Hash(i, 9) * 5; k++) c.Set(HutX + i, HutY - 26 + k, 0xD8ECF8); // icicles
            foreach (int w in new[] { 8, 50 }) { c.Box(HutX + w, HutY - 20, 15, 12, 0x2E2034); c.Box(HutX + w + 1, HutY - 19, 13, 10, 0xFFC860); c.Box(HutX + w + 1, HutY - 19, 13, 3, 0xFFE8A8); c.Box(HutX + w + 7, HutY - 19, 1, 10, 0x4A3040); c.Box(HutX + w + 1, HutY - 15, 13, 1, 0x4A3040); c.Box(HutX + w - 1, HutY - 8, 17, 2, 0xF0F4FA); }
            c.Box(HutX + 29, HutY - 22, 15, 23, 0x2E2034); c.Box(HutX + 30, HutY - 21, 13, 22, 0x8C4844); c.Box(HutX + 36, HutY - 21, 1, 22, 0x5C3038); c.Set(HutX + 41, HutY - 10, 0xF0D070);
            for (int k = 0; k < 14; k++) { double a = k * Math.PI / 7; c.Set((int)(HutX + 36.5 + Math.Cos(a) * 3.5), (int)(HutY - 15 + Math.Sin(a) * 3.5), k % 4 == 0 ? 0xE04848 : 0x3C7C58); } // wreath
        }

        static void Deer(Canvas c, int x, int foot, bool flip)
        {
            string[] deer = {
                "b.b..........", ".bb..........", "aab..........", "aaa..........", "..aa.........", "..aaaaaaaaaw.", "..aaaaaaaaaa.", "...aaaaaaaaa.", "...dwwwwwwda.", "...d.a..d..a.", "...d.a..d..a.", "...d.a..d..a." };
            Kit.Stamp(c, x, foot - deer.Length + 1, deer, "abdw", new[] { 0x8C6458, 0x4A3444, 0x5C4048, 0xD8C8C4 }, flip);
        }

        /// <summary>A fox that trots over the snow from one screen to the next.</summary>
        static void Fox(Canvas c, int t)
        {
            string[] fox = { ".............b.b", "...........aabab", "ww.........aaaak", ".aaa..aaaaaaaaw.", "..aaaaaaaaaaaw..", "....aaaaaaaaa..." };
            int x = (int)(t * 0.7 % (c.Width + 500)) - 30, foot = 244 + (int)(Math.Sin(x * 0.02) * 4), step = t / 4 % 2;
            Kit.Stamp(c, x, foot - 9 - step, fox, "abkw", new[] { 0xD8743C, 0x8C4030, 0x202438, 0xF4F0F0 }, false);
            foreach (int leg in new[] { 5, 11 }) { c.Box(x + leg - step, foot - 3 - step, 1, 3, 0x5C3038); c.Box(x + leg + 1 + step, foot - 3 - step, 1, 3, 0x5C3038); }
        }

        /// <summary>Northern lights: two curtains that wave slowly; each ray rises from a bright lower edge and fades upwards.</summary>
        static void Aurora(Canvas c, int t)
        {
            for (int k = 0; k < 2; k++)
                for (int x = Math.Max(k * 240, c.From); x < Math.Min(1010, c.To); x++)
                {
                    double u = x / 1010.0, wave = Math.Sin(x * 0.0085 + t * 0.006 + k * 1.7) * 44 + Math.Sin(x * 0.021 - t * 0.009 + k) * 15, foot = (k == 0 ? 150 + 95 * Math.Sin(u * 3.3 - 0.35) - u * 120 : 196 - u * 150) + wave;
                    if (!c.SeesRow((int)foot + 6) && !c.SeesRow((int)foot - 146)) continue;
                    double ray = Canvas.Noise(x * 0.11 + k * 50, t * 0.022) * 0.55 + Canvas.Noise(x * 0.028 - t * 0.012, k + 7) * 0.75, tall = 62 + 64 * ray, strong = Math.Min(1, Math.Min(x - k * 240, 1010 - x) / 110.0) * (0.25 + 0.75 * ray) * (k == 0 ? 0.95 : 0.62);
                    for (int j = -5; j < tall; j++)
                    {
                        double v = j < 0 ? 1 + j / 6.0 : Math.Pow(1 - j / tall, 1.6), a = Canvas.Steps(v * strong, 7, x, j + 8);
                        if (a > 0) c.Add(x, (int)foot - j, j > tall * 0.55 ? 0x3858A0 : j > tall * 0.3 ? 0x20A070 : 0x34D470, a * 0.8);
                    }
                }
        }

        static void Snowman(Canvas c, int x, int foot)
        {
            c.Disc(x, foot - 6, 7, 0xBCCCE4); c.Disc(x - 1, foot - 7, 5, 0xF0F4FA); c.Disc(x, foot - 17, 5, 0xBCCCE4); c.Disc(x - 1, foot - 18, 3, 0xF0F4FA);
            c.Box(x - 5, foot - 13, 11, 2, 0xD04850); c.Box(x + 3, foot - 12, 2, 6, 0xB03848); c.Set(x - 2, foot - 19, 0x202438); c.Set(x + 1, foot - 19, 0x202438); c.Box(x, foot - 17, 3, 1, 0xF09040);
            c.Box(x - 5, foot - 23, 10, 1, 0x282440); c.Box(x - 3, foot - 28, 6, 5, 0x282440); c.Line(x + 6, foot - 9, x + 13, foot - 15, 0x4A3444); c.Line(x - 6, foot - 9, x - 12, foot - 13, 0x4A3444);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Sky;
            c.Down = 0; Kit.Stars(c, 110, 501, 330, t, 0.9); Kit.ShootingStar(c, t, 57); Aurora(c, t); c.Down = Canvas.H;
            c.Layer = Hill;
            Kit.Smoke(c, HutX + 50, HutY - 68, t, 11, 0.62, 0.34, 0xB4B8D4, 0.85);
            double glow = 0.42 + 0.05 * Math.Sin(t * 0.11);
            foreach (int w in new[] { 15, 57 })
            {
                c.Glow(HutX + w, HutY - 14, 22, 0xFFA850, glow);
                for (int j = 0; j < 22; j++) for (int i = -7 - j / 2; i <= 7 + j / 2; i++) c.Blend(HutX + w + i - j / 3, HutY + 2 + j, 0xFFC078, Canvas.Steps(1 - j / 22.0, 4, i + 40, j) * 0.6); // light on the snow
            }
            for (int s = 0; s < Kit.Screens(c); s += 2)
                for (int k = 0; k < 26; k++) // lights on the tree
                {
                    int up = 8 + k * 64 / 26, x = s * Canvas.W + TreeX + (int)(Math.Sin(k * 2.3) * (TreeHeight - up) * 0.19);
                    int rgb = new[] { 0xFF6058, 0xFFD060, 0x60D8F0, 0xF080D0 }[k % 4];
                    bool on = Math.Sin(t * 0.07 + k * 1.7) > -0.4;
                    c.Set(x, TreeFoot - up, on ? rgb : 0x3C4468);
                    if (on) c.Glow(x, TreeFoot - up, 5, rgb, 0.4);
                }
            for (int s = 0; s < Kit.Screens(c); s += 2) { int x = s * Canvas.W + TreeX, y = TreeFoot - TreeHeight; c.Box(x - 1, y - 2, 3, 3, 0xFFE890); c.Set(x, y - 3, 0xFFE890); c.Glow(x, y - 1, 12, 0xFFD070, 0.6); }
            if (c.Width > Canvas.W) Fox(c, t);
            c.Layer = 255; c.Down = 0;
            for (int k = 0; k < 430 * Kit.Screens(c); k++)
            {
                int d = k % 3;
                double fall = (Canvas.Hash(k, 71) * 560 + t * (0.45 + d * 0.38)) % 560, x = (Canvas.Hash(k, 72) * (c.Width + 20) + t * (0.12 + d * 0.1) + Math.Sin(t * 0.03 + k) * (3 + d * 2)) % (c.Width + 20) - 10;
                c.Blend((int)x, (int)fall - 10, 0xF4F8FF, 0.45 + d * 0.22);
                if (d == 2 && k % 2 == 0) { c.Blend((int)x + 1, (int)fall - 10, 0xF4F8FF, 0.7); c.Blend((int)x, (int)fall - 9, 0xF4F8FF, 0.7); c.Blend((int)x + 1, (int)fall - 9, 0xC8D8F0, 0.7); }
            }
        }
    }
}
