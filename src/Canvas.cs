using System;

namespace PixelDesk
{
    /// <summary>A picture of 480 x 270 for one screen, or wider for a scene that runs across several. Colours are 0xRRGGBB. Layers let moving things pass behind nearer things.</summary>
    sealed class Canvas
    {
        /// <summary>The part that one screen shows.</summary>
        public const int W = 480, H = 270;
        /// <summary>A large scene: 3 screens wide and 2 high. Every arrangement of screens shows a part of it.</summary>
        public const int AllW = W * 3, AllH = H * 2;
        public readonly int Width, Height;
        /// <summary>Added to every place that is drawn, for things that count from the lower row or from another screen.</summary>
        public int Down, Right;
        int left, top, right, bottom; // the part that some screen shows; nothing is drawn outside it
        static readonly double[] dither = MakeDither();

        public readonly uint[] Px;
        readonly byte[] nearest;
        readonly bool recordLayers;

        /// <summary>The layer being drawn. Pixels already owned by a higher layer are left alone.</summary>
        public byte Layer;

        /// <summary>A still picture, which remembers the layer of every pixel.</summary>
        public Canvas(int width, int height = H) { Width = right = width; Height = bottom = height; Px = new uint[width * height]; nearest = new byte[width * height]; recordLayers = true; }

        /// <summary>A moving frame drawn over a still picture; it obeys the still picture's layers.</summary>
        public Canvas(Canvas still, uint[] pixels) { Width = right = still.Width; Height = bottom = still.Height; Px = pixels; nearest = still.nearest; }

        public void See(int x0, int y0, int x1, int y1) { left = x0; top = y0; right = x1; bottom = y1; }
        /// <summary>The columns worth drawing.</summary>
        public int From { get { return left - Right; } }
        public int To { get { return right - Right; } }
        public bool SeesRow(int y) { y += Down; return y >= top && y < bottom; }

        static double[] MakeDither()
        {
            var d = new double[16];
            for (int y = 0; y < 4; y++)
                for (int x = 0; x < 4; x++)
                {
                    int q = x ^ y;
                    d[y * 4 + x] = (((q & 1) << 3 | (y & 1) << 2 | (q & 2) | (y & 2) >> 1) + 0.5) / 16;
                }
            return d;
        }

        public static double Dither(int x, int y) { return dither[(y & 3) * 4 + (x & 3)]; }

        public bool Shows(int x, int y) { y += Down; x += Right; return x >= left && y >= top && x < right && y < bottom && nearest[y * Width + x] <= Layer; }

        public int Get(int x, int y) { y += Down; x += Right; return (int)(Px[y * Width + x] & 0xFFFFFF); }

        public void Set(int x, int y, int rgb)
        {
            if (Shows(x, y)) Put((y + Down) * Width + x + Right, rgb);
        }

        /// <summary>Writes pixel number i without checking it. Call only after Shows said yes.</summary>
        public void Put(int i, int rgb)
        {
            Px[i] = 0xFF000000u | (uint)rgb;
            if (recordLayers) nearest[i] = Layer;
        }

        public void Blend(int x, int y, int rgb, double a)
        {
            if (a <= 0 || !Shows(x, y)) return;
            int i = (y + Down) * Width + x + Right;
            Put(i, Mix((int)(Px[i] & 0xFFFFFF), rgb, a));
        }

        /// <summary>Adds light instead of covering what is there.</summary>
        public void Add(int x, int y, int rgb, double a)
        {
            if (a <= 0 || !Shows(x, y)) return;
            uint p = Px[(y + Down) * Width + x + Right];
            int r = Math.Min(255, (int)((p >> 16 & 255) + (rgb >> 16 & 255) * a));
            int g = Math.Min(255, (int)((p >> 8 & 255) + (rgb >> 8 & 255) * a));
            int b = Math.Min(255, (int)((p & 255) + (rgb & 255) * a));
            Px[(y + Down) * Width + x + Right] = 0xFF000000u | (uint)(r << 16 | g << 8 | b);
        }

        public void Box(int x, int y, int w, int h, int rgb)
        {
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, rgb);
        }

        public void Line(double x0, double y0, double x1, double y1, int rgb)
        {
            int n = (int)Math.Max(Math.Abs(x1 - x0), Math.Abs(y1 - y0)) + 1;
            for (int i = 0; i <= n; i++) Set((int)Math.Round(x0 + (x1 - x0) * i / n), (int)Math.Round(y0 + (y1 - y0) * i / n), rgb);
        }

