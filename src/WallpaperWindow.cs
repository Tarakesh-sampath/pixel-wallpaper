using System;

namespace PixelDesk
{
    /// <summary>A window under the desktop icons that shows one screen's part of the scene, enlarged by a whole number.</summary>
    sealed class WallpaperWindow : Window
    {
        const int WmPaint = 0xF, WmErase = 0x14, WsChild = 0x40000000, WsVisible = 0x10000000, ExLayered = 0x80000, ExNoActivate = 0x8000000;
        const uint SpawnWorker = 0x52C, NoActivate = 0x10, NoCopy = 0x100, SrcCopy = 0xCC0020;

        readonly ScenePlayer player;
        readonly int number;
        Rect screen;

        /// <summary>Other windows cover this screen, so its picture stands still.</summary>
        public bool Covered;

        /// <param name="number">The screen, counted from the left.</param>
        public WallpaperWindow(ScenePlayer player, int number) { this.player = player; this.number = number; }

        /// <summary>Creates the window, or again after Explorer restarts, and follows screen size changes. False if there is no desktop yet.</summary>
        public bool Ensure(Rect target)
        {
            Rect placed;
            if (Alive && target.Equals(screen) && Native.GetWindowRect(Handle, out placed) && placed.Equals(target)) return true; // the desktop's corner moves when a screen is added on the left
            base.Dispose();
            IntPtr parent, icons;
            FindHost(out parent, out icons);
            if (parent == IntPtr.Zero) return false;
            var at = new Pt { X = target.Left, Y = target.Top };
            Native.ScreenToClient(parent, ref at);
            Create("PixelDesk", WsChild | WsVisible, ExLayered | ExNoActivate, Rect.At(at.X, at.Y, target.Width, target.Height), parent);
            if (!Alive) return false;
            Native.SetLayeredWindowAttributes(Handle, 0, 255, 2);
            Native.SetWindowPos(Handle, icons, at.X, at.Y, target.Width, target.Height, NoActivate | NoCopy); // just below the icons
            screen = target;
            Show();
            return true;
        }

        /// <summary>Windows 11 24H2 and later keep the icons inside Progman; older versions use a separate WorkerW.</summary>
        static void FindHost(out IntPtr parent, out IntPtr icons)
        {
            IntPtr progman = Native.FindWindow("Progman", null), ignored;
            Native.SendMessageTimeout(progman, SpawnWorker, (IntPtr)0xD, (IntPtr)1, 2, 1000, out ignored);
            icons = Native.FindWindowEx(progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (icons != IntPtr.Zero) { parent = progman; return; }
            IntPtr worker = IntPtr.Zero;
            Native.EnumWindows(delegate(IntPtr h, IntPtr arg)
            {
                if (Native.FindWindowEx(h, IntPtr.Zero, "SHELLDLL_DefView", null) == IntPtr.Zero) return true;
                worker = Native.FindWindowEx(IntPtr.Zero, h, "WorkerW", null);
                return false;
            }, IntPtr.Zero);
            parent = worker;
        }

        public void Show()
        {
            IntPtr dc = Native.GetDC(Handle);
            if (dc == IntPtr.Zero) return;
            Draw(dc);
            Native.ReleaseDC(Handle, dc);
        }

        /// <summary>Fills the screen; if it is not 16:9, the edges of the picture are cropped evenly.</summary>
        void Draw(IntPtr dc)
        {
            int scale = Math.Max(Up(screen.Width, Canvas.W), Up(screen.Height, Canvas.H));
            int w = Canvas.W * scale, h = Canvas.H * scale;
            Cell part = player.PartOf(number);
            BitmapInfoHeader info = BitmapInfoHeader.For(player.Width, Canvas.H);
            Native.SetStretchBltMode(dc, 3); // nearest pixel, so edges stay sharp
            Native.StretchDIBits(dc, (screen.Width - w) / 2, (screen.Height - h) / 2, w, h, part.X, 0, Canvas.W, Canvas.H, ref player.Pixels[part.Y * player.Width], ref info, 0, SrcCopy);
        }

        static int Up(int a, int b) { return (a + b - 1) / b; }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            if (msg == WmErase) { result = (IntPtr)1; return true; }
            if (msg != WmPaint) return false;
            PaintStruct ps;
            Draw(Native.BeginPaint(Handle, out ps));
            Native.EndPaint(Handle, ref ps);
            return true;
        }
    }
}
