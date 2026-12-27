using System;
using System.Collections.Generic;
using System.IO;

namespace PixelDesk
{
    /// <summary>Tray icon, the quiet check, and the frame timer. While frozen, each check doubles the wait before the next.</summary>
    sealed class DesktopApp : IDisposable
    {
        const double MaxCovered = 0.10;
        const int CheckMs = 1000, LongWaitMs = 8000, LongestWaitMs = 60000, FrameMs = 45; // Windows rounds timers up to about 47 ms, close to 20 frames a second

        readonly Scene[] scenes;
        readonly string log;
        static readonly string settings = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "scene.txt");
        readonly ScenePlayer player = new ScenePlayer();
        readonly WallpaperWindow window;
        readonly DesktopBar bar;
        readonly Taskbar taskbar;
        readonly DesktopIcons icons;
        readonly WindowWatch watch;
        readonly SystemSignals signals = new SystemSignals();
        readonly RefreshSignal refresh = new RefreshSignal();
        readonly LoadMeter load = new LoadMeter();
        readonly QuietGate gate = new QuietGate();
        readonly Ticker check, frames;
        readonly TrayIcon tray;
        readonly PixelMenu menu = new PixelMenu();
        Scene current;
        int t, wait = CheckMs;
        bool still;
        string lastState = "";

        public DesktopApp(Scene[] scenes, string log)
        {
            this.scenes = scenes;
            this.log = log;
            window = new WallpaperWindow(player.Pixels);
            check = new Ticker(Check);
            frames = new Ticker(delegate { player.Step(++t); if (window.Alive) window.Show(); });
            tray = new TrayIcon(OpenMenu);
            Choose(Saved(scenes));
            bar = new DesktopBar(new TodoList(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "todo.txt"), Record), Record);
            signals.ReadingChanged += bar.Refresh;
            taskbar = new Taskbar(Record);
            icons = new DesktopIcons(new[] { Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), Environment.GetFolderPath(Environment.SpecialFolder.CommonDesktopDirectory) },
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "icons"), Record);
            bar.OnMenu = OpenMenu;
            watch = new WindowWatch(LookAtWindows);
            signals.Changed += delegate { SystemChanged(); Wake("system change"); };
            refresh.Refreshed += delegate { Wake("desktop refreshed"); };
            Check();
        }

        bool Asleep { get { return signals.Locked || signals.ScreenOff; } }

        void LookAtWindows()
        {
            if (Asleep) return;
            taskbar.KeepHidden();
            bar.Follow(DesktopView.Use());
        }

        void SystemChanged()
        {
            if (Asleep) { bar.Rest(); return; }
            bar.Wake();
            LookAtWindows();
        }

        void OpenMenu() { menu.Open(MenuRows()); }

        List<MenuRow> MenuRows()
        {
            var rows = new List<MenuRow>();
            foreach (Scene s in scenes)
            {
                Scene chosen = s;
                rows.Add(new MenuRow { Text = s.Name, Checked = s == current, Click = delegate { Choose(chosen); StillPicture.SceneChanged(); } });
            }
            rows.Add(new MenuRow());
            rows.Add(new MenuRow { Text = "Pause (still picture)", Checked = still, Click = delegate { still = !still; Wake("pause clicked"); } });
            rows.Add(new MenuRow { Text = "Hide the Windows taskbar", Checked = taskbar.Hidden, Click = taskbar.Toggle });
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
            player.Load(scene);
            player.Step(t);
            if (window.Alive) window.Show();
            try { File.WriteAllText(settings, scene.Name); }
            catch (UnauthorizedAccessException) { Record("scene choice not saved: no write access"); }
            catch (IOException e) { Record("scene choice not saved: " + e.Message); }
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
            if (!window.Ensure(Native.Screen)) { frames.Stop(); State("waiting for desktop"); BackOff(); return; } // Explorer is restarting
            refresh.Attach();
            LookAtWindows();
            string why = still ? "paused by hand" : signals.Locked ? "locked" : signals.ScreenOff ? "screen off"
                : SystemSignals.EnergySaver ? "energy saver" : null;
            double covered = why == null ? DesktopView.Covered(Native.WorkArea) : 0;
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
            Taskbar.GiveBack();
            watch.Dispose(); menu.Dispose(); bar.Dispose(); window.Dispose(); signals.Dispose(); refresh.Dispose(); load.Dispose();
            Record("exit");
        }
    }
}
