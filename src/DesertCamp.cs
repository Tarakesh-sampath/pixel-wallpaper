using System;

namespace PixelDesk
{
    /// <summary>A desert camp at night: campfire, resting camels, blowing sand, and a sky full of stars.</summary>
    sealed class DesertCamp : Scene
    {
        const int FireX = 262, FireY = 226;
        const byte Sky = 1, Far = 3, Middle = 5, Camp = 7, Front = 10;
        static readonly int[] sky = { 0x0A0E2A, 0x121A40, 0x1E2A58, 0x34406E, 0x5A5480, 0x8A6A84 };
        static readonly int[] farSand = { 0x2E2C50, 0x444066, 0x625876, 0x8C7888 };
        static readonly int[] midSand = { 0x241E3C, 0x3A2E4C, 0x5C4658, 0x8A6864, 0xB48C78 };
        static readonly int[] nearSand = { 0x181430, 0x2A203C, 0x443048, 0x6C4A50, 0x9A6E5C };

        public override string Name { get { return "Desert camp"; } }
        public override bool Spans { get { return true; } }

        static double FarTop(double x) { return 158 - 22 * Math.Exp(-Math.Pow((x - 120) / 70, 2)) - 30 * Math.Exp(-Math.Pow((x - 370) / 90, 2)); }
        static double MidTop(double x) { return 196 - 34 * Math.Exp(-Math.Pow((x - 30) / 110, 2)) - 22 * Math.Exp(-Math.Pow((x - 440) / 80, 2)); }
        static double NearTop(double x) { return 240 - 12 * Math.Sin(x * 0.0075 + 0.4) + 6 * Math.Sin(x * 0.019); }

        static double FarAt(Canvas c, double x) { return FarTop(Kit.Fold(c, x)); }
        static double MidAt(Canvas c, double x) { return MidTop(Kit.Fold(c, x)); }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = Sky;
            Kit.Sky(c, sky, 168, 1.2);
            for (int y = 0; y < 170; y++)
                for (int x = 0; x < c.Width; x++) // the Milky Way
                {
                    double off = (x * (0.42 / screens) + y - 200) / 40, band = Math.Exp(-off * off) * (Canvas.Rough(x * 0.03, y * 0.03) * 1.5 - 0.35);
                    if (band > 0) c.Add(x, y, 0x8C88C8, Canvas.Steps(Math.Min(1, band), 5, x, y) * 0.42);
                    if (Canvas.Hash(x, y + 900) > 0.9965 - Math.Max(0, band) * 0.02) c.Add(x, y, 0xE0E8FF, (0.25 + Canvas.Hash(y, x) * 0.6) * (1 - y / 190.0));
                }
            c.Layer = Far;
            Dune(c, x => FarAt(c, x), farSand, 0.3, 1);
            c.Layer = Middle;
            Dune(c, x => MidAt(c, x), midSand, 0.42, 2);
            c.Layer = Camp;
            Dune(c, NearTop, nearSand, 0.55, 3);
            Tent(c, 340, 236, 84, 46); Tent(c, 178, 232, 52, 30);
            Camel(c, 66, 212, false); Camel(c, 108, 219, true);
            for (int s = 1; s < screens; s++) // more of the camp
            {
                int o = s * Canvas.W;
                Tent(c, o + 128, (int)NearTop(o + 128) - 1, 58, 34); Tent(c, o + 322, (int)NearTop(o + 322) + 3, 72, 40); Tent(c, o + 250, (int)NearTop(o + 250) - 2, 40, 23);
                Camel(c, o + 30, (int)NearTop(o + 44) - 6, true); Camel(c, o + 386, (int)NearTop(o + 400) - 5, false);
            }
            for (int i = -26; i <= 26; i++) for (int j = 0; j < 5; j++) c.Set(FireX - 44 + i + j, 236 + j, Math.Abs(i) > 23 ? 0xE0B070 : (i + j + 60) % 8 < 2 ? 0xE0B070 : (i + 60) % 16 < 8 ? 0x8C3040 : 0x4A3064); // rug
            for (int k = 0; k < 9; k++) { double a = k * Math.PI * 2 / 9; c.Disc(FireX + Math.Cos(a) * 11, FireY + 5 + Math.Sin(a) * 4, 2, k % 2 == 0 ? 0x5C5060 : 0x443C50); }
            c.Line(FireX - 7, FireY + 5, FireX + 6, FireY + 1, 0x4A2A28); c.Line(FireX + 7, FireY + 5, FireX - 6, FireY + 1, 0x3A2024);
            c.Box(FireX + 24, FireY + 3, 7, 6, 0x7C7C90); c.Box(FireX + 26, FireY + 1, 3, 2, 0x5C5C70); c.Line(FireX + 31, FireY + 4, FireX + 34, FireY + 2, 0x7C7C90); // tea pot
            c.Layer = Front;
            for (int k = 0; k < 7 * screens; k++) { int x = 8 + k * 71 + (int)(Canvas.Hash(k, 5) * 30); for (int b = -4; b <= 4; b++) c.Line(x, 270, x + b * 2, 262 - 5 * Canvas.Hash(k, b + 9), b % 2 == 0 ? 0x2C2840 : 0x584858); }
        }

