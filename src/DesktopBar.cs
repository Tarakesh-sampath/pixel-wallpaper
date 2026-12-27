using System;

namespace PixelDesk
{
    /// <summary>The bar at the top: music, clock, battery and to-do list.</summary>
    sealed class DesktopBar : EdgePanel
    {
        const int WmChar = 0x102, WmKillFocus = 0x8, SongChanged = 0x8002, Backspace = 8, Enter = 13, Escape = 27;

        readonly BarView view;
        readonly BarState state;
        readonly MediaLink media;
        readonly Ticker minute;
        IntPtr typedFrom;

        public DesktopBar(TodoList todo, Action<string> record) : this(new BarView(), todo, record) { }

        DesktopBar(BarView view, TodoList todo, Action<string> record) : base("PixelDesk bar", view, false, 0)
        {
            this.view = view;
            state = new BarState { Todo = todo };
            minute = new Ticker(Refresh);
            media = new MediaLink(delegate { Native.PostMessage(Handle, SongChanged, IntPtr.Zero, IntPtr.Zero); }, record);
            view.OnPrevious = media.Previous; view.OnToggle = media.Toggle; view.OnNext = media.Next;
            view.OnList = delegate { state.ListOpen = !state.ListOpen; state.Draft = ""; if (!state.ListOpen) StopTyping(); };
            view.OnType = StartTyping;
            view.OnFlip = todo.Flip; view.OnRemove = todo.Remove;
        }

        /// <summary>Reads everything again, and sets the timer for the next minute.</summary>
        protected override void Draw()
        {
            state.Song = media.Now;
            state.Time = DateTime.Now;
            PowerStatus p;
            bool battery = Native.GetSystemPowerStatus(out p) && p.BatteryPercent <= 100 && (p.BatteryFlag & 128) == 0;
            state.Battery = battery ? p.BatteryPercent : -1;
            state.Charging = battery && p.AcLine == 1;
            view.Draw(state);
            minute.Start(60000 - state.Time.Second * 1000 - state.Time.Millisecond + 20);
        }

        public override void Rest() { base.Rest(); minute.Stop(); }

        protected override void Closed()
        {
            minute.Stop();
            StopTyping();
            state.ListOpen = false; state.Draft = "";
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            switch (msg)
            {
                case SongChanged: Refresh(); return true;
                case WmKillFocus: state.Typing = false; Refresh(); return true;
                case WmChar: Type((char)w); return true;
                default: return base.Handled(msg, w, l, ref result);
            }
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
            minute.Dispose();
            base.Dispose();
        }
    }
}
