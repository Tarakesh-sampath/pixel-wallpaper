using System;

namespace PixelDesk
{
    /// <summary>A street in monsoon rain: puddle ripples, an umbrella, and an auto-rickshaw passing.</summary>
    sealed class MonsoonStreet : Scene
    {
        const int Kerb = 196, Road = 204;
        const byte Sky = 1, Shops = 4, Ground = 5, Walker = 6, Traffic = 8, Front = 12;
        static readonly int[] sky = { 0x1E2E40, 0x26384A, 0x34505E, 0x486A72, 0x688688, 0x9A9C96, 0xB89A90 };
        const int Town = 952, Wall = 1092; // the shops end at Town; the garden wall starts at Wall; the temple is seen between them
        static readonly int[] walls = { 0x7A5A58, 0x4E6E74, 0x8A7650, 0x5C5A7C, 0x6E7C62, 0x86606C };
        static readonly int[] shades = { 0xC85A4A, 0x3E8E86, 0xE0A040, 0x5C78B0, 0xB4587C };
        const int FirstLamp = 116, LampGap = 152;
        static readonly CloudStrip clouds = new CloudStrip(74, 80, 0.7, 13), big = new CloudStrip(170, 150, 0.66, 31);

        public override string Name { get { return "Monsoon street"; } }
        public override bool Large { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            c.Layer = Sky;
            c.Down = 0; Kit.Sky(c, sky, 455, 1.25); c.Down = Canvas.H;
            c.Layer = 2;
            for (int x = c.From; x < c.To; x++) // far blocks in the rain haze
                for (int y = 92 - (int)(Canvas.Hash(x / 19, 3) * 34); y < Kerb; y++) if (x < Wall + 120) c.Set(x, y, (x % 19 > 3 && x % 5 < 2 && y % 7 < 3) ? (Canvas.Hash(x / 5, y / 7) > 0.82 ? 0xC8B078 : 0x4C6A74) : 0x58767C);
            Temple(c, 1022);
            foreach (int x in new[] { 226, 300, 520, 590, 846, 900 }) Kit.Leaves(c, x, 66, 50, 30, 0x24404A, 0x2C4E52, 0x3C6460, x, 0); // trees behind the houses
            Kit.Palm(c, 412, 150, 128, 6, 34, 0, 0x22383E, 0x2C4E4A, 0x40685C); Kit.Palm(c, 742, 150, 140, -8, 36, 0, 0x22383E, 0x2C4E4A, 0x40685C); Kit.Palm(c, 1074, Kerb, 96, 5, 26, 0, 0x34525A, 0x40606A, 0x527276);
            c.Layer = Shops;
            int at = -6;
            for (int k = 0; at < Town - 20; k++) { int w = k == 1 ? 112 : 52 + (int)(Canvas.Hash(k, 12) * 26); if (at + w > Town - 40) w = Town - at; Shop(c, k, at, w); if (k == 1) TeaStall(c, at, w); at += w; }
            Garden(c);
            c.Layer = Ground;
            for (int y = Kerb; y < Road; y++) for (int x = c.From; x < c.To; x++) c.Set(x, y, y == Kerb ? 0x9AA09C : y > Road - 3 ? ((x / 12) % 2 == 0 ? 0xC8B868 : 0x2A3036) : x % 14 == 0 ? 0x4E5A60 : 0x6A767A);
            c.Layer = 3;
            for (int y = Road; y < Canvas.AllH; y++) for (int x = c.From; x < c.To; x++) c.Set(x, y, 0x2A363E);
            c.Layer = Front;
            for (int x = FirstLamp; x < c.Width; x += LampGap) { c.Box(x, 118, 2, 80, 0x1C242C); c.Box(x - 1, 192, 4, 6, 0x1C242C); c.Line(x, 118, x + 12, 114, 0x1C242C); c.Box(x + 9, 114, 8, 2, 0x1C242C); c.Box(x + 10, 116, 6, 2, 0xFFE8B0); }
            for (int w = 0; w < 4; w++) for (int x = c.From; x < c.To; x++) { double u = ((x + 36) % LampGap) / (double)LampGap; c.Set(x, 120 + w * 3 + (int)(Math.Sin(u * Math.PI) * (7 + w * 2)), 0x1A222A); }
            Corners(c);
        }

        static void Temple(Canvas c, int x)
        {
            for (int j = 0; j < 9; j++) // storeys with statues, each narrower than the one below
            {
                int w = (int)(38 - 24 * Math.Pow(j / 9.0, 0.8)), h = 14 - j / 2, y = Kerb - j * 14 + j * (j - 1) / 4;
                c.Box(x - w, y - h, w * 2, h + 1, 0x4A666E); c.Box(x - w - 2, y - h, w * 2 + 4, 3, 0x74908E); c.Box(x + w / 2, y - h + 3, w - w / 2, h - 2, 0x3E5A62);
                for (int i = 4; i < w; i += 6) foreach (int q in new[] { -i - 1, i - 1 }) c.Box(x + q, y - h + 5, 3, h - 6, (i + j) % 4 == 0 ? 0x94968A : 0x324A54);
                c.Box(x - 2, y - h + 4, 4, h - 5, 0xF0C478);
            }
            c.Box(x - 12, Kerb - 114, 24, 6, 0x74908E); c.Disc(x - 12, Kerb - 112, 3, 0x74908E); c.Disc(x + 11, Kerb - 112, 3, 0x74908E);
            for (int i = -3; i <= 3; i++) { c.Box(x - 1 + i * 3, Kerb - 120, 2, 6, 0xE8C47C); c.Box(x - 1 + i * 3, Kerb - 122, 1, 2, 0xFFE8B0); }
        }