        /// <summary>Moonlit on the left of each crest, dark on the right, with wind ripples.</summary>
        static void Dune(Canvas c, Func<double, double> top, int[] ramp, double ripple, int seed)
        {
            for (int x = 0; x < c.Width; x++)
            {
                double crest = top(x), slope = top(x + 3) - top(x - 3);
                for (int y = (int)crest; y < Canvas.H; y++)
                {
                    double depth = y - crest, line = Math.Sin(depth * ripple * 2 + Math.Sin(x * 0.045 + seed) * 2.4 + x * 0.02);
                    double v = 0.46 - slope * 0.09 - depth * 0.0035 + (line > 0.55 ? 0.12 : line < -0.6 ? -0.08 : 0) + (depth < 2 ? 0.25 : 0) + (Canvas.Hash(x, y) - 0.5) * 0.06;
                    c.Set(x, y, Canvas.Tone(ramp, v, x, y));
                }
            }
        }

        static void Tent(Canvas c, int x, int foot, int w, int h)
        {
            for (int j = 0; j < h; j++)
            {
                double u = (double)j / h, half = w / 2.0 * (1 - u) * (1 - 0.35 * u * (1 - u) * 2);
                for (int i = (int)-half; i <= half; i++)
                {
                    bool door = Math.Abs(i - w * 0.04) < w * 0.13 * (1 - u * 1.4);
                    int rgb = door ? Canvas.Mix(0xFFE090, 0xE07838, u * 1.3) : (int)((i + 200) / (2.5 + (1 - u) * 6)) % 2 == 0 ? 0xC49474 : 0x94484C;
                    if (!door) rgb = Canvas.Mix(rgb, i < 0 ? 0xFFB070 : 0x1C1836, i < 0 ? 0.12 : 0.45);
                    c.Set(x + i, foot - j, rgb);
                }
            }
            c.Box(x, foot - h - 6, 1, 7, 0x4A3040); c.Box(x + 1, foot - h - 6, 6, 3, 0xD05048);
            c.Line(x - w / 4, foot - h / 2, x - w * 3 / 4, foot + 2, 0x5C4858); c.Line(x + w / 4, foot - h / 2, x + w * 3 / 4, foot + 2, 0x3C3048);
        }

