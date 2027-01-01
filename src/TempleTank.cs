using System;

namespace PixelDesk
{
    /// <summary>A temple tank at dawn: ripples, birds, lotus flowers, and oil lamps on the steps.</summary>
    sealed class TempleTank : Scene
    {
        const int Water = 184, Tower = 720;
        const byte Sky = 1, Shore = 4, Tank = 5, Lotus = 7, Steps = 12;
        static readonly int[] sky = { 0x1C2E58, 0x263E6A, 0x34507C, 0x54709A, 0x8090B0, 0xB4A8B8, 0xE4BCAC, 0xF8D0A0, 0xFFE4B0 };
        static readonly int[] paint = { 0xC86A58, 0x4C8A8C, 0xE0A850, 0x7A6AA0, 0xD88890, 0x5C9470 };
        static readonly CloudStrip clouds = new CloudStrip(64, 90, 0.5, 23), dawn = new CloudStrip(82, 72, 0.44, 47);

        public override string Name { get { return "Temple tank"; } }
        public override bool Large { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            int screens = Kit.Screens(c);
            c.Layer = Sky;
            c.Down = 0; Kit.Sky(c, sky, 438, 1.55); c.Down = Canvas.H;
            c.Glow(150, 112, 120, 0xFFB070, 0.5);
            c.Disc(150, 108, 12, 0xFFF0C4);
            c.Layer = 2;
            Kit.Range(c, 14, 148, 190, 78, Water, 0x9A94B4, 0xDCB4B0);
            Kit.Range(c, 5, 160, 70, 34, Water, 0x8C88A8, 0xE0B4A8);
            c.Layer = 3;
            for (int k = 0; k < 26 * screens; k++) Kit.Palm(c, k * 20 + Canvas.Hash(k, 1) * 12 - 8, 178, 18 + (int)(Canvas.Hash(k, 2) * 20), Canvas.Hash(k, 3) * 10 - 5, 11, 0, 0x4A5C70, 0x587080, 0x7C8C90);
            c.Layer = Shore;
            Hall(c, 0, 204); Hall(c, 296, 652); Hall(c, 788, 1044); Hall(c, 1136, c.Width);
            Gopuram(c, 250, 4); Gopuram(c, 1090, 4); Pavilion(c, 474); Pavilion(c, 916);
            Gopuram(c, Tower, 0);
            for (int s = 0; s < 4; s++) // steps down to the water
                for (int x = c.From; x < c.To; x++) for (int y = 172 + s * 3; y < Water; y++) c.Set(x, y, y == 172 + s * 3 ? 0xE4B49C : (x + s * 7) % 23 == 0 ? 0x6C5A6C : 0xA07C80);
            for (int s = 0; s < screens; s++)
            {
                int turn = s % 2 == 0 ? 1 : -1;
                if (s == 2) break; // the old tree stands there
                Kit.Palm(c, Kit.Place(s, 40), 174, 84, 16 * turn, 27, 0, 0x263C4A, 0x3A6058, 0x88A070);
                Kit.Palm(c, Kit.Place(s, 18), 175, 62, -12 * turn, 23, 0, 0x263C4A, 0x3A6058, 0x88A070);
                Kit.Palm(c, Kit.Place(s, 448), 174, 76, -14 * turn, 25, 0, 0x263C4A, 0x3A6058, 0x88A070);
            }
            c.Layer = Tank;
            for (int y = Water; y < Canvas.H; y++) for (int x = c.From; x < c.To; x++) c.Set(x, y, 0x5A7088);
            c.Layer = Steps;
            for (int s = 0; s < 3; s++)
                for (int x = c.From; x < c.To; x++)
                    for (int y = 246 + s * 8; y < Canvas.H; y++)
                        if (Math.Abs(x % Canvas.W - 240) > 96 - s * 34) c.Set(x, y, y - 246 - s * 8 < 2 ? 0xC89C8C : (x + s * 17) % 41 == 0 ? 0x3C3448 : Canvas.Tone(new[] { 0x4A3E54, 0x64505E, 0x7E646A }, 0.55 + (Canvas.Hash(x, y) - 0.5) * 0.4, x, y));
            c.Layer = Steps + 1;
            Banyan(c, 1352, 246);
            Woman(c, 1294, 222);
        }

