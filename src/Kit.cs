using System;

namespace PixelDesk
{
    /// <summary>Drawing pieces that several scenes share.</summary>
    static class Kit
    {
        public static int Screens(Canvas c) { return c.Width / Canvas.W; }

        /// <summary>For ground shaped for one screen: every second screen gets its mirror image, so the ground meets where the screens meet.</summary>
        public static double Fold(Canvas c, double x)
        {
            if (c.Width == Canvas.W) return x;
            double m = (x % (2 * Canvas.W) + 2 * Canvas.W) % (2 * Canvas.W);
            return m <= Canvas.W ? m : 2 * Canvas.W - m;
        }

        /// <summary>Where a thing that stands at x on the first screen stands on screen s, on the ground made by Fold.</summary>
        public static double Place(int s, double x) { return s * Canvas.W + (s % 2 == 0 ? x : Canvas.W - x); }

        public static void Sky(Canvas c, int[] ramp, double horizon, double curve)
        {
            for (int y = 0; y < c.Height; y++)
                for (int x = c.From; x < c.To; x++) c.Set(x, y, Canvas.Tone(ramp, Math.Pow(y / horizon, curve), x, y));
        }

        public static void Stars(Canvas c, int count, int seed, int depth, int t, double bright)
        {
            for (int i = 0; i < count * Screens(c); i++)
            {
                int x = (int)(Canvas.Hash(i, seed) * c.Width), y = (int)(Canvas.Hash(i, seed + 1) * depth);
                c.Add(x, y, 0xD8E4FF, bright * (0.45 + 0.4 * Math.Sin(t * 0.06 + i * 2.1)) * (1 - 0.8 * y / depth));
            }
        }

        /// <summary>A mountain range that fades into haze towards its foot.</summary>
        public static void Range(Canvas c, int seed, int baseY, double size, double height, int bottom, int rock, int haze)
        {
            for (int x = c.From; x < c.To; x++)
            {
                int top = (int)(baseY - Canvas.Rough(x / size + seed * 7.3, seed) * height);
                for (int y = top; y < bottom; y++)
                    c.Set(x, y, Canvas.Mix(rock, haze, Canvas.Steps(Math.Min(1, (y - top) / 44.0 * 0.85 + (y - top < 2 ? 0.3 : 0)), 5, x, y)));
            }
        }

        public static void Smoke(Canvas c, double x, double y, int t, int puffs, double rise, double drift, int rgb, double strength)
        {
            double life = puffs * 11;
            for (int k = 0; k < puffs; k++)
            {
                double age = (t * 0.28 + k * 11) % life;
                double cx = x + Math.Sin(age * 0.11 + k) * 2 + age * drift, cy = y - age * rise, r = 2 + age * 0.09;
                for (int j = (int)(cy - r); j <= cy + r; j++)
                    for (int i = (int)(cx - r); i <= cx + r; i++)
                    {
                        double d = Math.Sqrt((i - cx) * (i - cx) + (j - cy) * (j - cy)) / r;
                        if (d < 1) c.Blend(i, j, rgb, Canvas.Steps(1 - d, 4, i, j) * strength * (1 - age / life));
                    }
            }
        }

        /// <summary>Water that mirrors the still picture above it, broken up by waves that grow towards the viewer.</summary>
        public static void Mirror(Canvas c, Canvas still, int t, int top, double squash, int deep, int lit, double fadeFar, double fadeNear, double waves)
        {
            for (int y = top; y < Canvas.H; y++)
            {
                if (!c.SeesRow(y)) continue;
                double down = y - top, near = down / (Canvas.H - top), v = down * 0.62 - down * down * 0.0015;
                int from = Math.Max(0, top - 1 - (int)(down * squash));
                double row = Math.Sin(y * 0.8 - t * 0.08) * (0.6 + near * 3) * waves;
                var waveRow = new NoiseRow(v - t * 0.04);
                for (int x = c.From; x < c.To; x++)
                {
                    if (!c.Shows(x, y)) continue;
                    double wave = waveRow.At(x * 0.05 + t * 0.011);
                    int sx = Math.Max(0, Math.Min(c.Width - 1, (int)(x + row + (wave - 0.5) * (4 + near * 12) * waves)));
                    int rgb = Canvas.Mix(still.Get(sx, from), deep, fadeFar + (fadeNear - fadeFar) * near);
                    if (wave > 0.72) rgb = Canvas.Mix(rgb, lit, 0.34 * waves);
                    else if (wave < 0.22) rgb = Canvas.Mix(rgb, deep, 0.4);
                    c.Put((y + c.Down) * c.Width + x, rgb);
                }
            }
        }

