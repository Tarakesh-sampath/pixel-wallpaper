using System;

namespace PixelDesk
{
    /// <summary>Tea hills at dusk: drifting mist, and a small train crossing a stone viaduct.</summary>
    sealed class TeaHills : Scene
    {
        const int SunX = 338, SunY = 82, Track = 166;
        const byte Sky = 1, Far = 2, Bridge = 6, Train = 7, Middle = 8, Near = 10, Front = 12;
        static readonly int[] sky = { 0x2B2350, 0x3F2C66, 0x5F3A7C, 0x8A4A86, 0xB95F84, 0xE07F78, 0xF5A671, 0xFCCB82 };
        static readonly int[] backTea = { 0x2C3F55, 0x37545C, 0x4A6E62, 0x6B8A68, 0x9AA66F };
        static readonly int[] midTea = { 0x16293C, 0x1F3D45, 0x2C574E, 0x447556, 0x769560, 0xB8B26E };
        static readonly int[] nearTea = { 0x0C1628, 0x122536, 0x1A3A42, 0x28544A, 0x477450, 0x86985A };
        static readonly CloudStrip clouds = new CloudStrip(66, 70, 0.52, 11);

        public override string Name { get { return "Tea hills"; } }
        public override bool Spans { get { return true; } }

        static double BackTop(double x) { return 158 - 26 * Math.Exp(-Math.Pow((x - 95) / 80, 2)) - 18 * Math.Exp(-Math.Pow((x - 420) / 70, 2)) + 3 * Math.Sin(x * 0.05); }
        static double MidTop(double x) { return 214 - 58 * Math.Exp(-Math.Pow((x - 20) / 95, 2)) - 52 * Math.Exp(-Math.Pow((x - 470) / 105, 2)) - 10 * Math.Exp(-Math.Pow((x - 230) / 50, 2)); }
        static double NearTop(double x) { return 250 - 38 * Math.Exp(-Math.Pow((x - 350) / 120, 2)) - 14 * Math.Exp(-Math.Pow((x - 60) / 90, 2)); }

        static double Mid(Canvas c, double x) { return MidTop(Kit.Fold(c, x)); }
        static int HutX(int screen) { return screen == 0 ? 82 : screen * Canvas.W + 300; }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = Sky;
            for (int y = 0; y < Canvas.H; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    double warm = Math.Exp(-Math.Pow((x - SunX) / 190.0, 2)) * 0.16;
                    c.Set(x, y, Canvas.Tone(sky, Math.Pow(y / 134.0, 1.15) * 0.86 + warm * y / 134.0, x, y));
                }
            c.Glow(SunX, SunY, 74, 0xFF9A50, 0.5);
            c.Disc(SunX, SunY, 13, 0xFFE7A8);
            c.Disc(SunX - 1, SunY - 2, 10, 0xFFF6D2);

            c.Layer = Far;
            Kit.Range(c, 1, 118, 90, 54, 200, 0xA8638A, 0xD08487);
            Kit.Range(c, 2, 134, 64, 46, 200, 0x70487E, 0xA2688A);
            Kit.Range(c, 3, 146, 48, 34, 200, 0x493B6C, 0x79567F);
            c.Layer = 4;
            Tea(c, x => BackTop(Kit.Fold(c, x)), 215, 0.95, 5, backTea, 1);
            Viaduct(c);
            c.Layer = Middle;
            Tea(c, x => Mid(c, x), 270, 0.72, 8, midTea, 2);
            for (int s = 0; s < screens; s++)
            {
                Hut(c, HutX(s), (int)Mid(c, HutX(s)) + 12);
                foreach (int x in new[] { 8, 30, 47, 446, 461 }) SilverOak(c, (int)Kit.Place(s, x), (int)MidTop(x) + 6, 30 + x % 9, 0x14243A, 0x2B4650);
            }
            c.Layer = Near;
            Tea(c, x => NearTop(Kit.Fold(c, x)), 270, 0.55, 12, nearTea, 3);
            c.Layer = Front;
            for (int s = 0; s < screens; s++)
            {
                SilverOak(c, (int)Kit.Place(s, 408), 262, 92 - s * 14, 0x0A1224, 0x1B3140);
                SilverOak(c, (int)Kit.Place(s, 437), 270, 74 + s * 9, 0x0A1224, 0x1B3140);
                SilverOak(c, (int)Kit.Place(s, 14), 270, 58, 0x0A1224, 0x1B3140);
            }
        }

