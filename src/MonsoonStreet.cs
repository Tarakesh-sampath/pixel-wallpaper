using System;

namespace PixelDesk
{
    /// <summary>A street in monsoon rain: puddle ripples, an umbrella, and an auto-rickshaw passing.</summary>
    sealed class MonsoonStreet : Scene
    {
        const int Kerb = 196, Road = 204;
        const byte Sky = 1, Shops = 4, Ground = 5, Walker = 6, Traffic = 8, Front = 12;
        static readonly int[] sky = { 0x26384A, 0x34505E, 0x486A72, 0x688688, 0x8CA29A };
        static readonly int[] walls = { 0x7A5A58, 0x4E6E74, 0x8A7650, 0x5C5A7C, 0x6E7C62, 0x86606C };
        static readonly int[] shades = { 0xC85A4A, 0x3E8E86, 0xE0A040, 0x5C78B0, 0xB4587C };
        const int FirstLamp = 116, LampGap = 152;
        static readonly CloudStrip clouds = new CloudStrip(74, 80, 0.7, 13);

        public override string Name { get { return "Monsoon street"; } }
        public override bool Spans { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            c.Layer = Sky;
            Kit.Sky(c, sky, 150, 1.1);
            c.Layer = 2;
            for (int x = 0; x < c.Width; x++) // far blocks in the rain haze
                for (int y = 92 - (int)(Canvas.Hash(x / 19, 3) * 34); y < Kerb; y++) c.Set(x, y, (x % 19 > 3 && x % 5 < 2 && y % 7 < 3) ? (Canvas.Hash(x / 5, y / 7) > 0.82 ? 0xC8B078 : 0x4C6A74) : 0x58767C);
            c.Layer = Shops;
            int at = -6;
            for (int k = 0; at < c.Width; k++) { int w = 52 + (int)(Canvas.Hash(k, 12) * 26); Shop(c, k, at, w); at += w; }
            c.Layer = Ground;
            for (int y = Kerb; y < Road; y++) for (int x = 0; x < c.Width; x++) c.Set(x, y, y == Kerb ? 0x9AA09C : y > Road - 3 ? ((x / 12) % 2 == 0 ? 0xC8B868 : 0x2A3036) : x % 14 == 0 ? 0x4E5A60 : 0x6A767A);
            c.Layer = 3;
            for (int y = Road; y < Canvas.H; y++) for (int x = 0; x < c.Width; x++) c.Set(x, y, 0x2A363E);
            c.Layer = Front;
            for (int x = FirstLamp; x < c.Width; x += LampGap) { c.Box(x, 118, 2, 80, 0x1C242C); c.Box(x - 1, 192, 4, 6, 0x1C242C); c.Line(x, 118, x + 12, 114, 0x1C242C); c.Box(x + 9, 114, 8, 2, 0x1C242C); c.Box(x + 10, 116, 6, 2, 0xFFE8B0); }
            for (int w = 0; w < 4; w++) for (int x = 0; x < c.Width; x++) { double u = ((x + 36) % LampGap) / (double)LampGap; c.Set(x, 120 + w * 3 + (int)(Math.Sin(u * Math.PI) * (7 + w * 2)), 0x1A222A); }
        }

