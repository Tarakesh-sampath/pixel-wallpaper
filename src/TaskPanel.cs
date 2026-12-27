using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>Our own overview of the open windows.</summary>
    sealed class TaskPanel : Flyout
    {
        const int WmKeyDown = 0x100, WmChar = 0x102, WmClose = 0x10, Enter = 13, Escape = 27, Left = 0x25, Up = 0x26, Right = 0x27, Down = 0x28, AboveDock = 74;

        readonly LivePictures pictures = new LivePictures();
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
            cards = CardView.CardsOf(DockApps.Windows(), TaskView.Most);
            view.Arrange(cards);
            chosen = Math.Max(0, Math.Min(cards.Count - 1, chosen));
        }

        protected override void Opened() { pictures.Show(Handle, cards, Scale); }
        protected override void Closing() { pictures.Hide(); }

        /// <summary>A window opened, closed or changed while the overview is open.</summary>
        public void WindowsChanged()
        {
            if (!Alive) return;
            if (CardView.Shows(cards, DockApps.Windows(), TaskView.Most)) return; // only their order changed; do not move the cards under the cursor
            Find();
            view.Draw(cards, chosen);
            Show();
            pictures.Show(Handle, cards, Scale);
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