        /// <summary>A small open hall on pillars with a stepped roof.</summary>
        static void Pavilion(Canvas c, int x)
        {
            c.Box(x - 36, 128, 72, 45, 0x584860);
            for (int i = -34; i <= 28; i += 15) { c.Box(x + i, 134, 6, 39, 0xB88C80); c.Box(x + i, 134, 2, 39, 0xF0C4A0); c.Box(x + i - 1, 134, 8, 3, 0xD0A090); c.Box(x + i - 1, 169, 8, 4, 0x8A6A70); }
            for (int j = 0; j < 4; j++) { int w = 41 - j * 7; c.Box(x - w, 129 - j * 6, w * 2, 6, 0xC09484); c.Box(x - w, 129 - j * 6, w * 2, 1, 0xF8D8B0); c.Box(x - w, 134 - j * 6, w * 2, 1, 0x74586C); }
            c.Disc(x, 107, 4, 0xD09C88); c.Box(x, 100, 1, 4, 0xF0C050);
        }

        /// <summary>A very old banyan on a stone platform: a thick trunk, wide flat crowns, and roots that hang down.</summary>
        static void Banyan(Canvas c, int x, int foot)
        {
            const int Bark = 0x3A2C38, Lit = 0x7A5C54;
            c.Box(x - 66, foot - 20, 170, 24, 0x7E646A); c.Box(x - 70, foot - 23, 178, 4, 0xC89C8C); for (int i = -60; i < 100; i += 22) c.Box(x + i, foot - 18, 1, 22, 0x4A3E54); c.Box(x - 66, foot - 8, 170, 1, 0x4A3E54);
            for (int j = 0; j < 150; j++)
            {
                double u = j / 118.0; int w = (int)(20 - u * 9 + (j < 16 ? (16 - j) * 1.1 : 0)), at = (int)(x - 8 * Math.Sin(u * 3)); c.Box(at - w, foot - 23 - j, w * 2, 1, Bark);
                for (int i = -w; i < w; i += 5) c.Box(at + i + (int)(2 * Math.Sin(j * 0.13 + i)), foot - 23 - j, i < -w / 2 ? 3 : 1, 1, i < 0 ? Lit : 0x54424A); // ropes of bark
            }
            foreach (int q in new[] { -1, 1 }) for (int j = 0; j < 120; j++) { double u = j / 120.0; c.Box((int)(x - 4 + q * j * 1.25), (int)(foot - 112 - 46 * Math.Sin(u * 1.7)), 6, (int)(13 - u * 9), Bark); c.Box((int)(x - 4 + q * j * 1.25), (int)(foot - 112 - 46 * Math.Sin(u * 1.7)), 6, 1, Lit); }
            for (int k = 0; k < 34; k++) { int at = x - 150 + k * 9 + (int)(Canvas.Hash(k, 71) * 6), from = foot - 148, l = 18 + (int)(Canvas.Hash(k, 72) * 44); if (Math.Abs(at - x) > 24) c.Box(at, from, 1, l, k % 3 == 0 ? 0x6A5254 : 0x46363E); }
            Kit.Leaves(c, x - 128, foot - 158, 72, 24, 0x26383C, 0x40604A, 0x7C9058, 91, 0); Kit.Leaves(c, x + 50, foot - 168, 84, 30, 0x26383C, 0x3C5A48, 0x6C8454, 92, 0); Kit.Leaves(c, x - 60, foot - 186, 92, 32, 0x26383C, 0x40604A, 0x84985C, 93, 0); Kit.Leaves(c, x + 30, foot - 208, 86, 30, 0x26383C, 0x40604A, 0x84985C, 94, 0);
        }

