using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>Our own Start menu.</summary>
    sealed class StartMenu : Flyout
    {
        const int WmKeyDown = 0x100, WmChar = 0x102, WmWheel = 0x20A;
        const int Enter = 13, Escape = 27, Backspace = 8, PageUp = 0x21, PageDown = 0x22, Left = 0x25, Up = 0x26, Right = 0x27, Down = 0x28;
        const int MostTyped = 40, LockButton = 0, SleepButton = 1, SignOutButton = 2, RestartButton = 3;
        public const string Title = "PixelDesk Start";

        [DllImport("user32.dll")] static extern bool LockWorkStation();
        [DllImport("powrprof.dll")] static extern bool SetSuspendState(bool hibernate, bool force, bool noWake);

        readonly AppList list;
        StartView view;
        List<StartApp> shown = new List<StartApp>();
        string typed = "";
        int first, chosen, sure;

        public StartMenu(AppList list) : base(Title) { this.list = list; }

        protected override PanelView Begin()
        {
            typed = ""; first = chosen = 0; sure = -1;
            view = new StartView { OnApp = Launch, OnPower = PowerClicked };
            list.Load();
            Filter();
            return view;
        }

        protected override void Opened() { list.Update(); }

        void Filter()
        {
            shown = list.Matching(typed);
            Choose(chosen);
        }

        void Choose(int i)
        {
            const int columns = StartView.Columns, page = StartView.Rows * StartView.Columns;
            chosen = Math.Max(0, Math.Min(shown.Count - 1, i));
            if (chosen < first) first = chosen / columns * columns;
            if (chosen >= first + page) first = (chosen / columns - StartView.Rows + 1) * columns;
            view.Draw(shown, typed, first, chosen, sure, list.Apps.Count == 0);
        }

        void ScrollRows(int rows)
        {
            const int columns = StartView.Columns;
            int last = Math.Max(0, (shown.Count + columns - 1) / columns - StartView.Rows) * columns;
            first = Math.Max(0, Math.Min(last, first + rows * columns));
            chosen = Math.Max(first, Math.Min(first + StartView.Rows * columns - 1, chosen));
            Choose(chosen);
        }

        void Launch(StartApp app)
        {
            DockApps.Start(app.Launch, null);
            Close(false);
        }

        /// <summary>Anything that would close the user's programs needs a second click.</summary>
        void PowerClicked(int button)
        {
            if (button >= SignOutButton && sure != button) { sure = button; Choose(chosen); Show(); return; }
            Close(false);
            if (button == LockButton) LockWorkStation();
            else if (button == SleepButton) SetSuspendState(false, false, false);
            else DockApps.Start("shutdown.exe", button == SignOutButton ? "/l" : button == RestartButton ? "/r /t 0" : "/s /hybrid /t 0");
        }

        protected override void MouseAt(int x, int y)
        {
            int over = view.AppAt(x, y, first, shown.Count);
            if (over >= 0 && over != chosen) { Choose(over); Show(); }
        }

        protected override void NothingClicked() { if (sure >= 0) { sure = -1; Choose(chosen); Show(); } }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            switch (msg)
            {
                case AppList.Changed: list.Load(); Filter(); Show(); return true;
                case WmWheel: ScrollRows((short)((long)w >> 16 & 0xFFFF) > 0 ? -2 : 2); Show(); return true;
                case WmKeyDown: return Key((int)w);
                case WmChar: Type((char)w); return true;
                default: return base.Handled(msg, w, l, ref result);
            }
        }

        bool Key(int key)
        {
            const int columns = StartView.Columns;
            int step = key == Left ? -1 : key == Right ? 1 : key == Up ? -columns : key == Down ? columns : key == PageUp ? -StartView.Rows * columns : key == PageDown ? StartView.Rows * columns : 0;
            if (step == 0) return false;
            if (chosen + step >= 0 && chosen + step < shown.Count || Math.Abs(step) > columns) Choose(chosen + step);
            Show();
            return true;
        }

        void Type(char c)
        {
            if (c == Escape) { Close(true); return; }
            if (c == Enter) { if (chosen < shown.Count) Launch(shown[chosen]); return; }
            if (c == Backspace) { if (typed != "") typed = typed.Substring(0, typed.Length - 1); }
            else if (c >= ' ' && typed.Length < MostTyped) typed += c;
            sure = -1; first = chosen = 0;
            Filter();
            Show();
        }
    }
}
