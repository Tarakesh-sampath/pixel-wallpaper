using System;

namespace PixelDesk
{
    /// <summary>Palm backwaters on a clear afternoon, with a thatched houseboat drifting past.</summary>
    sealed class Backwaters : Scene
    {
        const int Water = 156;
        const byte Sky = 1, Bank = 4, River = 5, Boat = 7, Near = 12;
        static readonly int[] sky = { 0x1C5CA8, 0x2A70B6, 0x3E86C0, 0x5CA2D0, 0x82BCDC, 0xAED6E2, 0xD8ECE0, 0xF4F0D0 };
        static readonly CloudStrip clouds = new CloudStrip(80, 74, 0.5, 91), big = new CloudStrip(150, 104, 0.52, 63);

        public override string Name { get { return "Palm backwaters"; } }
        public override bool Large { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = Sky;
            c.Down = 0; Kit.Sky(c, sky, 420, 1.35); c.Down = Canvas.H;
            c.Layer = 2;
            Kit.Range(c, 18, 140, 170, 46, Water, 0x8CB8CC, 0xC4DCDC);
            Kit.Range(c, 8, 148, 80, 30, Water, 0x7CA8B8, 0xBCD8D0);
            c.Layer = 3;
            Trees(c, 140, 0x5C9490, 0x78AC9C, 0xA4C8A8, 31, 14, 9);
            c.Layer = Bank;
            for (int x = c.From; x < c.To; x++)
            {
                double edge = 143 + 5 * Math.Sin(x * 0.021) + Canvas.Noise(x * 0.11, 4) * 5;
                for (int y = (int)edge; y < Water; y++) c.Set(x, y, y > Water - 3 ? 0x6E5A48 : Canvas.Tone(new[] { 0x2C6450, 0x3C7C58, 0x5C9C60, 0x94BC68 }, 0.8 - (y - edge) * 0.05 + (Canvas.Hash(x, y) - 0.5) * 0.35, x, y));
            }
            for (int k = 0; k <= c.Width / 39; k++) Kit.Palm(c, k * 39 + Canvas.Hash(k, 21) * 22 - 6, 152, 40 + (int)(Canvas.Hash(k, 22) * 26), Canvas.Hash(k, 23) * 22 - 11, 17 + Canvas.Hash(k, 24) * 4, 0, 0x1E5048, 0x347858, 0x84B45C);
            House(c, 112); House(c, 356);
            for (int s = 1; s < screens; s++) { House(c, s * Canvas.W + 176); if (s == 1) House(c, s * Canvas.W + 226); }
            c.Layer = River;
            for (int y = Water; y < Canvas.H; y++) for (int x = c.From; x < c.To; x++) c.Set(x, y, 0x4090A0);
            c.Layer = Near;
            for (int x = c.From; x < c.To; x++)
            {
                double edge = 272 - 64 / (1 + Math.Exp((x - 190) / 16.0)) - 52 / (1 + Math.Exp((1236 - x) / 22.0)) - 10 * Math.Sin(x * 0.02) * (x > 1236 ? 1 : 0) + Canvas.Noise(x * 0.2, 1) * 4;
                for (int y = (int)edge; y < Canvas.H; y++) c.Set(x, y, Canvas.Tone(new[] { 0x143C3C, 0x1E5444, 0x34744C, 0x6CA050 }, 0.85 - (y - edge) * 0.03 + (Canvas.Hash(x, y) - 0.5) * 0.45, x, y));
            }
            Home(c, 66, 214);
            c.Layer = Near;
            for (int k = 0; k < 6; k++) for (int x = 1254; x < c.Width; x++) { int y = 228 + k * 8 + (int)(Math.Sin(x * 0.03 + k) * 2), h = 3 + (int)(Canvas.Hash(x, k) * 4); if (k == 2 || k == 4) for (int j = 0; j < 3; j++) c.Set(x, y + j, j == 0 ? 0xB8E4E4 : 0x6CB4C0); c.Box(x, y - h, 1, h, Canvas.Hash(x, k + 9) > 0.45 ? 0x8CC454 : 0x5CA04C); c.Set(x, y - h, 0xC0DC74); } // young rice in rows
            Kit.Leaves(c, 20, 232, 52, 30, 0x143C3C, 0x1E6044, 0x58A04C, 21, 0xF05850); Kit.Leaves(c, 186, 250, 28, 14, 0x143C3C, 0x1E6044, 0x58A04C, 22, 0xF8F0E0); Kit.Leaves(c, 1256, 254, 30, 15, 0x143C3C, 0x1E6044, 0x58A04C, 23, 0);
        }

        /// <summary>The house near the viewer: white walls, a tiled roof over a porch, and steps to the water.</summary>
        static void Home(Canvas c, int x, int foot)
        {
            c.Box(x, foot - 34, 82, 36, 0xF4E4C4); c.Box(x + 52, foot - 34, 30, 36, 0xB89C90); c.Box(x, foot - 2, 88, 6, 0x9A8478); c.Box(x, foot - 2, 88, 1, 0xD8C8B0);
            c.Box(x + 9, foot - 26, 13, 13, 0x6C4434); c.Box(x + 10, foot - 25, 11, 11, 0x2C5460); c.Box(x + 15, foot - 25, 1, 11, 0x6C4434); c.Box(x + 32, foot - 28, 13, 27, 0x7C4C3C); c.Box(x + 34, foot - 26, 9, 25, 0x5C3830);
            foreach (int i in new[] { 54, 66, 79 }) { c.Box(x + i, foot - 34, 3, 32, 0x7C4C3C); c.Box(x + i, foot - 34, 1, 32, 0xA87050); } c.Box(x + 54, foot - 13, 27, 1, 0x7C4C3C); for (int i = 56; i < 80; i += 4) c.Box(x + i, foot - 12, 1, 10, 0x7C4C3C);
            for (int j = 0; j < 22; j++) for (int i = -9 + j; i < 93 - j; i++) c.Set(x + i, foot - 34 - j, j == 0 ? 0x6C3430 : j % 4 == 0 ? 0x94402C : (i + j / 4 * 3) % 6 == 0 ? 0xA84C34 : i < 30 ? 0xE0784C : 0xC86040);
            c.Box(x + 12, foot - 57, 60, 2, 0xE8946C);
            for (int k = 0; k < 7; k++) { c.Box(x + 88 + k * 7, foot + 1 + k * 5, 14, 5, 0x8C7C78); c.Box(x + 88 + k * 7, foot + 1 + k * 5, 14, 1, 0xD0C0AC); }
        }

