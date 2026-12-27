using System;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>
    /// Windows' own Start, Search and quick settings stay loaded while our panels replace them. This makes them give back their memory.
    /// They keep running, and Windows loads what they need again when they are used.
    /// </summary>
    static class WindowsParts
    {
        const int Processes = 2, ReadLimited = 0x1000, SetQuota = 0x100;
        const long WorthIt = 20 << 20; // bytes in use; just after giving back they hold much less
        static readonly string[] names = { "StartMenuExperienceHost.exe", "SearchHost.exe", "ShellHost.exe" }, unused = { "ShellHost.exe" };

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        struct Entry { public int Size, Usage, Pid; public IntPtr Heap; public int Module, Threads, Parent, Priority, Flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)] public string Name; }
        [StructLayout(LayoutKind.Sequential)]
        struct Memory { public int Size, Faults; public IntPtr PeakInUse, InUse, A, B, C, D, PageFile, PeakPageFile; }

        [DllImport("kernel32.dll")] static extern IntPtr CreateToolhelp32Snapshot(int what, int pid);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32FirstW(IntPtr list, ref Entry e);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool Process32NextW(IntPtr list, ref Entry e);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll")] static extern bool K32GetProcessMemoryInfo(IntPtr process, ref Memory m, int size);

        /// <summary>Skips the one being used, and those that hold little. Returns how many gave back their memory.</summary>
        /// <param name="startIsUsed">The dock opens Windows' own Start and Search, so they should stay quick.</param>
        public static int GiveBack(bool startIsUsed)
        {
            int front, done = 0;
            Native.GetWindowThreadProcessId(Native.GetForegroundWindow(), out front);
            IntPtr list = CreateToolhelp32Snapshot(Processes, 0);
            if (list == (IntPtr)(-1)) return 0;
            var e = new Entry();
            e.Size = Marshal.SizeOf(e);
            for (bool more = Process32FirstW(list, ref e); more; more = Process32NextW(list, ref e))
                if (e.Pid != front && Array.Exists(startIsUsed ? unused : names, delegate(string n) { return DockApps.Same(n, e.Name); }) && GiveBack(e.Pid)) done++;
            CloseHandle(list);
            return done;
        }

        static bool GiveBack(int pid)
        {
            IntPtr process = OpenProcess(ReadLimited | SetQuota, false, pid);
            if (process == IntPtr.Zero) return false; // belongs to another user
            var m = new Memory();
            m.Size = Marshal.SizeOf(m);
            bool done = K32GetProcessMemoryInfo(process, ref m, m.Size) && (long)m.InUse > WorthIt && Native.K32EmptyWorkingSet(process);
            CloseHandle(process);
            return done;
        }
    }
}
