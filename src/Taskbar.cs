using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace PixelDesk
{
    /// <summary>
    /// Lets the dock take the Windows taskbar's place. Auto-hide gives its space to other windows, and then the taskbar itself is hidden.
    /// Windows does not bring it back by itself, so a second copy of this program waits, and does that if this one stops for any reason.
    /// </summary>
    sealed class Taskbar
    {
        const int GetState = 4, SetState = 10, AutoHide = 1, WaitAccess = 0x100000, HideIt = 0, ShowIt = 5, SettleMs = 600;
        const string GuardWord = "--guard";

        [StructLayout(LayoutKind.Sequential)]
        struct BarData { public int Size; public IntPtr Window; public int Message, Edge; public Rect Area; public IntPtr State; }

        [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int what, ref BarData data);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern int WaitForSingleObject(IntPtr h, int ms);

        static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "taskbar.txt"); // exists while the dock replaces the taskbar, and says how it was before
        readonly Action<string> record;
        readonly Ticker again; // Windows applies auto-hide a moment later, and shows the taskbar once more when it does
        bool guarded;

        public bool Replaced { get; private set; }

        public Taskbar(Action<string> record)
        {
            this.record = record;
            again = new Ticker(delegate { again.Stop(); if (Replaced) Native.ShowWindow(Window, HideIt); });
            Replaced = File.Exists(file);
            if (Replaced) TakeAway();
        }

        public void Toggle()
        {
            try
            {
                if (Replaced) { GiveBack(); File.Delete(file); Replaced = false; return; }
                File.WriteAllText(file, AutoHides ? "hidden" : "shown");
                Replaced = true;
                TakeAway();
            }
            catch (UnauthorizedAccessException) { record("taskbar choice not saved: no write access"); }
            catch (IOException e) { record("taskbar choice not saved: " + e.Message); }
        }

        void TakeAway()
        {
            if (!guarded) StartGuard();
            guarded = true;
            AutoHides = true;
            Native.ShowWindow(Window, HideIt);
            again.Start(SettleMs);
        }

        /// <summary>Under Explorer: whatever started this program may close it together with all that it started, and the guard must outlive that.</summary>
        static void StartGuard()
        {
            string program = typeof(Taskbar).Assembly.Location, args = GuardWord + " " + Native.GetCurrentProcessId();
            if (!Native.RunUnder(Window, program, args)) Native.Run(program, args);
        }

        /// <summary>Puts the taskbar back as the user had it. The choice is kept for the next start.</summary>
        public static void GiveBack()
        {
            if (!File.Exists(file)) return;
            Native.ShowWindow(Window, ShowIt);
            if (File.ReadAllText(file).Trim() != "hidden") AutoHides = false;
        }

        /// <summary>Shows the real taskbar with one of its parts open. It is hidden again once the user goes elsewhere.</summary>
        public void Peek(char part)
        {
            Native.ShowWindow(Window, ShowIt);
            Native.PressWindowsKey(part);
        }

        /// <summary>Hides the taskbar again after a peek, or after Explorer restarted.</summary>
        public void KeepHidden()
        {
            if (!Replaced || !Native.IsWindowVisible(Window) || InUse()) return;
            AutoHides = true;
            Native.ShowWindow(Window, HideIt);
        }

        static bool InUse()
        {
            IntPtr front = Native.GetForegroundWindow();
            string kind = Native.ClassOf(front);
            if (kind == "Windows.UI.Core.CoreWindow" || kind == "ControlCenterWindow") return true; // Start, notifications, quick settings
            int explorer, owner;
            Native.GetWindowThreadProcessId(Window, out explorer);
            Native.GetWindowThreadProcessId(front, out owner);
            return owner == explorer && kind != "CabinetWClass" && kind != "Progman" && kind != "WorkerW";
        }

        /// <summary>For the second copy: waits without using the processor. Returns false if this copy is not a guard.</summary>
        public static bool Guard(string[] args)
        {
            int pid;
            if (args.Length != 2 || args[0] != GuardWord || !int.TryParse(args[1], out pid)) return false;
            IntPtr watched = OpenProcess(WaitAccess, false, pid);
            Native.K32EmptyWorkingSet((IntPtr)(-1));
            if (watched != IntPtr.Zero) WaitForSingleObject(watched, Timeout.Infinite);
            GiveBack();
            return true;
        }

        static IntPtr Window { get { return Native.FindWindow("Shell_TrayWnd", null); } }

        static bool AutoHides
        {
            get { BarData d = Data(0); return ((int)SHAppBarMessage(GetState, ref d) & AutoHide) != 0; }
            set { BarData d = Data(value ? AutoHide : 0); SHAppBarMessage(SetState, ref d); }
        }

        static BarData Data(int state)
        {
            var d = new BarData { Window = Window, State = (IntPtr)state };
            d.Size = Marshal.SizeOf(d);
            return d;
        }
    }
}
