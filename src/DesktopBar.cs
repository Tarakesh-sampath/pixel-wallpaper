using System;

namespace PixelDesk
{
    /// <summary>The bar on the desktop: music, clock, battery and to-do list. It draws only when one of them changes.</summary>
    sealed class DesktopBar : Window
    {
        const int WmPaint = 0xF, WmErase = 0x14, WmLeftUp = 0x202, WmChar = 0x102, WmKillFocus = 0x8, SongChanged = 0x8002;
        const int WsChild = 0x40000000, WsVisible = 0x10000000, ClipSiblings = 0x4000000, ExLayered = 0x80000, ExNoActivate = 0x8000000;
        const int Backspace = 8, Enter = 13, Escape = 27, Gap = 8;
        const uint NoActivate = 0x10, ByColourAndAlpha = 3;
        const byte Alpha = 240;

        readonly BarView view = new BarView();
        readonly BarState state;
        readonly MediaLink media;
        readonly Ticker minute;
        bool resting;
        int scale;

        public DesktopBar(TodoList todo, Action<string> record)
        {
            state = new BarState { Todo = todo };
            minute = new Ticker(Refresh);
            media = new MediaLink(delegate { Native.PostMessage(Handle, SongChanged, IntPtr.Zero, IntPtr.Zero); }, record);
            view.OnPrevious = media.Previous; view.OnToggle = media.Toggle; view.OnNext = media.Next;
            view.OnList = delegate { state.ListOpen = !state.ListOpen; state.Draft = ""; };
            view.OnType = delegate { state.Typing = true; Native.SetFocus(Handle); };
            view.OnFlip = todo.Flip; view.OnRemove = todo.Remove;
        }

        /// <summary>Puts the bar above the icons, or again after Explorer restarts.</summary>
        public void Ensure()
        {
            if (Alive) return;
            IntPtr icons = Native.FindIconView();
            if (icons == IntPtr.Zero) return;
            Create("PixelDesk bar", WsChild | WsVisible | ClipSiblings, ExLayered | ExNoActivate, Rect.At(0, 0, 1, 1), Native.GetParent(icons));
            if (!Alive) return;
            Native.SetLayeredWindowAttributes(Handle, BarView.Clear, Alpha, ByColourAndAlpha); // this colour reads the same in either byte order
            Refresh();
        }

        /// <summary>No drawing while the PC is locked or the screen is off.</summary>
        public void Rest() { resting = true; minute.Stop(); }

        public void Wake() { resting = false; Refresh(); }

        /// <summary>Reads everything again, draws once, and waits for the next minute.</summary>
        public void Refresh()
        {
            if (resting || !Alive) return;
            state.Song = media.Now;
            state.Time = DateTime.Now;
            PowerStatus p;
            bool battery = Native.GetSystemPowerStatus(out p) && p.BatteryPercent <= 100 && (p.BatteryFlag & 128) == 0;
            state.Battery = battery ? p.BatteryPercent : -1;
            state.Charging = battery && p.AcLine == 1;
            view.Draw(state);
            Place();
            IntPtr dc = Native.GetDC(Handle);
            if (dc != IntPtr.Zero) { view.Sheet.CopyTo(dc, view.W, view.H, scale); Native.ReleaseDC(Handle, dc); }
            minute.Start(60000 - state.Time.Second * 1000 - state.Time.Millisecond + 20);
        }

        void Place()
        {
            Rect area = Native.WorkArea;
            scale = Math.Max(1, (int)Math.Round(Native.Screen.Height / 540.0)); // half the size of a wallpaper pixel
            var at = new Pt { X = area.Left + (area.Width - view.W * scale) / 2, Y = area.Top + Gap };
            Native.ScreenToClient(Native.GetParent(Handle), ref at);
            Native.SetWindowPos(Handle, IntPtr.Zero, at.X, at.Y, view.W * scale, view.H * scale, NoActivate);
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            switch (msg)
            {
                case WmErase: result = (IntPtr)1; return true;
                case WmPaint:
                    PaintStruct ps;
                    view.Sheet.CopyTo(Native.BeginPaint(Handle, out ps), view.W, view.H, scale);
                    Native.EndPaint(Handle, ref ps);
                    return true;
                case SongChanged: Refresh(); return true;
                case WmKillFocus: state.Typing = false; Refresh(); return true;
                case WmChar: Type((char)w); return true;
                case WmLeftUp: Clicked((short)((long)l & 0xFFFF) / scale, (short)((long)l >> 16 & 0xFFFF) / scale); return true;
                default: return false;
            }
        }

        void Clicked(int x, int y)
        {
            foreach (Hit h in view.Hits)
                if (h.Area.Has(x, y)) { h.Click(); Refresh(); return; }
        }

        void Type(char c)
        {
            if (!state.Typing) return;
            if (c == Enter) { state.Todo.Add(state.Draft); state.Draft = ""; }
            else if (c == Escape) { state.Draft = ""; state.ListOpen = state.Typing = false; }
            else if (c == Backspace) { if (state.Draft != "") state.Draft = state.Draft.Substring(0, state.Draft.Length - 1); }
            else if (c >= ' ' && state.Draft.Length < TodoList.LongestText) state.Draft += c;
            Refresh();
        }

        public override void Dispose()
        {
            minute.Dispose();
            base.Dispose();
            view.Sheet.Dispose();
        }
    }
}