        public static void Palm(Canvas c, double x, double foot, int height, double lean, double size, double sway, int dark, int mid, int light)
        {
            for (int j = 0; j < height; j++)
            {
                double u = (double)j / height, px = x + (lean + sway) * u * u, w = size * (0.13 - u * 0.06);
                for (double i = -w; i <= w; i++) c.Set((int)Math.Round(px + i), (int)foot - j, j % 4 == 0 || i > w * 0.3 ? dark : i < -w * 0.3 ? light : mid);
            }
            double tx = x + lean + sway, ty = foot - height;
            for (int k = 0; k < 10; k++) // an even number, so no leaf points straight up
            {
                double a = -Math.PI * 1.13 + k * Math.PI * 1.26 / 9, len = size * (0.85 + 0.35 * Canvas.Hash(k, (int)x));
                int side = Math.Cos(a) < 0 ? 1 : -1, steps = (int)(size * 1.6);
                for (int s = 0; s <= steps; s++)
                {
                    double u = (double)s / steps, fx = tx + Math.Cos(a) * len * u + sway * u * 0.6, fy = ty + Math.Sin(a) * len * u * 0.8 + u * u * len * 0.62;
                    int leaf = (int)((1 - Math.Abs(u - 0.45) * 1.7) * size * 0.27);
                    for (int q = 0; q <= leaf; q++) if (q == 0 || (s & 1) == 0 || q < leaf / 2) c.Set((int)(fx + side * q * 0.3), (int)fy + q, q == 0 ? light : q < 2 + leaf / 3 ? mid : dark);
                }
            }
            c.Disc(tx, ty + 2, Math.Max(1, size * 0.07), dark);
        }

        /// <summary>Draws letters as pixels; each letter in the picture names a colour in the palette, '.' is empty.</summary>
        public static void Stamp(Canvas c, int x, int y, string[] picture, string letters, int[] colours, bool flip)
        {
            for (int j = 0; j < picture.Length; j++)
                for (int i = 0; i < picture[j].Length; i++)
                {
                    int k = letters.IndexOf(picture[j][i]);
                    if (k >= 0) c.Set(x + (flip ? picture[j].Length - 1 - i : i), y + j, colours[k]);
                }
        }

        /// <summary>A crown of leaves: dark ones first, then lighter ones towards the top.</summary>
        public static void Leaves(Canvas c, double x, double y, double wide, double high, int dark, int mid, int light, int seed, int flower)
        {
            int n = (int)(wide * high / 4.5);
            for (int pass = 0; pass < (flower == 0 ? 3 : 4); pass++)
                for (int i = 0; i < (pass == 0 ? n : pass == 3 ? n / 11 : n / 2); i++)
                {
                    double a = Canvas.Hash(i, seed + pass * 7) * Math.PI * 2, r = Math.Sqrt(Canvas.Hash(i, seed + 50 + pass * 7)) * (0.82 + 0.22 * Math.Sin(a * 5 + seed) + 0.12 * Math.Sin(a * 9));
                    double px = x + Math.Cos(a) * r * wide, py = y + Math.Sin(a) * r * high - pass * high * 0.10;
                    if (pass > 0 && Canvas.Noise(px * 0.07 + seed, py * 0.11) < (pass == 1 ? 0.36 : 0.56)) continue; // gaps make clumps
                    int rgb = pass == 0 ? dark : pass == 1 ? mid : pass == 2 ? light : flower;
                    c.Box((int)px - 2, (int)py, pass == 0 ? 6 : 4, 2, rgb); c.Box((int)px - 1, (int)py - 1, pass == 0 ? 4 : 2, pass == 0 ? 4 : 3, rgb);
                }
        }

        /// <summary>A shooting star now and then, high up; it is drawn on the sky, so everything else hides it.</summary>
        public static void ShootingStar(Canvas c, int t, int seed)
        {
            const int Slot = 280, Life = 26;
            int turn = t / Slot, age = t % Slot - 30 - (int)(Canvas.Hash(turn, seed) * 180);
            if (age < 0 || age >= Life) return;
            double x0 = 200 + Canvas.Hash(turn, seed + 1) * (c.Width - 400), y0 = 20 + Canvas.Hash(turn, seed + 2) * 240, way = Canvas.Hash(turn, seed + 3) < 0.5 ? -1 : 1, fade = Math.Min(1, (Life - age) / 9.0);
            for (int k = 0; k < 40 && age * 7 > k; k++) c.Blend((int)(x0 + way * (age * 7 - k)), (int)(y0 + (age * 7 - k) * 0.36), 0xF4FCFF, fade * Math.Pow(1 - k / 40.0, 1.5));
        }

        public static void Bird(Canvas c, double x, double y, bool up, int rgb)
        {
            int d = up ? -1 : 1;
            c.Set((int)x, (int)y, rgb); c.Set((int)x - 1, (int)y + d, rgb); c.Set((int)x + 1, (int)y + d, rgb);
        }
    }
}
