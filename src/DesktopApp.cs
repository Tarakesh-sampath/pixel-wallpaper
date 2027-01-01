using System;
using System.Collections.Generic;
using System.IO;

namespace PixelDesk
{
    /// <summary>Tray icon, the quiet check, and the frame timer. While frozen, each check doubles the wait before the next.</summary>
    sealed class DesktopApp : IDisposable
    {
        const double MaxCovered = 0.90;
        const int CheckMs = 1000, LongWaitMs = 8000, LongestWaitMs = 60000, FrameMs = 45; // Windows rounds timers up to about 47 ms, close to 20 frames a second

        readonly Scene[] scenes;
        readonly string log;
        static readonly string settings = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scene.txt");
        readonly ScenePlayer player = new ScenePlayer();
        readonly List<WallpaperWindow> windows = new List<WallpaperWindow>(); // one for each screen
        readonly DesktopBar bar;
        readonly DesktopIcons icons;
        readonly WindowWatch watch;
        readonly SystemSignals signals = new SystemSignals();
        readonly RefreshSignal refresh = new RefreshSignal();
        readonly LoadMeter load = new LoadMeter();
        readonly QuietGate gate = new QuietGate();
        readonly Ticker check, frames;
        readonly TrayIcon tray;
        readonly PixelMenu menu = new PixelMenu();
        readonly List<ScreenDots> dots = new List<ScreenDots>(); // one for each screen, if there are several
        List<Display> screens = Native.Screens();
        Scene current;
        int t, wait = CheckMs;
        bool still;
        Pt spot; // where the user went last; the bar is on that screen
        string lastState = "";

