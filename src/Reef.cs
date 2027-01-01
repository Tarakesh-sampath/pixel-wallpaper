using System;

namespace PixelDesk
{
    /// <summary>A coral reef: light rays, fish, bubbles, swaying weed, and a turtle gliding past.</summary>
    sealed class Reef : Scene
    {
        const byte Open = 1, Back = 3, Coral = 6, Front = 10;
        static readonly int[] sea = { 0xA8F4E8, 0x58D4DC, 0x30B8D0, 0x2498C4, 0x2084B8, 0x2074AC, 0x20689C, 0x1A4A80, 0x163464, 0x12244C };
        static readonly int[] sand = { 0x24487C, 0x3C6890, 0x6890A4, 0xA0B8B0, 0xD8D8BC };

        const int Fan_ = 2200; // half the width of the fan of light, where it is widest
        double[] floor, rays;

        public override string Name { get { return "Coral reef"; } }
        public override bool Large { get { return true; } }

        static double Floor(double x) { return 236 + 7 * Math.Sin(x * 0.018 + 1) + 4 * Math.Sin(x * 0.043); }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            floor = new double[c.Width]; rays = new double[Fan_ * 4];
            for (int x = c.From; x < c.To; x++) floor[x] = Floor(x);
            c.Layer = Open;
            c.Down = 0; Kit.Sky(c, sea, 520, 0.72);
            for (int y = 0; y < 400; y++) for (int x = c.From; x < c.To; x++) { double d = Math.Sqrt((x - 720) * (x - 720) * 0.35 + y * y) / 400; if (d < 1) c.Add(x, y, 0x70E8D8, Canvas.Steps((1 - d) * (1 - d), 7, x, y) * 0.6); } // brightest under the sun
            c.Down = Canvas.H;
            c.Layer = 2;
            Rocks(c, 1, 168, 150, 0x2878AC, 0x3C94BC);
            c.Layer = Back;
            Rocks(c, 2, 208, 150, 0x1C5488, 0x347CA8);
            c.Layer = Coral;
            for (int x = c.From; x < c.To; x++)
                for (int y = (int)Floor(x); y < Canvas.H; y++) c.Set(x, y, Canvas.Tone(sand, 0.78 - (y - Floor(x)) * 0.012 + (Math.Sin((y - Floor(x)) * 0.9 + Math.Sin(x * 0.05) * 2) > 0.6 ? 0.12 : 0) + (Canvas.Hash(x, y) - 0.5) * 0.16, x, y));
            Bank(c);
            Branch(c, 62, 246, -1.57, 24, 5, 0xE8607C, 0xFFA0A8, 1); Branch(c, 92, 250, -1.45, 17, 4, 0xF08848, 0xFFC888, 2);
            Branch(c, 402, 246, -1.6, 27, 5, 0xA868C8, 0xDCA8F0, 3); Branch(c, 356, 252, -1.7, 16, 4, 0xF0C048, 0xFFF0A0, 4); Branch(c, 452, 252, -1.4, 19, 4, 0xE8607C, 0xFFA0A8, 5);
            Brain(c, 130, 250, 21, 0x4C9C8C, 0x90D8B0); Brain(c, 318, 252, 16, 0xC87850, 0xF8C088); Brain(c, 24, 256, 24, 0x8C68B0, 0xC8A8E0); Brain(c, 430, 262, 15, 0x4C9C8C, 0x90D8B0);
            Fan(c, 172, 250, 38, 0xD84C74, 0xF890A0); Fan(c, 378, 248, 30, 0xE09040, 0xFFD080);
            for (int k = 0; k < 8; k++) { int x = 196 + k * 13, h = 9 + (int)(Canvas.Hash(k, 3) * 15); for (int j = 0; j < h; j++) c.Box(x, 254 - j, 7, 1, j > h - 3 ? 0xF8E080 : 0xC8A040); c.Box(x + 2, 254 - h, 3, 2, 0x5C3C48); c.Box(x, 254 - h, 1, h, 0xF8E080); c.Box(x + 6, 254 - h, 1, h, 0x8C6838); } // tube sponges
            Starfish(c, 262, 259);
            for (int s = 1; s < screens; s++) Garden(c, s * Canvas.W);
        }

