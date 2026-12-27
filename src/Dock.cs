using System;
using System.Collections.Generic;
using System.Text;

namespace PixelDesk
{
    /// <summary>The dock at the bottom: the apps pinned to the Windows taskbar. When it replaces the taskbar, also open apps and system buttons.</summary>
    sealed class Dock : EdgePanel
    {
        const int CloseAfterMs = 3500;

        readonly DockView view;
        readonly Taskbar taskbar;
        readonly List<DockApp> others = new List<DockApp>(); // open but not pinned, in the order they were opened
        List<DockApp> pinned = new List<DockApp>();
        int version = -1;
        string drawn = "";

        public Dock(Taskbar taskbar) : this(new DockView(), taskbar) { }

        Dock(DockView view, Taskbar taskbar) : base("PixelDesk dock", view, true, CloseAfterMs)
        {
            this.view = view;
            this.taskbar = taskbar;
            view.OnApp = DockApps.Open;
            view.OnAppMenu = AppMenu;
            view.OnSearch = delegate { OnSearch(); };
            view.OnWindows = delegate { OnWindows(); };
            view.OnStart = delegate { OnStart(); };
            view.OnSettings = delegate { OnSettings(); };
            view.OnNotices = delegate { OnNotices(); };
            view.OnTray = delegate { OnTray(); };
        }

        public Action<List<MenuRow>> ShowMenu;
        public Action OnStart, OnSearch, OnWindows, OnTray, OnSettings, OnNotices;

        /// <summary>The app's windows by name, then what can be done with it.</summary>
        void AppMenu(DockApp app)
        {
            var rows = new List<MenuRow>();
            List<AppWindow> windows = DockApps.WindowsOf(app);
            foreach (AppWindow w in windows)
            {
                IntPtr h = w.Handle;
                rows.Add(new MenuRow { Text = w.Title, Click = delegate { DockApps.SwitchTo(h); } });
            }
            if (windows.Count > 0) rows.Add(new MenuRow());
            rows.Add(new MenuRow { Text = windows.Count > 0 ? "Open again" : "Open", Click = delegate { DockApps.StartNew(app); } });
            if (windows.Count > 0) rows.Add(new MenuRow { Text = windows.Count > 1 ? "Close all windows" : "Close", Click = delegate { DockApps.CloseAll(app); } });
            ShowMenu(rows);
        }

        protected override void Draw()
        {
            drawn = Find();
            view.Draw(pinned, others, taskbar.Replaced);
        }

        /// <summary>Another program's window opened, closed or changed. Draws only if that changes the dock.</summary>
        public void WindowsChanged() { if (IsOpen && Find() != drawn) Refresh(); }

        /// <summary>Finds the pinned and the open apps. Returns a text that differs when the dock should look different.</summary>
        string Find()
        {
            if (version != DockApps.Version)
            {
                version = DockApps.Version;
                pinned = DockApps.Pinned();
            }
            List<AppWindow> windows = DockApps.Windows();
            foreach (DockApp a in pinned) a.Running = windows.Exists(delegate(AppWindow w) { return w.Is(a); });
            others.RemoveAll(delegate(DockApp a) { return !windows.Exists(delegate(AppWindow w) { return w.Is(a); }) || pinned.Exists(delegate(DockApp p) { return new AppWindow { Program = a.Program, Id = a.Id }.Is(p); }); });
            foreach (AppWindow w in windows)
                if (pinned.Count + others.Count < DockApps.Most && !pinned.Exists(w.Is) && !others.Exists(w.Is))
                {
                    int[] icon = DockApps.IconOf(w.Program);
                    if (icon != null) others.Add(new DockApp { Program = w.Program, Id = w.Id, Icon = icon, Running = true });
                }
            var look = new StringBuilder(version.ToString());
            foreach (DockApp a in pinned) look.Append(a.Running ? '1' : '0');
            if (taskbar.Replaced) foreach (DockApp a in others) look.Append('|').Append(a.Program).Append(a.Id);
            return look.ToString();
        }
    }
}