        static void Trees(Canvas c, int foot, int dark, int mid, int light, int count, int height, double size)
        {
            for (int x = c.From; x < c.To; x++) for (int y = foot - 6 - (int)(Canvas.Noise(x * 0.09, 7) * 9); y < Water; y++) c.Set(x, y, Canvas.Hash(x, y) > 0.8 ? mid : dark);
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
            c.Down = 0; big.Draw(c, 6, t * 0.06, 0xF4F8FC, 0x8CB8DC, 0.85); big.Draw(c, 128, 520 + t * 0.08, 0xFFFFFF, 0xA0C8E4, 0.9); c.Down = Canvas.H; still.Down = Canvas.H;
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
            Houseboat(c, c.Width + 40 - (int)((t + 2700) * 0.25 % (c.Width + 220)), 204, t);
            c.Layer = Near;
            double wind = Math.Sin(t * 0.045) * 2.6 + Math.Sin(t * 0.019) * 1.6;
            Tall(c, 40, 262, 330, 62, 74, wind); Tall(c, 8, 256, 224, 40, 62, wind * 0.8); Tall(c, 92, 250, 212, 78, 54, wind * 0.9);
            Tall(c, 1318, 262, 224, -62, 50, wind); Tall(c, 1380, 266, 268, -50, 54, wind * 0.9); Tall(c, 1432, 268, 330, -44, 62, wind * 1.1);
            for (int k = 0; k < 64; k++) // reeds
            {
                double x = k < 40 ? 150 + k * 2.6 : 1196 + (k - 40) * 2.7, h = 12 + Canvas.Hash(k, 51) * 18, foot = k < 40 ? 262 + k / 5 : 272 - (k - 40) / 6;
                for (int j = 0; j < h; j++) c.Set((int)(x + wind * j * j / (h * h) * 1.5 + (Canvas.Hash(k, 52) - 0.5) * j * 0.4), (int)foot - j, j > h - 4 ? 0x9CC060 : 0x2C6848);
            }
            foreach (int e in new[] { 1284, 1302, 1350 }) { int bow = (t + e * 7) % 260 < 40 ? 3 : 0, y = e == 1302 ? 232 : 238; c.Box(e, y - 10, 7, 5, 0xFFFFFF); c.Box(e - 2, y - 9, 2, 3, 0xDCE8EC); c.Box(e + 2, y - 5, 1, 6, 0x3C3C40); c.Box(e + 5, y - 5, 1, 6, 0x3C3C40); c.Box(e + 7, y - 17 + bow, 2, 9, 0xFFFFFF); c.Box(e + 8, y - 18 + bow, 3, 2, 0xFFFFFF); c.Box(e + 11, y - 17 + bow, 3, 1, 0xF0A040); } // egrets in the rice
        }

        /// <summary>A palm close to the viewer, with a brown trunk and coconuts.</summary>
        static void Tall(Canvas c, double x, int foot, int height, double lean, double size, double sway)
        {
            for (int j = 0; j < height; j++) { double u = j / (double)height, w = size * (0.105 - u * 0.045); int at = (int)Math.Round(x + (lean + sway) * u * u); c.Box((int)(at - w), foot - j, (int)(w * 2) + 1, 1, j % 6 == 0 ? 0x4C3C34 : 0x7C6450); c.Box((int)(at - w), foot - j, Math.Max(1, (int)(w * 0.6)), 1, 0xB09470); }
            double tx = x + lean + sway, ty = foot - height;
            Kit.Palm(c, tx - sway, (int)ty + 6, 6, 0, size, sway, 0x0E4438, 0x1E7444, 0x7CBC48);
            foreach (int q in new[] { -6, 0, 5 }) { c.Disc(tx + q, ty + 9 - Math.Abs(q) / 3, 3.4, 0x7C6024); c.Disc(tx + q - 1, ty + 8 - Math.Abs(q) / 3, 1.5, 0xC8A850); }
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
            for (int q = 0; q < 3; q++) for (int k = 0; k < 130; k++) if (Canvas.Hash((k + t / 3) / 4, q) > 0.25) c.Blend(x + 52 + k + q * 5, line + 1 + (int)(k * (0.05 + q * 0.055) + Math.Sin(t * 0.1 + k * 0.2)), 0xE8FCF4, 0.6 * (1 - k / 130.0)); // wake
        }

        static void Spot(Canvas c, int x, int y, int line, int rgb, int t)
        {
            c.Set(x, y, rgb);
            int down = line + 1 + (line - y) * 3 / 4;
            if ((down + t / 6) % 4 != 0) c.Blend(x + (int)Math.Round(Math.Sin(down * 0.8 - t * 0.09) * 1.5), down, Canvas.Mix(rgb, 0x2A7C90, 0.4), 0.55);
        }
    }
}