        /// <summary>One shop is a tea stall: its front is open, and a man pours tea from high up.</summary>
        static void TeaStall(Canvas c, int x, int w)
        {
            for (int i = 5; i < w - 5; i++) for (int y = 163; y < Kerb; y++) c.Set(x + i, y, y < 170 ? 0xFFD890 : y < 182 ? 0xF0B45C : 0xC88848);
            int b = 183;
            c.Box(x + 14, b - 17, 11, 17, 0x8A98A0); c.Box(x + 14, b - 17, 3, 17, 0xD0DADC); c.Box(x + 13, b - 18, 13, 2, 0xB0BEC4); c.Box(x + 18, b - 20, 3, 2, 0x56646E);
            c.Box(x + 38, b - 11, 9, 12, 0xE8DCC0); c.Box(x + 45, b - 11, 2, 12, 0xB8A488); c.Box(x + 40, b - 17, 5, 6, 0x8A5840); c.Box(x + 39, b - 19, 7, 3, 0x1A161C); c.Box(x + 46, b - 12, 7, 2, 0x8A5840); c.Box(x + 52, b - 15, 4, 3, 0xD0DADC); c.Box(x + 55, b - 12, 1, 9, 0xC88040); c.Box(x + 53, b - 3, 4, 3, 0xB0BEC4);
            for (int i = 0; i < 4; i++) { c.Box(x + 66 + i * 9, b - 8, 7, 8, i % 2 == 0 ? 0xE0A050 : 0xC86848); c.Box(x + 66 + i * 9, b - 8, 2, 8, 0xFFE0A0); c.Box(x + 66 + i * 9, b - 10, 7, 2, 0x9AA8AE); }
            c.Box(x + 6, b, w - 12, 2, 0xC89058); c.Box(x + 6, b + 2, w - 12, 11, 0x6E4A3C); for (int i = 12; i < w - 12; i += 10) c.Box(x + i, b + 2, 1, 11, 0x4A3430);
            c.Box(x + 10, 198, 34, 2, 0xB88450); c.Box(x + 12, 200, 2, 5, 0x5A4034); c.Box(x + 40, 200, 2, 5, 0x5A4034); // bench on the pavement
            foreach (int s in new[] { 54, 66 }) { int rgb = s == 54 ? 0x3E9A90 : 0xC84A48; c.Box(x + s, 197, 8, 2, rgb); c.Box(x + s + 1, 199, 1, 6, rgb); c.Box(x + s + 6, 199, 1, 6, rgb); }
        }

        /// <summary>A garden wall with an iron fence, and big trees behind it.</summary>
        static void Garden(Canvas c)
        {
            Kit.Leaves(c, 1140, 138, 60, 40, 0x1E3A3E, 0x28503F, 0x3C6C4A, 21, 0xD8B040); Kit.Leaves(c, 1236, 132, 80, 46, 0x1A3438, 0x264A3C, 0x386646, 22, 0); Kit.Leaves(c, 1372, 130, 90, 50, 0x1A3034, 0x24483A, 0x366242, 23, 0xD8B040);
            Tree(c, 1206, 196, 150, 5); Tree(c, 1346, 196, 196, 8);
            Kit.Leaves(c, 1172, 44, 62, 34, 0x1E3A3C, 0x2C5840, 0x467A4C, 24, 0); Kit.Leaves(c, 1236, 22, 66, 38, 0x1E3A3C, 0x2C5840, 0x4A7E4E, 25, 0);
            Kit.Leaves(c, 1296, 4, 78, 42, 0x1A3436, 0x28523C, 0x40744A, 26, 0); Kit.Leaves(c, 1376, -26, 88, 48, 0x1A3436, 0x28523C, 0x447A4C, 27, 0);
            c.Layer = Shops + 0;
            for (int x = Wall; x < c.Width; x++)
            {
                for (int y = 168; y < Kerb; y++) c.Set(x, y, y < 171 ? 0xC08A70 : y > Kerb - 4 ? 0x6E3A44 : Canvas.Noise(x * 0.06, y * 0.12) > 0.80 ? 0x8A6A62 : 0x9C4C52);
                for (int y = 146; y < 168; y++) if (x % 6 < 1 || y == 149 || y == 164) c.Set(x, y, 0x18242C);
            }
            for (int x = Wall; x < c.Width + 10; x += 58) { c.Box(x - 6, 142, 13, Kerb - 142, 0x9A7E5C); c.Box(x - 6, 142, 3, Kerb - 142, 0xC0A070); c.Box(x + 4, 142, 3, Kerb - 142, 0x6A5848); c.Box(x - 8, 139, 17, 4, 0xC8AA78); c.Box(x - 5, 136, 11, 3, 0xA88A64); }
        }

