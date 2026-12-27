using System;
using System.IO;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>
    /// The switch for a separate program, PixelSkin, that gives Windows' own Start and Search our look. It is not part of this project's public files,
    /// so the switch is only shown if the program is there. While it runs, the dock's buttons open Windows' Start and Search instead of our panels.
    /// </summary>
    sealed class WindowsLook : IDisposable
    {
        const int Synchronize = 0x100000, StillRunning = 0x102;
        static readonly string home = AppDomain.CurrentDomain.BaseDirectory, program = Path.Combine(home, @"skin\bin\PixelSkin.exe"), file = Path.Combine(home, "look.txt"); // exists while switched on

        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr h, int ms);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        readonly Action<string> record;
        IntPtr running;

        public WindowsLook(Action<string> record)
        {
            this.record = record;
            if (Wanted) Begin();
        }

        public static bool Available { get { return File.Exists(program); } }
        public static bool Wanted { get { return Available && File.Exists(file); } }

        /// <summary>False if it ended by itself; then our own panels are used again.</summary>
        public bool Running { get { return running != IntPtr.Zero && WaitForSingleObject(running, 0) == StillRunning; } }

        public void Toggle()
        {
            try
            {
                if (Wanted) { File.Delete(file); End(); }
                else { File.WriteAllText(file, "on"); Begin(); }
            }
            catch (UnauthorizedAccessException) { record("look choice not saved: no write access"); }
            catch (IOException e) { record("look choice not saved: " + e.Message); }
        }

        void Begin()
        {
            End();
            int pid = Native.RunHidden(program, "on pixel --search --with " + Native.GetCurrentProcessId()); // it ends with this program, also after a crash
            if (pid != 0) running = OpenProcess(Synchronize, false, pid);
            record(pid != 0 ? "look for Windows' Start and Search started" : "look for Windows' Start and Search did not start");
        }

        void End()
        {
            if (running == IntPtr.Zero) return;
            if (Running) Native.RunHidden(program, "off");
            CloseHandle(running);
            running = IntPtr.Zero;
        }

        public void Dispose() { End(); }
    }
}
