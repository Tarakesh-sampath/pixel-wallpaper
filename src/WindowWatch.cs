using System;

namespace PixelDesk
{
    /// <summary>Hears from Windows when a program's window opens, closes, moves, or changes size. Nothing is polled.</summary>
    sealed class WindowWatch : IDisposable
    {
        const uint Foreground = 0x3, MoveEnd = 0xB, MinimizeStart = 0x16, MinimizeEnd = 0x17, LocationChange = 0x800B, SkipOwn = 2;
        const int SettleMs = 120;

        readonly Native.WinEventProc heard; // kept here so that it is not collected while Windows still calls it
        readonly Ticker settle;
        readonly IntPtr[] hooks;
        IntPtr sizeHook, front;

        /// <param name="changed">Called once, shortly after the last of a group of changes.</param>
        public WindowWatch(Action changed)
        {
            heard = Heard;
            settle = new Ticker(delegate { settle.Stop(); changed(); });
            hooks = new[] { Hook(Foreground, Foreground, 0), Hook(MoveEnd, MoveEnd, 0), Hook(MinimizeStart, MinimizeEnd, 0) };
            Follow(Native.GetForegroundWindow());
        }

        IntPtr Hook(uint first, uint last, int thread) { return Native.SetWinEventHook(first, last, IntPtr.Zero, heard, 0, thread, SkipOwn); }

        void Heard(IntPtr source, uint what, IntPtr h, int part, int child, uint thread, uint time)
        {
            if (what == LocationChange && (h != front || part != 0 || child != 0)) return; // a text cursor or a button moved, not the window
            if (what == Foreground) Follow(h);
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

        public void Dispose()
        {
            settle.Dispose();
            foreach (IntPtr h in hooks) Native.UnhookWinEvent(h);
            if (sizeHook != IntPtr.Zero) Native.UnhookWinEvent(sizeHook);
        }
    }
}