        /// <summary>The top of the reef wall close to the viewer: high at both edges, gone in the middle.</summary>
        static double BankTop(double x)
        {
            double side = Math.Max(0, Math.Abs(x - 720) - 300) / 420, step = Math.Floor(side * 7) / 7;
            return 246 - 132 * (side * 0.45 + step * 0.55) - Canvas.Rough(x * 0.05, 5) * 16 * Math.Min(1, side * 5);
        }

        static void Bank(Canvas c)
        {
            for (int x = c.From; x < c.To; x++)
            {
                if (Math.Abs(x - 720) < 300) continue;
                double top = BankTop(x);
                for (int y = (int)top; y < 256; y++) { double n = Canvas.Rough(x * 0.07, y * 0.1 + 3); c.Set(x, y, y < top + 3 ? 0x58A4B8 : n > 0.60 ? 0x34749C : n < 0.36 ? 0x143458 : 0x1F4E7C); }
            }
            int[] dark = { 0xE8607C, 0xF08848, 0xA868C8, 0xF0C048, 0xD84C9C }, light = { 0xFFA0A8, 0xFFC888, 0xDCA8F0, 0xFFF0A0, 0xFFA8D8 };
            foreach (int side in new[] { -1, 1 })
                for (int k = 0; k < 15; k++)
                {
                    int x = 720 + side * (704 - k * 27 - (int)(Canvas.Hash(k, 31 + side) * 12)), y = (int)BankTop(x) + 4, i = (k * 2 + side + 1) % 5; double size = (k == 1 || k == 6 ? 31 : 13) + Canvas.Hash(k, 41) * 8;
                    if (k % 4 == 3) Brain(c, x, y + 2, 9 + k % 3 * 4, Canvas.Mix(dark[i], 0x28306C, 0.25), light[i]); else if (k % 5 == 2) Fan(c, x, y + 2, 20 + k, dark[i], light[i]); else Branch(c, x, y, -1.57 + side * 0.1, size, k == 1 || k == 6 ? 5 : 4, dark[i], light[i], k + 20 + side * 9);
                }
        }

        static void Starfish(Canvas c, int sx, int sy)
        {
            for (int k = 0; k < 5; k++) { double a = -1.57 + k * 1.257; c.Line(sx, sy, sx + Math.Cos(a) * 7, sy + Math.Sin(a) * 4, 0xF07048); c.Line(sx + 1, sy, sx + Math.Cos(a) * 5, sy + Math.Sin(a) * 3, 0xFFA878); }
        }

