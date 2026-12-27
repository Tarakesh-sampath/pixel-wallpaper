using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.ComTypes;
using System.Text;

namespace PixelDesk
{
    /// <summary>Gives the shortcuts on the desktop pixel-art icons, and can put the old icons back. Only each shortcut's icon setting changes.</summary>
    sealed class DesktopIcons
    {
        const int Updated = 0x2000, ByPath = 5, ReadWrite = 2;
        const string WebSection = "InternetShortcut";
        static readonly int[] sizes = { 24, 48, 72, 96, 240 }; // whole multiples of 24, so that pixels stay square

        /// <summary>The start of IShellLinkW, in its fixed order. Only the icon functions are used.</summary>
        [ComImport, Guid("000214F9-0000-0000-C000-000000000046"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellLink
        {
            void GetPath(); void GetIDList(); void SetIDList(); void GetDescription(); void SetDescription(); void GetWorkingDirectory(); void SetWorkingDirectory();
            void GetArguments(); void SetArguments(); void GetHotkey(); void SetHotkey(); void GetShowCmd(); void SetShowCmd();
            [PreserveSig] int GetIconLocation([Out, MarshalAs(UnmanagedType.LPWStr)] StringBuilder file, int size, out int index);
            [PreserveSig] int SetIconLocation([MarshalAs(UnmanagedType.LPWStr)] string file, int index);
        }
        [ComImport, Guid("00021401-0000-0000-C000-000000000046")] class ShellLink { }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetPrivateProfileString(string section, string key, string none, StringBuilder value, int size, string file);
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)] static extern bool WritePrivateProfileString(string section, string key, string value, string file);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern void SHChangeNotify(int what, int flags, string item, IntPtr none);

        struct Setting { public string File; public string Index; }

        readonly string[] desktops;
        readonly string folder, list;
        readonly Action<string> record;

        /// <param name="folder">Keeps the new icons, copies of the old shortcuts, and a list of the old icon settings.</param>
        public DesktopIcons(string[] desktops, string folder, Action<string> record)
        {
            this.desktops = desktops;
            this.folder = folder;
            this.record = record;
            list = Path.Combine(folder, "originals.txt");
        }

        public bool Applied { get { return File.Exists(list); } }

        public void Toggle() { if (Applied) Undo(); else Apply(); }

        void Apply()
        {
            string copies = Path.Combine(folder, "originals");
            Directory.CreateDirectory(copies);
            int number = 0;
            foreach (string desktop in desktops)
                foreach (string shortcut in Directory.GetFiles(desktop))
                {
                    if (!IsLink(shortcut) && !IsWeb(shortcut)) continue;
                    number++;
                    Try(shortcut, delegate
                    {
                        Setting old = Read(shortcut);
                        int[] art = PixelIcon.Of(IsWeb(shortcut) && File.Exists(old.File) ? old.File : shortcut, 24);
                        if (art == null) { record("no icon to change: " + shortcut); return; }
                        string icon = Path.Combine(folder, number + ".ico");
                        WriteIcon(icon, art);
                        File.Copy(shortcut, Path.Combine(copies, number + " " + Path.GetFileName(shortcut)), true);
                        File.AppendAllText(list, shortcut + "\t" + old.File + "\t" + old.Index + "\t" + icon + "\r\n"); // before the change, so that it can always be undone
                        Write(shortcut, new Setting { File = icon, Index = "0" });
                    });
                }
        }

        void Undo()
        {
            bool all = true;
            foreach (string line in File.ReadAllLines(list))
            {
                string[] was = line.Split('\t');
                if (was.Length != 4 || !File.Exists(was[0])) continue; // the user deleted this shortcut
                all &= Try(was[0], delegate
                {
                    if (string.Equals(Read(was[0]).File, was[3], StringComparison.OrdinalIgnoreCase)) Write(was[0], new Setting { File = was[1], Index = was[2] }); // unless someone gave it another icon since
                });
            }
            if (all) File.Move(list, Path.Combine(folder, "originals " + DateTime.Now.ToString("yyyy-MM-dd HH.mm.ss") + ".txt"));
        }

        /// <summary>One shortcut that cannot be changed, such as one shared by all users, must not stop the others.</summary>
        bool Try(string shortcut, Action change)
        {
            try { change(); return true; }
            catch (UnauthorizedAccessException) { record("no permission to change: " + shortcut); }
            catch (IOException e) { record("not changed: " + shortcut + ": " + e.Message); }
            catch (COMException e) { record("not changed: " + shortcut + ": " + e.Message); }
            return false;
        }

        static bool IsLink(string file) { return file.EndsWith(".lnk", StringComparison.OrdinalIgnoreCase); }
        static bool IsWeb(string file) { return file.EndsWith(".url", StringComparison.OrdinalIgnoreCase); }

        static Setting Read(string shortcut)
        {
            var file = new StringBuilder(1024);
            if (IsWeb(shortcut))
            {
                var number = new StringBuilder(16);
                GetPrivateProfileString(WebSection, "IconFile", "", file, file.Capacity, shortcut);
                GetPrivateProfileString(WebSection, "IconIndex", "", number, number.Capacity, shortcut);
                return new Setting { File = file.ToString(), Index = number.ToString() };
            }
            int index;
            var link = new ShellLink();
            ((IPersistFile)link).Load(shortcut, 0);
            ((IShellLink)link).GetIconLocation(file, file.Capacity, out index);
            Marshal.ReleaseComObject(link);
            return new Setting { File = file.ToString(), Index = index.ToString() };
        }

        static void Write(string shortcut, Setting s)
        {
            if (IsWeb(shortcut))
            {
                bool ok = WritePrivateProfileString(WebSection, "IconFile", s.File == "" ? null : s.File, shortcut) & WritePrivateProfileString(WebSection, "IconIndex", s.Index == "" ? null : s.Index, shortcut);
                if (!ok) throw new UnauthorizedAccessException();
            }
            else
            {
                var link = new ShellLink();
                ((IPersistFile)link).Load(shortcut, ReadWrite);
                Marshal.ThrowExceptionForHR(((IShellLink)link).SetIconLocation(s.File, int.Parse(s.Index)));
                ((IPersistFile)link).Save(shortcut, true);
                Marshal.ReleaseComObject(link);
            }
            SHChangeNotify(Updated, ByPath, shortcut, IntPtr.Zero);
        }

        static void WriteIcon(string file, int[] art)
        {
            using (var w = new BinaryWriter(File.Create(file)))
            {
                w.Write((short)0); w.Write((short)1); w.Write((short)sizes.Length);
                int at = 6 + 16 * sizes.Length;
                foreach (int n in sizes)
                {
                    int bytes = 40 + n * n * 4 + MaskRow(n) * n;
                    w.Write((byte)n); w.Write((byte)n); w.Write((short)0); w.Write((short)1); w.Write((short)32); w.Write(bytes); w.Write(at);
                    at += bytes;
                }
                foreach (int n in sizes)
                {
                    w.Write(40); w.Write(n); w.Write(2 * n); w.Write((short)1); w.Write((short)32); for (int i = 0; i < 6; i++) w.Write(0);
                    for (int y = n - 1; y >= 0; y--) // icons are stored bottom row first
                        for (int x = 0; x < n; x++)
                        {
                            int c = art[y * 24 / n * 24 + x * 24 / n];
                            w.Write(c == PanelView.Clear ? 0 : unchecked((int)0xFF000000) | c);
                        }
                    w.Write(new byte[MaskRow(n) * n]);
                }
            }
        }

        static int MaskRow(int n) { return (n + 31) / 32 * 4; }
    }
}
