using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32;

namespace PixelDesk
{
    /// <summary>
    /// The second process behind TrayPanel. Windows tells accessibility programs which icons are hidden, but only while its own panel is shown,
    /// so that panel is shown outside the screen. Clicks go to the real icons.
    /// </summary>
    static class TrayReader
    {
        public const string Word = "--tray";
        public const int LeftClick = 0x8010, RightClick = 0x8011, Quit = 0x8012, Clicked = 0x8013;
        const int OutsideX = -4000, NoSize = 1, NoOrder = 4, NoActivate = 0x10, ShowQuietly = 8, Descendants = 4, InvokePattern = 10000, CheckMs = 2000, Tries = 40, WmCopyData = 0x4A, WmTimer = 0x113;
        const string IconList = @"Control Panel\NotifyIconSettings";

        [DllImport("ole32.dll")] static extern int CoCreateInstance([MarshalAs(UnmanagedType.LPStruct)] Guid what, IntPtr outer, int context, [MarshalAs(UnmanagedType.LPStruct)] Guid id, out IntPtr made);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, ref CopyData l);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetMessage(out Msg m, IntPtr h, int first, int last);
        [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out Rect r);
        [StructLayout(LayoutKind.Sequential)] struct CopyData { public IntPtr Kind; public int Size; public IntPtr Data; }

        // UI Automation has very long interfaces and only these functions are needed, so each is called by its place in the interface.
        delegate int GetOne(IntPtr me, out IntPtr value);
        delegate int GetFor(IntPtr me, IntPtr from, out IntPtr value);
        delegate int GetAt(IntPtr me, int number, out IntPtr value);
        delegate int GetCount(IntPtr me, out int count);
        delegate int FindIn(IntPtr me, int scope, IntPtr condition, out IntPtr list);
        delegate int Do(IntPtr me);
        const int FromWindow = 6, AnyElement = 21, FindAll = 6, PatternOf = 16, NameOf = 23, AutomationIdOf = 29, Count = 3, ItemOf = 4, Invoke = 3, ShowMenu = 91;

        static T Function<T>(IntPtr thing, int place) { return (T)(object)Marshal.GetDelegateForFunctionPointer(Marshal.ReadIntPtr(Marshal.ReadIntPtr(thing), place * IntPtr.Size), typeof(T)); }

        /// <summary>The second process's whole work. Returns false if this copy is not a reader.</summary>
        public static bool Helper(string[] args)
        {
            long owner;
            if (args.Length != 2 || args[0] != Word || !long.TryParse(args[1], out owner)) return false;
            var panel = (IntPtr)owner;
            IntPtr hidden = Native.FindWindow("TopLevelWindowForOverflowXamlIsland", null), automation;
            if (hidden == IntPtr.Zero || CoCreateInstance(new Guid("e22ad333-b25f-460c-83d0-0581107395c9"), IntPtr.Zero, 1, new Guid("30cbe57d-d9d0-452a-ab13-7ac5ac4825ee"), out automation) != 0) { Send(panel, null); return true; }
            Rect was;
            GetWindowRect(hidden, out was);
            Native.SetWindowPos(hidden, IntPtr.Zero, OutsideX, was.Top, 0, 0, NoSize | NoOrder | NoActivate);
            Native.ShowWindow(hidden, ShowQuietly);
            try
            {
                List<IntPtr> icons = Icons(automation, hidden);
                Send(panel, icons.ConvertAll<TrayItem>(Describe));
                Native.SetTimer(IntPtr.Zero, IntPtr.Zero, CheckMs, null); // wakes the loop, to notice if the panel's process ended
                Msg m;
                while (GetMessage(out m, IntPtr.Zero, 0, 0) > 0 && m.Id != Quit && Native.IsWindow(panel))
                {
                    if (m.Id != LeftClick && m.Id != RightClick || (int)m.W >= icons.Count) continue;
                    Click(icons[(int)m.W], m.Id == RightClick);
                    Native.PostMessage(panel, Clicked, IntPtr.Zero, IntPtr.Zero);
                }
            }
            finally
            {
                Native.ShowWindow(hidden, 0);
                Native.SetWindowPos(hidden, IntPtr.Zero, was.Left, was.Top, 0, 0, NoSize | NoOrder | NoActivate);
            }
            return true;
        }

