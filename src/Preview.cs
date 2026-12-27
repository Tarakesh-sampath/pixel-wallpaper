using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>Lays out and draws what appears above the dock: a card per window of one app, or only a name.</summary>
    sealed class PreviewView : CardView
    {
        public const int Most = 12;
        const int MostW = 900, Pad = 8, Gap = 8, CardW = 140, NameH = 20;

        public PreviewView() : base(MostW, 2 * Pad + HeadH + CardW * 9 / 16) { }

        public void DrawName(string name)
        {
            Start(Math.Min(MostW, Sheet.WidthOf(name) + 2 * Pad + 1), NameH);
            Sheet.Text(name, Pad, 0, W - 2 * Pad, NameH - 1, Light);
        }

        public void DrawCards(List<TaskCard> cards, int chosen)
        {
            int w = Math.Min(CardW, (MostW - 2 * Pad + Gap) / cards.Count - Gap), tall = w * 9 / 16;
            Start(2 * Pad + cards.Count * (w + Gap) - Gap, 2 * Pad + HeadH + tall);
            for (int i = 0; i < cards.Count; i++)
            {
                cards[i].Preview = Rect.At(Pad + i * (w + Gap), Pad + HeadH, w, tall);
                DrawCard(cards[i], i == chosen);
            }
        }

        void Start(int w, int h)
        {
            Hits.Clear();
            W = w; H = h;
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
        }
    }

    /// <summary>Appears above the dock while the cursor rests on a button. It never takes the keyboard. Its window and picture exist only while it is shown.</summary>
    sealed class Preview : Window
    {
        const int WmErase = 0x14, WmPaint = 0xF, WmMouseMove = 0x200, WmMouseLeave = 0x2A3, WmLeftUp = 0x202, WmMouseActivate = 0x21, KeepFocus = 3, WmClose = 0x10;
        const int LeaveMs = 300, Gap = 8;
        const byte Alpha = 246;

        readonly LivePictures pictures = new LivePictures();
        readonly Ticker leave;
        List<TaskCard> cards = new List<TaskCard>();
        PreviewView view;
        DockApp app;
        int chosen, scale, middle, bottom;

        public Preview() { leave = new Ticker(CloseUnused); }

        /// <param name="app">Null for a system button, which has only a name.</param>
        /// <param name="middle">Where to centre it, in screen pixels.</param>
        /// <param name="above">The top of the dock.</param>
        public void Show(DockApp app, string name, int middle, int above, int scale)
        {
            leave.Stop();
            this.app = app; this.middle = middle; this.scale = scale;
            bottom = above - Gap;
            chosen = -1;
            cards = app == null ? new List<TaskCard>() : CardView.CardsOf(DockApps.WindowsOf(app), PreviewView.Most);
            if (cards.Count == 0 && name == "") { Close(); return; }
            if (!Alive)
            {
                view = new PreviewView
                {
                    OnOpen = delegate(TaskCard c) { DockApps.SwitchTo(c.Window.Handle); Close(); },
                    OnClose = delegate(TaskCard c) { Native.PostMessage(c.Window.Handle, WmClose, IntPtr.Zero, IntPtr.Zero); } // the program may still ask to save
                };
                Create("PixelDesk preview", EdgePanel.Popup, EdgePanel.Floating, Rect.At(0, 0, 1, 1), IntPtr.Zero);
                Native.SetLayeredWindowAttributes(Handle, PanelView.Clear, Alpha, 1 | EdgePanel.ByAlpha);
            }
            if (cards.Count == 0) view.DrawName(name); else view.DrawCards(cards, chosen);
            Present();
            pictures.Show(Handle, cards, scale);
        }

        /// <summary>The cursor is back on the button that this belongs to.</summary>
        public void Keep() { leave.Stop(); }

        /// <summary>The cursor left the button. It may be on its way to this panel.</summary>
        public void CloseLater() { if (Alive) leave.Start(LeaveMs); }

        void CloseUnused()
        {
            leave.Stop();
            Pt p;
            Native.GetCursorPos(out p);
            if (Native.WindowFromPoint(p) == Handle) Native.TellWhenCursorLeaves(Handle); else Close();
        }

        /// <summary>A window opened or closed while this is shown.</summary>
        public void WindowsChanged()
        {
            if (!Alive || app == null) return;
            List<AppWindow> now = DockApps.WindowsOf(app);
            if (CardView.Shows(cards, now, PreviewView.Most)) return;
            if (now.Count == 0) { Close(); return; }
            cards = CardView.CardsOf(now, PreviewView.Most);
            chosen = -1;
            int before = view.W * scale;
            view.DrawCards(cards, chosen);
            StayUnderCursor(before);
            Present();
            pictures.Show(Handle, cards, scale);
        }

        /// <summary>After a card closed, the panel is narrower. It must not shrink away from the cursor that clicked the cross, or it would close.</summary>
        void StayUnderCursor(int before)
        {
            Pt p;
            Native.GetCursorPos(out p);
            if (Native.WindowFromPoint(p) != Handle) return;
            int now = view.W * scale, left = Left(before);
            if (p.X >= left + now) left += before - now; // keep the right side in place instead
            middle = left + now / 2;
        }

        int Left(int w)
        {
            Rect area = Native.WorkArea;
            return Math.Max(area.Left + Gap, Math.Min(area.Right - Gap - w, middle - w / 2));
        }

        void Present()
        {
            int w = view.W * scale, h = view.H * scale;
            EdgePanel.Float(Handle, Rect.At(Left(w), bottom - h, w, h));
            IntPtr dc = Native.GetDC(Handle);
            if (dc == IntPtr.Zero) return;
            view.Sheet.CopyTo(dc, view.W, view.H, scale);
            Native.ReleaseDC(Handle, dc);
        }

        void Choose(int card)
        {
            if (card == chosen) return;
            chosen = card;
            view.DrawCards(cards, chosen);
            Present();
        }

        public void Close()
        {
            leave.Stop();
            if (!Alive) return;
            pictures.Hide();
            base.Dispose();
            view.Sheet.Dispose();
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            int x = (short)((long)l & 0xFFFF) / scale, y = (short)((long)l >> 16 & 0xFFFF) / scale;
            switch (msg)
            {
                case WmMouseActivate: result = (IntPtr)KeepFocus; return true;
                case WmErase: result = (IntPtr)1; return true;
                case WmPaint:
                    PaintStruct ps;
                    view.Sheet.CopyTo(Native.BeginPaint(Handle, out ps), view.W, view.H, scale);
                    Native.EndPaint(Handle, ref ps);
                    return true;
                case WmMouseMove:
                    leave.Stop();
                    Native.TellWhenCursorLeaves(Handle);
                    if (cards.Count > 0) Choose(CardView.CardAt(x, y, cards));
                    return true;
                case WmMouseLeave: CloseLater(); return true;
                case WmLeftUp:
                    Hit hit = view.Hits.Find(delegate(Hit h) { return h.Area.Has(x, y); });
                    if (hit.Click != null) hit.Click();
                    return true;
                default: return false;
            }
        }

        public override void Dispose() { Close(); }
    }
}
