using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;

namespace PixelDesk
{
    static class Program
    {
        static readonly Scene[] scenes =
        {
            new TeaHills(), new NightHarbour(), new CityRooftop(), new MonsoonStreet(), new TempleTank(), new Backwaters(),
            new DesertCamp(), new SnowHut(), new Reef(), new SpaceStation(), new NightTrain(), new DeveloperDesk()
        };

        /// <summary>No arguments: run. "--render DIR": save scene pictures. "--log FILE": also record state changes. "--sign-in": wait for the desktop first.</summary>
        [STAThread]
        static void Main(string[] args)
        {
            if (StillPicture.Helper(args, delegate { return DesktopApp.Saved(scenes); })) return;
            if (args.Length == 2 && args[0] == "--render") { Render(args[1]); return; }
            if (args.Length == 1 && args[0] == "--sign-in" && !StartUp.DesktopReady()) return;
            string log = args.Length == 2 && args[0] == "--log" ? Path.GetFullPath(args[1]) : null;
            bool first;
            using (new Mutex(true, "PixelDesk.Running", out first))
            {
                if (!first) return;
                using (new DesktopApp(scenes, log)) Native.RunMessages();
            }
        }

        /// <summary>Saves the bar with made-up contents: playing, no music, and the list open.</summary>
        static void RenderBar(string dir)
        {
            var todo = new TodoList(null, null);
            todo.Add("Water the plants"); todo.Add("Finish the monthly report"); todo.Flip(todo.Items[0]);
            var cover = new int[MediaLink.CoverSide * MediaLink.CoverSide];
            for (int i = 0; i < cover.Length; i++) cover[i] = Canvas.Tone(new[] { 0x2C2060, 0xA04080, 0xFFB060 }, i / 324.0, i % 18, i / 18);
            var song = new NowPlaying { Title = "Morning Rain on the Hills", Artist = "Example Band", Playing = true, Cover = cover };
            var time = new DateTime(2026, 12, 27, 12, 24, 0);
            var states = new[]
            {
                new BarState { Song = song, Time = time, Battery = 84, Todo = todo }, new BarState { Time = time, Battery = 15, Todo = todo },
                new BarState { Song = new NowPlaying { Title = "\u0BAE\u0BB4\u0BC8", Artist = "\u0BAA\u0BBE\u0B9F\u0BB2\u0BCD" }, Time = time, Battery = 60, Charging = true, Todo = todo, ListOpen = true, Typing = true, Draft = "Call home" }
            };
            var view = new BarView();
            for (int n = 0; n < states.Length; n++)
            {
                view.Draw(states[n]);
                using (var picture = new Bitmap(view.W, view.H))
                {
                    for (int y = 0; y < view.H; y++) for (int x = 0; x < view.W; x++) picture.SetPixel(x, y, Color.FromArgb(255, Color.FromArgb(view.Sheet.Get(x, y))));
                    picture.Save(Path.Combine(dir, "bar-" + (n + 1) + ".png"), ImageFormat.Png);
                }
            }
            view.Sheet.Dispose();
        }

        static void Render(string dir)
        {
            Directory.CreateDirectory(dir);
            RenderBar(dir);
            foreach (Scene s in scenes)
                for (int screens = 1; screens <= (s.Spans ? 2 : 1); screens++) RenderScene(dir, s, screens);
        }

        static void RenderScene(string dir, Scene s, int screens)
        {
            string name = s.Name.Replace(" ", "-").ToLowerInvariant() + (screens > 1 ? "-wide" : "");
            var player = new ScenePlayer();
            player.Load(s, screens);
            foreach (int t in new[] { 0, 250, 700 })
            {
                player.Step(t);
                using (var small = new Bitmap(player.Width, Canvas.H, PixelFormat.Format32bppRgb))
                {
                    var data = small.LockBits(new Rectangle(0, 0, player.Width, Canvas.H), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                    for (int y = 0; y < Canvas.H; y++)
                        Marshal.Copy((int[])(object)player.Pixels, y * player.Width, IntPtr.Add(data.Scan0, y * data.Stride), player.Width);
                    small.UnlockBits(data);
                    small.Save(Path.Combine(dir, name + "-" + t + ".png"), ImageFormat.Png);
                }
            }
            var clock = Stopwatch.StartNew();
            for (int t = 0; t < 200; t++) player.Step(t);
            File.AppendAllText(Path.Combine(dir, "timing.txt"), name + ": " + (clock.Elapsed.TotalMilliseconds / 200).ToString("0.00") + " ms per frame\r\n");
        }
    }
}
