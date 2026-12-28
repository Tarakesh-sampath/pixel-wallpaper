using System;

namespace PixelDesk
{
    /// <summary>Palm backwaters on a clear afternoon, with a thatched houseboat drifting past.</summary>
    sealed class Backwaters : Scene
    {
        const int Water = 156;
        const byte Sky = 1, Bank = 4, River = 5, Boat = 7, Near = 12;
        static readonly int[] sky = { 0x3E86C0, 0x5CA2D0, 0x82BCDC, 0xAED6E2, 0xD8ECE0, 0xF4F0D0 };
        static readonly CloudStrip clouds = new CloudStrip(80, 74, 0.5, 91);

        public override string Name { get { return "Palm backwaters"; } }
        public override bool Spans { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = Sky;
            Kit.Sky(c, sky, 150, 1);
            c.Layer = 2;
            Kit.Range(c, 8, 148, 80, 30, Water, 0x7CA8B8, 0xBCD8D0);
            c.Layer = 3;
            Trees(c, 140, 0x5C9490, 0x78AC9C, 0xA4C8A8, 31, 14, 9);
            c.Layer = Bank;
            for (int x = 0; x < c.Width; x++)
            {
                double edge = 143 + 5 * Math.Sin(x * 0.021) + Canvas.Noise(x * 0.11, 4) * 5;
                for (int y = (int)edge; y < Water; y++) c.Set(x, y, y > Water - 3 ? 0x6E5A48 : Canvas.Tone(new[] { 0x2C6450, 0x3C7C58, 0x5C9C60, 0x94BC68 }, 0.8 - (y - edge) * 0.05 + (Canvas.Hash(x, y) - 0.5) * 0.35, x, y));
            }
            for (int k = 0; k <= c.Width / 39; k++) Kit.Palm(c, k * 39 + Canvas.Hash(k, 21) * 22 - 6, 152, 40 + (int)(Canvas.Hash(k, 22) * 26), Canvas.Hash(k, 23) * 22 - 11, 17 + Canvas.Hash(k, 24) * 4, 0, 0x1E5048, 0x347858, 0x84B45C);
            House(c, 112); House(c, 356);
            for (int s = 1; s < screens; s++) { House(c, s * Canvas.W + 176); House(c, s * Canvas.W + 226); }
            c.Layer = River;
            for (int y = Water; y < Canvas.H; y++) for (int x = 0; x < c.Width; x++) c.Set(x, y, 0x4090A0);
            c.Layer = Near;
            for (int x = 0; x < c.Width; x++)
            {
                double at = Kit.Fold(c, x), edge = 270 - 40 * Math.Exp(-Math.Pow(at / 74.0, 2)) - 30 * Math.Exp(-Math.Pow((480 - at) / 58.0, 2)) + Canvas.Noise(x * 0.2, 1) * 4;
                for (int y = (int)edge; y < Canvas.H; y++) c.Set(x, y, Canvas.Tone(new[] { 0x143C3C, 0x1E5444, 0x34744C, 0x6CA050 }, 0.85 - (y - edge) * 0.03 + (Canvas.Hash(x, y) - 0.5) * 0.45, x, y));
            }
        }

        static void Trees(Canvas c, int foot, int dark, int mid, int light, int count, int height, double size)
        {
            for (int x = 0; x < c.Width; x++) for (int y = foot - 6 - (int)(Canvas.Noise(x * 0.09, 7) * 9); y < Water; y++) c.Set(x, y, Canvas.Hash(x, y) > 0.8 ? mid : dark);
            for (int k = 0; k < count * Kit.Screens(c); k++) Kit.Palm(c, k * 480.0 / count + Canvas.Hash(k, 31) * 9, foot, height + (int)(Canvas.Hash(k, 32) * 15), Canvas.Hash(k, 33) * 8 - 4, size, 0, dark, mid, light);
        }

