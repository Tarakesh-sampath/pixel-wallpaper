using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace PixelDesk
{
    sealed class StartApp
    {
        public string Name, Id;
        /// <summary>Null until it is made.</summary>
        public int[] Icon;
        public string Launch { get { return @"shell:AppsFolder\" + Id; } }
    }

    /// <summary>
    /// All apps that Windows lists in Start, kept in a file with their icons. A second copy of this program updates the file each time the menu opens, and ends:
    /// Windows' icon code would otherwise stay in memory, about 22 MB.
    /// </summary>
    sealed class AppList
    {
        const int DisplayName = 0, IdInFolder = unchecked((int)0x80018001), SaveEvery = 24, Format = 1;
        const string HelperWord = "--read-apps";
        public const int Changed = 0x8003;
        static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "apps.cache");

        [ComImport, Guid("43826d1e-e718-42ee-bc55-a1e261c37bfe"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IShellItem
        {
            [PreserveSig] int BindToHandler(IntPtr context, [MarshalAs(UnmanagedType.LPStruct)] Guid handler, [MarshalAs(UnmanagedType.LPStruct)] Guid id, out IEnumShellItems items);
            void GetParent();
            [PreserveSig] int GetDisplayName(int kind, out IntPtr name);
        }
        [ComImport, Guid("70629033-e363-4a28-a567-0db78006e6d7"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IEnumShellItems { [PreserveSig] int Next(int count, out IShellItem item, out int got); }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] static extern int SHCreateItemFromParsingName(string path, IntPtr context, [MarshalAs(UnmanagedType.LPStruct)] Guid id, out IShellItem item);
        static readonly Guid enumItems = new Guid("94f60519-2850-4924-aa5a-d15e84868039");

        DateTime loaded;

        /// <summary>Sorted by name.</summary>
        public List<StartApp> Apps { get; private set; }

        public AppList() { Apps = new List<StartApp>(); }

        /// <summary>Apps whose name starts with the text come first, then those with a word that does, then the rest that contain it. No text: all apps.</summary>
        public List<StartApp> Matching(string text)
        {
            if (text == "") return Apps;
            var groups = new[] { new List<StartApp>(), new List<StartApp>(), new List<StartApp>() };
            foreach (StartApp a in Apps)
            {
                int at = a.Name.IndexOf(text, StringComparison.CurrentCultureIgnoreCase);
                if (at >= 0) groups[at == 0 ? 0 : a.Name.IndexOf(" " + text, StringComparison.CurrentCultureIgnoreCase) >= 0 ? 1 : 2].Add(a);
            }
            groups[0].AddRange(groups[1]); groups[0].AddRange(groups[2]);
            return groups[0];
        }

        /// <summary>Starts the second copy. It sends Changed to the open menu whenever the file is new.</summary>
        public void Update() { Native.Run(typeof(AppList).Assembly.Location, HelperWord); }

        public void Load()
        {
            if (File.GetLastWriteTimeUtc(file) == loaded) return;
            DateTime time = File.GetLastWriteTimeUtc(file);
            List<StartApp> read = ReadFile();
            if (read == null) return;
            Apps = read;
            loaded = time;
        }

        /// <summary>The second copy's whole work. Returns false if this copy is not a helper.</summary>
        public static bool Helper(string[] args)
        {
            if (args.Length != 1 || args[0] != HelperWord) return false;
            bool first;
            using (new Mutex(true, "PixelDesk.ReadingApps", out first))
            {
                if (!first) return true;
                var old = new Dictionary<string, StartApp>();
                List<StartApp> before = ReadFile() ?? new List<StartApp>();
                foreach (StartApp a in before) old[a.Id] = a;
                List<StartApp> list = Listed();
                if (list.Count == 0) return true;
                list.Sort(delegate(StartApp a, StartApp b) { return string.Compare(a.Name, b.Name, StringComparison.CurrentCultureIgnoreCase); });
                bool same = list.Count == before.Count;
                for (int i = 0; i < list.Count; i++)
                {
                    StartApp known;
                    if (old.TryGetValue(list[i].Id, out known)) list[i].Icon = known.Icon; // keep icons that are already made
                    same &= known != null && known.Name == list[i].Name && known.Icon != null;
                }
                if (same) return true;
                Save(list);
                int made = 0;
                foreach (StartApp a in list)
                {
                    if (a.Icon != null) continue;
                    a.Icon = PixelIcon.Of(a.Launch, StartView.Icon) ?? new int[0];
                    if (++made % SaveEvery == 0) Save(list);
                }
                Save(list);
            }
            return true;
        }

        static void Save(List<StartApp> list)
        {
            try
            {
                using (var w = new BinaryWriter(File.Create(file + ".new")))
                {
                    w.Write(Format); w.Write(list.Count);
                    foreach (StartApp a in list)
                    {
                        w.Write(a.Name); w.Write(a.Id); w.Write(a.Icon == null ? -1 : a.Icon.Length);
                        if (a.Icon != null) foreach (int c in a.Icon) w.Write(c);
                    }
                }
                if (File.Exists(file)) File.Replace(file + ".new", file, null); else File.Move(file + ".new", file);
            }
            catch (IOException) { return; } // the menu is reading it now; the next save or the next opening writes it
            catch (UnauthorizedAccessException) { return; }
            Native.PostMessage(Native.FindWindow(null, StartMenu.Title), Changed, IntPtr.Zero, IntPtr.Zero);
        }

        /// <summary>Null if there is no usable file.</summary>
        static List<StartApp> ReadFile()
        {
            try
            {
                using (var r = new BinaryReader(new FileStream(file, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete)))
                {
                    if (r.ReadInt32() != Format) return null;
                    var list = new List<StartApp>();
                    for (int n = r.ReadInt32(); n > 0; n--)
                    {
                        var a = new StartApp { Name = r.ReadString(), Id = r.ReadString() };
                        int size = r.ReadInt32();
                        if (size >= 0)
                        {
                            a.Icon = new int[size == StartView.Icon * StartView.Icon ? size : 0];
                            for (int i = 0; i < size; i++) { int c = r.ReadInt32(); if (i < a.Icon.Length) a.Icon[i] = c; }
                        }
                        list.Add(a);
                    }
                    return list;
                }
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
        }

        static List<StartApp> Listed()
        {
            var list = new List<StartApp>();
            IShellItem folder, item;
            IEnumShellItems items;
            int got;
            if (SHCreateItemFromParsingName("shell:AppsFolder", IntPtr.Zero, typeof(IShellItem).GUID, out folder) != 0) return list;
            if (folder.BindToHandler(IntPtr.Zero, enumItems, typeof(IEnumShellItems).GUID, out items) == 0)
            {
                while (items.Next(1, out item, out got) == 0 && got == 1)
                {
                    string name = Text(item, DisplayName), id = Text(item, IdInFolder);
                    if (name != "" && id != "") list.Add(new StartApp { Name = name, Id = id });
                    Marshal.ReleaseComObject(item);
                }
                Marshal.ReleaseComObject(items);
            }
            Marshal.ReleaseComObject(folder);
            return list;
        }

        static string Text(IShellItem item, int kind)
        {
            IntPtr p;
            if (item.GetDisplayName(kind, out p) != 0) return "";
            string s = Marshal.PtrToStringUni(p);
            Marshal.FreeCoTaskMem(p);
            return s;
        }
    }
}
