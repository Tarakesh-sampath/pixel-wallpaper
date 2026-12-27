using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;
using System.Threading;
using Microsoft.Win32;

namespace PixelDesk
{
    sealed class DockApp
    {
        /// <summary>Null for an app that is open but not pinned.</summary>
        public string Shortcut;
        public string Program;
        /// <summary>Tells apart two profiles of one browser. Empty for most programs.</summary>
        public string Id = "";
        public int[] Icon;
        public bool Running;
    }

    struct AppWindow
    {
        public IntPtr Handle;
        /// <summary>The program's file, or "shell:AppsFolder\\..." for a Microsoft Store app.</summary>
        public string Program, Id, Title;
        public bool Is(DockApp app) { return app.Id != "" && Id != "" ? DockApps.Same(app.Id, Id) : DockApps.Same(app.Program, Program); }
    }

    /// <summary>The apps pinned to the Windows taskbar, the windows that are open, and how to switch between them.</summary>
    static class DockApps
    {
        public const int Most = 18;
        const int ExStyle = -20, ToolWindow = 0x80, DwmCloaked = 14, Owner = 4, Restore = 9, LimitedInfo = 0x1000, Close = 0x10, TextKind = 31;
        const string PinList = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Taskband";
        static readonly string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Internet Explorer\Quick Launch\User Pinned");
        static readonly string explorer = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe");

        static readonly Dictionary<string, int[]> icons = new Dictionary<string, int[]>(StringComparer.OrdinalIgnoreCase);