        public void Disc(double cx, double cy, double r, int rgb)
        {
            for (int y = (int)(cy - r); y <= cy + r; y++)
                for (int x = (int)(cx - r); x <= cx + r; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r + 0.5) Set(x, y, rgb);
        }

        /// <summary>Soft light in five dithered steps, so it still looks like pixel art.</summary>
        public void Glow(double cx, double cy, double r, int rgb, double strength)
        {
            for (int y = (int)(cy - r); y <= cy + r; y++)
                for (int x = (int)(cx - r); x <= cx + r; x++)
                {
                    double square = (x - cx) * (x - cx) + (y - cy) * (y - cy);
                    if (square >= r * r || !Shows(x, y)) continue; // skip the square root outside the circle or behind something
                    double d = Math.Sqrt(square) / r;
                    if (d < 1) Add(x, y, rgb, Steps((1 - d) * (1 - d), 5, x, y) * strength);
                }
        }

        /// <summary>Picks a colour from a list for v in 0..1, mixing neighbours with a dither pattern.</summary>
        public static int Tone(int[] ramp, double v, int x, int y)
        {
            double f = Math.Max(0, Math.Min(0.9999, v)) * (ramp.Length - 1);
            int k = (int)f;
            return ramp[(f - k - 0.2) / 0.6 > Dither(x, y) ? k + 1 : k];
        }

        public static double Steps(double v, int n, int x, int y)
        {
            double f = v * n;
            int k = (int)f;
            if (k > f) k--; // round down for negative values too
            return (double)(k + (f - k > Dither(x, y) ? 1 : 0)) / n;
        }

        public static int Mix(int a, int b, double k)
        {
            if (k >= 1) return b;
            int r = (int)((a >> 16 & 255) + ((b >> 16 & 255) - (a >> 16 & 255)) * k);
            int g = (int)((a >> 8 & 255) + ((b >> 8 & 255) - (a >> 8 & 255)) * k);
            int bl = (int)((a & 255) + ((b & 255) - (a & 255)) * k);
            return r << 16 | g << 8 | bl;
        }

        /// <summary>A repeatable pseudo-random number in 0..1 for a grid point.</summary>
        public static double Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)x * 0x9E3779B1u ^ (uint)y * 0x85EBCA77u;
                h = (h ^ h >> 15) * 0x2C1B3C6Du;
                h = (h ^ h >> 12) * 0x297A2D39u;
                return ((h ^ h >> 15) & 0xFFFFFF) / 16777216.0;
            }
        }

        public static double Noise(double x, double y)
        {
            int ix = (int)Math.Floor(x), iy = (int)Math.Floor(y);
            double fx = x - ix, fy = y - iy;
            fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            double a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
            return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
        }

        /// <summary>Three sizes of noise added together, about 0..1.</summary>
        public static double Rough(double x, double y)
        {
            return Noise(x, y) * 0.57 + Noise(x * 2.1 + 9, y * 2.1 + 5) * 0.28 + Noise(x * 4.3 + 3, y * 4.3 + 7) * 0.15;
        }
    }

    /// <summary>Canvas.Noise along one row. It keeps the four corner values until x enters the next cell, so most pixels need no hashing.</summary>
    struct NoiseRow
    {
        readonly int row;
        readonly double fy;
        int cell;
        bool ready;
        double a, across, down, twist;

        public NoiseRow(double y) : this()
        {
            row = (int)Math.Floor(y);
            double f = y - row;
            fy = f * f * (3 - 2 * f);
        }

        public double At(double x)
        {
            int ix = (int)x;
            if (ix > x) ix--;
            if (ix != cell || !ready) Enter(ix);
            double fx = x - ix;
            fx = fx * fx * (3 - 2 * fx);
            return a + across * fx + down + twist * fx * fy;
        }

        void Enter(int ix)
        {
            a = Canvas.Hash(ix, row);
            double b = Canvas.Hash(ix + 1, row), c = Canvas.Hash(ix, row + 1), d = Canvas.Hash(ix + 1, row + 1);
            across = b - a; down = (c - a) * fy; twist = a - b - c + d;
            cell = ix; ready = true;
        }
    }
}
