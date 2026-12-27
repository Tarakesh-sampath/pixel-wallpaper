using System;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>A small picture that Windows can write text into. The bar is drawn here, then enlarged.</summary>
    sealed class Sheet : IDisposable
    {
        const int SrcCopy = 0xCC0020, Plain = 3, OneLine = 0x20, CentreV = 4, Ellipsis = 0x8000, NoPrefix = 0x800;
        public readonly int W, H;
        readonly IntPtr dc, bitmap, bits, font, oldBitmap, oldFont;

        public Sheet(int w, int h)
        {
            W = w; H = h;
            dc = Native.CreateCompatibleDC(IntPtr.Zero);
            BitmapInfoHeader info = BitmapInfoHeader.For(w, h);
            bitmap = Native.CreateDIBSection(dc, ref info, 0, out bits, IntPtr.Zero, 0);
            if (bitmap == IntPtr.Zero) throw new OutOfMemoryException("Windows could not make the bar's picture.");
            font = Native.CreateFont(-11, 0, 0, 0, 400, 0, 0, 0, 1, 0, 0, Plain, 0, "Tahoma"); // not smoothed, so letters keep hard pixel edges
            oldBitmap = Native.SelectObject(dc, bitmap);
            oldFont = Native.SelectObject(dc, font);
            Native.SetBkMode(dc, 1);
        }

        public void Set(int x, int y, int rgb)
        {
            if (x >= 0 && y >= 0 && x < W && y < H) Marshal.WriteInt32(bits, (y * W + x) * 4, rgb);
        }

        public int Get(int x, int y) { return Marshal.ReadInt32(bits, (y * W + x) * 4) & 0xFFFFFF; }

        public void Box(int x, int y, int w, int h, int rgb)
        {
            Native.GdiFlush(); // finish any text before writing pixels directly
            for (int j = y; j < y + h; j++) for (int i = x; i < x + w; i++) Set(i, j, rgb);
        }

        /// <summary>Draws a picture made of text rows; '#' is a filled pixel.</summary>
        public void Icon(int x, int y, string[] rows, int rgb)
        {
            Native.GdiFlush();
            for (int j = 0; j < rows.Length; j++) for (int i = 0; i < rows[j].Length; i++) if (rows[j][i] == '#') Set(x + i, y + j, rgb);
        }

        public int WidthOf(string text)
        {
            Pt size;
            Native.GetTextExtentPoint32(dc, text, text.Length, out size);
            return size.X;
        }

        /// <summary>Writes one line; text that does not fit ends in dots.</summary>
        public void Text(string text, int x, int y, int w, int h, int rgb)
        {
            Native.SetTextColor(dc, (rgb & 255) << 16 | (rgb & 0xFF00) | rgb >> 16);
            Rect r = Rect.At(x, y, w, h);
            Native.DrawText(dc, text, text.Length, ref r, OneLine | CentreV | Ellipsis | NoPrefix);
        }

        public void CopyTo(IntPtr target, int w, int h, int scale)
        {
            Native.SetStretchBltMode(target, 3);
            Native.StretchBlt(target, 0, 0, w * scale, h * scale, dc, 0, 0, w, h, SrcCopy);
        }

        public void Dispose()
        {
            Native.SelectObject(dc, oldBitmap); Native.SelectObject(dc, oldFont);
            Native.DeleteObject(bitmap); Native.DeleteObject(font);
            Native.DeleteDC(dc);
        }
    }
}