        static void Tree(Canvas c, int x, int foot, int high, int thick)
        {
            for (int j = 0; j < high; j++) { double u = j / (double)high; int w = Math.Max(1, (int)(thick * (1 - u * 0.6))), at = (int)(x + 6 * Math.Sin(u * 4)); c.Box(at - w, foot - j, w * 2, 1, 0x2A2A30); c.Box(at - w, foot - j, Math.Max(1, w / 2), 1, 0x4A443E); }
            foreach (int q in new[] { -1, 1 }) for (int j = 0; j < high / 5; j++) c.Box(x + q * j * 9 / 10, foot - high * 11 / 20 - j, 3, 2, 0x2A2A30);
        }

        /// <summary>Leaves and flowers close to the viewer, in the upper corners.</summary>
        static void Corners(Canvas c)
        {
            c.Layer = Front + 1;
            for (int j = 0; j < 210; j++) { double u = j / 210.0; c.Box((int)(u * u * 110), 40 - j, (int)(9 - u * 6), 2, 0x2A2428); }
            Kit.Leaves(c, 96, -236, 130, 44, 0x142A2C, 0x204436, 0x34623E, 41, 0); Kit.Leaves(c, 24, -170, 90, 52, 0x142A2C, 0x204436, 0x34623E, 42, 0);
            Kit.Leaves(c, 26, -62, 66, 66, 0x183430, 0x2A5A3C, 0xB83C78, 43, 0xE860A0); Kit.Leaves(c, 4, 24, 34, 50, 0x183430, 0x2A5A3C, 0xB83C78, 44, 0xE860A0);
            Kit.Palm(c, 1432, 274, 440, -18, 100, 0, 0x162E2E, 0x264C3A, 0x42724A);
            for (int j = 0; j < 424; j++) { double u = j / 440.0; int w = (int)(11 - u * 5), x = (int)Math.Round(1432 - 18 * u * u); c.Box(x - w - 2, 274 - j, w * 2 + 5, 1, j % 9 < 2 ? 0x1E1E24 : 0x38322E); c.Box(x - w - 2, 274 - j, 4, 1, j % 9 < 2 ? 0x2E2A2A : 0x544838); }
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
            c.Down = 0; big.Draw(c, -6, t * 0.10, 0x4C6674, 0x1A2838, 0.62); big.Draw(c, 120, 430 + t * 0.13, 0x5E7C84, 0x22343F, 0.55); c.Down = Canvas.H;
            clouds.Draw(c, 0, t * 0.16, 0x9A9C98, 0x3A525C, 0.55);
            c.Layer = 3;
            still.Down = Canvas.H; Kit.Mirror(c, still, t, Road, 1.7, 0x1C2A34, 0x86A4A8, 0.42, 0.62, 0.55);
            for (int k = 0; k < 46 * more; k++) // rings where drops land
            {
                int age = (t + k * 7) % 22, turn = (t + k * 7) / 22, y = 210 + (int)(Canvas.Hash(k, turn) * 58);
                double x = Canvas.Hash(turn, k + 90) * c.Width, r = 1 + age * (0.18 + (y - 204) * 0.004);
                for (int a = 0; a < 14; a++) c.Blend((int)(x + Math.Cos(a * 0.45) * r), (int)(y + Math.Sin(a * 0.45) * r * 0.36), 0xC0D4D4, 0.5 * (1 - age / 22.0));
            }
            for (int x = FirstLamp; x < c.Width; x += LampGap) { c.Layer = Front; c.Glow(x + 13, 118, 28, 0xFFC878, 0.4); }
            Person(c, c.Width + 20 - (720 + t * 0.30) % (c.Width + 80), t);
            c.Layer = Shops; c.Glow(89, 171, 30, 0xFFE0A0, 0.14 + 0.08 * Canvas.Noise(t * 0.2, 3)); Kit.Smoke(c, 110, 178, t, 3, 0.45, 0.10, 0xF0ECE4, 0.5);
            Auto(c, t * 1.6 % (c.Width + 420) - 70, t);
            c.Layer = 255;
            c.Down = 0;
            int rain = c.Width + 60;
            for (int k = 0; k < 400 * more; k++) // three depths of rain
            {
                int d = k % 3, len = 4 + d * 3, y = (int)((Canvas.Hash(k, 61) * 580 + t * (5 + d * 2.6)) % 580) - 20, x = (int)((Canvas.Hash(k, 62) * rain + rain - (t * (5 + d * 2.6) + Canvas.Hash(k, 61) * 580) * 0.16 % rain) % rain) - 20;
                for (int j = 0; j < len; j++) c.Blend(x - j / 6, y + j, 0xCCE0E4, 0.16 + d * 0.09);
            }
            c.Down = Canvas.H;
            for (int k = 0; k < 17; k++) { int x = 20 + k * 53, y = 163 + (t * 3 + k * 23) % 33; c.Blend(x, y, 0xE0F0F0, 0.7); c.Blend(x, y - 1, 0xE0F0F0, 0.35); } // drips from awnings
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