        /// <summary>She sits on her heels and lights a lamp.</summary>
        static void Woman(Canvas c, int x, int foot)
        {
            string[] her = { "....kk.......", "...kkkk......", "..kkkss......", "..kkkss......", "...krss......", "..orrro......", "..orrrosss...", ".oorrroo.ss..", ".ooroooooo...", "oooooooooog..", "oooooooooogg.", "ggggggggggggg" };
            Kit.Stamp(c, x, foot - her.Length + 1, her, "ksorg", new[] { 0x1C1828, 0x8C5C48, 0xE0963C, 0xA83C4C, 0xC07030 }, false);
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

        static void Egret(Canvas c, double at, double high, int t)
        {
            int x = (int)at, y = (int)high, up = (int)Math.Round(Math.Sin(t * 0.16) * 5);
            c.Box(x - 5, y, 11, 2, 0xFFFAF0); c.Box(x + 6, y - 1, 3, 2, 0xFFFAF0); c.Box(x + 9, y, 3, 1, 0xE8A040); c.Box(x - 11, y + 1, 6, 1, 0x5A5468);
            for (int i = 0; i < 9; i++) { c.Box(x - 3 - i / 3, y - up * i / 8, 5 - i / 3, 1, i > 6 ? 0xC8C8D4 : 0xFFFAF0); }
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Sky;
            c.Down = 0; dawn.Draw(c, 30, t * 0.04, 0x8C98B8, 0x3C5480, 0.55); dawn.Draw(c, 125, 450 + t * 0.05, 0xE8B4AC, 0x6C7CA0, 0.62); dawn.Draw(c, 212, 800 + t * 0.06, 0xFFC8A4, 0x98A0B8, 0.62); c.Down = Canvas.H; still.Down = Canvas.H;
            clouds.Draw(c, 14, t * 0.06, 0xFFD8B8, 0xA8A0B8, 0.55);
            for (int k = 0; k < 9; k++) Kit.Bird(c, (t * 0.3 + k * 11) % (c.Width + 320) - 80, 70 + Math.Abs(k - 3) * 4 + Math.Sin(t * 0.03 + k) * 2, (t / 4 + k) % 4 < 2, 0x3C4460);
            for (int k = 0; k < 2; k++) Egret(c, 620 + (t * 0.5 + k * 34) % 1100 - 200, 84 + k * 13 + Math.Sin(t * 0.03 + k) * 3, t + k * 5);
            c.Layer = Tank;
            Kit.Mirror(c, still, t, Water, 1.72, 0x4C6484, 0xF4D0B4, 0.2, 0.5, 0.7);
            for (int y = Water; y < 214; y++) // morning mist on the water
            {
                var mist = new NoiseRow(y * 0.12 + 4);
                double band = Math.Sin((y - Water) * Math.PI / 30);
                for (int x = c.From; x < c.To; x++)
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
                int side = k / 8 % 2, i = k % 8; if (k >= 40) break; // the tree's platform is there
                int x = k / 16 * Canvas.W + (side == 0 ? 6 + i * 18 : 344 + i * 18), y = 246;
                if (k > 37) { x = k == 38 ? 1290 : 1312; y = 222; } // the two that she lights, on the platform
                double flick = Canvas.Noise(t * 0.16, k * 5);
                c.Box(x - 3, y - 2, 7, 2, 0x9A5438); c.Box(x - 2, y, 5, 1, 0x6A3830);
                c.Box(x, y - 5 - (flick > 0.55 ? 1 : 0), 1, 3, 0xFFF0B0); c.Set(x + (flick > 0.7 ? 1 : 0), y - 3, 0xFFB040); c.Set(x - 1, y - 3, 0xFFB040);
                c.Glow(x, y - 4, 11, 0xFF9C40, 0.45 + flick * 0.25);
            }
        }
    }
}