        static void Shop(Canvas c, int k, int x, int w)
        {
            int wall = walls[k % walls.Length], shade = shades[k * 2 % shades.Length], top = 58 + (int)(Canvas.Hash(k, 13) * 34), dark = Canvas.Mix(wall, 0x18222C, 0.5);
            for (int i = 0; i < w; i++) for (int y = top; y < Kerb; y++) c.Set(x + i, y, i == 0 || y < top + 2 ? Canvas.Mix(wall, 0xB8C8C4, 0.35) : i > w - 3 ? dark : Canvas.Mix(wall, 0x22303A, 0.12 + 0.1 * Math.Round(Canvas.Noise((x + i) * 0.09, y * 0.03) * 3)));
            c.Box(x, top - 3, w, 3, dark);
            if (k % 3 == 1) { c.Box(x + 8, top - 13, 16, 10, 0x1C2430); c.Box(x + 8, top - 13, 3, 10, 0x4A5A66); c.Box(x + 11, top - 15, 10, 2, 0x1C2430); }
            for (int y = top + 9; y < 128; y += 26)
                for (int i = 7; i < w - 14; i += 19)
                {
                    bool lit = Canvas.Hash(k * 40 + i, y) > 0.45;
                    c.Box(x + i - 1, y - 1, 13, 16, dark); c.Box(x + i, y, 11, 14, lit ? 0xF4BC68 : 0x2E4450); c.Box(x + i + 5, y, 1, 14, dark);
                    if (lit) c.Box(x + i, y, 11, 3, 0xFFE0A0);
                    c.Box(x + i - 3, y - 4, 17, 2, Canvas.Mix(wall, 0xB8C8C4, 0.2));
                    if (k % 2 == 0) for (int b = -3; b < 14; b++) c.Box(x + i + b, y + 13, 1, b % 3 == 0 ? 7 : 1, 0x1C2630); // balcony rail
                }
            // sign with made-up marks, awning, then the open shop or its shutter
            c.Box(x + 4, 142, w - 8, 11, shade); c.Box(x + 4, 142, w - 8, 1, 0xF0E0C0); c.Box(x + 4, 152, w - 8, 1, dark);
            for (int i = 9; i < w - 12; i += 5) if (Canvas.Hash(k, i) > 0.2) { c.Box(x + i, 145, 3, 1, 0xFFF0D0); c.Box(x + i + (int)(Canvas.Hash(i, k) * 3), 145, 1, 5, 0xFFF0D0); }
            bool open = k % 4 != 2;
            for (int i = 5; i < w - 5; i++)
                for (int y = 160; y < Kerb; y++)
                    c.Set(x + i, y, !open ? (y % 3 == 0 ? 0x4A5660 : 0x76848A) : y > 184 ? (y == 185 ? 0xD89860 : 0x7A4A3C) : (y - 160) % 9 == 8 ? 0x8A5A40 : i % 5 < 3 && (y - 160) % 9 > 2 ? shades[(i / 5 + y / 9 + k) % shades.Length] : 0xF0B45C);
            for (int j = 0; j < 9; j++) for (int i = 2 - j / 3; i < w - 2 + j / 3; i++) c.Set(x + i, 154 + j, (i + 40) / 5 % 2 == 0 ? Canvas.Mix(shade, 0x18222C, j > 6 ? 0.4 : 0.05) : j > 6 ? 0x9AA09C : 0xE4DCC8);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            int more = c.Width / Canvas.W; // as much rain on every screen
            c.Layer = Sky;
            clouds.Draw(c, 0, t * 0.16, 0x7A9496, 0x2C4250, 0.55);
            c.Layer = 3;
            Kit.Mirror(c, still, t, Road, 1.7, 0x1C2A34, 0x86A4A8, 0.42, 0.62, 0.55);
            for (int k = 0; k < 46 * more; k++) // rings where drops land
            {
                int age = (t + k * 7) % 22, turn = (t + k * 7) / 22, y = 210 + (int)(Canvas.Hash(k, turn) * 58);
                double x = Canvas.Hash(turn, k + 90) * c.Width, r = 1 + age * (0.18 + (y - 204) * 0.004);
                for (int a = 0; a < 14; a++) c.Blend((int)(x + Math.Cos(a * 0.45) * r), (int)(y + Math.Sin(a * 0.45) * r * 0.36), 0xC0D4D4, 0.5 * (1 - age / 22.0));
            }
            for (int x = FirstLamp; x < c.Width; x += LampGap) { c.Layer = Front; c.Glow(x + 13, 118, 28, 0xFFC878, 0.4); }
            Person(c, c.Width + 20 - t * 0.16 % (c.Width + 80), t);
            Auto(c, t * 1.1 % (c.Width + 820) - 70, t);
            c.Layer = 255;
            int rain = c.Width + 60;
            for (int k = 0; k < 230 * more; k++) // three depths of rain
            {
                int d = k % 3, len = 4 + d * 3, y = (int)((Canvas.Hash(k, 61) * 300 + t * (5 + d * 2.6)) % 300) - 20, x = (int)((Canvas.Hash(k, 62) * rain + rain - (t * (5 + d * 2.6) + Canvas.Hash(k, 61) * 300) * 0.16 % rain) % rain) - 20;
                for (int j = 0; j < len; j++) c.Blend(x - j / 6, y + j, 0xCCE0E4, 0.16 + d * 0.09);
            }
            for (int k = 0; k < 9 * more; k++) { int x = 20 + k * 53, y = 163 + (t * 3 + k * 23) % 33; c.Blend(x, y, 0xE0F0F0, 0.7); c.Blend(x, y - 1, 0xE0F0F0, 0.35); } // drips from awnings
        }

