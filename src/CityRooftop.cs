using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>A city seen from a rooftop in the evening: slow clouds, blinking windows, washing in the wind.</summary>
    sealed class CityRooftop : Scene
    {
        struct Window { public int X, Y, W, H, Off; }

        const byte Sky = 1, Skyline = 6, Roof = 12;
        static readonly int[] sky = { 0x12163E, 0x1A1E4C, 0x2A2660, 0x3E3678, 0x50508E, 0x80609C, 0xB87AA0, 0xE49A98, 0xF6C29A, 0xFFDDA6 };
        static readonly int[] glass = { 0xFFD27A, 0xFFE6AE, 0xF7AE62, 0xBFE4E8 };
        static readonly int[] cloth = { 0xE07A6A, 0xF2E6D0, 0x5AA0A8, 0xF0B860, 0xB888C0 };
        static readonly CloudStrip high = new CloudStrip(70, 96, 0.5, 51), low = new CloudStrip(54, 60, 0.42, 77), evening = new CloudStrip(88, 66, 0.46, 15);
        readonly List<Window> windows = new List<Window>();
        readonly List<int[]> beacons = new List<int[]>();

        public override string Name { get { return "City rooftop"; } }
        public override bool Large { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            windows.Clear();
            beacons.Clear();
            c.Layer = Sky;
            c.Down = Canvas.H;
            for (int y = -Canvas.H; y < Canvas.H; y++) for (int x = c.From; x < c.To; x++) c.Set(x, y, Canvas.Tone(sky, Math.Pow((y + Canvas.H) / 442.0, 1.9), x, y + Canvas.H));
            c.Glow(96, 168, 130, 0xFF9A60, 0.34);
            c.Layer = 2;
            Mast(c, 1034, 176);
            Row(c, 1, 178, 11, 20, 26, 74, 0x9C84A8, 0xC49CA8, 0.12);
            c.Layer = 3;
            Row(c, 2, 196, 16, 28, 30, 92, 0x66608E, 0x8A7A9C, 0.3);
            c.Layer = Skyline;
            Row(c, 3, 232, 24, 44, 34, 84, 0x343A66, 0x4E4C78, 0.42);
            c.Layer = Skyline + 1;
            for (int k = 0; k < 19; k++) Kit.Leaves(c, 20 + k * 78 + Canvas.Hash(k, 61) * 30, 226, 34 + Canvas.Hash(k, 62) * 26, 11 + Canvas.Hash(k, 63) * 10, 0x1A2448, 0x25385A, 0x3A5468, 60 + k, 0); // tree tops below the wall
            c.Layer = Roof;
            Rooftop(c);
            c.Layer = Roof + 1;
            Kit.Leaves(c, 14, 240, 62, 34, 0x18203C, 0x28484C, 0x447058, 81, 0xF4E8E8); Kit.Leaves(c, 104, 190, 13, 32, 0x18203C, 0x28484C, 0x447058, 82, 0xF4E8E8); Kit.Leaves(c, 1424, 232, 74, 42, 0x18203C, 0x28484C, 0x447058, 83, 0xF4E8E8); Kit.Leaves(c, 1372, 258, 40, 18, 0x18203C, 0x28484C, 0x447058, 84, 0xF4E8E8); // jasmine
        }

        void Row(Canvas c, int depth, int foot, int minW, int maxW, int minH, int maxH, int body, int light, double lit)
        {
            int x = -(int)(Canvas.Hash(depth, 1) * 14);
            for (int k = 0; x < c.Width; k++)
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
            for (int x = c.From; x < c.To; x++)
                for (int y = 226; y < Canvas.H; y++)
                {
                    int rgb;
                    if (y < 230) rgb = y == 226 ? 0xD89A8C : 0x8A5C70;
                    else if (y < 250) rgb = (y - 230) % 5 == 4 || (x + (y - 230) / 5 % 2 * 6) % 12 == 0 ? 0x33244A : Canvas.Hash(x / 12 + (y - 230) / 5 * 90, 7) > 0.6 ? 0x6E4860 : 0x5C3C58;
                    else rgb = Canvas.Tone(new[] { 0x1C1A38, 0x282344, 0x383052 }, 0.75 - (y - 250) * 0.03 + (Canvas.Hash(x, y) - 0.5) * 0.3, x, y);
                    c.Set(x, y, rgb);
                }
            // stair room with a lit doorway
            c.Box(96, 178, 74, 74, 0x4A3858); c.Box(96, 178, 4, 74, 0x8E6478); c.Box(91, 173, 84, 5, 0x33284C); c.Box(91, 173, 84, 1, 0xB07C84);
            c.Box(136, 206, 20, 46, 0x241C38); c.Box(138, 208, 16, 44, 0xE89C58); c.Box(138, 208, 5, 44, 0xFFD084); c.Box(108, 194, 15, 13, 0x241C38); c.Box(109, 195, 13, 11, 0xFFC870); c.Box(115, 195, 1, 11, 0x241C38);
            for (int i = 0; i < 26; i++) c.Box(138 - i / 2, 252 + i / 2, 16 + i, 1, Canvas.Mix(0x282344, 0xE89C58, 0.42 - i * 0.016)); // light on the floor
            // round black water tank
            c.Box(110, 141, 40, 32, 0x1E1C34); c.Box(110, 141, 5, 32, 0x5A5272); c.Box(115, 141, 3, 32, 0x34304C); c.Box(114, 137, 32, 4, 0x2A2742); c.Box(124, 134, 12, 3, 0x1E1C34);
            for (int y = 147; y < 172; y += 7) c.Box(110, y, 40, 1, 0x12122A);
            // air conditioner, antenna, plants, chair
            Cooler(c, 196);
            Antenna(c, 484);
            Pot(c, 184, 226, 1); Pot(c, 204, 226, 0); Pot(c, 440, 226, 2); Leaves2(c);
            c.Box(398, 238, 18, 2, 0x9A6A5C); c.Box(398, 240, 2, 14, 0x5A3C48); c.Box(414, 222, 2, 32, 0x5A3C48); c.Box(412, 224, 3, 12, 0x9A6A5C);
            c.Line(260, 168, 260, 252, 0x2C2440); c.Line(370, 168, 370, 252, 0x2C2440); // clothes posts
            for (int s = 1; s < Kit.Screens(c); s++) // the next roofs: a tank on legs, plants, and more washing
            {
                int o = s * Canvas.W;
                c.Box(o, 222, 5, 48, 0x4A3858); c.Box(o, 220, 5, 2, 0xB07C84);
                Pot(c, o + 128, 226, 2); Pot(c, o + 148, 226, 0); Pot(c, o + 430, 226, 1); Pot(c, o + 450, 226, 2);
                foreach (int x in new[] { 196, 236 }) c.Box(o + x, 196, 3, 58, 0x241C38);
                c.Line(o + 198, 200, o + 236, 224, 0x241C38); c.Line(o + 236, 200, o + 198, 224, 0x241C38);
                c.Box(o + 190, 193, 55, 4, 0x33284C); c.Box(o + 196, 158, 43, 35, 0x6A4A68); c.Box(o + 196, 158, 6, 35, 0xB07C84); c.Box(o + 228, 158, 11, 35, 0x443256); c.Box(o + 192, 154, 51, 4, 0x33284C); c.Box(o + 206, 151, 23, 3, 0x33284C);
                for (int y = 166; y < 192; y += 8) c.Box(o + 196, y, 43, 1, 0x33284C);
                Cooler(c, o + 262); Antenna(c, o + 414);
                c.Line(o + 296, 168, o + 296, 252, 0x2C2440); c.Line(o + 406, 168, o + 406, 252, 0x2C2440);
            }
        }

        static void Leaves2(Canvas c) { for (int k = 0; k < 12; k++) for (int j = 0; j < 7 + k * 5 % 13; j++) c.Box(228 + k * 2 - 4, 226 + j, 2, 1, (j + k) % 3 == 0 ? 0x5C9468 : 0x2C5850); } // ivy over the wall

        /// <summary>A radio mast far away, above the houses.</summary>
        void Mast(Canvas c, int x, int foot)
        {
            for (int j = 0; j < 112; j++) { int w = j > 84 ? 0 : (int)(11 * Math.Pow(1 - j / 88.0, 1.7)) + 1; c.Set(x - w, foot - j, 0x7C6C9C); c.Set(x + w, foot - j, 0x7C6C9C); if (j % 7 == 0) c.Box(x - w, foot - j, w * 2, 1, 0x7C6C9C); else if (w > 1) c.Set(x - w + j % 7 * 2 * w / 7, foot - j, 0x7C6C9C); }
            beacons.Add(new[] { x, foot - 112, (int)c.Layer, 7 });
        }

        static void Cooler(Canvas c, int x)
        {
            c.Box(x, 236, 27, 17, 0x8C8AA0); c.Box(x, 236, 27, 1, 0xD0C4C8); c.Box(x, 252, 27, 2, 0x1C1A38); c.Disc(x + 13, 244, 6, 0x34304C);
        }

        static void Fan(Canvas c, int x, int t)
        {
            int turn = t / 2 % 3;
            for (int k = 0; k < 3; k++) { double a = (k * 2 + turn * 0.7) * Math.PI / 3; c.Line(x, 244, x + Math.Cos(a) * 5, 244 + Math.Sin(a) * 5, 0x8C8AA0); }
        }

        static void Antenna(Canvas c, int x)
        {
            c.Line(x, 226, x, 168, 0x241C38); for (int k = 0; k < 5; k++) c.Line(x - 14 + k, 171 + k * 5, x + 14 - k, 171 + k * 5, 0x241C38);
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
            c.Layer = Sky; c.Down = 0; Kit.ShootingStar(c, t, 91); evening.Draw(c, 24, t * 0.05, 0xA45C9C, 0x34285E, 0.62); evening.Draw(c, 120, 420 + t * 0.07, 0xD87894, 0x54386E, 0.68); evening.Draw(c, 205, 760 + t * 0.09, 0xFF9C8C, 0x7C4A84, 0.68); c.Down = Canvas.H; still.Down = Canvas.H;
            high.Draw(c, 14, t * 0.05, 0xF0A0A0, 0x8A609C, 0.55);
            low.Draw(c, 78, t * 0.12, 0xFFC4A8, 0xA880A4, 0.62);
            for (int i = 0; i < 100 * Kit.Screens(c); i++)
            {
                int x = (int)(Canvas.Hash(i, 41) * c.Width), y = (int)(Canvas.Hash(i, 42) * 330) - Canvas.H;
                c.Add(x, y, 0xE0E8FF, (0.3 + 0.25 * Math.Sin(t * 0.06 + i * 2.1)) * Math.Min(1, 1 - y / 64.0));
            }
            Plane(c, t + 1500);
            for (int k = 0; k < 8; k++) Kit.Bird(c, (300 + t * 0.34 + k * 12 + k % 3 * 5) % (c.Width + 300) - 60, 92 + Math.Abs(k - 4) * 4 + Math.Sin(t * 0.03 + k) * 2, (t / 4 + k) % 4 < 2, 0x2A2450);
            Lights(c, t);
            c.Layer = Roof;
            Washing(c, 260, t);
            StringLights(c, 176, 260, 176, 168, t); StringLights(c, 370, 415, 168, 176, t);
            StringLights(c, 415, 460, 176, 176, t);
            c.Line(415, 176, 415, 226, 0x2C2440);
            for (int s = 1; s < Kit.Screens(c); s++)
            {
                int o = s * Canvas.W;
                Washing(c, o + 296, t + 37);
                for (int k = 0; k < 3; k++) { StringLights(c, o - 20 + k * 72, o + 52 + k * 72, k == 0 ? 176 : 180, 180, t + k * 9); if (k < 2) c.Line(o + 52 + k * 72, 180, o + 52 + k * 72, 226, 0x2C2440); }
                Fan(c, o + 275, t);
            }
            Cat(c, 574, 225, t);
            c.Glow(146, 228, 30, 0xFFA850, 0.2);
            Fan(c, 209, t);
        }

        void Lights(Canvas c, int t)
        {
            for (int k = 0; k < 46 * Kit.Screens(c); k++) // each slot changes one window every 6 to 20 seconds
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
            double x = c.Width + 40 - t * 0.5 % (c.Width + 620), y = -60 + x * 0.05;
            c.Set((int)x, (int)y, 0xE8E0F0); c.Set((int)x + 1, (int)y, 0xB8B4D0);
            if (t % 24 < 4) c.Glow(x, y, 4, 0xFF5048, 0.9);
        }

        static void Washing(Canvas c, int from, int t)
        {
            for (int x = from; x <= from + 110; x++) c.Set(x, 171 + (int)(Math.Sin((x - from) * Math.PI / 110) * 6), 0xD8C8D0);
            for (int k = 0; k < 5; k++)
            {
                int left = from + 7 + k * 20, w = k % 2 == 0 ? 15 : 12, h = 22 + k * 7 % 12;
                for (int i = 0; i < w; i++)
                {
                    int top = 172 + (int)(Math.Sin((left + i - from) * Math.PI / 110) * 6);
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

        static void StringLights(Canvas c, double x0, double x1, double y0, double y1, int t)
        {
            for (int i = 0; i <= 80; i++)
            {
                double u = i / 80.0, x = x0 + (x1 - x0) * u, y = y0 + (y1 - y0) * u + Math.Sin(u * Math.PI) * 13 + Math.Sin(t * 0.05 + u * 5) * 0.8;
                c.Set((int)x, (int)y, 0x2C2440);
                if (i % 10 != 5) continue;
                c.Box((int)x, (int)y + 1, 2, 2, 0xFFE6A8);
                c.Glow(x + 0.5, y + 2, 9, 0xFFB450, 0.42 + 0.08 * Math.Sin(t * 0.07 + i));
            }
        }

        static void Cat(Canvas c, int x, int foot, int t)
        {
            string[] cat = { ".#...#...", ".#####...", ".#####...", ".######..", "..######.", "..#######", "..#######", "..#######" };
            for (int j = 0; j < cat.Length; j++) for (int i = 0; i < 9; i++) if (cat[j][i] == '#') c.Set(x + i, foot - 7 + j, i < 2 || j == 1 ? 0xF4B470 : (i + j * 2) % 5 == 0 ? 0x9C5434 : 0xD8823E);
            if (t % 130 > 4) { c.Set(x + 2, foot - 5, 0x2A1A28); c.Set(x + 4, foot - 5, 0x2A1A28); }
            for (int j = 0; j < 11; j++) c.Set(x + 9 + (int)Math.Round(Math.Sin(t * 0.06 + j * 0.3) * j * 0.24), foot + j, j > 8 ? 0xF4B470 : 0xC07038); // tail over the wall
        }
    }
}