        /// <summary>Rows of round tea bushes that follow the hill and get larger towards the viewer.</summary>
        static void Tea(Canvas c, Func<double, double> top, int bottom, double rows, double bush, int[] ramp, int seed)
        {
            for (int x = 0; x < c.Width; x++)
            {
                double ridge = top(x), side = (top(x + 4) - top(x - 4)) * 0.045 * Math.Sign(x - SunX + 0.5);
                for (int y = (int)ridge; y < bottom; y++)
                {
                    double depth = y - ridge, bend = 5 * Math.Sin(x * 0.017 + seed * 2) * Math.Min(1, depth / 30);
                    double q = Math.Pow(Math.Max(0, depth + bend + 4), 0.82) * rows * 0.36, row = Math.Floor(q), f = q - row;
                    double along = x / bush + Canvas.Hash((int)row, seed) * 3, round = Math.Abs(Math.Sin(along * Math.PI));
                    double v = 0.66 - f * 0.62 + side - depth * 0.0022;
                    if (f < 0.42 * (1 - round)) v = 0.06;                       // dark gap between bushes
                    if (depth < 3) v += 0.3;                                    // last sun along the ridge
                    v += (Canvas.Hash(x, y + seed * 300) - 0.5) * 0.14;         // leaves
                    c.Set(x, y, Canvas.Tone(ramp, v, x, y));
                }
            }
        }

        static void Viaduct(Canvas c)
        {
            c.Layer = Bridge;
            for (int x = 0; x < c.Width; x++)
                for (int y = Track; y < 226; y++)
                {
                    int u = (x + 6) % 34 - 17; // each arch is 34 wide, with a 6-wide pier
                    int spring = Track + 20, half = 13;
                    bool hole = Math.Abs(u) <= half && y > spring - Math.Sqrt(half * half - u * u);
                    if (hole) continue;
                    double v = y < Track + 2 ? 0.95 : 0.55 - (y - Track) * 0.006 + (u > half ? 0.25 : 0) - (Math.Abs(u) == half + 1 && u < 0 ? 0.2 : 0);
                    if (y > Track + 3 && ((y - Track) % 5 == 0 || (x + (y - Track) / 5 % 2 * 4) % 8 == 0)) v -= 0.17; // stone joints
                    c.Set(x, y, Canvas.Tone(new[] { 0x2B2444, 0x46385C, 0x6B4F6C, 0x9A6C78, 0xD3947F }, v, x, y));
                }
        }

        static void SilverOak(Canvas c, int x, int foot, int height, int dark, int light)
        {
            for (int j = 0; j < height; j++)
            {
                double up = (double)j / height;
                c.Set(x, foot - j, dark);
                if (height > 50) c.Set(x + 1, foot - j, up < 0.5 ? light : dark);
                if (up < 0.25) continue;
                double reach = height * 0.15 * Math.Sin((up - 0.2) * 3.6) * (0.55 + 0.45 * Math.Abs(Math.Sin(j * 0.62)));
                for (int i = (int)-reach; i <= reach; i++)
                    if (Canvas.Hash(x + i, j) > 0.16 + 0.4 * Math.Abs(i) / (reach + 1)) c.Set(x + i, foot - j, i > reach * 0.3 && Canvas.Hash(i, j + x) > 0.45 ? light : dark);
            }
        }

        static void Hut(Canvas c, int x, int y)
        {
            c.Box(x, y - 10, 22, 11, 0x4A3550); c.Box(x, y - 10, 5, 11, 0x35274A);
            for (int j = 0; j < 7; j++) c.Box(x - 3 + j, y - 11 - j, 28 - 2 * j, 1, j == 0 ? 0x5C2F45 : j % 2 == 0 ? 0xB0564E : 0x94464C);
            c.Box(x + 8, y - 7, 4, 4, 0xFFD277); c.Box(x + 15, y - 7, 4, 8, 0x2A1E36);
            c.Set(x + 10, y - 6, 0xB98142);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Sky;
            clouds.Draw(c, 18, t * 0.09, 0xF09A88, 0x9A5688, 0.62);
            for (int i = 0; i < 40 * Kit.Screens(c); i++)
            {
                int x = (int)(Canvas.Hash(i, 1) * c.Width), y = (int)(Canvas.Hash(i, 2) * 48);
                c.Add(x, y, 0xFFE8FF, (0.35 + 0.3 * Math.Sin(t * 0.05 + i * 2.4)) * (1 - y / 52.0));
            }
            Birds(c, t);
            Mist(c, t, Far, 128, 34, 0xE0A09C, 0.5, 0.05, 3);
            RunTrain(c, t);
            Mist(c, t, Train, 176, 44, 0xB98AA6, 0.55, 0.11, 8);
            c.Layer = Middle;
            for (int s = 0; s < Kit.Screens(c); s++)
            {
                int hut = HutX(s);
                double top = Mid(c, hut);
                c.Glow(hut + 10, top + 7, 15, 0xFFB050, 0.34 + 0.04 * Math.Sin(t * 0.2));
                for (int k = 0; k < 4; k++) // cooking smoke
                {
                    double age = (t * 0.25 + k * 12) % 48;
                    c.Glow(hut + 16 + Math.Sin(age * 0.12 + k) * 2 + age * 0.15, top - 6 - age * 0.6, 2 + age * 0.07, 0xC8A0B4, 0.42 * (1 - age / 48));
                }
            }
            Mist(c, t, Middle, 222, 36, 0x7C789C, 0.36, 0.17, 5);
            Fireflies(c, t);
        }