        static void Camel(Canvas c, int x, int y, bool flip)
        {
            string[] camel = {
                "..aa..........................",
                ".abba..........aaa............",
                "aabbb.........abbbba..........",
                ".bbbb........abbbbbba.........",
                "...bbb......abbbbbbbbba.......",
                "...bbb.....arrrrrrrrbbba......",
                "....bbb...abrrrrrrrrbbbba.....",
                "....bbbbabbbryryryrrbbbbbba...",
                ".....bbbbbbbrrrrrrrrbbbbbbbd..",
                "......bbbbbbbbbbbbbbbbbbbbbd..",
                ".......bbbbbbbbbbbbbbbbbbbbdd.",
                "......dddddddddddddddddddddd..",
                ".....dddd..ddddd...ddddddd...." };
            Kit.Stamp(c, x, y, camel, "abdry", new[] { 0xC09478, 0x7C5C5C, 0x3C2C44, 0x9A3444, 0xE8B460 }, flip);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Sky;
            Kit.Stars(c, 90, 401, 150, t, 0.9);
            int shot = t % 620; // a shooting star about every 30 seconds
            if (shot < 16) for (int k = 0; k < 14; k++) c.Add(120 + t / 620 * 97 % (c.Width - 220) + shot * 7 - k * 2, 24 + shot * 3 - k * 6 / 7, 0xFFFFFF, (1 - k / 14.0) * 0.9);
            if (c.Width > Canvas.W) Caravan(c, t);
            Sand(c, t, Far, x => FarAt(c, x), 0xA890A0, 0.5);
            Sand(c, t, Middle, x => MidAt(c, x), 0xC8A088, 0.8);
            c.Layer = Camp;
            double flick = 0.75 + 0.25 * Canvas.Noise(t * 0.22, 3);
            for (int y = 200; y < Canvas.H; y++) // firelight on the sand and tents
                for (int x = FireX - 100; x <= FireX + 100; x++)
                {
                    double d = Math.Sqrt((x - FireX) * (x - FireX) + (y - FireY - 6) * (y - FireY - 6) * 5.0) / 100;
                    if (d < 1) c.Add(x, y, 0xFF8038, Canvas.Steps((1 - d) * (1 - d), 6, x, y) * 0.55 * flick);
                }
            for (int j = 0; j < 22; j++) // flames
            {
                double u = j / 22.0, half = 7 * (1 - u) * (0.6 + 0.4 * Math.Sin(u * 5)) + 1, mid = Math.Sin(t * 0.28 + j * 0.35) * u * 4 + (Canvas.Noise(t * 0.3, j * 0.2) - 0.5) * 5 * u;
                if (Canvas.Noise(t * 0.35, 8) * 0.5 + 0.6 < u) break;
                for (int i = (int)-half; i <= half; i++) { double heat = 1 - Math.Abs(i) / (half + 1) - u * 0.6; c.Set((int)(FireX + mid + i), FireY + 3 - j, heat > 0.55 ? 0xFFF4B8 : heat > 0.25 ? 0xFFC048 : heat > 0 ? 0xF87C30 : 0xC84430); }
            }
            for (int k = 0; k < 12; k++) // sparks
            {
                double age = (t * 0.8 + k * 8) % 90;
                c.Add((int)(FireX + Math.Sin(age * 0.09 + k * 2) * (3 + age * 0.12)), (int)(FireY - 14 - age * 0.8), 0xFFA850, (1 - age / 90) * 0.95);
            }
            Kit.Smoke(c, FireX, FireY - 24, t, 7, 0.9, 0.22, 0x6C6484, 0.25);
            Sand(c, t, Camp, NearTop, 0xD8A880, 1);
        }

        /// <summary>Camels far away, walking along the ridge from one screen to the next.</summary>
        static void Caravan(Canvas c, int t)
        {
            string[] camel = { "aa....a...", ".a...aaa..", ".a..aaaaa.", ".aaaaaaaaa", "...aaaaaaa" };
            c.Layer = Far;
            for (int k = 0; k < 6; k++)
            {
                double x = t * 0.16 % (c.Width + 160) - 20 - k * 17 - Canvas.Hash(k, 77) * 4;
                int foot = (int)FarAt(c, x + 5) + 2, step = (t / 9 + k) % 2;
                Kit.Stamp(c, (int)x, foot - 8, camel, "a", new[] { 0x241E3C }, true);
                foreach (int leg in new[] { 0, 5 }) { c.Box((int)x + leg + step, foot - 3, 1, 3, 0x241E3C); c.Box((int)x + leg + 2 - step, foot - 3, 1, 3, 0x241E3C); }
                if (k % 2 == 0) c.Box((int)x + 2, foot - 9, 2, 2, 0x8C3040);
            }
        }

        static void Sand(Canvas c, int t, byte layer, Func<double, double> top, int rgb, double strength)
        {
            c.Layer = layer;
            for (int k = 0; k < 90 * Kit.Screens(c); k++)
            {
                double x = (Canvas.Hash(k, layer) * (c.Width + 40) + t * (0.7 + Canvas.Hash(k, 4) * 0.9)) % (c.Width + 40) - 20, gust = Canvas.Noise(x * 0.012 - t * 0.012, layer);
                if (gust < 0.42) continue;
                int y = (int)(top(x) - Canvas.Hash(k, 6) * 7 * gust + 1);
                for (int i = 0; i < 5; i++) c.Blend((int)x - i, y, rgb, (gust - 0.4) * strength * (1 - i / 5.0));
            }
        }
    }
}
