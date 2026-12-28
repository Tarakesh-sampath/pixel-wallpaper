using System;

namespace PixelDesk
{
    enum ScreenUse { Empty, Windows, Fullscreen }

    /// <summary>Measures how much of a screen other programs' windows cover, from 0 to 1.</summary>
    static class DesktopView
    {
        const int Cols = 64, Rows = 36;
        const int ExStyle = -20, Transparent = 0x20, ToolWindow = 0x80, Style = -16, Caption = 0xC00000, SmallestWindow = 60, Layered = 0x80000, AlphaFlag = 2;
        const int DwmFrameBounds = 9, DwmCloaked = 14;
        static readonly int ownPid = Native.GetCurrentProcessId();

        public static double Covered(Rect area)
        {
            var cells = new bool[Cols * Rows];
            Native.EnumWindows(delegate(IntPtr h, IntPtr arg)
            {
                Rect r;
                if (Counts(h) && Native.DwmGetWindowAttribute(h, DwmFrameBounds, out r, 16) == 0) Mark(cells, area, r);
                return true;
            }, IntPtr.Zero);
            int hit = 0;
            foreach (bool c in cells) if (c) hit++;
            return (double)hit / cells.Length;
        }

        /// <summary>Empty: no program's window is on this screen. Fullscreen: the front-most window that covers the screen also covers the taskbar's place.</summary>
        public static ScreenUse Use(Display on)
        {
            Rect screen = on.Screen, area = on.Work;
            bool taskbarStays = area.Height < screen.Height || area.Width < screen.Width;
            var use = ScreenUse.Empty;
            Native.EnumWindows(delegate(IntPtr h, IntPtr arg)
            {
                Rect r;
                if (!Counts(h) || (Native.GetWindowLong(h, ExStyle) & ToolWindow) != 0 || Native.ClassOf(h) == "Windows.UI.Core.CoreWindow" // Start menu and pop-ups
                    || Native.DwmGetWindowAttribute(h, DwmFrameBounds, out r, 16) != 0) return true;
                int w = Math.Min(r.Right, screen.Right) - Math.Max(r.Left, screen.Left), tall = Math.Min(r.Bottom, screen.Bottom) - Math.Max(r.Top, screen.Top);
                if (w >= SmallestWindow && tall >= SmallestWindow) use = ScreenUse.Windows;
                if (!Covers(r, area)) return true;
                // A maximized window leaves the taskbar visible. If the taskbar hides itself, only a maximized window still has a title bar.
                bool maximized = !Covers(r, screen) || (!taskbarStays && Native.IsZoomed(h) && (Native.GetWindowLong(h, Style) & Caption) == Caption);
                if (!maximized) use = ScreenUse.Fullscreen;
                return false;
            }, IntPtr.Zero);
            return use;
        }

        /// <summary>Where the user went when this window came to the front: to the window, or to the cursor if it is the desktop or a taskbar, which are on every screen. False if it does not tell.</summary>
        public static bool WentTo(IntPtr h, out Pt spot)
        {
            Native.GetCursorPos(out spot);
            string cls = Native.ClassOf(h);
            if (cls == "Progman" || cls == "WorkerW" || cls == "Shell_TrayWnd" || cls == "Shell_SecondaryTrayWnd") return true;
            Rect r;
            if (cls == "XamlExplorerHostIslandWindow" || !Counts(h) || Native.DwmGetWindowAttribute(h, DwmFrameBounds, out r, 16) != 0) return false; // the first is the Alt+Tab list
            spot = new Pt { X = (r.Left + r.Right) / 2, Y = (r.Top + r.Bottom) / 2 };
            return true;
        }

        static bool Covers(Rect r, Rect area) { return r.Left <= area.Left && r.Top <= area.Top && r.Right >= area.Right && r.Bottom >= area.Bottom; }

        /// <summary>Skips windows the user cannot see, click-through overlays, and the shell itself.</summary>
        static bool Counts(IntPtr h)
        {
            if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return false;
            int style = Native.GetWindowLong(h, ExStyle), cloaked, pid;
            if ((style & Transparent) != 0) return false;
            uint key, flags; byte alpha;
            if ((style & Layered) != 0 && Native.GetLayeredWindowAttributes(h, out key, out alpha, out flags)
                && (flags & AlphaFlag) != 0 && alpha == 0) return false;
            if (Native.DwmGetWindowAttribute(h, DwmCloaked, out cloaked, 4) == 0 && cloaked != 0) return false;
            Native.GetWindowThreadProcessId(h, out pid);
            if (pid == ownPid) return false;
            string cls = Native.ClassOf(h);
            return cls != "Progman" && cls != "WorkerW" && cls != "Shell_TrayWnd" && cls != "Shell_SecondaryTrayWnd";
        }

        static void Mark(bool[] cells, Rect area, Rect r)
        {
            for (int y = 0; y < Rows; y++)
            {
                int py = area.Top + (2 * y + 1) * area.Height / (2 * Rows);
                if (py < r.Top || py >= r.Bottom) continue;
                for (int x = 0; x < Cols; x++)
                {
                    int px = area.Left + (2 * x + 1) * area.Width / (2 * Cols);
                    if (px >= r.Left && px < r.Right) cells[y * Cols + x] = true;
                }
            }
        }
    }
}