        /// <summary>The reef on the next screens, with a treasure chest.</summary>
        static void Garden(Canvas c, int o)
        {
            Branch(c, o + 48, 250, -1.6, 19, 4, 0xF0C048, 0xFFF0A0, 6); Branch(c, o + 112, 250, -1.5, 26, 5, 0xE8607C, 0xFFA0A8, 7); Branch(c, o + 336, 248, -1.6, 24, 5, 0xF08848, 0xFFC888, 8);
            Branch(c, o + 392, 250, -1.7, 18, 4, 0xA868C8, 0xDCA8F0, 9); Branch(c, o + 440, 252, -1.5, 23, 5, 0xE8607C, 0xFFA0A8, 10);
            Brain(c, o + 78, 254, 18, 0xC87850, 0xF8C088); Brain(c, o + 166, 254, 23, 0x8C68B0, 0xC8A8E0); Brain(c, o + 362, 256, 19, 0x4C9C8C, 0x90D8B0); Brain(c, o + 414, 262, 14, 0xC87850, 0xF8C088);
            Fan(c, o + 142, 248, 32, 0xE09040, 0xFFD080); Fan(c, o + 298, 250, 36, 0xA868C8, 0xDCA8F0);
            int x = o + 220, y = 254; // chest
            c.Box(x, y - 13, 30, 13, 0x6C4434); c.Box(x, y - 13, 30, 1, 0xA87450); c.Box(x, y - 7, 30, 1, 0x4A2E28); c.Box(x, y - 1, 30, 1, 0x3A2428);
            for (int j = 0; j < 9; j++) c.Box(x - 3 - j / 3, y - 14 - j, 30 - j / 2, 1, j > 6 ? 0xA87450 : j == 0 ? 0x2A1E28 : 0x7C5038);
            for (int i = 0; i < 26; i++) c.Box(x + 2 + i, y - 15 - (int)(Canvas.Hash(i, 88) * 3), 1, 3, i % 5 == 2 ? 0xF07088 : i % 7 == 4 ? 0x70E0F0 : i % 2 == 0 ? 0xFFE080 : 0xE0A840);
            foreach (int i in new[] { 3, 24 }) c.Box(x + i, y - 13, 3, 13, 0xD8A848);
            c.Box(x + 13, y - 11, 4, 5, 0xF0C860); c.Set(x + 14, y - 9, 0x2A1E28);
            Starfish(c, o + 272, 260);
        }

        static void Rocks(Canvas c, int seed, int baseY, double height, int dark, int light)
        {
            for (int x = c.From; x < c.To; x++)
            {
                double side = Math.Pow(Math.Abs(x - 720) / 720.0, 1.5), top = baseY + 34 - side * height - Canvas.Rough(x * 0.03 + seed * 5, seed) * (26 + 30 * side);
                for (int y = (int)top; y < 250; y++) c.Set(x, y, Canvas.Rough(x * 0.08, y * 0.1 + seed) > 0.52 + (y - top) * 0.004 || y < top + 2 ? light : dark);
            }
        }

        static void Branch(Canvas c, double x, double y, double angle, double length, int depth, int body, int tip, int seed)
        {
            double ex = x + Math.Cos(angle) * length, ey = y + Math.Sin(angle) * length;
            for (int w = -depth / 2; w <= depth / 2; w++) c.Line(x + w, y, ex + w * 0.7, ey, w < 0 ? tip : w == 0 ? body : Canvas.Mix(body, 0x28306C, 0.35));
            if (depth == 0) { c.Disc(ex, ey, 1, tip); return; }
            for (int k = 0; k < 2 + depth % 2; k++) Branch(c, ex, ey, angle + (k - 0.5 - depth % 2 * 0.5) * 0.75 + (Canvas.Hash(seed * 7 + k, depth) - 0.5) * 0.4, length * 0.68, depth - 1, body, tip, seed * 3 + k);
        }

        static void Brain(Canvas c, int x, int foot, int r, int dark, int light)
        {
            for (int i = -r; i <= r; i++) for (int j = 0; j <= r * 0.8; j++) if (i * i + j * j * 1.5 <= r * r) c.Set(x + i, foot - j, Math.Sin(i * 0.9 + Math.Sin(j * 0.8) * 2) > 0.2 ? Canvas.Mix(light, 0x28306C, i > r / 3 ? 0.3 : 0) : Canvas.Mix(dark, 0x28306C, i > r / 3 ? 0.35 : 0));
        }

