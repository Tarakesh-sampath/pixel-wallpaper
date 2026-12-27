using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>Turns a program's own icon into a small picture with few colours.</summary>
    static class PixelIcon
    {
        const int Colours = 14, Large = 256, Small = 48, Seen = 40, IconOnly = 4, CloseEnough = 300;
        const double LeastFilled = 0.08;

        [ComImport, Guid("bcc18b79-ba16-442f-80c4-8a59c30c463b"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IImageFactory { [PreserveSig] int GetImage(Pt size, int flags, out IntPtr bitmap); }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        static extern int SHCreateItemFromParsingName(string path, IntPtr context, [MarshalAs(UnmanagedType.LPStruct)] Guid id, out IImageFactory item);
        [DllImport("gdi32.dll")]
        static extern int GetDIBits(IntPtr dc, IntPtr bitmap, int first, int count, byte[] pixels, ref BitmapInfoHeader info, int usage);

        /// <summary>side x side colours, with PanelView.Clear where the icon is empty. Null if Windows gives no icon.</summary>
        public static int[] Of(string file, int side)
        {
            byte[] icon = Read(file, Large);
            if (icon == null) return null;
            int seen = 0;
            for (int i = 3; i < icon.Length; i += 4) if (icon[i] > Seen) seen++;
            if (seen > Large * Large * LeastFilled) return From(icon, Large, side);
            icon = Read(file, Small); // Windows puts a small icon in the middle of an empty large one
            return icon == null ? null : From(icon, Small, side);
        }

        /// <summary>From n x n pixels: blue, green, red, how solid; colours already multiplied by how solid they are.</summary>
        public static int[] From(byte[] pixels, int n, int side) { return FewColours(Shrink(pixels, n, side)); }

        static byte[] Read(string file, int side)
        {
            IImageFactory item;
            if (SHCreateItemFromParsingName(file, IntPtr.Zero, typeof(IImageFactory).GUID, out item) != 0) return null;
            IntPtr bitmap;
            int failed = item.GetImage(new Pt { X = side, Y = side }, IconOnly, out bitmap);
            Marshal.ReleaseComObject(item);
            if (failed != 0) return null;
            var pixels = new byte[side * side * 4];
            BitmapInfoHeader info = BitmapInfoHeader.For(side, side);
            IntPtr dc = Native.CreateCompatibleDC(IntPtr.Zero);
            int rows = GetDIBits(dc, bitmap, 0, side, pixels, ref info, 0);
            Native.DeleteDC(dc);
            Native.DeleteObject(bitmap);
            return rows == side ? pixels : null;
        }

        /// <summary>Cuts off the empty edges, then averages blocks of pixels. A block stays if at least half of it is filled.</summary>
        static int[] Shrink(byte[] from, int n, int side)
        {
            int x0 = n, y0 = n, x1 = 0, y1 = 0;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                    if (from[(y * n + x) * 4 + 3] > Seen) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x + 1); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y + 1); }
            double size = Math.Max(Math.Max(x1 - x0, y1 - y0), 1), left = (x0 + x1 - size) / 2, top = (y0 + y1 - size) / 2, step = size / side;
            var to = new int[side * side];
            for (int y = 0; y < side; y++)
                for (int x = 0; x < side; x++)
                {
                    int fromX = (int)Math.Floor(left + x * step), toX = Math.Max(fromX + 1, (int)Math.Floor(left + (x + 1) * step));
                    int fromY = (int)Math.Floor(top + y * step), toY = Math.Max(fromY + 1, (int)Math.Floor(top + (y + 1) * step));
                    int r = 0, g = 0, b = 0, a = 0;
                    for (int j = Math.Max(0, fromY); j < Math.Min(n, toY); j++)
                        for (int i = Math.Max(0, fromX); i < Math.Min(n, toX); i++)
                        {
                            int p = (j * n + i) * 4;
                            b += from[p]; g += from[p + 1]; r += from[p + 2]; a += from[p + 3];
                        }
                    bool filled = a >= 127 * (toX - fromX) * (toY - fromY) && a > 0; // colours arrive multiplied by how solid they are
                    to[y * side + x] = filled ? Part(r, a) << 16 | Part(g, a) << 8 | Part(b, a) : PanelView.Clear;
                }
            return to;
        }

        static int Part(int sum, int solid) { return Math.Min(255, (int)(sum * 255L / solid)); }

        /// <summary>Picks up to 14 colours that differ most, moves each to the middle of the pixels nearest to it, and uses only those.</summary>
        static int[] FewColours(int[] p)
        {
            var palette = new List<int>();
            for (int next = Array.FindIndex(p, delegate(int c) { return c != PanelView.Clear; }); next >= 0 && palette.Count < Colours; )
            {
                palette.Add(p[next]);
                int far = CloseEnough;
                next = -1;
                for (int i = 0; i < p.Length; i++)
                {
                    if (p[i] == PanelView.Clear) continue;
                    int d = Difference(p[i], palette[Nearest(palette, p[i])]);
                    if (d > far) { far = d; next = i; }
                }
            }
            for (int round = 0; round < 8 && palette.Count > 0; round++)
            {
                var sum = new int[palette.Count, 4];
                foreach (int c in p)
                {
                    if (c == PanelView.Clear) continue;
                    int k = Nearest(palette, c);
                    sum[k, 0] += c >> 16; sum[k, 1] += c >> 8 & 255; sum[k, 2] += c & 255; sum[k, 3]++;
                }
                for (int k = 0; k < palette.Count; k++)
                    if (sum[k, 3] > 0) palette[k] = sum[k, 0] / sum[k, 3] << 16 | sum[k, 1] / sum[k, 3] << 8 | sum[k, 2] / sum[k, 3];
            }
            for (int i = 0; i < p.Length; i++)
                if (p[i] != PanelView.Clear) { int c = palette[Nearest(palette, p[i])]; p[i] = c == PanelView.Clear ? c - 1 : c; }
            return p;
        }

        static int Nearest(List<int> palette, int c)
        {
            int best = 0;
            for (int k = 1; k < palette.Count; k++) if (Difference(palette[k], c) < Difference(palette[best], c)) best = k;
            return best;
        }

        /// <summary>The eye sees green best, so it counts most.</summary>
        static int Difference(int a, int b)
        {
            int r = (a >> 16) - (b >> 16), g = (a >> 8 & 255) - (b >> 8 & 255), l = (a & 255) - (b & 255);
            return 2 * r * r + 4 * g * g + 3 * l * l;
        }
    }
}
