using System;

namespace PixelDesk
{
    /// <summary>A coral reef: light rays, fish, bubbles, swaying weed, and a turtle gliding past.</summary>
    sealed class Reef : Scene
    {
        const byte Open = 1, Back = 3, Coral = 6, Front = 10;
        static readonly int[] sea = { 0x7CD8D8, 0x48B4C8, 0x2C8CB4, 0x20689C, 0x1A4A80, 0x163464, 0x12244C };
        static readonly int[] sand = { 0x24487C, 0x3C6890, 0x6890A4, 0xA0B8B0, 0xD8D8BC };

        double[] floor, rays;

        public override string Name { get { return "Coral reef"; } }
        public override bool Spans { get { return true; } }

        static double Floor(double x) { return 236 + 7 * Math.Sin(x * 0.018 + 1) + 4 * Math.Sin(x * 0.043); }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            floor = new double[c.Width]; rays = new double[(c.Width + 90) * 2];
            for (int x = 0; x < c.Width; x++) floor[x] = Floor(x);
            c.Layer = Open;
            Kit.Sky(c, sea, 250, 0.8);
            c.Layer = 2;
            Rocks(c, 1, 176, 52, 0x245C90, 0x3478A4);
            c.Layer = Back;
            Rocks(c, 2, 212, 70, 0x1C4478, 0x34689C);
            c.Layer = Coral;
            for (int x = 0; x < c.Width; x++)
                for (int y = (int)Floor(x); y < Canvas.H; y++) c.Set(x, y, Canvas.Tone(sand, 0.78 - (y - Floor(x)) * 0.012 + (Math.Sin((y - Floor(x)) * 0.9 + Math.Sin(x * 0.05) * 2) > 0.6 ? 0.12 : 0) + (Canvas.Hash(x, y) - 0.5) * 0.16, x, y));
            Branch(c, 62, 246, -1.57, 24, 5, 0xE8607C, 0xFFA0A8, 1); Branch(c, 92, 250, -1.45, 17, 4, 0xF08848, 0xFFC888, 2);
            Branch(c, 402, 246, -1.6, 27, 5, 0xA868C8, 0xDCA8F0, 3); Branch(c, 356, 252, -1.7, 16, 4, 0xF0C048, 0xFFF0A0, 4); Branch(c, 452, 252, -1.4, 19, 4, 0xE8607C, 0xFFA0A8, 5);
            Brain(c, 130, 250, 21, 0x4C9C8C, 0x90D8B0); Brain(c, 318, 252, 16, 0xC87850, 0xF8C088); Brain(c, 24, 256, 24, 0x8C68B0, 0xC8A8E0); Brain(c, 430, 262, 15, 0x4C9C8C, 0x90D8B0);
            Fan(c, 172, 250, 38, 0xD84C74, 0xF890A0); Fan(c, 378, 248, 30, 0xE09040, 0xFFD080);
            for (int k = 0; k < 8; k++) { int x = 196 + k * 13, h = 9 + (int)(Canvas.Hash(k, 3) * 15); for (int j = 0; j < h; j++) c.Box(x, 254 - j, 7, 1, j > h - 3 ? 0xF8E080 : 0xC8A040); c.Box(x + 2, 254 - h, 3, 2, 0x5C3C48); c.Box(x, 254 - h, 1, h, 0xF8E080); c.Box(x + 6, 254 - h, 1, h, 0x8C6838); } // tube sponges
            Starfish(c, 262, 259);
            for (int s = 1; s < screens; s++) Garden(c, s * Canvas.W);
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
            for (int x = 0; x < c.Width; x++)
            {
                double side = Math.Pow(Math.Abs(Kit.Fold(c, x) - 240) / 240.0, 1.6), top = baseY + 34 - side * height - Canvas.Rough(x * 0.03 + seed * 5, seed) * height * 0.8;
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
                double u = k / 2.0 - 90;
                rays[k] = broad.At(u * 0.022 + t * 0.0035) * 0.65 + thin.At(u * 0.06 - t * 0.006) * 0.35;
            }
            for (int y = 0; y < 232; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    if (!c.Shows(x, y)) continue;
                    double ray = rays[(int)((x - y * 0.38 + 90) * 2)];
                    if (ray > 0.52) c.Add(x, y, 0xA8F0E0, Canvas.Steps(Math.Min(1, (ray - 0.52) * 3.4) * (1 - y / 240.0), 5, x, y) * 0.32);
                }
            Turtle(c, c.Width + 80 - t * 0.35 % (c.Width + 520), 84 + Math.Sin(t * 0.02) * 9, t);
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
                double go = (t * (0.24 + Canvas.Hash(k, 9) * 0.32) + Canvas.Hash(k, 10) * lap) % lap - 60, x = left ? c.Width + 60 - go - 60 : go, y = 60 + k * 16 % 150 + 22 * Canvas.Hash(k, 11) + Math.Sin(t * 0.04 + k * 2) * 5;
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
                for (int x = 0; x < c.Width; x++)
                {
                    if (y <= floor[x]) continue;
                    double n = Math.Abs(ripple.At(x * 0.06 + t * 0.013) - 0.5);
                    if (n < 0.045) c.Add(x, y, 0xB0F0E0, 0.24);
                }
            }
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