        static void Person(Canvas c, double at, int t)
        {
            c.Layer = Walker;
            int x = (int)at, y = 201, step = t / 5 % 4, bob = step % 2;
            c.Box(x - 1 + (step == 1 ? -2 : 0), y - 8, 2, 8, 0x2A2A3C); c.Box(x + 1 + (step == 3 ? 2 : 0), y - 8, 2, 8, 0x20202E);
            c.Box(x - 3, y - 19 - bob, 7, 12, 0xD0A040); c.Box(x + 2, y - 19 - bob, 2, 12, 0x9A7030); c.Box(x - 1, y - 23 - bob, 4, 4, 0x8A5A44); c.Box(x - 1, y - 24 - bob, 5, 2, 0x1C1824);
            c.Box(x - 4, y - 33 - bob, 1, 17, 0x1C1824);
            for (int i = -13; i <= 13; i++) { int h = (int)(Math.Sqrt(170 - i * i) * 0.62); for (int j = 0; j < h; j++) c.Set(x - 3 + i, y - 27 - bob - j, (i + 26) / 6 % 2 == 0 ? (i > 5 ? 0x8A2C40 : 0xC04858) : i > 5 ? 0x702438 : 0xA83A4C); }
        }

        static void Auto(Canvas c, double at, int t)
        {
            if (at > c.Width + 60) return;
            c.Layer = Traffic;
            int x = (int)at, y = 232, bob = t / 3 % 2;
            string[] body = {
                "........KKKKKKKKKKKKKKKKKKK........",
                "......KKYYYYYYYYYYYYYYYYYYKKK......",
                ".....KYYYYYYYYYYYYYYYYYYYYYYKK.....",
                "....KYYyyyyyyyyyyyyyyyyyyyyYYYK....",
                "....KYK..........KK.......KgggK....",
                "....KYK..........KK........KgggK...",
                "...KKYK..........KK........KggggK..",
                "...KKYK..rrrr....KK..bb....KggggK..",
                "...KKYK..rrrr....KK.bbbb....KgggK..",
                "...KGGKrrrrrrr...KK.bbbbb...KKKKKK.",
                "..KGGGGGGGGGGGGGGKKKbbbbbKKKGGGGGK.",
                "..KGGGGGGGGGGGGGGGK.bbbb..KGGGGGGWW",
                "..KGGGGGGGGGGGGGGGK.......KGGGGGGWW",
                "..KGgGGGGGGGGGGGGGKKKKKKKKKGGGGGGK.",
                "..RGGGGGGGGGGGGGGGGGGGGGGGGGGGGGK..",
                "..RDDDDDDDDDDDDDDDDDDDDDDDDDDDDDK..",
                "...KKKK...KKKKKKKKKKKKKKKK..KKK...." };
            var colours = new[] { 0x1A2028, 0xF0B838, 0xC08828, 0x9CC4C8, 0x5A3A34, 0x3A5C8A, 0x2E7A50, 0xFFF4C8, 0xE84038, 0x1C5038 };
            for (int j = 0; j < 14; j++) for (int i = 4; i < 32; i++) c.Blend(x + i, y + 5 + j, body[16 - j].Length > i && body[16 - j][i] != '.' ? (body[16 - j][i] == 'Y' ? 0xF0B838 : 0x20302E) : 0x1C2A34, (y + j + t / 5) % 3 == 0 ? 0.15 : 0.45); // wet reflection
            Kit.Stamp(c, x, y - 17 + bob, body, "KYygrbGWRD", colours, false);
            foreach (int w in new[] { 7, 27 }) { c.Disc(x + w, y, 4, 0x12161C); c.Disc(x + w, y, 1.5, 0x8A9498); c.Set(x + w + (t % 4 < 2 ? 2 : -2), y + (t % 4 % 2 == 0 ? 0 : 2), 0x5A6468); }
            c.Glow(x + 38, y - 5, 17, 0xFFE090, 0.7);
            for (int i = 0; i < 46; i++) for (int j = -i / 7; j <= i / 7; j++) c.Add(x + 36 + i, y + 2 + j + i / 8, 0xFFE090, 0.26 * (1 - i / 46.0)); // beam on the road
            for (int k = 0; k < 7; k++) c.Blend(x + 5 - k * 2 - t % 3, y + 3 - (int)(Canvas.Hash(k, t / 2) * 6), 0xD0E4E4, 0.6);
        }
    }
}
