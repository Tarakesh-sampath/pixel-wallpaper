using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>The view from a space station: a slowly turning planet, its moon, and a control desk.</summary>
    sealed class SpaceStation : Scene
    {
        struct Spot { public int At; public short Lon, Lat; public float Sun; public float Rim; }

        const int MapW = 1024, MapH = 256, PlanetX = 262, PlanetY = 214, Radius = 142;
        const byte Space = 1, Station = 10;
        int[] day, night; // these three maps take 3 MB, so they are made only when this scene is chosen
        float[] cloud;
        readonly List<Spot> planet = new List<Spot>();

        public override string Name { get { return "Space station"; } }
        public override bool Spans { get { return true; } }

        public override void DrawStill(Canvas c)
        {
            c.Layer = Space;
            for (int y = 0; y < Canvas.H; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    double gas = Canvas.Rough(x * 0.011 + 3, y * 0.016 + 8) * 1.7 - 0.72;
                    c.Set(x, y, Canvas.Tone(new[] { 0x070918, 0x0E1230, 0x1C1C4C, 0x3A2A68, 0x643C80 }, gas, x, y));
                    double h = Canvas.Hash(x, y + 77);
                    if (h > 0.9955) c.Add(x, y, h > 0.9985 ? 0xFFE8C0 : 0xC8D8FF, 0.3 + (h - 0.9955) * 150);
                }
            MakeMaps();
            FindPlanet(c);
            for (int s = 1; s < Kit.Screens(c); s++) RingedPlanet(c, s * Canvas.W + 312, 92);
            c.Disc(94, 66, 15, 0x4C5068); // the moon
            for (int j = -15; j <= 15; j++) for (int i = -15; i <= 15; i++) if (i * i + j * j <= 225 && i + j * 0.4 < 6 - (Canvas.Rough(i * 0.16, j * 0.16) - 0.5) * 6) c.Set(94 + i, 66 + j, Canvas.Rough(i * 0.21 + 9, j * 0.21) > 0.56 ? 0x9898A8 : 0xD0D0D0);
            c.Layer = Station;
            Frame(c);
        }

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

        /// <summary>For each planet pixel: where it falls on the map, and how much sun it gets. The light comes from the upper left.</summary>
        void FindPlanet(Canvas c)
        {
            planet.Clear();
            for (int j = -Radius - 6; j <= Radius + 6; j++)
                for (int i = -Radius - 6; i <= Radius + 6; i++)
                {
                    int x = PlanetX + i, y = PlanetY + j;
                    double u = (double)i / Radius, v = (double)j / Radius, d = u * u + v * v;
                    if (x < 0 || y < 0 || x >= c.Width || y >= Canvas.H || d > 1.08) continue;
                    double z = Math.Sqrt(Math.Max(0, 1 - d)), tu = u * 0.94 + v * 0.34, tv = v * 0.94 - u * 0.34; // tilted axis
                    planet.Add(new Spot
                    {
                        At = y * c.Width + x, Rim = (float)(d > 1 ? -(1.08 - d) / 0.08 : Math.Pow(1 - z, 3)), Sun = (float)(-u * 0.72 - v * 0.52 + z * 0.4),
                        Lon = (short)(Math.Atan2(tu, z) / (2 * Math.PI) * MapW + MapW / 2), Lat = (short)Math.Min(MapH - 1, Math.Acos(Math.Max(-1, Math.Min(1, -tv))) / Math.PI * MapH)
                    });
                }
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

        static void Frame(Canvas c)
        {
            var glassAt = new List<int[]> { new[] { 22, 134, 20, 196 }, new[] { 148, 332, 14, 202 }, new[] { 346, 458, 20, 196 } };
            for (int s = 1; s < Kit.Screens(c); s++) { int o = s * Canvas.W; glassAt.Add(new[] { o + 22, o + 134, 20, 196 }); glassAt.Add(new[] { o + 148, o + 458, 14, 202 }); }
            for (int y = 0; y < Canvas.H; y++)
                for (int x = 0; x < c.Width; x++)
                {
                    bool glass = false; double bevel = 9;
                    foreach (int[] w in glassAt)
                    {
                        int cut = 16, dx = Math.Min(x - w[0], w[1] - x), dy = Math.Min(y - w[2], w[3] - y);
                        double inside = Math.Min(Math.Min(dx, dy), (dx + dy - cut) * 0.7);
                        if (inside >= 0) glass = true; else bevel = Math.Min(bevel, -inside);
                    }
                    if (glass) continue;
                    int panel = Canvas.Tone(new[] { 0x1C2038, 0x2A3050, 0x3C4468 }, 0.5 - y * 0.0014 + (Canvas.Hash(x / 34, y / 27) - 0.5) * 0.25, x, y);
                    c.Set(x, y, bevel < 2 ? 0x0C0E20 : bevel < 4 ? 0x8C98BC : bevel < 7 ? 0x4C5880 : x % 34 == 0 || y % 27 == 0 ? 0x141830 : (x % 34 == 3 || x % 34 == 31) && (y % 27 == 3 || y % 27 == 24) ? 0x7480A4 : panel);
                }
            for (int y = 212; y < Canvas.H; y++) // desk
            {
                int inset = (270 - y) / 2;
                for (int s = 0; s < Kit.Screens(c); s++) for (int x = s * Canvas.W + 30 + inset; x < s * Canvas.W + 450 - inset; x++) c.Set(x, y, y < 214 ? 0x98A4C8 : y > 262 ? 0x141830 : Canvas.Tone(new[] { 0x20264A, 0x30385C, 0x444E78 }, 0.8 - (y - 212) * 0.014, x, y));
            }
            for (int s = 0; s < Kit.Screens(c); s++) foreach (int at in new[] { 86, 204, 316 }) { int x = s * Canvas.W + at; c.Box(x - 2, 218, 74, 36, 0x0C0E20); c.Box(x, 220, 70, 32, 0x0E2438); c.Box(x - 2, 218, 74, 1, 0x7480A4); }
            c.Box(422, 176, 13, 14, 0xC87850); c.Box(422, 176, 4, 14, 0xF0A070); c.Box(420, 174, 17, 3, 0xD88858); // plant pot on the sill
            for (int k = 0; k < 9; k++) { double a = -2.8 + k * 0.31; c.Line(428, 174, 428 + Math.Cos(a) * 13, 172 + Math.Sin(a) * (15 + k % 3 * 4), k % 2 == 0 ? 0x58B070 : 0x347C5C); }
            c.Box(418, 189, 20, 3, 0x8C98BC);
        }

        public override void DrawMoving(Canvas c, Canvas still, int t)
        {
            c.Layer = Space;
            Kit.Stars(c, 70, 601, 230, t, 0.9);
            int turn = (int)(t * 0.11), drift = (int)(t * 0.15);
            foreach (Spot s in planet)
            {
                int x = s.At % c.Width, y = s.At / c.Width;
                if (!c.Shows(x, y)) continue;
                if (s.Rim < 0) { c.Add(x, y, 0x60B8FF, Canvas.Steps(-s.Rim, 4, x, y) * Math.Max(0, s.Sun + 0.25) * 0.8); continue; }
                int at = s.Lat * MapW + (s.Lon + turn) % MapW, rgb = Canvas.Mix(day[at], 0xF8FCFF, Canvas.Steps(cloud[s.Lat * MapW + (s.Lon + drift) % MapW], 3, x, y) * 0.9);
                double lit = Canvas.Steps(Math.Max(0, Math.Min(1, s.Sun * 1.7 + 0.12)), 7, x, y);
                rgb = Canvas.Mix(0x080C24, rgb, lit);
                if (lit < 0.15 && night[at] != 0) rgb = Canvas.Mix(rgb, night[at], 0.85);
                c.Set(x, y, Canvas.Mix(rgb, 0x80D0FF, Canvas.Steps(s.Rim, 5, x, y) * 0.7 * lit));
            }
            double sat = t * 0.5 % (c.Width + 280) - 60; // a passing satellite
            int sx = (int)sat, sy = 50 + (int)(sat * (0.12 / Kit.Screens(c)));
            c.Box(sx, sy, 5, 4, 0xD0D4E0); c.Box(sx - 8, sy + 1, 7, 2, 0x4070C8); c.Box(sx + 6, sy + 1, 7, 2, 0x4070C8); c.Set(sx - 5, sy + 1, 0x90B8F8); c.Set(sx + 9, sy + 1, 0x90B8F8);
            if (t % 30 < 5) c.Glow(sx + 2, sy, 5, 0xFF5050, 0.9);
            c.Layer = Station;
            for (int s = 0; s < Kit.Screens(c); s++) Screens(c, s * Canvas.W, t + s * 211);
            for (int s = 0; s < Kit.Screens(c); s++) for (int k = 0; k < 22; k++) // small lights on the walls and desk
            {
                int x = s * Canvas.W + (k < 12 ? 40 + k * 36 : 172 + (k - 12) * 3), y = k < 12 ? 207 : 258;
                bool on = Canvas.Hash(k + s * 22, t / (14 + k % 5 * 6)) > 0.45;
                c.Box(x, y, 2, 2, on ? new[] { 0x60F0A0, 0xF8C050, 0x60C0FF, 0xF86868 }[k % 4] : 0x2C3454);
            }
            double px = 392 + Math.Sin(t * 0.012) * 9, py = 120 + Math.Sin(t * 0.017) * 13, turnA = t * 0.02; // a pen floating by the window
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
