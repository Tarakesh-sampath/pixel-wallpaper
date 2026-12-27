using System;
using System.Threading;
using Microsoft.Win32;

namespace PixelDesk
{
    /// <summary>Whether Windows opens this program when the user signs in. Only for this user, and Task Manager lists it too.</summary>
    static class StartUp
    {
        const string Name = "PixelDesk", Run = @"Software\Microsoft\Windows\CurrentVersion\Run", Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\Run";

        static string Command { get { return "\"" + typeof(StartUp).Assembly.Location + "\""; } }

        /// <summary>False too if the user switched it off in Task Manager, or if the program was moved since.</summary>
        public static bool On
        {
            get
            {
                using (RegistryKey run = Registry.CurrentUser.OpenSubKey(Run), approved = Registry.CurrentUser.OpenSubKey(Approved))
                {
                    var state = approved == null ? null : approved.GetValue(Name) as byte[];
                    bool blocked = state != null && state.Length > 0 && (state[0] & 1) == 1; // Task Manager writes an odd number for "disabled"
                    return !blocked && run != null && string.Equals(run.GetValue(Name) as string, Command, StringComparison.OrdinalIgnoreCase);
                }
            }
        }

        /// <summary>For a sign-in task, which can run before there is a desktop. False if the user switched starting off, or if no desktop came.</summary>
        public static bool DesktopReady()
        {
            const int TryMs = 100, Tries = 600;
            if (!On) return false;
            for (int n = 0; n < Tries; n++)
            {
                if (Native.FindIconView() != IntPtr.Zero && Native.FindWindow("Shell_TrayWnd", null) != IntPtr.Zero) return true;
                Thread.Sleep(TryMs);
            }
            return false;
        }

        public static void Toggle()
        {
            bool turnOn = !On;
            using (RegistryKey run = Registry.CurrentUser.CreateSubKey(Run), approved = Registry.CurrentUser.OpenSubKey(Approved, true))
            {
                if (turnOn) run.SetValue(Name, Command); else run.DeleteValue(Name, false);
                if (approved != null) approved.DeleteValue(Name, false);
            }
        }
    }
}
