using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>Our own panel for the hidden apps. TrayReader does the Windows part in a second process while this is open.</summary>
    sealed class TrayPanel : Flyout
    {
        const int WmChar = 0x102, Escape = 27, WmCopyData = 0x4A;
        readonly Action missing;
        TrayView view;
        List<TrayItem> items;
        int chosen, reader;

        [DllImport("user32.dll")] static extern bool PostThreadMessage(int thread, int msg, IntPtr w, IntPtr l);
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int pid);

        /// <param name="missing">Windows has no list of hidden icons yet: show the real taskbar instead.</param>
        public TrayPanel(Action missing) : base("PixelDesk tray panel") { this.missing = missing; }

        protected override PanelView Begin()
        {
            items = null; chosen = -1;
            view = new TrayView { OnItem = Pass };
            view.Draw(items, chosen);
            return view;
        }

        protected override void Opened() { reader = Native.Run(typeof(TrayPanel).Assembly.Location, TrayReader.Word + " " + Handle.ToInt64()); }

        protected override void Closing() { PostThreadMessage(reader, TrayReader.Quit, IntPtr.Zero, IntPtr.Zero); }

        void Pass(int item, bool right)
        {
            AllowSetForegroundWindow(-1); // so that the program may bring its own window or menu to the front
            PostThreadMessage(reader, right ? TrayReader.RightClick : TrayReader.LeftClick, (IntPtr)item, IntPtr.Zero);
        }

        protected override void MouseAt(int x, int y)
        {
            int over = items == null ? -1 : view.ItemAt(x, y, items.Count);
            if (over == chosen) return;
            chosen = over;
            view.Draw(items, chosen);
            Show();
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            if (msg == WmChar && (int)w == Escape) { Close(true); return true; }
            if (msg == TrayReader.Clicked) { Close(false); return true; }
            if (msg != WmCopyData) return base.Handled(msg, w, l, ref result);
            var data = new byte[Marshal.ReadInt32(l, 8)];
            if (data.Length > 0) Marshal.Copy(Marshal.ReadIntPtr(l, 16), data, 0, data.Length);
            items = TrayReader.Unpack(data);
            result = (IntPtr)1;
            if (items == null) { Close(false); missing(); return true; }
            view.Draw(items, chosen);
            Show();
            return true;
        }
    }
}
