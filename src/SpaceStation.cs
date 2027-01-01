using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>The view from a space station: a slowly turning planet, its moon, and a control desk.</summary>
    sealed class SpaceStation : Scene
    {
        struct Spot { public int At, Lon; public short Lat; public float Sun, Rim; public bool Seen; }

        const int MapW = 1024, MapH = 256, PlanetX = 720, PlanetY = 1766, Radius = 1400; // in the whole picture, so only its upper edge is seen
        const int Share = 5; // the planet turns so slowly that each frame renews only one of this many rows
        const byte Space = 1, Station = 10;
        int[] day, night; // these three maps take 3 MB, so they are made only when this scene is chosen
        float[] cloud;
        Spot[] planet;
        int[] shown;
        bool fresh;

        public override string Name { get { return "Space station"; } }
        public override bool Large { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            c.Layer = Space;
            for (int y = 0; y < Canvas.AllH; y++)
                for (int x = c.From; x < c.To; x++)
                {
                    double lane = (y - 190 + (x - 720) * 0.16 + 46 * Math.Sin(x * 0.006)) / 105, gas = Canvas.Rough(x * 0.008 + 3, y * 0.012 + 8) * 1.7 - 0.80 + Math.Exp(-lane * lane) * (Canvas.Rough(x * 0.013 + 30, y * 0.02) - 0.40) * 1.6;
                    c.Set(x, y, Canvas.Tone(new[] { 0x060716, 0x0B0E28, 0x161640, 0x2E2260, 0x523084, 0x7C44A4, 0xA868C0 }, gas, x, y));
                    double h = Canvas.Hash(x, y + 77);
                    if (h > 0.9955) c.Add(x, y, h > 0.9985 ? 0xFFE8C0 : 0xC8D8FF, 0.3 + (h - 0.9955) * 150);
                }
            MakeMaps();
            FindPlanet(c);
            RingedPlanet(c, 1196, 150);
            c.Disc(214, 318, 15, 0x4C5068); // the moon
            for (int j = -15; j <= 15; j++) for (int i = -15; i <= 15; i++) if (i * i + j * j <= 225 && i + j * 0.4 < 6 - (Canvas.Rough(i * 0.16, j * 0.16) - 0.5) * 6) c.Set(214 + i, 318 + j, Canvas.Rough(i * 0.21 + 9, j * 0.21) > 0.56 ? 0x9898A8 : 0xD0D0D0);
            c.Layer = Station;
            Frame(c);
        }

        public override void Left() { day = night = shown = null; cloud = null; planet = null; }

        void MakeMaps()
        {
            day = new int[MapW * MapH]; night = new int[MapW * MapH]; cloud = new float[MapW * MapH];
            for (int y = 0; y < MapH; y++)
                for (int x = 0; x < MapW; x++)
                {
                    double join = Math.Max(0, (x - MapW + 200) / 200.0), cold = Math.Abs(y - MapH / 2) / (MapH / 2.0);
                    double land = Wrapped(x, y, 0.013, 0.021, 4, join), dry = Wrapped(x, y, 0.03, 0.04, 40, join), air = Wrapped(x, y, 0.018, 0.05, 70, join);
                    bool ice = cold > 0.8 - dry * 0.12;
                    int i = y * MapW + x;
                    day[i] = ice ? 0xE8F4F8 : land > 0.53 ? Canvas.Tone(new[] { 0x3C7C50, 0x60944C, 0xA8A060, 0xC89C68 }, (dry - 0.3) * 1.8 + (land - 0.53) * 1.5, x, y) : Canvas.Tone(new[] { 0x3CA0B8, 0x2870A8, 0x1C4C8C, 0x183C78 }, (0.53 - land) * 7, x, y);
                    night[i] = land > 0.54 && !ice && Canvas.Hash(x, y + 50) > 0.86 && Canvas.Noise(x * 0.07, y * 0.07) > 0.52 ? 0xFFC060 : 0;
                    cloud[i] = (float)Math.Max(0, Math.Min(1, (air - 0.52) * 5));
                }
        }

        static double Wrapped(int x, int y, double sx, double sy, int seed, double join)
        {
            double a = Canvas.Rough(x * sx + seed, y * sy + seed);
            return join <= 0 ? a : a + (Canvas.Rough((x - MapW) * sx + seed, y * sy + seed) - a) * join;
        }

        /// <summary>For each planet pixel: where it falls on the map, and how much sun it gets. The light comes from the left, so it is night on the right.</summary>
        void FindPlanet(Canvas c)
        {
            var all = new List<Spot>();
            for (int y = PlanetY - Radius - 16; y < Canvas.AllH; y++)
                for (int x = c.From; x < c.To; x++)
                {
                    double dx = x - PlanetX, dy = PlanetY - y, far = Math.Sqrt(dx * dx + dy * dy) - Radius;
                    if (far > 15) continue;
                    double z = far > 0 ? 0 : Math.Sqrt(1 - Math.Pow(1 + far / Radius, 2)), angle = Math.Atan2(dx, dy); // z: how much it faces us
                    all.Add(new Spot { At = y * c.Width + x, Rim = (float)(far > 0 ? -(15 - far) / 15 : Math.Max(0, 1 - z * 5.5)), Sun = (float)(0.62 - dx / 980 + z * 0.3), Lon = (int)(MapW + angle * 640 * (1 - z * 0.25) + MapW / 2), Lat = (short)Math.Min(MapH - 1, 34 + z * 400) });
                }
            planet = all.ToArray(); shown = new int[planet.Length]; fresh = true;
        }

        /// <summary>A far planet with rings; the light comes from the upper left here too.</summary>
        static void RingedPlanet(Canvas c, int px, int py)
        {
            const int R = 38;
            for (int j = -R * 2; j <= R * 2; j++)
                for (int i = -R * 3; i <= R * 3; i++)
                {
                    double u = (double)i / R, v = (double)j / R, d = u * u + v * v;
                    double along = u * 0.95 - v * 0.31, across = (v * 0.95 + u * 0.31) / 0.26, ring = Math.Sqrt(along * along + across * across);
                    bool front = across > 0, body = d <= 1;
                    if (body)
                    {
                        double z = Math.Sqrt(1 - d), sun = -u * 0.72 - v * 0.52 + z * 0.4, belt = Math.Sin((v * 0.95 + u * 0.31) * 13 + Canvas.Noise(i * 0.07, j * 0.1) * 1.6);
                        int rgb = belt > 0.35 ? 0xF0C890 : belt > -0.4 ? 0xD89C70 : 0xA86C64;
                        c.Set(px + i, py + j, Canvas.Mix(0x120E28, rgb, Canvas.Steps(Math.Max(0, Math.Min(1, sun * 1.5 + 0.15)), 7, i + 200, j + 200)));
                    }
                    if (ring < 1.35 || ring > 2.35 || ring > 1.86 && ring < 1.96 || body && !front) continue;
                    c.Blend(px + i, py + j, (int)(ring * 14) % 2 == 0 ? 0xE8D0B0 : 0xB49088, u > 0.2 && !front && d < 2.6 ? 0.25 : 0.85); // the planet's shadow falls on the rings behind it
                }
        }

        /// <summary>One wide window over all screens, with a strut where two screens meet; below it a desk on both sides and a rail in the middle.</summary>
        static void Frame(Canvas c)
        {
            const int L = 26, R = 1414, T = 22, B = 470, Cut = 120;
            for (int y = 0; y < Canvas.AllH; y++)
                for (int x = c.From; x < c.To; x++)
                {
                    int dx = Math.Min(x - L, R - x), dy = Math.Min(y - T, B - y), corner = y < 270 ? Cut : 40, strut = Math.Min(Math.Abs(x - 480), Math.Abs(x - 960)) - 7;
                    double inside = Math.Min(Math.Min(Math.Min(dx, dy), (dx + dy - corner) * 0.7), strut);
                    if (inside >= 0) continue;
                    double bevel = -inside;
                    int panel = Canvas.Tone(new[] { 0x141830, 0x1C2038, 0x2A3050, 0x3C4468 }, 0.55 - Math.Abs(y - 300) * 0.0012 + (Canvas.Hash(x / 34, y / 27) - 0.5) * 0.25, x, y);
                    c.Set(x, y, bevel < 2 ? 0x0C0E20 : bevel < 4 ? 0x8C98BC : bevel < 7 ? 0x4C5880 : x % 34 == 0 || y % 27 == 0 ? 0x10142A : (x % 34 == 3 || x % 34 == 31) && (y % 27 == 3 || y % 27 == 24) ? 0x7480A4 : panel);
                }
            c.Down = Canvas.H;
            for (int y = 212; y < Canvas.H; y++) // desks left and right, and the floor between them
            {
                int inset = (270 - y) / 2;
                foreach (int o in new[] { 0, 960 }) for (int x = o + 30 + inset; x < o + 450 - inset; x++) c.Set(x, y, y < 214 ? 0x98A4C8 : y > 262 ? 0x141830 : Canvas.Tone(new[] { 0x20264A, 0x30385C, 0x444E78 }, 0.8 - (y - 212) * 0.014, x, y));
                if (y > 232) for (int x = 472; x < 968; x++) { double shine = Math.Exp(-Math.Pow((x - 720) / (40.0 + (y - 232) * 2), 2)); c.Set(x, y, y == 233 ? 0x7480A4 : Canvas.Tone(new[] { 0x10142A, 0x1A2040, 0x283460, 0x3C5C90, 0x60A0C8 }, 0.25 + shine * 0.55 * (1 - (y - 233) / 60.0) + (Math.Abs(x - 720) * 24 / (y - 150) % 9 < 1 ? -0.2 : 0), x, y)); }
            }
            foreach (int o in new[] { 0, 960 }) foreach (int at in new[] { 86, 204, 316 }) { int x = o + at; c.Box(x - 2, 218, 74, 36, 0x0C0E20); c.Box(x, 220, 70, 32, 0x0E2438); c.Box(x - 2, 218, 74, 1, 0x7480A4); }
            c.Box(490, 208, 460, 3, 0x8C98BC); c.Box(490, 211, 460, 1, 0x3C4468); for (int x = 500; x < 950; x += 55) { c.Box(x, 211, 3, 23, 0x4C5880); c.Box(x, 211, 1, 23, 0x8C98BC); } // rail
            Watcher(c, 720, 246);
            c.Box(452, 176, 13, 14, 0xC87850); c.Box(452, 176, 4, 14, 0xF0A070); c.Box(450, 174, 17, 3, 0xD88858); // plant pot on a shelf
            for (int k = 0; k < 9; k++) { double a = -2.8 + k * 0.31; c.Line(458, 174, 458 + Math.Cos(a) * 13, 172 + Math.Sin(a) * (15 + k % 3 * 4), k % 2 == 0 ? 0x58B070 : 0x347C5C); }
            c.Box(446, 190, 28, 3, 0x8C98BC);
        }

        /// <summary>An astronaut with the helmet off one arm, seen from behind; the planet lights the edges.</summary>
        static void Watcher(Canvas c, int x, int foot)
        {
            const int Suit = 0xB8C0D4, Shade = 0x7C86A4, Dark = 0x4A5272;
            c.Box(x - 9, foot - 20, 8, 19, Shade); c.Box(x + 1, foot - 20, 8, 19, Dark); c.Box(x - 9, foot - 20, 2, 19, Suit); c.Box(x + 7, foot - 20, 2, 19, Suit); c.Box(x - 10, foot - 3, 9, 4, 0x303650); c.Box(x + 1, foot - 3, 9, 4, 0x303650);
            c.Box(x - 11, foot - 45, 22, 26, Shade); c.Box(x - 11, foot - 45, 3, 26, Suit); c.Box(x + 8, foot - 45, 3, 26, Suit); c.Box(x - 8, foot - 44, 16, 19, Dark); c.Box(x - 7, foot - 43, 14, 17, 0x606A8C); c.Box(x - 7, foot - 43, 14, 2, 0x98A4C0); c.Box(x - 4, foot - 36, 3, 3, 0xF06058); c.Box(x + 2, foot - 36, 3, 3, 0x60C0FF); // life support on the back
            c.Box(x - 16, foot - 44, 5, 20, Shade); c.Box(x - 16, foot - 44, 2, 20, Suit); c.Box(x + 11, foot - 44, 5, 20, Shade); c.Box(x + 14, foot - 44, 2, 20, Suit); c.Box(x - 16, foot - 25, 5, 4, 0xD87858); c.Box(x + 11, foot - 25, 5, 4, 0xD87858);
            for (int i = -9; i <= 9; i++) for (int j = -9; j <= 9; j++) { int d = i * i + j * j; if (d <= 84) c.Set(x + i, foot - 54 + j, d > 60 ? 0xE0E8F4 : j > 4 ? Dark : i + j < -5 ? Suit : Shade); }
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Space;
            c.Down = 0; Kit.Stars(c, 130, 601, 420, t, 1); Kit.ShootingStar(c, t, 15);
            int turn = (int)(t * 0.11), drift = (int)(t * 0.15);
            for (int n = 0; n < planet.Length; n++)
            {
                Spot s = planet[n];
                int x = s.At % c.Width, y = s.At / c.Width;
                if (fresh) planet[n].Seen = s.Seen = c.Shows(x, y);
                if (!s.Seen) continue;
                if (s.Rim < 0) { c.Add(x, y, 0x58B0FF, Canvas.Steps(-s.Rim * -s.Rim, 5, x, y) * Math.Max(0.12, Math.Min(1, s.Sun + 0.3)) * 0.95); continue; }
                if (fresh || (y + t) % Share == 0)
                {
                    int at = s.Lat * MapW + (s.Lon + turn) % MapW, rgb = Canvas.Mix(day[at], 0xF8FCFF, Canvas.Steps(cloud[s.Lat * MapW + (s.Lon + drift) % MapW], 3, x, y) * 0.9);
                    double lit = Canvas.Steps(Math.Max(0, Math.Min(1, s.Sun * 1.5 + 0.12)), 7, x, y);
                    rgb = Canvas.Mix(0x080C24, rgb, lit);
                    if (lit < 0.3 && night[at] != 0) rgb = Canvas.Mix(rgb, night[at], 0.85);
                    shown[n] = Canvas.Mix(rgb, 0x90D8FF, Canvas.Steps(s.Rim, 6, x, y) * 0.8 * Math.Max(0.25, lit));
                }
                c.Put(s.At, shown[n]);
            }
            fresh = false;
            c.Down = Canvas.H;
            double sat = (t + 900) * 0.5 % (c.Width + 280) - 60; // a passing satellite
            int sx = (int)sat, sy = 22 + (int)(sat * (0.12 / Kit.Screens(c)));
            c.Box(sx, sy, 5, 4, 0xD0D4E0); c.Box(sx - 8, sy + 1, 7, 2, 0x4070C8); c.Box(sx + 6, sy + 1, 7, 2, 0x4070C8); c.Set(sx - 5, sy + 1, 0x90B8F8); c.Set(sx + 9, sy + 1, 0x90B8F8);
            if (t % 30 < 5) c.Glow(sx + 2, sy, 5, 0xFF5050, 0.9);
            c.Layer = Station;
            for (int s = 0; s < Kit.Screens(c); s += 2) Screens(c, s * Canvas.W, t + s * 211);
            for (int s = 0; s < Kit.Screens(c); s++) for (int k = 0; k < 22; k++) // small lights on the walls and desk
            {
                int x = s * Canvas.W + (k < 12 ? 40 + k * 36 : 172 + (k - 12) * 3), y = k < 12 ? 206 : 258;
                if (s == 1 && (k >= 12 || k > 3 && k < 8)) continue;
                bool on = Canvas.Hash(k + s * 22, t / (14 + k % 5 * 6)) > 0.45;
                c.Box(x, y, 2, 2, on ? new[] { 0x60F0A0, 0xF8C050, 0x60C0FF, 0xF86868 }[k % 4] : 0x2C3454);
            }
            double px = 872 + Math.Sin(t * 0.012) * 9, py = 120 + Math.Sin(t * 0.017) * 13, turnA = t * 0.02; // a pen floating by the window
            c.Line(px - Math.Cos(turnA) * 6, py - Math.Sin(turnA) * 6, px + Math.Cos(turnA) * 6, py + Math.Sin(turnA) * 6, 0xE8E0D0); c.Set((int)(px + Math.Cos(turnA) * 7), (int)(py + Math.Sin(turnA) * 7), 0xF06058);
        }

        static void Screens(Canvas c, int o, int t)
        {
            for (int i = 0; i < 70; i++) // left: pulse line, middle: orbit map, right: bars
            {
                double u = (i + t * 0.7) % 35;
                int y = 236 - (int)(u > 14 && u < 21 ? Math.Sin((u - 14) * 1.8) * 10 : Math.Sin(u * 0.4) * 1.5);
                c.Set(o + 86 + i, y, 0x60F0B0); c.Blend(o + 86 + i, y + 1, 0x60F0B0, 0.4); if (i % 10 == 0) for (int j = 221; j < 251; j += 3) c.Set(o + 86 + i, j, 0x1C4458);
                double orbit = i * Math.PI * 2 / 70; c.Set(o + 204 + i, 236 + (int)(Math.Sin(orbit) * 10), 0xF8C060); c.Set(o + 204 + i, 236 - (int)(Math.Sin(orbit) * 10), 0x2C6080);
            }
            c.Disc(o + 239, 236, 4, 0x3890C0); double at = t * 0.3 % 70; c.Disc(o + 204 + at, 236 + Math.Sin(at * Math.PI * 2 / 70) * 10, 1, 0xFFFFFF);
            for (int k = 0; k < 11; k++) { int h = 4 + (int)(Canvas.Noise(t * 0.05, k * 3.1) * 23); c.Box(o + 319 + k * 6, 250 - h, 4, h, h > 20 ? 0xF87868 : 0x58B8F0); c.Box(o + 319 + k * 6, 250 - h, 4, 1, 0xD0F0FF); }
        }
    }
}
