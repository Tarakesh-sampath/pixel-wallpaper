using System;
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