        static void Mist(Canvas c, int t, byte layer, int top, int height, int rgb, double strength, double speed, int seed)
        {
            c.Layer = layer;
            for (int y = 0; y < height; y++)
            {
                double band = Math.Sin(Math.PI * (y + 0.5) / height);
                NoiseRow wide = new NoiseRow(y * 0.075 + seed), fine = new NoiseRow(y * 0.15 + seed);
                for (int x = 0; x < c.Width; x++)
                {
                    if (!c.Shows(x, top + y)) continue;
                    double n = wide.At((x + t * speed) * 0.013 + seed) * 0.7 + fine.At((x + t * speed * 1.6) * 0.036) * 0.3;
                    double a = (n - 0.36) * 2.1 * band;
                    if (a > 0) c.Blend(x, top + y, rgb, Canvas.Steps(Math.Min(1, a), 4, x, y) * strength);
                }
            }
        }

        static void RunTrain(Canvas c, int t)
        {
            const int Car = 25, Cars = 4;
            double at = t * 0.42 % (c.Width + 420) - 40;
            int nose = (int)at, y = Track - 1;
            if (nose - Car * (Cars + 1) > c.Width) return;
            c.Layer = Train;
            for (int k = 1; k <= Cars; k++)
            {
                int x = nose - k * Car - 2;
                c.Box(x, y - 11, Car - 2, 9, 0x2F5D86); c.Box(x, y - 11, Car - 2, 1, 0x8A7FA0); c.Box(x - 0, y - 12, Car - 2, 1, 0x4A3E63);
                c.Box(x, y - 5, Car - 2, 1, 0xE8C9A0); c.Box(x, y - 3, Car - 2, 1, 0x1D3553);
                for (int w = 2; w < Car - 5; w += 5) { c.Box(x + w, y - 9, 3, 3, 0xFFDC8C); c.Set(x + w, y - 9, 0xFFF3C8); }
                c.Box(x + 3, y - 2, 4, 2, 0x17172B); c.Box(x + Car - 9, y - 2, 4, 2, 0x17172B); c.Box(x + Car - 2, y - 4, 2, 1, 0x17172B);
                for (int i = 0; i < Car - 2; i++) c.Add(x + i, y + 1, 0xFFB860, 0.28);
            }
            int e = nose - Car + 1;
            c.Box(e, y - 12, 8, 10, 0x274F74); c.Box(e - 1, y - 13, 10, 1, 0x4A3E63); c.Box(e + 2, y - 10, 4, 3, 0xFFDC8C);
            c.Box(e + 8, y - 9, 13, 7, 0x1E3350); c.Box(e + 8, y - 9, 13, 1, 0x6F6C93); c.Box(e + 16, y - 13, 3, 4, 0x17172B); c.Box(e + 11, y - 11, 2, 2, 0xC79A5A);
            c.Box(e + 21, y - 8, 1, 5, 0x17172B); c.Box(e + 2, y - 2, 4, 2, 0x17172B); c.Box(e + 9, y - 2, 4, 2, 0x17172B); c.Box(e + 15, y - 2, 4, 2, 0x17172B);
            c.Set(e + 22, y - 7, 0xFFF3C8); c.Glow(e + 25, y - 6, 11, 0xFFD890, 0.6);
            for (int k = 0; k < 9; k++) // steam trails behind the chimney
            {
                double age = (t * 0.5 + k * 6) % 54;
                c.Glow(e + 17 - age * 1.0, y - 15 - age * 0.34 + Math.Sin(age * 0.2 + k), 2.5 + age * 0.14, 0xF0C8C8, 0.55 * (1 - age / 54));
            }
        }

        static void Birds(Canvas c, int t)
        {
            for (int k = 0; k < 6; k++)
            {
                double x = (t * 0.33 + k * 9 + (k % 2) * 4) % (c.Width + 280) - 60, y = 66 + Math.Abs(k - 2) * 4 + Math.Sin(t * 0.03 + k) * 2;
                int wing = (t / 4 + k) % 4 < 2 ? -1 : 1;
                c.Set((int)x, (int)y, 0x3A2850); c.Set((int)x - 1, (int)y + wing, 0x3A2850); c.Set((int)x + 1, (int)y + wing, 0x3A2850);
            }
        }

        static void Fireflies(Canvas c, int t)
        {
            c.Layer = Front;
            for (int k = 0; k < 14 * Kit.Screens(c); k++)
            {
                double on = Math.Sin(t * 0.045 + k * 1.9);
                if (on < 0.35) continue;
                double x = k / 14 * Canvas.W + 120 + Canvas.Hash(k, 5) * 270 + Math.Sin(t * 0.018 + k * 3) * 9, y = 218 + Canvas.Hash(k, 6) * 44 + Math.Cos(t * 0.023 + k) * 5;
                c.Glow(x, y, 4, 0xC8E070, (on - 0.35) * 0.8);
                c.Blend((int)x, (int)y, 0xF6FFC0, on);
            }
        }
    }
}