        [StructLayout(LayoutKind.Sequential)] struct PropertyKey { public Guid Set; public int Id; }
        [StructLayout(LayoutKind.Sequential)] struct PropertyValue { public short Kind, A, B, C; public IntPtr Value, More; }
        [ComImport, Guid("886d8eeb-8cf2-4446-8d02-cdba1dbdcf99"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IPropertyStore { [PreserveSig] int GetCount(out int n); [PreserveSig] int GetAt(int i, out PropertyKey key); [PreserveSig] int GetValue(ref PropertyKey key, out PropertyValue value); }
        [DllImport("shell32.dll")] static extern int SHGetPropertyStoreForWindow(IntPtr h, [MarshalAs(UnmanagedType.LPStruct)] Guid id, out IPropertyStore store);
        [DllImport("ole32.dll")] static extern int PropVariantClear(ref PropertyValue value);

        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLink { [PreserveSig] int GetPath([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder path, int size, IntPtr data, int flags); }
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }

        [DllImport("kernel32.dll")] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool QueryFullProcessImageName(IntPtr process, int flags, StringBuilder name, ref int size);
        [DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, int which);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder text, int size);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern IntPtr ShellExecute(IntPtr h, string verb, string file, string args, string dir, int show);

        /// <summary>Changes when an app is pinned or unpinned.</summary>
        public static int Version { get { using (RegistryKey k = Registry.CurrentUser.OpenSubKey(PinList)) return k == null ? 0 : (int)k.GetValue("FavoritesChanges", 0); } }

        /// <summary>In the order of the taskbar. Windows keeps one list of names, and the shortcuts in two folders.</summary>
        public static List<DockApp> Pinned()
        {
            var list = new List<DockApp>();
            var places = new List<int>();
            byte[] names;
            using (RegistryKey k = Registry.CurrentUser.OpenSubKey(PinList)) names = k == null ? null : k.GetValue("Favorites") as byte[];
            if (names == null) return list;
            foreach (string part in new[] { "TaskBar", "ImplicitAppShortcuts" })
            {
                string from = Path.Combine(folder, part);
                if (!Directory.Exists(from)) continue;
                foreach (string file in Directory.GetFiles(from, "*.lnk", SearchOption.AllDirectories))
                {
                    int place = Find(names, Encoding.Unicode.GetBytes(Path.GetFileName(file) + "\0"));
                    if (place < 0 || list.Count == Most) continue;
                    string program = Target(file);
                    int[] icon = IconCache.Of(file, program);
                    if (icon == null) continue;
                    int at = places.FindIndex(delegate(int p) { return p > place; });
                    if (at < 0) at = places.Count;
                    places.Insert(at, place);
                    list.Insert(at, new DockApp { Shortcut = file, Program = program, Id = IdOf(file), Icon = icon });
                }
            }
            return list;
        }

        static int Find(byte[] all, byte[] part)
        {
            for (int i = 0; i + part.Length <= all.Length; i++)
            {
                int n = 0;
                while (n < part.Length && all[i + n] == part[n]) n++;
                if (n == part.Length) return i;
            }
            return -1;
        }

        static string Target(string file)
        {
            if (Path.GetFileName(file) == "File Explorer.lnk") return explorer; // this one names no program
            var link = new ShellLink();
            var path = new StringBuilder(1024);
            ((IPersistFile)link).Load(file, 0);
            ((IShellLink)link).GetPath(path, path.Capacity, IntPtr.Zero, 0);
            Marshal.ReleaseComObject(link);
            return path.ToString();
        }

        public static List<AppWindow> WindowsOf(DockApp app) { return Windows().FindAll(delegate(AppWindow w) { return w.Is(app); }); }

        /// <summary>Switches to the app's window, or to its next window if it is already in front, or starts it.</summary>
        public static void Open(DockApp app)
        {
            List<AppWindow> mine = WindowsOf(app);
            if (mine.Count == 0) StartNew(app);
            else SwitchTo(mine[mine[0].Handle == Native.GetForegroundWindow() ? mine.Count - 1 : 0].Handle);
        }

        public static void StartNew(DockApp app) { Start(app.Shortcut ?? app.Program, null); }

        public static void SwitchTo(IntPtr h)
        {
            if (Native.IsIconic(h)) Native.ShowWindow(h, Restore);
            Native.SetForegroundWindow(h);
        }

        /// <summary>Asks the windows to close, so that programs can still offer to save.</summary>
        public static void CloseAll(DockApp app) { foreach (AppWindow w in WindowsOf(app)) Native.PostMessage(w.Handle, Close, IntPtr.Zero, IntPtr.Zero); }

        /// <summary>Starts a program on its own thread, because that can take a while.</summary>
        public static void Start(string file, string args)
        {
            var start = new Thread(delegate() { ShellExecute(IntPtr.Zero, null, file, args, null, 1); });
            start.SetApartmentState(ApartmentState.STA);
            start.Start();
        }

        public static bool Same(string a, string b) { return string.Equals(a, b, StringComparison.OrdinalIgnoreCase); }

        /// <summary>The windows that the taskbar would show, front-most first, with the program each belongs to.</summary>
        public static List<AppWindow> Windows()
        {
            var list = new List<AppWindow>();
            Native.EnumWindows(delegate(IntPtr h, IntPtr arg)
            {
                int cloaked, pid;
                var title = new StringBuilder(80);
                if (!Native.IsWindowVisible(h) || GetWindow(h, Owner) != IntPtr.Zero || (Native.GetWindowLong(h, ExStyle) & ToolWindow) != 0 || GetWindowText(h, title, title.Capacity) == 0
                    || (Native.DwmGetWindowAttribute(h, DwmCloaked, out cloaked, 4) == 0 && cloaked != 0)) return true;
                Native.GetWindowThreadProcessId(h, out pid);
                string program = ProgramOf(pid);
                if (Same(program, explorer) && Native.ClassOf(h) != "CabinetWClass") return true; // the desktop and taskbar also belong to Explorer
                string id = IdOf(h);
                if (program.EndsWith("ApplicationFrameHost.exe", StringComparison.OrdinalIgnoreCase)) program = @"shell:AppsFolder\" + id; // one program shows the windows of all Store apps
                if (program != "") list.Add(new AppWindow { Handle = h, Program = program, Id = id, Title = title.ToString() });
                return true;
            }, IntPtr.Zero);
            return list;
        }

        /// <summary>Looked up once per app, then kept in memory.</summary>
        public static int[] IconOf(string program)
        {
            int[] icon;
            if (!icons.TryGetValue(program, out icon)) icons[program] = icon = IconCache.Of(program, program);
            return icon;
        }

        static string IdOf(IntPtr h)
        {
            IPropertyStore store;
            return SHGetPropertyStoreForWindow(h, typeof(IPropertyStore).GUID, out store) == 0 ? IdFrom(store) : "";
        }

        static string IdOf(string shortcut)
        {
            var link = new ShellLink();
            ((IPersistFile)link).Load(shortcut, 0);
            return IdFrom((IPropertyStore)link);
        }

        static string IdFrom(IPropertyStore store)
        {
            var appId = new PropertyKey { Set = new Guid("9F4C2855-9F79-4B39-A8D0-E1D42DE1D5F3"), Id = 5 };
            PropertyValue v;
            string id = store.GetValue(ref appId, out v) == 0 && v.Kind == TextKind ? Marshal.PtrToStringUni(v.Value) : "";
            PropVariantClear(ref v);
            Marshal.ReleaseComObject(store);
            return id;
        }

        static string ProgramOf(int pid)
        {
            IntPtr process = OpenProcess(LimitedInfo, false, pid);
            if (process == IntPtr.Zero) return "";
            var name = new StringBuilder(1024);
            int size = name.Capacity;
            bool ok = QueryFullProcessImageName(process, 0, name, ref size);
            CloseHandle(process);
            return ok ? name.ToString() : "";
        }
    }
}