        public DesktopApp(Scene[] scenes, string log)
        {
            this.scenes = scenes;
            this.log = log;
            check = new Ticker(Check);
            frames = new Ticker(delegate { player.Step(++t); Show(false); });
            tray = new TrayIcon(OpenMenu);
            Choose(Saved(scenes));
            bar = new DesktopBar(new TodoList(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "todo.txt"), Record), Record);
            signals.ReadingChanged += bar.Refresh;
            icons = new DesktopIcons(new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) },
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons"), Record);
            bar.OnMenu = OpenMenu;
            watch = new WindowWatch(delegate(IntPtr h) { Pt to; if (DesktopView.WentTo(h, out to)) spot = to; }, LookAtWindows);
            signals.Changed += delegate { SystemChanged(); Wake("system change"); };
            refresh.Clicked += delegate { Native.GetCursorPos(out spot); LookAtWindows(); };
            refresh.Refreshed += delegate { Wake("desktop refreshed"); };
            Check();
            HandBack();
        }

        /// <summary>Starting, and making a new picture, need far more memory than showing it does. Windows brings back what is used again.</summary>
        static void HandBack()
        {
            GC.Collect();
            Native.K32EmptyWorkingSet((IntPtr)(-1));
        }

        bool Asleep { get { return signals.Locked || signals.ScreenOff; } }

        void LookAtWindows()
        {
            if (Asleep) return;
            bar.Follow(spot);
            foreach (ScreenDots d in dots) d.Follow(Native.ScreenAt(spot));
        }

        void CallBar(Pt to)
        {
            spot = to;
            bar.OpenAt(to);
            LookAtWindows();
        }

        void SystemChanged()
        {
            if (Asleep) { bar.Rest(); return; }
            bar.Wake();
            foreach (ScreenDots d in dots) d.Wake();
            LookAtWindows();
        }

        void OpenMenu() { menu.Open(MenuRows()); }

        List<MenuRow> MenuRows()
        {
            var rows = new List<MenuRow>();
            bool pictures = false;
            foreach (Scene s in scenes)
            {
                if ((s is PictureScene || s is HeroRoulette) && !pictures) { rows.Add(new MenuRow()); pictures = true; }
                Scene chosen = s;
                rows.Add(new MenuRow { Text = s.Name, Checked = s == current, Click = delegate { chosen.Picked(); Choose(chosen); StillPicture.SceneChanged(); HandBack(); } });
            }
            rows.Add(new MenuRow());
            rows.Add(new MenuRow { Text = "Pause (still picture)", Checked = still, Click = delegate { still = !still; Wake("pause clicked"); } });
            rows.Add(new MenuRow { Text = "Automatically hide the taskbar", Checked = Taskbar.Hides, Click = Taskbar.Toggle });
            rows.Add(new MenuRow { Text = "Pixel-art desktop icons", Checked = icons.Applied, Click = icons.Toggle });
            rows.Add(new MenuRow { Text = "Scene on the lock screen", Checked = StillPicture.Lock.On, Click = StillPicture.Lock.Toggle });
            rows.Add(new MenuRow { Text = "Scene while Windows starts", Checked = StillPicture.Desktop.On, Click = StillPicture.Desktop.Toggle });
            rows.Add(new MenuRow { Text = "Start with Windows", Checked = StartUp.On, Click = StartUp.Toggle });
            rows.Add(new MenuRow { Text = "Exit", Click = delegate { Native.PostQuitMessage(0); } });
            return rows;
        }

        public static Scene Saved(Scene[] scenes)
        {
            string name = File.Exists(settings) ? File.ReadAllText(settings).Trim() : "";
            return Array.Find(scenes, delegate(Scene s) { return s.Name == name; }) ?? scenes[0];
        }

        void Choose(Scene scene)
        {
            current = scene;
            player.Load(scene, Layout.Of(screens));
            player.Step(t);
            Show(true);
            try { File.WriteAllText(settings, scene.Name); }
            catch (UnauthorizedAccessException) { Record("scene choice not saved: no write access"); }
            catch (IOException e) { Record("scene choice not saved: " + e.Message); }
        }

        void Show(bool coveredToo)
        {
            foreach (WallpaperWindow w in windows) if (w.Alive && (coveredToo || !w.Covered)) w.Show();
        }

        /// <summary>One window on every screen. Follows screens that are added, removed or moved. False if there is no desktop yet.</summary>
        bool Arrange()
        {
            List<Display> now = Native.Screens();
            if (now.Count == 0) return false;
            bool same = now.Count == screens.Count;
            for (int i = 0; same && i < now.Count; i++) same = now[i].Screen.Equals(screens[i].Screen);
            screens = now;
            if (!same || windows.Count == 0)
            {
                foreach (WallpaperWindow w in windows) w.Dispose();
                windows.Clear();
                foreach (ScreenDots d in dots) d.Dispose();
                dots.Clear();
                if (now.Count > 1) foreach (Display d in now) dots.Add(new ScreenDots(d.Screen, CallBar) { OnMenu = OpenMenu });
                for (int i = 0; i < now.Count; i++) windows.Add(new WallpaperWindow(player, i));
            }
            if (!same)
            {
                player.Load(current, Layout.Of(now));
                player.Step(t);
                StillPicture.SceneChanged();
            }
            for (int i = 0; i < now.Count; i++) if (!windows[i].Ensure(now[i].Screen)) return false;
            return true;
        }

        /// <summary>Notes which screens are covered. Returns how much of the freest one is covered, from 0 to 1.</summary>
        double Covered()
        {
            double least = 1;
            for (int i = 0; i < windows.Count; i++)
            {
                double covered = DesktopView.Covered(screens[i].Work);
                windows[i].Covered = covered > MaxCovered;
                least = Math.Min(least, covered);
            }
            if (least <= MaxCovered && player.Watch(i => !windows[i].Covered)) player.Step(t); // with every screen covered nothing moves anyway
            return least;
        }

        /// <summary>Forgets the long wait and checks again at once, from the timer so that checks never overlap.</summary>
        void Wake(string reason)
        {
            if (wait > CheckMs || !check.Running) Record("wake: " + reason);
            wait = CheckMs;
            check.Start(1);
        }

        void Check()
        {
            if (!Arrange()) { frames.Stop(); State("waiting for desktop"); BackOff(); return; } // Explorer is restarting
            refresh.Attach();
            LookAtWindows();
            string why = still ? "paused by hand" : signals.Locked ? "locked" : signals.ScreenOff ? "screen off"
                : SystemSignals.EnergySaver ? "energy saver" : null;
            double covered = why == null ? Covered() : 0;
            if (covered > MaxCovered) why = "covered";
            if (why == null)
            {
                bool fresh = load.Fresh;
                load.Sample();
                if (!fresh) { Next(CheckMs); return; } // this only starts the measurement; the next check reads it
            }
            bool busy = why == null && (load.Cpu > QuietGate.BusyPercent || load.Gpu > QuietGate.BusyPercent);
            bool run = gate.Update(Native.GetTickCount64(), why != null, load.Cpu, load.GpuReadable ? load.Gpu : 0);
            if (run && !frames.Running) frames.Start(FrameMs);
            else if (!run) frames.Stop();
            State(run ? "animating" : "frozen: " + (why ?? (busy ? "busy" : "waiting for 10 quiet seconds")),
                why != null ? "" : string.Format("covered {0:P0}, cpu {1:0}%, gpu {2}", covered, load.Cpu, load.GpuReadable ? load.Gpu.ToString("0") + "%" : "unreadable"));
            if (run || (why == null && !busy)) { wait = CheckMs; Next(CheckMs); return; }
            if (Asleep || wait >= LongWaitMs)
                Native.K32EmptyWorkingSet((IntPtr)(-1)); // hand the memory to other programs
            if (Asleep) { check.Stop(); Record("no checks until Windows reports a change"); }
            else BackOff();
        }

        void BackOff()
        {
            Record("next check in " + wait / 1000 + " s");
            Next(wait);
            wait = Math.Min(wait * 2, LongestWaitMs);
        }

        void Next(int ms) { check.Start(ms); }

        void State(string state, string detail = "")
        {
            if (state == lastState) return;
            lastState = state;
            Record(state + (detail == "" ? "" : " (" + detail + ")") + ", frame " + t);
        }

        void Record(string line)
        {
            if (log != null) lock (log) File.AppendAllText(log, DateTime.Now.ToString("HH:mm:ss.f") + "  " + line + "\r\n");
        }

        public void Dispose()
        {
            check.Dispose(); frames.Dispose(); tray.Dispose();
            watch.Dispose(); menu.Dispose(); bar.Dispose(); foreach (ScreenDots d in dots) d.Dispose(); foreach (WallpaperWindow w in windows) w.Dispose(); signals.Dispose(); refresh.Dispose(); load.Dispose();
            Record("exit");
        }
    }
}
