using System;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>Hidden window that hears about locking, the screen, the battery, the clock being set, and Explorer restarting.</summary>
    sealed class SystemSignals : Window
    {
        const int WmPower = 0x218, PowerSettingChange = 0x8013, BatteryChange = 0xA, WmSession = 0x2B1, Lock = 7, Unlock = 8;
        const int WmDisplayChange = 0x7E, WmSettingChange = 0x1A, WorkAreaChange = 0x2F, WmTimeChange = 0x1E, WmHotKey = 0x312, CtrlAltNoRepeat = 0x4003, KeyS = 0x53, Popup = unchecked((int)0x80000000);
        static Guid displayState = new Guid("6fe69556-704a-47a0-8f24-c28d936fda47");
        static readonly int taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");
        readonly IntPtr power;

        /// <summary>Something that decides whether to animate has changed.</summary>
        public event Action Changed;
        /// <summary>Only what the bar shows has changed: battery or clock.</summary>
        public event Action ReadingChanged;
        /// <summary>Ctrl+Alt+S was pressed. Windows watches for it, so this program does not see other keys.</summary>
        public event Action StartPressed;
        public bool HotKeyTaken { get; private set; }
        public bool Locked { get; private set; }
        public bool ScreenOff { get; private set; }

        public SystemSignals()
        {
            Create("PixelDesk signals", Popup, 0, new Rect(), IntPtr.Zero);
            power = Native.RegisterPowerSettingNotification(Handle, ref displayState, 0);
            Native.WTSRegisterSessionNotification(Handle, 0);
            HotKeyTaken = !Native.RegisterHotKey(Handle, 1, CtrlAltNoRepeat, KeyS);
        }

        public static bool EnergySaver
        {
            get { PowerStatus s; return Native.GetSystemPowerStatus(out s) && s.SaverOn == 1; }
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            if (msg == WmSession)
            {
                if ((int)w == Lock) Locked = true;
                else if ((int)w == Unlock) Locked = false;
                Tell(Changed);
            }
            else if (msg == WmPower && (int)w == PowerSettingChange)
            {
                ScreenOff = Marshal.ReadInt32(l, 20) == 0; // data follows a 16-byte id and a 4-byte length
                Tell(Changed);
            }
            else if (msg == WmHotKey) Tell(StartPressed);
            else if (msg == WmDisplayChange || msg == taskbarCreated || (msg == WmSettingChange && (int)w == WorkAreaChange)) Tell(Changed);
            else if (msg == WmTimeChange || (msg == WmPower && (int)w == BatteryChange)) Tell(ReadingChanged);
            return false;
        }

        static void Tell(Action listeners) { if (listeners != null) listeners(); }

        public override void Dispose()
        {
            if (power != IntPtr.Zero) Native.UnregisterPowerSettingNotification(power);
            if (Alive) Native.WTSUnRegisterSessionNotification(Handle);
            base.Dispose();
        }
    }
}