        static void Fan(Canvas c, int x, int foot, int r, int dark, int light)
        {
            for (int i = -r; i <= r; i++)
                for (int j = 0; j <= r; j++)
                {
                    double d = Math.Sqrt(i * i + j * j), a = Math.Atan2(j, i);
                    if (d > r * (0.85 + 0.12 * Math.Sin(a * 9)) || a < 0.35 || a > 2.8) continue;
                    if (Math.Abs(Math.Sin(a * 15 + d * 0.06)) > 0.72 || (int)d % 5 == 0) c.Set(x + i, foot - 4 - j, d > r * 0.75 ? light : dark);
                }
            c.Box(x - 1, foot - 6, 3, 8, dark);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Back;
            NoiseRow broad = new NoiseRow(3), thin = new NoiseRow(9); // brightness depends only on the slanted position, so work it out once per frame
            for (int k = 0; k < rays.Length; k++)
            {
                double u = k / 2.0;
                rays[k] = broad.At(u * 0.022 + t * 0.0035) * 0.65 + thin.At(u * 0.06 - t * 0.006) * 0.35;
            }
            c.Down = 0;
            for (int y = 30; y < 490; y++) // the light fans out from one place above the water
            {
                if (!c.SeesRow(y)) continue;
                double wide = 560.0 / (y + 190) * 2, fade = Math.Min(1, (y - 30) / 60.0) * (1 - y / 500.0);
                for (int x = c.From; x < c.To; x++)
                {
                    double ray = rays[(int)((x - 720) * wide) + Fan_ * 2];
                    if (ray > 0.53 && c.Shows(x, y)) c.Add(x, y, 0xA8F0E0, Canvas.Steps(Math.Min(1, (ray - 0.53) * 3.4) * fade, 5, x, y) * 0.36);
                }
            }
            Surface(c, t);
            c.Down = Canvas.H; still.Down = Canvas.H;
            Whale(c, 1620 - (t + 2700) * 0.3 % (c.Width + 500), 120 + Math.Sin(t * 0.016) * 8, t);
            Turtle(c, c.Width + 80 - (t + 2000) * 0.35 % (c.Width + 520), 26 + Math.Sin(t * 0.02) * 9, t);
            for (int k = 0; k < 26; k++) // a school of small silver fish
            {
                double x = (t * 0.62 + Canvas.Hash(k, 1) * 74) % (c.Width + 280) - 100, y = 112 + Canvas.Hash(k, 2) * 34 + Math.Sin(t * 0.035 + Canvas.Hash(k, 1) * 3) * 11;
                c.Box((int)x, (int)y, 4, 1, 0xD0F0F0); c.Box((int)x + 1, (int)y + 1, 2, 1, 0x7CB8D0); c.Set((int)x - 1, (int)y + (t / 3 + k) % 2, 0x9CD0DC); c.Set((int)x + 3, (int)y, 0x183050);
            }
            c.Layer = Coral;
            for (int s = 0; s < Kit.Screens(c); s++) for (int k = 0; k < 15; k++) // weed
            {
                double x = Kit.Place(s, k < 8 ? 8 + k * 5.5 : 466 - (k - 8) * 6.0), h = 34 + Canvas.Hash(k, 6) * 44;
                for (int j = 0; j < h; j++)
                {
                    double u = j / h, bend = Math.Sin(t * 0.04 + k * 0.7 - j * 0.07) * u * 7;
                    c.Box((int)(x + bend), 262 - j, u > 0.85 ? 1 : 2, 1, j % 7 < 2 ? 0x74C878 : 0x2C8468);
                    if (j % 9 == 4) c.Box((int)(x + bend) + (j % 2 == 0 ? 2 : -2), 261 - j, 2, 2, 0x4CA870);
                }
            }
            string[] angel = { "....a....", "...aab...", ".abbabbt.", "abwbabbtt", "abbbabbt.", ".bbbabbtt", "...aab...", "....a...." };
            string[] clown = { "..aa....", ".oowoowt", "okowoowo", "ooowoowt", "..aa...." };
            string[] tang = { "..aaaaa...", ".abbbbbb.y", "akbbbbbbyy", ".abbbbbb.y", "..aaaaa..." };
            int lap = c.Width + 140;
            for (int k = 0; k < 11 * Kit.Screens(c); k++)
            {
                bool left = k % 2 == 0;
                double go = (t * (0.24 + Canvas.Hash(k, 9) * 0.32) + Canvas.Hash(k, 10) * lap) % lap - 60, x = left ? c.Width + 60 - go - 60 : go, y = (k % 3 == 1 ? 60 : -40) + k * 23 % 190 + 22 * Canvas.Hash(k, 11) + Math.Sin(t * 0.04 + k * 2) * 5;
                if (k % 3 == 0) Kit.Stamp(c, (int)x, (int)y, angel, "abwt", new[] { 0xF8E070, 0x2C3C70, 0xF0F8F8, 0xF0B040 }, !left);
                else if (k % 3 == 1) Kit.Stamp(c, (int)x, (int)y + 40, clown, "aowkt", new[] { 0xF89040, 0xF07030, 0xF8F8F0, 0x182040, 0xF8A858 }, !left);
                else Kit.Stamp(c, (int)x, (int)y, tang, "abky", new[] { 0x203C9C, 0x3C78E8, 0x101838, 0xF8D848 }, !left);
            }
            for (int k = 0; k < 30 * Kit.Screens(c); k++) // bubbles
            {
                int spring = k % 3;
                double age = (t * (0.8 + spring * 0.1) + k * 25) % 250, x = k / 30 * Canvas.W + new[] { 148, 236, 424 }[spring] + Math.Sin(age * 0.09 + k) * 4, y = 244 - age;
                if (k % 2 == 0) { c.Blend((int)x, (int)y, 0xE0FCFC, 0.75); continue; }
                c.Blend((int)x, (int)y - 1, 0xE0FCFC, 0.8); c.Blend((int)x - 1, (int)y, 0xE0FCFC, 0.6); c.Blend((int)x + 1, (int)y, 0x90D8E8, 0.6); c.Blend((int)x, (int)y + 1, 0x90D8E8, 0.6);
            }
            for (int y = 232; y < Canvas.H; y++) // moving light on the sand
            {
                var ripple = new NoiseRow(y * 0.16 - t * 0.01);
                for (int x = c.From; x < c.To; x++)
                {
                    if (y <= floor[x]) continue;
                    double n = Math.Abs(ripple.At(x * 0.06 + t * 0.013) - 0.5);
                    if (n < 0.045) c.Add(x, y, 0xB0F0E0, 0.24);
                }
            }
        }

