using System;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>Windows' own setting "Automatically hide the taskbar". Windows keeps it and does all the work.</summary>
    static class Taskbar
    {
        const int GetState = 4, SetState = 10, AutoHide = 1;

        [StructLayout(LayoutKind.Sequential)]
        struct BarData { public int Size; public IntPtr Window; public int Message, Edge; public Rect Area; public IntPtr State; }

        [DllImport("shell32.dll")] static extern IntPtr SHAppBarMessage(int what, ref BarData data);

        public static bool Hides { get { return (State & AutoHide) != 0; } }

        public static void Toggle()
        {
            BarData d = Data(State ^ AutoHide);
            SHAppBarMessage(SetState, ref d);
        }

        static int State { get { BarData d = Data(0); return (int)SHAppBarMessage(GetState, ref d); } }

        static BarData Data(int state)
        {
            var d = new BarData { Window = Native.FindWindow("Shell_TrayWnd", null), State = (IntPtr)state };
            d.Size = Marshal.SizeOf(d);
            return d;
        }
    }
}
