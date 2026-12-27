using System;
using System.Collections.Generic;
using System.Data.OleDb;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PixelDesk
{
    sealed class FoundFile { public string Name, Path; public bool IsFolder; }

    /// <summary>The second process behind SearchPanel. It asks the index that Windows Search keeps, so no folder is searched here. It ends when the panel closes.</summary>
    sealed class FileFinder : Window
    {
        const string Word = "--find";
        public const int Ready = 0x8020, WmCopyData = 0x4A, Most = 8;
        const int Ask = 0x8021, WmClose = 0x10, CheckMs = 2000, Popup = unchecked((int)0x80000000), LongestWaitSeconds = 5;

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr SendMessage(IntPtr h, int msg, IntPtr w, ref CopyData l);
        [StructLayout(LayoutKind.Sequential)] struct CopyData { public IntPtr Kind; public int Size; public IntPtr Data; }

        readonly IntPtr panel;
        string wanted;

        FileFinder(IntPtr panel) { this.panel = panel; Create("PixelDesk finder", Popup, 0, new Rect(), IntPtr.Zero); }

        public static void StartFor(IntPtr panel) { Native.Run(typeof(FileFinder).Assembly.Location, Word + " " + panel.ToInt64()); }

        /// <summary>The second process's whole work. Returns false if this copy is not a finder.</summary>
        public static bool Helper(string[] args)
        {
            long owner;
            if (args.Length != 2 || args[0] != Word || !long.TryParse(args[1], out owner)) return false;
            var panel = (IntPtr)owner;
            using (var finder = new FileFinder(panel))
            using (var check = new Ticker(delegate { if (!Native.IsWindow(panel)) Native.PostQuitMessage(0); }))
            {
                check.Start(CheckMs);
                Native.PostMessage(panel, Ready, finder.Handle, IntPtr.Zero);
                Native.RunMessages();
            }
            return true;
        }

        public static void Send(IntPtr to, byte[] data)
        {
            GCHandle pin = GCHandle.Alloc(data, GCHandleType.Pinned);
            var c = new CopyData { Size = data.Length, Data = pin.AddrOfPinnedObject() };
            SendMessage(to, WmCopyData, IntPtr.Zero, ref c);
            pin.Free();
        }

        public static byte[] Receive(IntPtr l)
        {
            var data = new byte[Marshal.ReadInt32(l, 8)];
            if (data.Length > 0) Marshal.Copy(Marshal.ReadIntPtr(l, 16), data, 0, data.Length);
            return data;
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            if (msg == WmCopyData)
            {
                wanted = Encoding.Unicode.GetString(Receive(l)); // only remember it, so that the panel need not wait
                Native.PostMessage(Handle, Ask, IntPtr.Zero, IntPtr.Zero);
                return true;
            }
            if (msg == WmClose) { Native.PostQuitMessage(0); return true; }
            if (msg != Ask) return false;
            string text = wanted;
            wanted = null; // while the user types fast, only the newest text is looked up
            if (text != null) Send(panel, Pack(text, Find(text)));
            return true;
        }

        /// <summary>Names with a word that starts with the text, newest first. Null if Windows' index does not answer.</summary>
        static List<FoundFile> Find(string text)
        {
            string safe = text.Replace("'", "''").Replace("\"", "").Trim();
            var found = new List<FoundFile>();
            if (safe == "") return found;
            try
            {
                using (var index = new OleDbConnection("Provider=Search.CollatorDSO;Extended Properties='Application=Windows';"))
                using (var question = new OleDbCommand("SELECT TOP " + Most + " System.ItemNameDisplay, System.ItemPathDisplay, System.ItemType FROM SystemIndex WHERE scope='file:' AND CONTAINS(System.FileName, '\"" + safe + "*\"') ORDER BY System.DateModified DESC", index))
                {
                    question.CommandTimeout = LongestWaitSeconds;
                    index.Open();
                    using (OleDbDataReader r = question.ExecuteReader())
                        while (r.Read()) found.Add(new FoundFile { Name = r[0] as string ?? "", Path = r[1] as string ?? "", IsFolder = (r[2] as string) == "Directory" });
                }
                return found;
            }
            catch (OleDbException) { return null; }
            catch (InvalidOperationException) { return null; }
        }

        static byte[] Pack(string text, List<FoundFile> files)
        {
            var bytes = new MemoryStream();
            var w = new BinaryWriter(bytes);
            w.Write(text); w.Write(files == null ? -1 : files.Count);
            if (files != null) foreach (FoundFile f in files) { w.Write(f.Name); w.Write(f.Path); w.Write(f.IsFolder); }
            return bytes.ToArray();
        }

        /// <param name="text">What these files were found for.</param>
        public static List<FoundFile> Unpack(byte[] data, out string text)
        {
            var r = new BinaryReader(new MemoryStream(data));
            text = r.ReadString();
            int n = r.ReadInt32();
            if (n < 0) return null;
            var files = new List<FoundFile>();
            for (; n > 0; n--) files.Add(new FoundFile { Name = r.ReadString(), Path = r.ReadString(), IsFolder = r.ReadBoolean() });
            return files;
        }
    }
}