        static void House(Canvas c, int x)
        {
            c.Box(x, 137, 30, 14, 0xF0DCB8); c.Box(x + 24, 137, 6, 14, 0xC0A898); c.Box(x + 5, 141, 5, 5, 0x3C6878); c.Box(x + 14, 140, 5, 11, 0x7C4C3C);
            for (int j = 0; j < 9; j++) c.Box(x - 4 + j, 136 - j, 38 - 2 * j, 1, j % 2 == 0 ? 0xC8603C : 0xA84C38);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Sky;
            clouds.Draw(c, 12, t * 0.1, 0xFFFDF0, 0xB8D0E0, 0.85);
            for (int k = 0; k < 5; k++) Kit.Bird(c, c.Width + 60 - (t * 0.4 + k * 10) % (c.Width + 420), 60 + Math.Abs(k - 2) * 4 + Math.Sin(t * 0.04 + k) * 2, (t / 4 + k) % 4 < 2, 0xF8FCF8);
            c.Layer = River;
            Kit.Mirror(c, still, t, Water, 1.3, 0x2A7C90, 0xD0F0E4, 0.24, 0.56, 0.85);
            for (int k = 0; k < 60 * Kit.Screens(c); k++) // sun sparkles
            {
                int turn = (t + k * 11) / 26, y = 160 + (int)(Canvas.Hash(k, turn) * 100);
                double on = Math.Sin(((t + k * 11) % 26) / 26.0 * Math.PI);
                int x = (int)(Canvas.Hash(turn, k + 7) * c.Width);
                for (int i = 0; i < 2 + (y - 156) / 24; i++) c.Blend(x + i, y, 0xFFFFF0, on * 0.75);
            }
            Houseboat(c, c.Width + 40 - (int)(t * 0.22 % (c.Width + 220)), 204, t);
            c.Layer = Near;
            double wind = Math.Sin(t * 0.045) * 2.6 + Math.Sin(t * 0.019) * 1.6;
            for (int s = 0; s < Kit.Screens(c); s++)
            {
                int turn = s % 2 == 0 ? 1 : -1;
                Kit.Palm(c, Kit.Place(s, 34), 244, 158, 54 * turn, 52, wind, 0x0E3438, 0x1C5444, 0x5C9448);
                Kit.Palm(c, Kit.Place(s, 8), 246, 108, 20 * turn, 44, wind * 0.8, 0x0E3438, 0x1C5444, 0x5C9448);
                Kit.Palm(c, Kit.Place(s, 462), 252, 140 - s * 24, -40 * turn, 48, wind, 0x0E3438, 0x1C5444, 0x5C9448);
            }
            for (int s = 0; s < Kit.Screens(c); s++) for (int k = 0; k < 40; k++) // reeds
            {
                double x = Kit.Place(s, k < 24 ? k * 4.1 : 414 + (k - 24) * 4.3), h = 12 + Canvas.Hash(k, 51) * 18;
                for (int j = 0; j < h; j++) c.Set((int)(x + wind * j * j / (h * h) * 1.5 + (Canvas.Hash(k, 52) - 0.5) * j * 0.4), 266 - (k < 24 ? 24 - k : k - 24) / 2 - j, j > h - 4 ? 0x9CC060 : 0x2C6848);
            }
        }

        static void Houseboat(Canvas c, int x, int y, int t)
        {
            c.Layer = Boat;
            int line = y + (int)Math.Round(Math.Sin(t * 0.04) * 1.2);
            for (int i = -58; i <= 60; i++)
            {
                double u = i / 59.0;
                int deck = line - 9 - (int)(Math.Pow(Math.Abs(u), 4) * 13), roof = line - 19 - (int)(Math.Sqrt(Math.Max(0, 1 - Math.Pow((i + 2) / 47.0, 2))) * 19);
                for (int yy = deck; yy <= line - (int)(Math.Pow(Math.Abs(u), 3) * 6); yy++) Spot(c, x + i, yy, line, yy == deck ? 0xB88858 : yy > line - 2 ? 0x2A1E20 : (yy - deck) % 4 == 3 ? 0x4A2E28 : 0x6C4434, t);
                if (Math.Abs(i + 2) > 46) continue;
                for (int yy = roof; yy < line - 9; yy++)
                {
                    int rgb = yy < line - 20 ? (yy < roof + 2 ? 0xF0D088 : (i + yy / 3) % 7 == 0 ? 0x8C6440 : (yy + i / 5) % 3 == 0 ? 0xB48C54 : 0xD0A868) : yy < line - 18 ? 0x7C5438 : i % 13 == 0 ? 0xA87C4C : i > 22 ? 0x3C4C4C : (i + 60) % 13 < 9 && yy > line - 17 && yy < line - 11 ? 0x4C6C70 : 0xC89C64;
                    if (i > 30 && yy < line - 20) rgb = Canvas.Mix(rgb, 0x5C4038, 0.3);
                    Spot(c, x + i, yy, line, rgb, t);
                }
            }
            for (int j = 0; j < 10; j++) Spot(c, x + 52 + (j < 6 ? 0 : 1), line - 15 - j, line, j > 6 ? 0x7C4C3C : 0xF0E8D8, t); // boatman
            c.Line(x + 56, line - 28, x + 64, line + 8, 0x8C6440);
            for (int k = 0; k < 20; k++) c.Blend(x + 60 + k + (int)(Math.Sin(t * 0.1 + k) * 2), line + 1 + k / 7, 0xE8FCF4, 0.6 * (1 - k / 20.0)); // wake
        }

        static void Spot(Canvas c, int x, int y, int line, int rgb, int t)
        {
            c.Set(x, y, rgb);
            int down = line + 1 + (line - y) * 3 / 4;
            if ((down + t / 6) % 4 != 0) c.Blend(x + (int)Math.Round(Math.Sin(down * 0.8 - t * 0.09) * 1.5), down, Canvas.Mix(rgb, 0x2A7C90, 0.4), 0.55);
        }
    }
}
