using System;

namespace PixelDesk
{
    /// <summary>Hears the user refresh the desktop: Windows then empties the whole icon list. Also hears a click on the desktop, even if it was in front already.</summary>
    sealed class RefreshSignal : IDisposable
    {
        const uint ItemDestroyed = 0x8001, MouseHeld = 0x8;
        const int ClientArea = -4;

        readonly Native.WinEventProc heard; // kept here so that it is not collected while Windows still calls it
        IntPtr icons, hook, clickHook;

        public event Action Refreshed, Clicked;

        public RefreshSignal() { heard = Heard; }

        /// <summary>Listens to the current icon list, which is a new one after Explorer restarts.</summary>
        public void Attach()
        {
            IntPtr view = Native.FindIconView();
            IntPtr list = view == IntPtr.Zero ? IntPtr.Zero : Native.FindWindowEx(view, IntPtr.Zero, "SysListView32", null);
            if (list == icons && hook != IntPtr.Zero) return;
            Detach();
            if (list == IntPtr.Zero) return;
            int pid, thread = Native.GetWindowThreadProcessId(list, out pid);
            hook = Native.SetWinEventHook(ItemDestroyed, ItemDestroyed, IntPtr.Zero, heard, pid, thread, 0);
            clickHook = Native.SetWinEventHook(MouseHeld, MouseHeld, IntPtr.Zero, heard, pid, thread, 0);
            icons = list;
        }

        /// <summary>Child 0 means the whole list; removing one icon names that icon instead.</summary>
        void Heard(IntPtr source, uint what, IntPtr h, int part, int child, uint thread, uint time)
        {
            if (what == MouseHeld) { if (h == icons && Clicked != null) Clicked(); return; }
            if (h == icons && part == ClientArea && child == 0 && Refreshed != null) Refreshed();
        }

        void Detach()
        {
            if (hook != IntPtr.Zero) Native.UnhookWinEvent(hook);
            if (clickHook != IntPtr.Zero) Native.UnhookWinEvent(clickHook);
            hook = clickHook = icons = IntPtr.Zero;
        }

        public void Dispose() { Detach(); }
    }
}
