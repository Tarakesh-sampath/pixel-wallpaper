using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>Our own overview of the open windows. Windows draws the live pictures straight into it, so this program never sees what they show.</summary>
    sealed class TaskPanel : Flyout
    {
        const int WmKeyDown = 0x100, WmChar = 0x102, WmClose = 0x10, Enter = 13, Escape = 27, Left = 0x25, Up = 0x26, Right = 0x27, Down = 0x28, AboveDock = 74;
        const int HasPlace = 1, HasVisible = 8;

        [StructLayout(LayoutKind.Sequential)] struct Picture { public int Flags; public Rect Place, Source; public byte Solid; public int Visible, OnlyClient; }
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr to, IntPtr from, out IntPtr id);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr id);
        [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr id, out Pt size);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr id, ref Picture p);

        readonly List<IntPtr> pictures = new List<IntPtr>();
        List<TaskCard> cards = new List<TaskCard>();
        TaskView view;
        int chosen;

        public TaskPanel() : base("PixelDesk windows") { }

        protected override PanelView Begin()
        {
            view = new TaskView
            {
                OnOpen = delegate(TaskCard c) { DockApps.SwitchTo(c.Window.Handle); Close(false); }, // in this order: once this panel is closed, Windows brings some other window to the front itself
                OnClose = delegate(TaskCard c) { Native.PostMessage(c.Window.Handle, WmClose, IntPtr.Zero, IntPtr.Zero); } // the program may still ask to save
            };
            chosen = 0;
            Find();
            view.Draw(cards, chosen);
            return view;
        }

        void Find()
        {
            cards = new List<TaskCard>();
            foreach (AppWindow w in DockApps.Windows())
                if (cards.Count < TaskView.Most) cards.Add(new TaskCard { Window = w, Icon = DockApps.IconOf(w.Program), Minimized = Native.IsIconic(w.Handle) });
            view.Arrange(cards);
            chosen = Math.Max(0, Math.Min(cards.Count - 1, chosen));
        }

        protected override void Opened() { ShowPictures(); }
        protected override void Closing() { HidePictures(); }

        void HidePictures()
        {
            foreach (IntPtr p in pictures) DwmUnregisterThumbnail(p);
            pictures.Clear();
        }

        void ShowPictures()
        {
            HidePictures();
            foreach (TaskCard c in cards)
            {
                IntPtr id;
                Pt size;
                if (c.Minimized || DwmRegisterThumbnail(Handle, c.Window.Handle, out id) != 0) continue;
                pictures.Add(id);
                if (DwmQueryThumbnailSourceSize(id, out size) != 0 || size.X <= 0 || size.Y <= 0) continue;
                int w = c.Preview.Width * Scale, h = c.Preview.Height * Scale;
                double fit = Math.Min(1, Math.Min((double)w / size.X, (double)h / size.Y));
                int pw = (int)(size.X * fit), ph = (int)(size.Y * fit);
                var p = new Picture { Flags = HasPlace | HasVisible, Visible = 1, Place = Rect.At(c.Preview.Left * Scale + (w - pw) / 2, c.Preview.Top * Scale + (h - ph) / 2, pw, ph) };
                DwmUpdateThumbnailProperties(id, ref p);
            }
        }

        /// <summary>A window opened, closed or changed while the overview is open.</summary>
        public void WindowsChanged()
        {
            if (!Alive) return;
            List<AppWindow> now = DockApps.Windows();
            bool same = Math.Min(now.Count, TaskView.Most) == cards.Count && cards.TrueForAll(delegate(TaskCard c) { return now.Exists(delegate(AppWindow w) { return w.Handle == c.Window.Handle; }); });
            if (same) return; // only their order changed; do not move the cards under the cursor
            Find();
            view.Draw(cards, chosen);
            Show();
            ShowPictures();
        }

        protected override Rect Place(int w, int h)
        {
            Rect area = Native.WorkArea;
            return Rect.At(area.Left + (area.Width - w) / 2, area.Top + Math.Max(0, (area.Height - AboveDock - h) / 2), w, h);
        }

        void Choose(int card)
        {
            if (card < 0 || card >= cards.Count || card == chosen) return;
            chosen = card;
            view.Draw(cards, chosen);
            Show();
        }

        protected override void MouseAt(int x, int y) { Choose(TaskView.CardAt(x, y, cards)); }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            int key = (int)((long)w & 0xFFFF);
            if (msg == WmKeyDown)
            {
                int step = key == Left ? -1 : key == Right ? 1 : key == Up ? -view.Columns : key == Down ? view.Columns : 0;
                if (step == 0) return false;
                Choose(chosen + step);
                return true;
            }
            if (msg != WmChar) return base.Handled(msg, w, l, ref result);
            if (key == Escape) Close(true);
            else if (key == Enter && chosen < cards.Count) view.OnOpen(cards[chosen]);
            return true;
        }
    }
}
