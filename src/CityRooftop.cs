using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>A city seen from a rooftop in the evening: slow clouds, blinking windows, washing in the wind.</summary>
    sealed class CityRooftop : Scene
    {
        struct Window { public int X, Y, W, H, Off; }

        const byte Sky = 1, Skyline = 6, Roof = 12;
        static readonly int[] sky = { 0x1E2A58, 0x2E3E74, 0x4A568E, 0x7470A0, 0xA886A6, 0xDCA2A0, 0xF6C29A, 0xFFDDA6 };
        static readonly int[] glass = { 0xFFD27A, 0xFFE6AE, 0xF7AE62, 0xBFE4E8 };
        static readonly int[] cloth = { 0xE07A6A, 0xF2E6D0, 0x5AA0A8, 0xF0B860, 0xB888C0 };
        static readonly CloudStrip high = new CloudStrip(70, 96, 0.5, 51), low = new CloudStrip(54, 60, 0.42, 77);
        readonly List<Window> windows = new List<Window>();
        readonly List<int[]> beacons = new List<int[]>();

        public override string Name { get { return "City rooftop"; } }

        public override void DrawStill(Canvas c)
        {
            windows.Clear();
            beacons.Clear();
            c.Layer = Sky;
            for (int y = 0; y < Canvas.H; y++) for (int x = 0; x < Canvas.W; x++) c.Set(x, y, Canvas.Tone(sky, Math.Pow(y / 172.0, 1.05), x, y));
            c.Glow(96, 168, 130, 0xFF9A60, 0.34);
            c.Layer = 2;
            Row(c, 1, 178, 11, 20, 26, 74, 0x9C84A8, 0xC49CA8, 0.12);
            c.Layer = 3;
            Row(c, 2, 196, 16, 28, 30, 92, 0x66608E, 0x8A7A9C, 0.3);
            c.Layer = Skyline;
            Row(c, 3, 232, 24, 44, 34, 84, 0x343A66, 0x4E4C78, 0.42);
            c.Layer = Roof;
            Rooftop(c);
        }

        void Row(Canvas c, int depth, int foot, int minW, int maxW, int minH, int maxH, int body, int light, double lit)
        {
            int x = -(int)(Canvas.Hash(depth, 1) * 14);
            for (int k = 0; x < Canvas.W; k++)
            {
                int seed = depth * 1000 + k, w = minW + (int)(Canvas.Hash(seed, 2) * (maxW - minW));
                double tall = Canvas.Hash(seed, 3);
                int h = minH + (int)(tall * tall * (maxH - minH)), top = foot - h;
                int tint = Canvas.Mix(body, 0x202850, Canvas.Hash(seed, 4) * 0.25);
                for (int i = 0; i < w; i++)
                    for (int y = top; y < 246; y++)
                        c.Set(x + i, y, i < 2 || y == top ? light : i > w - 1 - w / 5 ? Canvas.Mix(tint, 0x141A3C, 0.3) : tint);
                Crown(c, seed, depth, x, w, top, tint, light);
                int stepX = depth == 1 ? 3 : depth == 2 ? 4 : 6, stepY = depth == 1 ? 4 : depth == 2 ? 5 : 8, ww = depth == 3 ? 3 : depth == 2 ? 2 : 1, wh = depth == 3 ? 4 : 2;
                for (int y = top + stepY; y < foot + 8; y += stepY)
                    for (int i = 3; i + ww < w - 2; i += stepX)
                    {
                        double r = Canvas.Hash(seed * 31 + i, y);
                        int off = Canvas.Mix(tint, 0x141A3C, 0.42);
                        c.Box(x + i, y, ww, wh, r < lit ? Canvas.Mix(glass[(int)(r * 997) % glass.Length], tint, depth == 1 ? 0.45 : depth == 2 ? 0.2 : 0) : off);
                        if (depth > 1) windows.Add(new Window { X = x + i, Y = y, W = ww, H = wh, Off = off });
                    }
                x += w + (Canvas.Hash(seed, 8) > 0.75 ? 3 : 0);
            }
        }

        void Crown(Canvas c, int seed, int depth, int x, int w, int top, int tint, int light)
        {
            double r = Canvas.Hash(seed, 6);
            if (r < 0.3)
            {
                int h = 9 + depth * 4;
                c.Box(x + w / 2, top - h, 1, h, tint); c.Box(x + w / 2 - 2, top - h / 2, 5, 1, tint);
                beacons.Add(new[] { x + w / 2, top - h, c.Layer, seed % 40 });
            }
            else if (r < 0.55) { c.Box(x + w / 5, top - 4, w * 3 / 5, 4, tint); c.Box(x + w / 5, top - 4, w * 3 / 5, 1, light); }
            else if (r < 0.72 && depth == 3) // water tank on legs
            {
                c.Box(x + 5, top - 12, 12, 8, 0x4A3E5E); c.Box(x + 5, top - 12, 2, 8, 0x7A6480); c.Box(x + 6, top - 14, 10, 2, 0x3A3050);
                c.Box(x + 6, top - 4, 1, 4, tint); c.Box(x + 15, top - 4, 1, 4, tint);
            }
        }

        static void Rooftop(Canvas c)
        {
            for (int x = 0; x < Canvas.W; x++)
                for (int y = 226; y < Canvas.H; y++)
                {
                    int rgb;
                    if (y < 230) rgb = y == 226 ? 0xD89A8C : 0x8A5C70;
                    else if (y < 250) rgb = (y - 230) % 5 == 4 || (x + (y - 230) / 5 % 2 * 6) % 12 == 0 ? 0x33244A : Canvas.Hash(x / 12 + (y - 230) / 5 * 90, 7) > 0.6 ? 0x6E4860 : 0x5C3C58;
                    else rgb = Canvas.Tone(new[] { 0x1C1A38, 0x282344, 0x383052 }, 0.75 - (y - 250) * 0.03 + (Canvas.Hash(x, y) - 0.5) * 0.3, x, y);
                    c.Set(x, y, rgb);
                }
            // stair room with a lit doorway
            c.Box(384, 178, 74, 74, 0x4A3858); c.Box(384, 178, 4, 74, 0x8E6478); c.Box(379, 173, 84, 5, 0x33284C); c.Box(379, 173, 84, 1, 0xB07C84);
            c.Box(424, 206, 20, 46, 0x241C38); c.Box(426, 208, 16, 44, 0xE89C58); c.Box(426, 208, 5, 44, 0xFFD084); c.Box(396, 194, 15, 13, 0x241C38); c.Box(397, 195, 13, 11, 0xFFC870); c.Box(403, 195, 1, 11, 0x241C38);
            for (int i = 0; i < 26; i++) c.Box(426 - i / 2, 252 + i / 2, 16 + i, 1, Canvas.Mix(0x282344, 0xE89C58, 0.42 - i * 0.016)); // light on the floor
            // round black water tank
            c.Box(398, 141, 40, 32, 0x1E1C34); c.Box(398, 141, 5, 32, 0x5A5272); c.Box(403, 141, 3, 32, 0x34304C); c.Box(402, 137, 32, 4, 0x2A2742); c.Box(412, 134, 12, 3, 0x1E1C34);
            for (int y = 147; y < 172; y += 7) c.Box(398, y, 40, 1, 0x12122A);
            // air conditioner, antenna, plants, chair
            c.Box(342, 236, 27, 17, 0x8C8AA0); c.Box(342, 236, 27, 1, 0xD0C4C8); c.Box(342, 252, 27, 2, 0x1C1A38); c.Disc(355, 244, 6, 0x34304C);
            c.Line(28, 226, 28, 168, 0x241C38); for (int k = 0; k < 5; k++) c.Line(14 + k, 171 + k * 5, 42 - k, 171 + k * 5, 0x241C38);
            Pot(c, 60, 226, 0); Pot(c, 80, 226, 1); Pot(c, 312, 226, 2);
            c.Box(232, 238, 18, 2, 0x9A6A5C); c.Box(232, 240, 2, 14, 0x5A3C48); c.Box(248, 222, 2, 32, 0x5A3C48); c.Box(246, 224, 3, 12, 0x9A6A5C);
            c.Line(112, 168, 112, 252, 0x2C2440); c.Line(222, 168, 222, 252, 0x2C2440); // clothes posts
        }

        static void Pot(Canvas c, int x, int foot, int kind)
        {
            for (int j = 0; j < 9; j++) c.Box(x + j / 4, foot - 9 + j, 13 - j / 4 * 2, 1, j < 2 ? 0xC87A5C : 0x96543F);
            for (int k = 0; k < 11; k++)
            {
                double a = -Math.PI * (k + 0.5) / 11, r = (kind == 1 ? 15 : 11) + Canvas.Hash(k, kind) * 6;
                c.Line(x + 6, foot - 10, x + 6 + Math.Cos(a) * r * 0.7, foot - 10 + Math.Sin(a) * r, k % 3 == 0 ? 0x5C9468 : k % 3 == 1 ? 0x3A6E5C : 0x28504C);
                if (kind == 2 && k % 2 == 0) c.Box((int)(x + 6 + Math.Cos(a) * r * 0.7), (int)(foot - 10 + Math.Sin(a) * r), 2, 2, 0xF08098);
            }
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Sky;
            high.Draw(c, 14, t * 0.05, 0xB49AB8, 0x5C609A, 0.5);
            low.Draw(c, 78, t * 0.12, 0xFFC4A8, 0xA880A4, 0.62);
            for (int i = 0; i < 34; i++)
            {
                int x = (int)(Canvas.Hash(i, 41) * Canvas.W), y = (int)(Canvas.Hash(i, 42) * 60);
                c.Add(x, y, 0xE0E8FF, (0.3 + 0.25 * Math.Sin(t * 0.06 + i * 2.1)) * (1 - y / 64.0));
            }
            Plane(c, t);
            Lights(c, t);
            c.Layer = Roof;
            Washing(c, t);
            StringLights(c, t);
            Cat(c, 178, 225, t);
            c.Glow(434, 228, 30, 0xFFA850, 0.2);
            int turn = t / 2 % 3; // fan blades
            for (int k = 0; k < 3; k++) { double a = (k * 2 + turn * 0.7) * Math.PI / 3; c.Line(355, 244, 355 + Math.Cos(a) * 5, 244 + Math.Sin(a) * 5, 0x8C8AA0); }
        }

        void Lights(Canvas c, int t)
        {
            for (int k = 0; k < 46; k++) // each slot changes one window every 6 to 20 seconds
            {
                int period = 120 + (int)(Canvas.Hash(k, 21) * 280), turn = (t + k * 97) / period;
                Window w = windows[(int)(Canvas.Hash(k, turn + 500) * windows.Count)];
                c.Layer = Skyline;
                bool lit = IsLit(c, w);
                c.Box(w.X, w.Y, w.W, w.H, lit ? w.Off : glass[(k + turn) % glass.Length]);
            }
            foreach (int[] b in beacons)
            {
                if ((t + b[3]) % 40 >= 14) continue;
                c.Layer = (byte)b[2];
                c.Set(b[0], b[1], 0xFF6A5A); c.Glow(b[0], b[1], 6, 0xFF3A30, 0.55);
            }
        }

        static bool IsLit(Canvas c, Window w) { return c.Shows(w.X, w.Y) && c.Get(w.X, w.Y) != w.Off; }

        static void Plane(Canvas c, int t)
        {
            double x = 520 - t * 0.5 % 1100, y = 34 + x * 0.03;
            c.Set((int)x, (int)y, 0xE8E0F0); c.Set((int)x + 1, (int)y, 0xB8B4D0);
            if (t % 24 < 4) c.Glow(x, y, 4, 0xFF5048, 0.9);
        }

        static void Washing(Canvas c, int t)
        {
            for (int x = 112; x <= 222; x++) c.Set(x, 171 + (int)(Math.Sin((x - 112) * Math.PI / 110) * 6), 0xD8C8D0);
            for (int k = 0; k < 5; k++)
            {
                int left = 119 + k * 20, w = k % 2 == 0 ? 15 : 12, h = 22 + k * 7 % 12;
                for (int i = 0; i < w; i++)
                {
                    int top = 172 + (int)(Math.Sin((left + i - 112) * Math.PI / 110) * 6);
                    double gust = 0.6 + 0.4 * Math.Sin(t * 0.021);
                    for (int j = 0; j < h; j++)
                    {
                        double swing = Math.Sin(t * 0.11 + k * 0.8 - j * 0.13) * j * 0.13 * gust, fold = Math.Sin(i * 0.7 + t * 0.09 + k - j * 0.06);
                        if (k == 1 && j > 7 && (i < 3 || i > w - 4)) continue; // a shirt: sleeves only at the top
                        c.Set(left + i + (int)Math.Round(swing), top + j, Canvas.Mix(cloth[k], fold > 0.3 ? 0xFFE8C8 : 0x2A2450, fold > 0.3 ? 0.22 : fold < -0.4 ? 0.4 : 0.16));
                    }
                }
            }
        }

        static void StringLights(Canvas c, int t)
        {
            for (int s = 0; s < 2; s++)
            {
                double x0 = s == 0 ? 222 : 300, x1 = s == 0 ? 300 : 384, y0 = s == 0 ? 168 : 178, y1 = 178;
                for (int i = 0; i <= 80; i++)
                {
                    double u = i / 80.0, x = x0 + (x1 - x0) * u, y = y0 + (y1 - y0) * u + Math.Sin(u * Math.PI) * 13 + Math.Sin(t * 0.05 + u * 5) * 0.8;
                    c.Set((int)x, (int)y, 0x2C2440);
                    if (i % 10 != 5) continue;
                    c.Box((int)x, (int)y + 1, 2, 2, 0xFFE6A8);
                    c.Glow(x + 0.5, y + 2, 9, 0xFFB450, 0.42 + 0.08 * Math.Sin(t * 0.07 + i));
                }
            }
            c.Line(300, 178, 300, 226, 0x2C2440);
        }

        static void Cat(Canvas c, int x, int foot, int t)
        {
            string[] cat = { ".#...#...", ".#####...", ".#####...", ".######..", "..######.", "..#######", "..#######", "..#######" };
            for (int j = 0; j < cat.Length; j++) for (int i = 0; i < 9; i++) if (cat[j][i] == '#') c.Set(x + i, foot - 7 + j, i < 2 ? 0x6A4A68 : 0x1C1630);
            if (t % 130 > 4) { c.Set(x + 2, foot - 5, 0xF6D860); c.Set(x + 4, foot - 5, 0xF6D860); }
            for (int j = 0; j < 11; j++) c.Set(x + 9 + (int)Math.Round(Math.Sin(t * 0.06 + j * 0.3) * j * 0.24), foot + j, 0x1C1630); // tail over the wall
        }
    }
}
