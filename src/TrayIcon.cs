using System;

namespace PixelDesk
{
    /// <summary>The icon near the Windows clock.</summary>
    sealed class TrayIcon : Window
    {
        const int Notify = 0x8001, LeftUp = 0x202, RightUp = 0x205, Popup = unchecked((int)0x80000000);
        const int Add = 0, Remove = 2, HasMessage = 1, HasIcon = 2, HasTip = 4;
        static readonly int taskbarCreated = Native.RegisterWindowMessage("TaskbarCreated");

        readonly Action clicked;
        readonly IntPtr icon = MakeIcon();

        public TrayIcon(Action clicked)
        {
            this.clicked = clicked;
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
            if (button == RightUp || button == LeftUp) clicked();
            return true;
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