        /// <summary>The water surface seen from below: bright lines that move and grow smaller towards the distance.</summary>
        static void Surface(Canvas c, int t)
        {
            for (int y = 0; y < 62; y++)
            {
                if (!c.SeesRow(y)) continue;
                double near = 1 - y / 62.0, size = 0.018 + 0.05 * (1 - near); var one = new NoiseRow(900 / (y + 14.0) + t * 0.020); var two = new NoiseRow(1500 / (y + 14.0) - t * 0.016 + 50);
                for (int x = c.From; x < c.To; x++)
                {
                    double n = 1 - Math.Abs(one.At((x - 720) * size + 90 + t * 0.008) - 0.5) * 3.2 - Math.Abs(two.At((x - 720) * size * 1.7 + 190 - t * 0.011) - 0.5) * 1.5, a = (n - 0.34) * 2.2 * (0.35 + near * 0.65);
                    if (a > 0) c.Add(x, y, 0xE0FFF4, Canvas.Steps(Math.Min(1, a), 4, x, y) * 0.62);
                }
            }
        }

        /// <summary>A whale that crosses slowly to the left; its tail goes up and down.</summary>
        static void Whale(Canvas c, double at, double high, int t)
        {
            const int Long = 176;
            double beat = Math.Sin(t * 0.045);
            for (int i = 0; i < Long; i++)
            {
                double u = i / (double)Long, body = u < 0.28 ? Math.Sqrt(u / 0.28) : Math.Pow(1 - (u - 0.28) / 0.72, 1.25), up = 19 * body + 1.5, down = 21 * body * (u < 0.5 ? 1 : 1 - (u - 0.5) * 0.5) + 1.5, mid = high + Math.Pow(u, 2.2) * beat * 15 - Math.Sin(u * 2.6) * 5;
                int x = (int)(at + i);
                for (int y = (int)(mid - up); y <= mid + down; y++)
                {
                    double v = (y - mid) / (y < mid ? up : down), jaw = 0.08 + u * 1.15 + Math.Pow(u * 2.17, 6) * 0.45;
                    int rgb = u < 0.46 && v > jaw ? ((int)(y - mid + i * 0.10) % 4 == 0 ? 0x7FA8C4 : 0xC4DCE4) : v < -0.72 ? 0x6CA8CC : v < -0.1 ? 0x356E9C : v < 0.55 ? 0x285A88 : 0x1E4670;
                    if (u < 0.46 && Math.Abs(v - jaw) < 0.06) rgb = 0x17365C;
                    c.Set(x, y, rgb);
                }
                if (i > 112 && i < 124) c.Box(x, (int)(mid - up) - (i < 120 ? (i - 112) / 2 : 124 - i), 1, 5, 0x356E9C); // small fin on its back
            }
            int tx = (int)at + Long - 8; double ty = high + beat * 15 - Math.Sin(2.6) * 5; // the fluke, seen a little from the side
            for (int k = 0; k < 26; k++)
            {
                double v = k / 26.0; int wide = (int)(13 * Math.Sin(Math.Min(1, v * 0.9 + 0.22) * Math.PI)) + 1, back = (int)(k * 0.95);
                c.Box(tx + back, (int)(ty - k * 0.62 - beat * k * 0.3), wide, 2, 0x356E9C); c.Box(tx + back, (int)(ty - k * 0.62 - beat * k * 0.3), wide, 1, 0x6CA8CC);
                if (k < 20) c.Box(tx + back, (int)(ty + k * 0.30 - beat * k * 0.3), wide, 2, 0x285A88);
            }
            double flap = Math.Sin(t * 0.045 - 1);
            for (int k = 0; k < 44; k++) // the long flipper
            {
                int wide = (int)(15 * Math.Sqrt(1 - k / 44.0)) + 2, x = (int)(at + 50 + k * 0.85), y = (int)(high + 14 + k * (0.50 + flap * 0.2));
                c.Box(x, y, wide, 2, k < 2 ? 0x17365C : 0x1E4670); c.Box(x, y, 3, 2, 0x8CBCD4); if (k % 6 == 0) c.Set(x - 1, y, 0xC4DCE4);
            }
            int ex = (int)(at + 36), ey = (int)(high + 2); c.Box(ex, ey, 3, 2, 0x0C1C34); c.Set(ex, ey, 0xE0F4F8);
        }

        static void Turtle(Canvas c, double at, double y, int t)
        {
            int x = (int)at, top = (int)y, flap = (int)Math.Round(Math.Sin(t * 0.075) * 7);
            for (int k = 0; k < 15; k++) { c.Box(x + 10 + k / 2, top + 9 + k * flap / 15 + k / 4, 5 - k / 5, 2, k % 4 == 0 ? 0x90C088 : 0x4C8C78); if (k < 8) c.Box(x + 31 + k / 2, top + 9 + k * flap / 22, 3, 2, 0x4C8C78); }
            for (int i = -15; i <= 15; i++) for (int j = -8; j <= 5; j++) if (i * i / 225.0 + j * j / (j < 0 ? 64.0 : 26.0) <= 1) c.Set(x + 22 + i, top + 6 + j, j > 2 ? 0xD8D0A0 : (i + j * 2 + 60) % 9 == 0 || (i - j * 2 + 60) % 9 == 0 ? 0x2C4C50 : i < -4 ? 0xA8A060 : 0x748450);
            c.Disc(x + 4, top + 4, 4, 0x5C9C80); c.Disc(x + 3, top + 3, 2, 0x90C898); c.Set(x + 2, top + 3, 0x101830);
        }
    }
}
