using System;
using System.Runtime.InteropServices;
using System.Text;

namespace PixelDesk
{
    [StructLayout(LayoutKind.Sequential)]
    struct Rect
    {
        public int Left, Top, Right, Bottom;
        public int Width { get { return Right - Left; } }
        public int Height { get { return Bottom - Top; } }
        public static Rect At(int x, int y, int w, int h) { return new Rect { Left = x, Top = y, Right = x + w, Bottom = y + h }; }
        public bool Equals(Rect o) { return Left == o.Left && Top == o.Top && Right == o.Right && Bottom == o.Bottom; }
        public bool Has(int x, int y) { return x >= Left && x < Right && y >= Top && y < Bottom; }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Pt { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    struct BitmapInfoHeader
    {
        public int Size, Width, Height;
        public short Planes, BitCount;
        public int Compression, SizeImage, XPels, YPels, ClrUsed, ClrImportant;
        /// <summary>32-bit pixels, top row first.</summary>
        public static BitmapInfoHeader For(int w, int h) { return new BitmapInfoHeader { Size = 40, Width = w, Height = -h, Planes = 1, BitCount = 32 }; }
    }

    [StructLayout(LayoutKind.Sequential)]
    struct PowerStatus { public byte AcLine, BatteryFlag, BatteryPercent, SaverOn; public int LifeTime, FullLifeTime; }

    [StructLayout(LayoutKind.Sequential)]
    struct PaintStruct
    {
        public IntPtr Hdc; public int Erase; public Rect Paint; public int Restore, IncUpdate;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] Reserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MouseTrack { public int Size, Flags; public IntPtr Window; public int HoverMs; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WindowClass { public int Style; public IntPtr Proc; public int ClsExtra, WndExtra; public IntPtr Instance, Icon, Cursor, Background; public string Menu, Name; }

    [StructLayout(LayoutKind.Sequential)]
    struct Msg { public IntPtr Window; public int Id; public IntPtr W, L; public uint Time; public Pt At; public int Private; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct NotifyData
    {
        public int Size; public IntPtr Window; public int Id, Flags, Message; public IntPtr Icon;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Tip;
        public int State, StateMask;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 256)] public string Info;
        public int Version;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string InfoTitle;
        public int InfoFlags; public Guid Item; public IntPtr BalloonIcon;
    }

    delegate bool EnumProc(IntPtr hwnd, IntPtr arg);

    static class Native
    {
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindow(string cls, string title);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr FindWindowEx(IntPtr parent, IntPtr after, string cls, string title);
        [DllImport("user32.dll")] public static extern IntPtr SendMessageTimeout(IntPtr h, uint msg, IntPtr w, IntPtr l, uint flags, uint ms, out IntPtr result);
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc f, IntPtr arg);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(IntPtr h, StringBuilder s, int n);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr h, out int pid);
        [DllImport("user32.dll")] public static extern bool GetLayeredWindowAttributes(IntPtr h, out uint key, out byte alpha, out uint flags);
        [DllImport("user32.dll")] public static extern bool SetLayeredWindowAttributes(IntPtr h, uint key, byte alpha, uint flags);
        [DllImport("user32.dll")] public static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
        [DllImport("user32.dll")] public static extern bool ScreenToClient(IntPtr h, ref Pt p);
        [DllImport("user32.dll")] public static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] public static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("user32.dll")] public static extern IntPtr BeginPaint(IntPtr h, out PaintStruct ps);
        [DllImport("user32.dll")] public static extern bool EndPaint(IntPtr h, ref PaintStruct ps);
        [DllImport("user32.dll")] public static extern IntPtr RegisterPowerSettingNotification(IntPtr h, ref Guid setting, int flags);
        [DllImport("user32.dll")] public static extern bool UnregisterPowerSettingNotification(IntPtr handle);
        [DllImport("user32.dll")] public static extern bool DestroyIcon(IntPtr icon);
        [DllImport("wtsapi32.dll")] public static extern bool WTSRegisterSessionNotification(IntPtr h, int flags);
        [DllImport("wtsapi32.dll")] public static extern bool WTSUnRegisterSessionNotification(IntPtr h);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int value, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out Rect value, int size);
        [DllImport("kernel32.dll")] public static extern bool GetSystemTimes(out long idle, out long kernel, out long user);
        [DllImport("kernel32.dll")] public static extern bool GetSystemPowerStatus(out PowerStatus s);
        [DllImport("gdi32.dll")] public static extern int SetStretchBltMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")] public static extern int StretchDIBits(IntPtr dc, int dx, int dy, int dw, int dh, int sx, int sy, int sw, int sh, uint[] bits, ref BitmapInfoHeader info, uint usage, uint rop);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] public static extern IntPtr CreateDIBSection(IntPtr dc, ref BitmapInfoHeader info, uint usage, out IntPtr bits, IntPtr section, uint offset);
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateFont(int height, int width, int slant, int turn, int weight, uint italic, uint underline, uint strike, uint charset, uint precision, uint clip, uint quality, uint pitch, string name);
        [DllImport("gdi32.dll")] public static extern IntPtr SelectObject(IntPtr dc, IntPtr thing);
        [DllImport("gdi32.dll")] public static extern bool DeleteObject(IntPtr thing);
        [DllImport("gdi32.dll")] public static extern int SetBkMode(IntPtr dc, int mode);
        [DllImport("gdi32.dll")] public static extern int SetTextColor(IntPtr dc, int bgr);
        [DllImport("gdi32.dll")] public static extern bool GdiFlush();
        [DllImport("gdi32.dll", CharSet = CharSet.Unicode)] public static extern bool GetTextExtentPoint32(IntPtr dc, string text, int length, out Pt size);
        [DllImport("gdi32.dll")] public static extern bool StretchBlt(IntPtr to, int x, int y, int w, int h, IntPtr from, int sx, int sy, int sw, int sh, int rop);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int DrawText(IntPtr dc, string text, int length, ref Rect r, int format);
        [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] public static extern IntPtr WindowFromPoint(Pt p);
        [DllImport("user32.dll")] static extern void keybd_event(byte key, byte scan, int flags, IntPtr extra);

        public static void PressEscape() { keybd_event(27, 0, 0, IntPtr.Zero); keybd_event(27, 0, 2, IntPtr.Zero); }

        /// <summary>Presses the Windows key together with another key, or alone.</summary>
        public static void PressWindowsKey(char with = '\0')
        {
            const byte windowsKey = 0x5B;
            keybd_event(windowsKey, 0, 0, IntPtr.Zero);
            if (with != '\0')
            {
                keybd_event((byte)with, 0, 0, IntPtr.Zero);
                keybd_event((byte)with, 0, 2, IntPtr.Zero);
            }
            keybd_event(windowsKey, 0, 2, IntPtr.Zero);
        }

        [DllImport("user32.dll")] public static extern bool IsZoomed(IntPtr h);
        [DllImport("user32.dll")] static extern bool TrackMouseEvent(ref MouseTrack t);

        /// <summary>Asks for one WM_MOUSELEAVE message, so that nothing has to watch the cursor.</summary>
        public static void TellWhenCursorLeaves(IntPtr h)
        {
            var t = new MouseTrack { Flags = 2, Window = h };
            t.Size = Marshal.SizeOf(t);
            TrackMouseEvent(ref t);
        }
        [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int how);
        [DllImport("user32.dll")] public static extern bool RegisterHotKey(IntPtr h, int id, int with, int key);
        [DllImport("user32.dll")] public static extern IntPtr SetCapture(IntPtr h);
        [DllImport("user32.dll")] public static extern bool ReleaseCapture();
        [DllImport("user32.dll")] public static extern IntPtr SetFocus(IntPtr h);
        [DllImport("pdh.dll")] public static extern int PdhOpenQuery(IntPtr source, IntPtr user, out IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] public static extern int PdhAddEnglishCounter(IntPtr query, string path, IntPtr user, out IntPtr counter);
        [DllImport("pdh.dll")] public static extern int PdhCollectQueryData(IntPtr query);
        [DllImport("pdh.dll", CharSet = CharSet.Unicode)] public static extern int PdhGetFormattedCounterArray(IntPtr counter, uint format, ref int bytes, out int count, IntPtr buffer);
        [DllImport("pdh.dll")] public static extern int PdhCloseQuery(IntPtr query);

        public delegate void WinEventProc(IntPtr source, uint what, IntPtr h, int part, int child, uint thread, uint time);
        [DllImport("user32.dll")] public static extern IntPtr SetWinEventHook(uint first, uint last, IntPtr module, WinEventProc f, int pid, int thread, uint flags);
        [DllImport("user32.dll")] public static extern bool UnhookWinEvent(IntPtr hook);
        [DllImport("user32.dll")] public static extern bool RegisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern bool DeregisterShellHookWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int RegisterWindowMessage(string name);
        [DllImport("kernel32.dll")] public static extern bool K32EmptyWorkingSet(IntPtr process);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern short RegisterClass(ref WindowClass c);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr CreateWindowEx(int exStyle, string cls, string title, int style, int x, int y, int w, int h, IntPtr parent, IntPtr menu, IntPtr instance, IntPtr param);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr DefWindowProc(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern bool DestroyWindow(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern IntPtr LoadCursor(IntPtr instance, IntPtr name);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetMessage(out Msg m, IntPtr h, int first, int last);
        [DllImport("user32.dll")] static extern bool TranslateMessage(ref Msg m);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr DispatchMessage(ref Msg m);
        [DllImport("user32.dll")] public static extern void PostQuitMessage(int code);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool PostMessage(IntPtr h, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] public static extern IntPtr SetTimer(IntPtr h, IntPtr id, int ms, TimerProc f);
        [DllImport("user32.dll")] public static extern bool KillTimer(IntPtr h, IntPtr id);
        [DllImport("user32.dll")] static extern int GetSystemMetrics(int index);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool SystemParametersInfo(int action, int a, ref Rect r, int b);
        [DllImport("user32.dll")] public static extern bool GetCursorPos(out Pt p);
        [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern IntPtr CreateIcon(IntPtr instance, int w, int h, byte planes, byte bits, byte[] mask, byte[] colour);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] public static extern bool Shell_NotifyIcon(int what, ref NotifyData data);
        [DllImport("kernel32.dll")] public static extern int GetCurrentProcessId();
        [DllImport("kernel32.dll")] public static extern long GetTickCount64();
        [DllImport("kernel32.dll")] public static extern bool GetProcessTimes(IntPtr process, out long created, out long exited, out long kernel, out long user);

        [StructLayout(LayoutKind.Sequential)]
        struct StartInfo { public int Size; public IntPtr A, B, C; public int X, Y, W, H, D, E, F, Flags; public short Show, G; public IntPtr K, L, M, N; }
        [StructLayout(LayoutKind.Sequential)]
        struct Started { public IntPtr Process, Thread; public int ProcessId, ThreadId; }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool CreateProcess(string program, StringBuilder line, IntPtr a, IntPtr b, bool inherit, int flags, IntPtr environment, string dir, ref StartInfo info, out Started started);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [StructLayout(LayoutKind.Sequential)]
        struct StartInfoWithParent { public StartInfo Info; public IntPtr Attributes; }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool CreateProcess(string program, StringBuilder line, IntPtr a, IntPtr b, bool inherit, int flags, IntPtr environment, string dir, ref StartInfoWithParent info, out Started started);
        [DllImport("kernel32.dll")] static extern bool InitializeProcThreadAttributeList(IntPtr list, int count, int flags, ref IntPtr size);
        [DllImport("kernel32.dll")] static extern bool UpdateProcThreadAttribute(IntPtr list, int flags, IntPtr what, ref IntPtr value, IntPtr size, IntPtr before, IntPtr beforeSize);
        [DllImport("kernel32.dll")] static extern void DeleteProcThreadAttributeList(IntPtr list);
        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);

        /// <summary>Starts a program file without Windows' shell code, which would stay in memory. Returns its main thread's number, or 0.</summary>
        public static int Run(string program, string args)
        {
            var info = new StartInfo();
            info.Size = Marshal.SizeOf(info);
            Started s;
            if (!CreateProcess(program, new StringBuilder("\"" + program + "\" " + args), IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, null, ref info, out s)) return 0;
            CloseHandle(s.Process); CloseHandle(s.Thread);
            return s.ThreadId;
        }

        /// <summary>Starts a program without its text window. Returns its process number, or 0.</summary>
        public static int RunHidden(string program, string args)
        {
            const int NoWindow = 0x8000000;
            var info = new StartInfo();
            info.Size = Marshal.SizeOf(info);
            Started s;
            if (!CreateProcess(program, new StringBuilder("\"" + program + "\" " + args), IntPtr.Zero, IntPtr.Zero, false, NoWindow, IntPtr.Zero, null, ref info, out s)) return 0;
            CloseHandle(s.Process); CloseHandle(s.Thread);
            return s.ProcessId;
        }

        /// <summary>Like Run, but Windows treats the new program as started by the owner of the given window, so it is not closed together with this one.</summary>
        public static bool RunUnder(IntPtr window, string program, string args)
        {
            const int CreateUnder = 0x80, HasAttributes = 0x80000, ParentProcess = 0x20000;
            int pid;
            GetWindowThreadProcessId(window, out pid);
            IntPtr parent = OpenProcess(CreateUnder, false, pid), size = IntPtr.Zero;
            if (parent == IntPtr.Zero) return false;
            InitializeProcThreadAttributeList(IntPtr.Zero, 1, 0, ref size); // only asks for the size
            IntPtr list = Marshal.AllocHGlobal(size);
            bool ready = InitializeProcThreadAttributeList(list, 1, 0, ref size), done = false;
            if (ready && UpdateProcThreadAttribute(list, 0, (IntPtr)ParentProcess, ref parent, (IntPtr)IntPtr.Size, IntPtr.Zero, IntPtr.Zero))
            {
                var info = new StartInfoWithParent { Attributes = list };
                info.Info.Size = Marshal.SizeOf(info);
                Started s;
                done = CreateProcess(program, new StringBuilder("\"" + program + "\" " + args), IntPtr.Zero, IntPtr.Zero, false, HasAttributes, IntPtr.Zero, null, ref info, out s);
                if (done) { CloseHandle(s.Process); CloseHandle(s.Thread); }
            }
            if (ready) DeleteProcThreadAttributeList(list);
            Marshal.FreeHGlobal(list);
            CloseHandle(parent);
            return done;
        }

        public static Rect Screen { get { return Rect.At(0, 0, GetSystemMetrics(0), GetSystemMetrics(1)); } }

        /// <summary>The main screen without the taskbar.</summary>
        public static Rect WorkArea { get { var r = new Rect(); return SystemParametersInfo(0x30, 0, ref r, 0) ? r : Screen; } }

        public static void RunMessages()
        {
            Msg m;
            while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0) { TranslateMessage(ref m); DispatchMessage(ref m); }
        }

        /// <summary>The window that holds the desktop icons: inside Progman, or inside a WorkerW on older layouts.</summary>
        public static IntPtr FindIconView()
        {
            IntPtr view = FindWindowEx(FindWindow("Progman", null), IntPtr.Zero, "SHELLDLL_DefView", null);
            for (IntPtr w = IntPtr.Zero; view == IntPtr.Zero && (w = FindWindowEx(IntPtr.Zero, w, "WorkerW", null)) != IntPtr.Zero; )
                view = FindWindowEx(w, IntPtr.Zero, "SHELLDLL_DefView", null);
            return view;
        }

        public static string ClassOf(IntPtr h)
        {
            var s = new StringBuilder(128);
            GetClassName(h, s, s.Capacity);
            return s.ToString();
        }
    }
}
