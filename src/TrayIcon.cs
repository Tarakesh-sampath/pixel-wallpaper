using System;
using System.Collections.Generic;

namespace PixelDesk
{
    struct MenuRow { public string Text; public bool Checked; public Action Click; }

    /// <summary>The icon near the clock and its menu. A row without a Click is a dividing line.</summary>
    sealed class TrayIcon : Window
    {
        const int Notify = 0x8001, LeftUp = 0x202, RightUp = 0x205, Popup = unchecked((int)0x80000000);
        const int Add = 0, Remove = 2, HasMessage = 1, HasIcon = 2, HasTip = 4;
        const int Checked = 8, Divider = 0x800, ReturnChoice = 0x100, RightButton = 2;
        static readonly int taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");

        readonly Func<List<MenuRow>> rows;
        readonly IntPtr icon = MakeIcon();

        public TrayIcon(Func<List<MenuRow>> rows)
        {
            this.rows = rows;
            Create("PixelDesk tray", Popup, 0, new Rect(), IntPtr.Zero);
            Send(Add);
        }

        void Send(int what)
        {
            var data = new NotifyData { Window = Handle, Id = 1, Flags = HasMessage | HasIcon | HasTip, Message = Notify, Icon = icon, Tip = "PixelDesk" };
            data.Size = System.Runtime.InteropServices.Marshal.SizeOf(data);
            Native.Shell_NotifyIcon(what, ref data);
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            if (msg == taskbarCreated) Send(Add); // Explorer restarted and lost the icon
            if (msg != Notify) return false;
            int button = (int)l;
            if (button == RightUp || button == LeftUp) ShowMenu();
            return true;
        }

        void ShowMenu()
        {
            List<MenuRow> list = rows();
            IntPtr menu = Native.CreatePopupMenu();
            for (int i = 0; i < list.Count; i++)
                Native.AppendMenu(menu, list[i].Click == null ? Divider : list[i].Checked ? Checked : 0, (IntPtr)(i + 1), list[i].Text);
            Pt at;
            Native.GetCursorPos(out at);
            Native.SetForegroundWindow(Handle); // without this the menu stays open when the user clicks elsewhere
            int choice = Native.TrackPopupMenu(menu, ReturnChoice | RightButton, at.X, at.Y, 0, Handle, IntPtr.Zero);
            Native.DestroyMenu(menu);
            if (choice > 0) list[choice - 1].Click();
        }

        static IntPtr MakeIcon()
        {
            var mask = new byte[32];
            var colour = new byte[16 * 16 * 4];
            for (int y = 0; y < 16; y++)
                for (int x = 0; x < 16; x++)
                {
                    bool sun = (x - 10) * (x - 10) + (y - 6) * (y - 6) <= 10, hill = y > 9 + Math.Abs(x - 5) / 2;
                    int rgb = hill ? 0x265C4E : sun ? 0xFFD682 : 0x5C3E78, i = (y * 16 + x) * 4;
                    colour[i] = (byte)rgb; colour[i + 1] = (byte)(rgb >> 8); colour[i + 2] = (byte)(rgb >> 16); colour[i + 3] = 255;
                }
            return Native.CreateIcon(IntPtr.Zero, 16, 16, 1, 32, mask, colour);
        }

        public override void Dispose()
        {
            Send(Remove);
            Native.DestroyIcon(icon);
            base.Dispose();
        }
    }
}
