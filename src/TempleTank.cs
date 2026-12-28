using System;

namespace PixelDesk
{
    /// <summary>A temple tank at dawn: ripples, birds, lotus flowers, and oil lamps on the steps.</summary>
    sealed class TempleTank : Scene
    {
        const int Water = 184, Tower = 300, SmallTower = 210;
        const byte Sky = 1, Shore = 4, Tank = 5, Lotus = 7, Steps = 12;
        static readonly int[] sky = { 0x34507C, 0x54709A, 0x8090B0, 0xB4A8B8, 0xE4BCAC, 0xF8D0A0, 0xFFE4B0 };
        static readonly int[] paint = { 0xC86A58, 0x4C8A8C, 0xE0A850, 0x7A6AA0, 0xD88890, 0x5C9470 };
        static readonly CloudStrip clouds = new CloudStrip(64, 90, 0.5, 23);

        public override string Name { get { return "Temple tank"; } }
        public override bool Spans { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = Sky;
            Kit.Sky(c, sky, 168, 1.05);
            c.Glow(150, 150, 110, 0xFFB070, 0.4);
            c.Disc(150, 146, 12, 0xFFF0C4);
            c.Layer = 2;
            Kit.Range(c, 5, 160, 70, 34, Water, 0x8C88A8, 0xE0B4A8);
            c.Layer = 3;
            for (int k = 0; k < 26 * screens; k++) Kit.Palm(c, k * 20 + Canvas.Hash(k, 1) * 12 - 8, 178, 18 + (int)(Canvas.Hash(k, 2) * 20), Canvas.Hash(k, 3) * 10 - 5, 11, 0, 0x4A5C70, 0x587080, 0x7C8C90);
            c.Layer = Shore;
            Hall(c, 0, 232);
            int from = 368;
            for (int s = 1; s < screens; s++) { int gate = s * Canvas.W + SmallTower; Hall(c, from, gate - 46); Gopuram(c, gate, 4); from = gate + 46; }
            Hall(c, from, c.Width);
            Gopuram(c, Tower, 0);
            for (int s = 0; s < 4; s++) // steps down to the water
                for (int x = 0; x < c.Width; x++) for (int y = 172 + s * 3; y < Water; y++) c.Set(x, y, y == 172 + s * 3 ? 0xE4B49C : (x + s * 7) % 23 == 0 ? 0x6C5A6C : 0xA07C80);
            for (int s = 0; s < screens; s++)
            {
                int turn = s % 2 == 0 ? 1 : -1;
                Kit.Palm(c, Kit.Place(s, 40), 174, 84, 16 * turn, 27, 0, 0x263C4A, 0x3A6058, 0x88A070);
                Kit.Palm(c, Kit.Place(s, 18), 175, 62, -12 * turn, 23, 0, 0x263C4A, 0x3A6058, 0x88A070);
                Kit.Palm(c, Kit.Place(s, 448), 174, 76, -14 * turn, 25, 0, 0x263C4A, 0x3A6058, 0x88A070);
            }
            c.Layer = Tank;
            for (int y = Water; y < Canvas.H; y++) for (int x = 0; x < c.Width; x++) c.Set(x, y, 0x5A7088);
            c.Layer = Steps;
            for (int s = 0; s < 3; s++)
                for (int x = 0; x < c.Width; x++)
                    for (int y = 246 + s * 8; y < Canvas.H; y++)
                        if (Math.Abs(x % Canvas.W - 240) > 96 - s * 34) c.Set(x, y, y - 246 - s * 8 < 2 ? 0xC89C8C : (x + s * 17) % 41 == 0 ? 0x3C3448 : Canvas.Tone(new[] { 0x4A3E54, 0x64505E, 0x7E646A }, 0.55 + (Canvas.Hash(x, y) - 0.5) * 0.4, x, y));
        }

        static void Hall(Canvas c, int x0, int x1)
        {
            c.Box(x0, 146, x1 - x0, 7, 0xB88C80); c.Box(x0, 146, x1 - x0, 1, 0xF4CCA4); c.Box(x0, 152, x1 - x0, 1, 0x6C5468); c.Box(x0, 153, x1 - x0, 20, 0x584860);
            for (int x = x0 + 3; x < x1; x += 15) { c.Box(x, 153, 5, 20, 0xA88078); c.Box(x, 153, 2, 20, 0xE0B090); c.Box(x - 1, 153, 7, 3, 0xC09484); c.Box(x - 1, 170, 7, 3, 0x8A6A70); }
            for (int x = x0 + 5; x < x1 - 6; x += 30) { c.Disc(x + 4, 143, 4, 0xC89480); c.Set(x + 4, 138, 0xF0C060); c.Box(x, 144, 9, 2, 0xA07870); }
        }

