using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>The dock's icons, kept in a file. Making them takes a quarter of a second and leaves about 6 MB of Windows' icon code in memory.</summary>
    static class IconCache
    {
        const int Format = 1; // raise this when PixelIcon draws differently
        const int Size = DockView.Icon * DockView.Icon, Most = 200;
        const string StoreApp = @"shell:AppsFolder\";
        static readonly string file = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "dock.cache");

        struct Kept { public string Program; public long Time; public int[] Icon; }
        static readonly Dictionary<string, bool> asked = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
        static Dictionary<string, Kept> all;
        static bool changed;

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern int GetPackagesByPackageFamily(string family, ref int count, IntPtr names, ref int length, IntPtr buffer);

        /// <summary>Makes the icon only if it is new, or if the shortcut or the program changed since. Null if Windows gives no icon.</summary>
        /// <param name="source">A shortcut, a program, or a Store app.</param>
        /// <param name="program">What the shortcut starts, or the source again.</param>
        public static int[] Of(string source, string program)
        {
            if (all == null) Load();
            long time = TimeOf(source) ^ (TimeOf(program) << 1);
            Kept k;
            if (all.TryGetValue(source, out k) && k.Time == time && DockApps.Same(k.Program, program) && !Gone(source, program)) return k.Icon;
            int[] icon = PixelIcon.Of(source, DockView.Icon);
            bool again = asked.ContainsKey(source);
            asked[source] = true;
            if (icon == null || Gone(source, program)) return icon;
            if (again) // Windows gives one program the same icon each time, even after an update: ask again at the next start
            {
                all.Remove(source);
                changed = true;
                return icon;
            }
            if (all.Count >= Most) all.Clear(); // the ones still in use come back
            all[source] = new Kept { Program = program, Time = time, Icon = icon };
            changed = true;
            return icon;
        }

        /// <summary>Forgets the icons of apps that were unpinned or removed.</summary>
        public static void Tidy()
        {
            if (all == null) Load();
            foreach (string source in new List<string>(all.Keys))
                if (Gone(source, all[source].Program)) { all.Remove(source); changed = true; }
        }

        static long TimeOf(string path) { return path == "" || path.StartsWith(StoreApp) ? 0 : File.GetLastWriteTimeUtc(path).Ticks; }

        static bool Gone(string source, string program) { return Gone(source) || Gone(program); }

        static bool Gone(string path)
        {
            if (path == "") return false; // some shortcuts name no program
            if (!path.StartsWith(StoreApp)) return !File.Exists(path);
            int count = 0, length = 0, end = path.IndexOf('!');
            if (end < 0) return false;
            GetPackagesByPackageFamily(path.Substring(StoreApp.Length, end - StoreApp.Length), ref count, IntPtr.Zero, ref length, IntPtr.Zero);
            return count == 0;
        }

        static void Load()
        {
            all = new Dictionary<string, Kept>(StringComparer.OrdinalIgnoreCase);
            if (!File.Exists(file)) return;
            try
            {
                using (var r = new BinaryReader(File.OpenRead(file)))
                {
                    if (r.ReadInt32() != Format) return;
                    for (int n = r.ReadInt32(); n > 0; n--)
                    {
                        string source = r.ReadString();
                        var k = new Kept { Program = r.ReadString(), Time = r.ReadInt64(), Icon = new int[Size] };
                        for (int i = 0; i < Size; i++) k.Icon[i] = r.ReadInt32();
                        all[source] = k;
                    }
                }
            }
            catch (IOException) { all.Clear(); } // a damaged file: make the icons again
            catch (FormatException) { all.Clear(); }
            catch (UnauthorizedAccessException) { all.Clear(); }
        }

        /// <summary>Writes the file if an icon was added or forgotten.</summary>
        public static void Save()
        {
            if (!changed) return;
            changed = false;
            try
            {
                using (var w = new BinaryWriter(File.Create(file + ".new")))
                {
                    w.Write(Format); w.Write(all.Count);
                    foreach (KeyValuePair<string, Kept> k in all)
                    {
                        w.Write(k.Key); w.Write(k.Value.Program); w.Write(k.Value.Time);
                        foreach (int c in k.Value.Icon) w.Write(c);
                    }
                }
                if (File.Exists(file)) File.Replace(file + ".new", file, null); else File.Move(file + ".new", file);
            }
            catch (IOException) { } // the icons are only made again at the next start
            catch (UnauthorizedAccessException) { }
        }
    }
}
