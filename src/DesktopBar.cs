using System;

namespace PixelDesk
{
    /// <summary>
    /// The bar: music, clock, battery and to-do list.
    /// Empty desktop: always shown. Normal windows open: hidden until the cursor touches the top edge of the screen.
    /// A window fills the screen: off.
    /// </summary>
    sealed class DesktopBar : Window
    {
        const int WmPaint = 0xF, WmErase = 0x14, WmMouseMove = 0x200, WmLeftUp = 0x202, WmChar = 0x102, WmKillFocus = 0x8, SongChanged = 0x8002;
        const int Popup = unchecked((int)0x80000000), ExLayered = 0x80000, ExNoActivate = 0x8000000, ExToolWindow = 0x80, ExTopmost = 0x8;
        const int Backspace = 8, Enter = 13, Escape = 27;
        const int Gap = 8, StripW = 320, StripH = 4, Near = 24, NearCheckMs = 150, ChecksToHide = 3;
        const uint NoActivate = 0x10, ShowIt = 0x40, ByColour = 1, ByAlpha = 2;
        const byte Alpha = 240, AlmostClear = 1; // at 0, Windows would send the mouse to the window below
        static readonly IntPtr topmost = (IntPtr)(-1);

        readonly BarView view = new BarView();
        readonly BarState state;
        readonly MediaLink media;
        readonly WindowWatch watch;
        readonly Ticker minute, near;
        ScreenUse use = ScreenUse.Filled;
        bool resting, open;
        int scale, away;
        Rect place;
        IntPtr typedFrom;

        public DesktopBar(TodoList todo, Action<string> record)
        {
            state = new BarState { Todo = todo };
            minute = new Ticker(Refresh);
            near = new Ticker(HideWhenAway);
            Create("PixelDesk bar", Popup, ExLayered | ExNoActivate | ExToolWindow | ExTopmost, Rect.At(0, 0, 1, 1), IntPtr.Zero);
            media = new MediaLink(delegate { Native.PostMessage(Handle, SongChanged, IntPtr.Zero, IntPtr.Zero); }, record);
            view.OnPrevious = media.Previous; view.OnToggle = media.Toggle; view.OnNext = media.Next;
            view.OnList = delegate { state.ListOpen = !state.ListOpen; state.Draft = ""; if (!state.ListOpen) StopTyping(); };
            view.OnType = StartTyping;
            view.OnFlip = todo.Flip; view.OnRemove = todo.Remove;
            view.OnHide = Hide;
            watch = new WindowWatch(Look);
            Look();
        }

        /// <summary>Looks at the windows on the screen and picks how the bar should be.</summary>
        public void Look()
        {
            if (resting) return;
            ScreenUse now = DesktopView.Use();
            if (now == use) return;
            use = now;
            if (use == ScreenUse.Empty) Open();
            else if (use == ScreenUse.Filled || !(open && CursorNear())) Hide();
            else Open(); // the user is on the bar right now, so let it close by itself
        }

        /// <summary>No drawing while the PC is locked or the screen is off.</summary>
        public void Rest() { resting = true; minute.Stop(); near.Stop(); }

        /// <summary>After unlocking, or when the screen size changed.</summary>
        public void Wake()
        {
            resting = false;
            use = DesktopView.Use();
            if (use == ScreenUse.Empty) Open(); else Hide();
        }

        void Open()
        {
            open = true;
            away = 0;
            state.CanHide = use == ScreenUse.Windowed;
            Refresh();
            Native.SetLayeredWindowAttributes(Handle, BarView.Clear, Alpha, ByColour | ByAlpha); // this colour reads the same in either byte order
            if (state.CanHide) near.Start(NearCheckMs); else near.Stop();
        }

        /// <summary>Leaves only an invisible strip at the top edge that feels the cursor, or nothing at all.</summary>
        void Hide()
        {
            open = false;
            minute.Stop(); near.Stop();
            StopTyping();
            state.ListOpen = false; state.Draft = "";
            if (use == ScreenUse.Filled) { Native.ShowWindow(Handle, 0); return; }
            Rect area = Native.WorkArea;
            Native.SetLayeredWindowAttributes(Handle, 0, AlmostClear, ByAlpha);
            Native.SetWindowPos(Handle, topmost, area.Left + (area.Width - StripW) / 2, area.Top, StripW, StripH, NoActivate | ShowIt);
        }

