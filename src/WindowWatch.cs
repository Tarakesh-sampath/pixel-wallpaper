using System;

namespace PixelDesk
{
    /// <summary>Hears from Windows when a program's window opens, closes, moves, or changes size. Nothing is polled.</summary>
    sealed class WindowWatch : Window
    {
        const uint Foreground = 0x3, MoveEnd = 0xB, MinimizeStart = 0x16, MinimizeEnd = 0x17, LocationChange = 0x800B, SkipOwn = 2;
        const int SettleMs = 120, Opened = 1, Closed = 2;

        readonly Native.WinEventProc heard; // kept here so that it is not collected while Windows still calls it
        readonly Ticker settle;
        readonly Action<IntPtr> cameToFront;
        readonly IntPtr[] hooks;
        readonly int shellMessage = Native.RegisterWindowMessage("SHELLHOOK");
        IntPtr sizeHook, front;

        /// <param name="cameToFront">Called at once with the window that the user went to.</param>
        /// <param name="changed">Called once, shortly after the last of a group of changes.</param>
        public WindowWatch(Action<IntPtr> cameToFront, Action changed)
        {
            this.cameToFront = cameToFront;
            heard = Heard;
            settle = new Ticker(delegate { settle.Stop(); changed(); });
            hooks = new[] { Hook(Foreground, Foreground, 0), Hook(MoveEnd, MoveEnd, 0), Hook(MinimizeStart, MinimizeEnd, 0) };
            Follow(Native.GetForegroundWindow());
            Create("PixelDesk windows opened and closed", EdgePanel.Popup, 0, Rect.At(0, 0, 0, 0), IntPtr.Zero); // never shown
            Native.RegisterShellHookWindow(Handle); // the hooks above do not hear a window close behind the one in front
        }

        IntPtr Hook(uint first, uint last, int thread) { return Native.SetWinEventHook(first, last, IntPtr.Zero, heard, 0, thread, SkipOwn); }

        void Heard(IntPtr source, uint what, IntPtr h, int part, int child, uint thread, uint time)
        {
            if (what == LocationChange && (h != front || part != 0 || child != 0)) return; // a text cursor or a button moved, not the window
            if (what == Foreground) { Follow(h); cameToFront(h); }
            settle.Start(SettleMs);
        }

        /// <summary>Maximizing is only reported as a size change, so listen for those, but just in the window being used.</summary>
        void Follow(IntPtr h)
        {
            front = h;
            if (sizeHook != IntPtr.Zero) Native.UnhookWinEvent(sizeHook);
            int pid, thread = Native.GetWindowThreadProcessId(h, out pid);
            sizeHook = thread == 0 || pid == Native.GetCurrentProcessId() ? IntPtr.Zero : Hook(LocationChange, LocationChange, thread);
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            if (msg != shellMessage) return false;
            if ((int)w == Opened || (int)w == Closed) settle.Start(SettleMs);
            return true;
        }

        public override void Dispose()
        {
            if (Alive) Native.DeregisterShellHookWindow(Handle);
            base.Dispose();
            settle.Dispose();
            foreach (IntPtr h in hooks) Native.UnhookWinEvent(h);
            if (sizeHook != IntPtr.Zero) Native.UnhookWinEvent(sizeHook);
        }
    }
}