        /// <summary>A gateway tower: painted storeys that narrow upwards, with a curved roof and brass finials.</summary>
        /// <param name="lower">How many storeys fewer than the great one.</param>
        static void Gopuram(Canvas c, int at, int lower)
        {
            int y = 173;
            for (int s = 0; s < 9 - lower; s++)
            {
                int h = s == 0 ? 26 : 15 - s, half = 45 - (s + lower) * 7 / 2;
                for (int j = 0; j < h; j++)
                    for (int i = -half; i <= half; i++)
                    {
                        int u = Math.Abs(i) % 10, rgb = s == 0 ? 0xB8908A : Canvas.Mix(0xD8A890, paint[(s + Math.Abs(i) / 10) % paint.Length], 0.45);
                        if (j == h - 1) rgb = 0xF8D8B0; else if (j == h - 2) rgb = paint[s % paint.Length]; else if (j == 0) rgb = 0x74586C;
                        else if (s > 0 && u > 2 && u < 7 && j < h - 4) rgb = u == 4 || u == 5 ? (j == h - 5 ? 0xF0C8A0 : paint[(s * 3 + i / 10 + 9) % paint.Length]) : 0x6A5068; // small figures in niches
                        if (i > half * 0.45) rgb = Canvas.Mix(rgb, 0x4A4468, 0.42); else if (i < -half * 0.72) rgb = Canvas.Mix(rgb, 0xFFE8B8, 0.3);
                        c.Set(at + i, y - j, rgb);
                    }
                if (s == 0) { for (int j = 0; j < 22; j++) c.Box(at - 9, y - j, 19, 1, j > 19 ? 0xE0B050 : 0x2C2438); c.Box(at - 7, y - 18, 15, 18, 0x4A3040); c.Box(at - 2, y - 12, 5, 12, 0xF0A850); }
                y -= h;
            }
            for (int i = -19; i <= 19; i++) for (int j = 0; j < 9 - i * i / 60; j++) c.Set(at + i, y - j, j == 0 ? 0x74586C : i > 8 ? 0x8C6470 : (i + 40) % 5 == 0 ? 0xF0C890 : 0xD08C78);
            for (int i = -15; i <= 15; i += 5) { c.Box(at + i, y - 12, 1, 4, 0xF0C050); c.Set(at + i, y - 13, 0xFFF0B0); }
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Sky;
            clouds.Draw(c, 14, t * 0.06, 0xFFD8B8, 0xA8A0B8, 0.55);
            for (int k = 0; k < 9; k++) Kit.Bird(c, (t * 0.3 + k * 11) % (c.Width + 320) - 80, 70 + Math.Abs(k - 3) * 4 + Math.Sin(t * 0.03 + k) * 2, (t / 4 + k) % 4 < 2, 0x3C4460);
            c.Layer = Tank;
            Kit.Mirror(c, still, t, Water, 1.72, 0x4C6484, 0xF4D0B4, 0.2, 0.5, 0.7);
            for (int y = Water; y < 214; y++) // morning mist on the water
            {
                var mist = new NoiseRow(y * 0.12 + 4);
                double band = Math.Sin((y - Water) * Math.PI / 30);
                for (int x = 0; x < c.Width; x++)
                {
                    double a = (mist.At((x + t * 0.1) * 0.016) - 0.35) * 1.5 * band;
                    if (a > 0) c.Blend(x, y, 0xF8DCC8, Canvas.Steps(Math.Min(1, a), 4, x, y) * 0.5);
                }
            }
            c.Layer = Lotus;
            for (int k = 0; k < 15 * Kit.Screens(c); k++)
            {
                int side = k % 2, x = (int)(k / 15 * Canvas.W + side * 330 + 12 + Canvas.Hash(k, 7) * 130 + Math.Sin(t * 0.02 + k)), y = 214 + (int)(Canvas.Hash(k, 8) * 30), r = 5 + (y - 210) / 7;
                for (int i = -r; i <= r; i++) for (int j = -r / 3; j <= r / 3; j++) if (i * i + j * j * 8 <= r * r && !(i > 0 && Math.Abs(j) < i / 4)) c.Set(x + i, y + j, j < 0 && i < 0 ? 0x7CA880 : 0x4A7C6C);
                if (k % 3 == 0) { c.Box(x - 3, y - 3, 7, 2, 0xE87C9C); c.Box(x - 2, y - 5, 2, 3, 0xF8A8B8); c.Box(x + 1, y - 5, 2, 3, 0xF8A8B8); c.Box(x, y - 6, 1, 4, 0xFFD8DC); c.Set(x, y - 3, 0xF8D060); }
            }
            c.Layer = Steps;
            for (int k = 0; k < 16 * Kit.Screens(c); k++)
            {
                int side = k / 8 % 2, i = k % 8, x = k / 16 * Canvas.W + (side == 0 ? 6 + i * 18 : 344 + i * 18), y = 246;
                double flick = Canvas.Noise(t * 0.16, k * 5);
                c.Box(x - 3, y - 2, 7, 2, 0x9A5438); c.Box(x - 2, y, 5, 1, 0x6A3830);
                c.Box(x, y - 5 - (flick > 0.55 ? 1 : 0), 1, 3, 0xFFF0B0); c.Set(x + (flick > 0.7 ? 1 : 0), y - 3, 0xFFB040); c.Set(x - 1, y - 3, 0xFFB040);
                c.Glow(x, y - 4, 11, 0xFF9C40, 0.45 + flick * 0.25);
            }
        }
    }
}