        /// <summary>Runs only while the bar is open over other windows.</summary>
        void HideWhenAway()
        {
            away = state.ListOpen || CursorNear() ? 0 : away + 1;
            if (away >= ChecksToHide) Hide();
        }

        bool CursorNear()
        {
            Pt p;
            return Native.GetCursorPos(out p) && p.X >= place.Left - Near && p.X < place.Right + Near && p.Y < place.Bottom + Near;
        }

        /// <summary>Reads everything again, draws once, and waits for the next minute. Does nothing while hidden.</summary>
        public void Refresh()
        {
            if (resting || !open) return;
            state.Song = media.Now;
            state.Time = DateTime.Now;
            PowerStatus p;
            bool battery = Native.GetSystemPowerStatus(out p) && p.BatteryPercent <= 100 && (p.BatteryFlag & 128) == 0;
            state.Battery = battery ? p.BatteryPercent : -1;
            state.Charging = battery && p.AcLine == 1;
            view.Draw(state);
            Rect area = Native.WorkArea;
            scale = Math.Max(1, (int)Math.Round(Native.Screen.Height / 540.0)); // half the size of a wallpaper pixel
            place = Rect.At(area.Left + (area.Width - view.W * scale) / 2, area.Top + Gap, view.W * scale, view.H * scale);
            Native.SetWindowPos(Handle, topmost, place.Left, place.Top, place.Width, place.Height, NoActivate | ShowIt);
            IntPtr dc = Native.GetDC(Handle);
            if (dc != IntPtr.Zero) { view.Sheet.CopyTo(dc, view.W, view.H, scale); Native.ReleaseDC(Handle, dc); }
            minute.Start(60000 - state.Time.Second * 1000 - state.Time.Millisecond + 20);
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            switch (msg)
            {
                case WmErase: result = (IntPtr)1; return true;
                case WmPaint:
                    PaintStruct ps;
                    IntPtr dc = Native.BeginPaint(Handle, out ps);
                    if (open) view.Sheet.CopyTo(dc, view.W, view.H, scale);
                    Native.EndPaint(Handle, ref ps);
                    return true;
                case WmMouseMove:
                    if (open) return false;
                    Look(); // in case a window filled the screen unnoticed
                    if (!open && use == ScreenUse.Windowed) Open();
                    return true;
                case SongChanged: Refresh(); return true;
                case WmKillFocus: state.Typing = false; Refresh(); return true;
                case WmChar: Type((char)w); return true;
                case WmLeftUp: if (open) Clicked((short)((long)l & 0xFFFF) / scale, (short)((long)l >> 16 & 0xFFFF) / scale); return true;
                default: return false;
            }
        }

        void Clicked(int x, int y)
        {
            foreach (Hit h in view.Hits)
                if (h.Area.Has(x, y)) { h.Click(); Refresh(); return; }
        }

        void StartTyping()
        {
            if (state.Typing) return;
            typedFrom = Native.GetForegroundWindow();
            state.Typing = true;
            Native.SetForegroundWindow(Handle);
            Native.SetFocus(Handle);
        }

        /// <summary>Gives the keyboard back to the program that had it.</summary>
        void StopTyping()
        {
            if (!state.Typing) return;
            state.Typing = false;
            if (Native.GetForegroundWindow() == Handle) Native.SetForegroundWindow(typedFrom);
        }

        void Type(char c)
        {
            if (!state.Typing) return;
            if (c == Enter) { state.Todo.Add(state.Draft); state.Draft = ""; }
            else if (c == Escape) { state.Draft = ""; state.ListOpen = false; StopTyping(); }
            else if (c == Backspace) { if (state.Draft != "") state.Draft = state.Draft.Substring(0, state.Draft.Length - 1); }
            else if (c >= ' ' && state.Draft.Length < TodoList.LongestText) state.Draft += c;
            Refresh();
        }

        public override void Dispose()
        {
            watch.Dispose(); minute.Dispose(); near.Dispose();
            base.Dispose();
            view.Sheet.Dispose();
        }
    }
}