        static List<IntPtr> Icons(IntPtr automation, IntPtr window)
        {
            var icons = new List<IntPtr>();
            IntPtr any, root, list;
            int count, before = -1;
            Function<GetOne>(automation, AnyElement)(automation, out any);
            for (int i = 0; i < Tries; i++) // Windows fills its panel a moment after it is shown
            {
                Thread.Sleep(25);
                if (Function<GetFor>(automation, FromWindow)(automation, window, out root) != 0 || Function<FindIn>(root, FindAll)(root, Descendants, any, out list) != 0 || list == IntPtr.Zero) continue;
                Function<GetCount>(list, Count)(list, out count);
                if (count != before || count < 3) { before = count; continue; }
                for (int n = 0; n < count; n++)
                {
                    IntPtr e;
                    if (Function<GetAt>(list, ItemOf)(list, n, out e) == 0 && Text(e, AutomationIdOf) == "NotifyItemIcon") icons.Add(e);
                }
                break;
            }
            return icons;
        }

        static string Text(IntPtr element, int place)
        {
            IntPtr s;
            if (Function<GetOne>(element, place)(element, out s) != 0 || s == IntPtr.Zero) return "";
            string text = Marshal.PtrToStringBSTR(s);
            Marshal.FreeBSTR(s);
            return text;
        }

        static void Click(IntPtr icon, bool right)
        {
            IntPtr target;
            var third = new Guid("8471df34-aee0-4a01-a7de-7db9af12c296");
            if (right) { if (Marshal.QueryInterface(icon, ref third, out target) == 0) Function<Do>(target, ShowMenu)(target); }
            else if (Function<GetAt>(icon, PatternOf)(icon, InvokePattern, out target) == 0 && target != IntPtr.Zero) Function<Do>(target, Invoke)(target);
        }

        static TrayItem Describe(IntPtr icon)
        {
            string name = Text(icon, NameOf).Split('\n')[0].Trim();
            return new TrayItem { Name = name == "" ? "(no name)" : name, Icon = PictureOf(name) };
        }

        /// <summary>Windows keeps a picture of every tray icon it has seen, with the text the icon had then.</summary>
        static int[] PictureOf(string name)
        {
            using (RegistryKey all = Registry.CurrentUser.OpenSubKey(IconList))
            {
                if (all == null || name == "") return null;
                foreach (string id in all.GetSubKeyNames())
                    using (RegistryKey k = all.OpenSubKey(id))
                    {
                        string text = ((k.GetValue("InitialTooltip") as string) ?? "").Split('\n')[0].Trim(), program = (k.GetValue("ExecutablePath") as string) ?? "";
                        var picture = k.GetValue("IconSnapshot") as byte[];
                        bool same = text != "" ? text == name : name.StartsWith("Windows Security", StringComparison.Ordinal) && program.EndsWith("SecurityHealthSystray.exe", StringComparison.OrdinalIgnoreCase);
                        if (same && picture != null) return Shrink(picture);
                    }
            }
            return null;
        }

        static int[] Shrink(byte[] file)
        {
            try
            {
                using (var picture = new Bitmap(new MemoryStream(file)))
                {
                    int n = Math.Min(picture.Width, picture.Height);
                    BitmapData data = picture.LockBits(new Rectangle(0, 0, n, n), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
                    var pixels = new byte[n * n * 4];
                    for (int y = 0; y < n; y++) Marshal.Copy(IntPtr.Add(data.Scan0, y * data.Stride), pixels, y * n * 4, n * 4);
                    picture.UnlockBits(data);
                    return PixelIcon.From(pixels, n, TrayView.Icon);
                }
            }
            catch (ArgumentException) { return null; } // not a picture
        }

        static void Send(IntPtr panel, List<TrayItem> items)
        {
            byte[] data = Pack(items);
            GCHandle pin = GCHandle.Alloc(data, GCHandleType.Pinned);
            var c = new CopyData { Size = data.Length, Data = pin.AddrOfPinnedObject() };
            SendMessage(panel, WmCopyData, IntPtr.Zero, ref c);
            pin.Free();
        }

        /// <summary>No bytes at all means that Windows has no list.</summary>
        static byte[] Pack(List<TrayItem> items)
        {
            if (items == null) return new byte[0];
            var bytes = new MemoryStream();
            var w = new BinaryWriter(bytes);
            w.Write(items.Count);
            foreach (TrayItem i in items)
            {
                w.Write(i.Name); w.Write(i.Icon != null);
                if (i.Icon != null) foreach (int c in i.Icon) w.Write(c);
            }
            return bytes.ToArray();
        }

        public static List<TrayItem> Unpack(byte[] data)
        {
            if (data.Length == 0) return null;
            var items = new List<TrayItem>();
            var r = new BinaryReader(new MemoryStream(data));
            for (int n = r.ReadInt32(); n > 0; n--)
            {
                var i = new TrayItem { Name = r.ReadString() };
                if (r.ReadBoolean()) { i.Icon = new int[TrayView.Icon * TrayView.Icon]; for (int p = 0; p < i.Icon.Length; p++) i.Icon[p] = r.ReadInt32(); }
                items.Add(i);
            }
            return items;
        }
    }
}
