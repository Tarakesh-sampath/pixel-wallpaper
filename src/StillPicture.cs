using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using Windows.Foundation;
using Windows.Storage;
using Windows.System.UserProfile;

namespace PixelDesk
{
    /// <summary>
    /// Puts a still picture of the chosen scene where Windows shows a picture itself: on the lock screen, or as the desktop picture that is seen until this program has started.
    /// A second copy of this program makes the picture and ends, because the drawing library would otherwise stay in memory.
    /// </summary>
    sealed class StillPicture
    {
        const string TurnOn = "on", TurnOff = "off", Follow = "follow";
        const int LongestWaitMs = 10000;

        public static readonly StillPicture Lock = new StillPicture("--lock-screen", "lock", 250, LockNow, UseOnLock,
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Web\Screen\img100.jpg")); // Windows' own first picture
        public static readonly StillPicture Desktop = new StillPicture("--desktop-picture", "desktop", 0, DesktopNow, UseOnDesktop, ""); // frame 0, where the moving scene starts; no file means a plain colour

        readonly string word, folder, original, originalCopy, fallback; // "original" exists while our picture is in use, and names the user's own
        readonly int moment;
        readonly Func<string> now;
        readonly Action<string> use;

        StillPicture(string word, string name, int moment, Func<string> now, Action<string> use, string fallback)
        {
            this.word = word; this.moment = moment; this.now = now; this.use = use; this.fallback = fallback;
            folder = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, name);
            original = Path.Combine(folder, "original.txt");
            originalCopy = Path.Combine(folder, "original.jpg");
        }

        public bool On { get { return File.Exists(original); } }

        public void Toggle() { Start(On ? TurnOff : TurnOn); }
        public static void SceneChanged() { foreach (StillPicture p in new[] { Lock, Desktop }) if (p.On) p.Start(Follow); }
        void Start(string what) { Native.Run(typeof(StillPicture).Assembly.Location, word + " " + what); }

        /// <summary>The second copy's whole work. Returns false if this copy is not for a still picture.</summary>
        /// <param name="chosen">Finds the scene that is chosen now, so that after quick changes the last one wins.</param>
        public static bool Helper(string[] args, Func<Scene> chosen)
        {
            StillPicture place = args.Length != 2 ? null : args[0] == Lock.word ? Lock : args[0] == Desktop.word ? Desktop : null;
            if (place == null) return false;
            place.Work(args[1], chosen);
            return true;
        }

        void Work(string what, Func<Scene> chosen)
        {
            using (var turn = new Mutex(false, "PixelDesk" + word))
            {
                try { turn.WaitOne(); } catch (AbandonedMutexException) { } // the copy before was stopped; the turn is ours
                try
                {
                    Directory.CreateDirectory(folder);
                    if (what == TurnOff) PutBack();
                    else { if (!On) Remember(); Show(chosen()); }
                }
                catch (Exception e) { File.WriteAllText(Path.Combine(folder, "error.txt"), DateTime.Now + " " + e); } // no window to show it in
                finally { turn.ReleaseMutex(); }
            }
        }

        void Remember()
        {
            string file = now();
            if (!File.Exists(file)) file = "";
            File.Delete(originalCopy);
            if (file != "") File.Copy(file, originalCopy, true); // in case that file is deleted later
            File.WriteAllText(original, file);
        }

        void PutBack()
        {
            if (!On) return;
            string file = File.ReadAllText(original).Trim();
            if (!File.Exists(file)) file = originalCopy;
            if (!File.Exists(file)) file = fallback;
            use(file);
            File.Delete(original);
        }

        /// <summary>One frame of the scene. As desktop picture each screen gets its own part.</summary>
        void Show(Scene scene)
        {
            List<Display> screens = Native.Screens();
            var player = new ScenePlayer();
            player.Load(scene, Layout.Of(screens));
            player.Step(moment);
            bool parts = screens.Count > 1;
            for (int i = 0; i < screens.Count; i++)
            {
                if (!screens[i].Main && !(parts && this == Desktop)) continue;
                string file = Path.Combine(folder, scene.FileName + (scene.Large ? " " + player.PartOf(i).Row + "-" + player.PartOf(i).Column : parts ? " " + (i + 1) + " of " + screens.Count : "") + ".png"); // a name per picture, because Windows may not notice new contents in the same file
                Save(player, i, screens[i].Screen, file);
                if (parts && this == Desktop) DesktopPictures.Set(screens[i].Screen, file); else use(file);
            }
        }

        /// <summary>Enlarged by a whole number and cropped evenly, just as the wallpaper is.</summary>
        static void Save(ScenePlayer player, int number, Rect screen, string file)
        {
            int scale = Math.Max((screen.Width + Canvas.W - 1) / Canvas.W, (screen.Height + Canvas.H - 1) / Canvas.H), left = (Canvas.W * scale - screen.Width) / 2, top = (Canvas.H * scale - screen.Height) / 2;
            using (var picture = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppRgb))
            {
                BitmapData data = picture.LockBits(new Rectangle(0, 0, screen.Width, screen.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                var row = new int[screen.Width];
                Cell part = player.PartOf(number);
                for (int y = 0; y < screen.Height; y++)
                {
                    int from = ((y + top) / scale + part.Y) * player.Width + part.X;
                    for (int x = 0; x < row.Length; x++) row[x] = (int)player.Pixels[from + (x + left) / scale];
                    Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * data.Stride), row.Length);
                }
                picture.UnlockBits(data);
                picture.Save(file, ImageFormat.Png);
            }
        }

        static string DesktopNow() { return Native.DesktopPicture; }
        static void UseOnDesktop(string file) { Native.DesktopPicture = file; }

        static string LockNow()
        {
            Uri file = LockScreen.OriginalImageFile;
            return file != null && file.IsFile ? file.LocalPath : "";
        }

        static void UseOnLock(string file)
        {
            IAsyncOperation<StorageFile> open = StorageFile.GetFileFromPathAsync(file);
            Wait(open);
            Wait(LockScreen.SetImageFileAsync(open.GetResults()));
        }

        static void Wait(IAsyncInfo work)
        {
            for (int i = 0; work.Status == AsyncStatus.Started && i < LongestWaitMs / 20; i++) Thread.Sleep(20);
            if (work.Status == AsyncStatus.Error) throw work.ErrorCode;
            if (work.Status != AsyncStatus.Completed) throw new TimeoutException("Windows did not answer about the lock screen");
        }
    }

    /// <summary>Windows' desktop picture for one screen at a time.</summary>
    static class DesktopPictures
    {
        [ComImport, Guid("C2CF3110-460E-4fc1-B9D0-8A1C0C9CC4BD")] class Maker { }

        [ComImport, Guid("B92B56A9-8B55-4E14-9A89-0199BBB6F93B"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDesktopWallpaper // only the first functions; their order is Windows'
        {
            void SetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string screen, [MarshalAs(UnmanagedType.LPWStr)] string file);
            [return: MarshalAs(UnmanagedType.LPWStr)] string GetWallpaper([MarshalAs(UnmanagedType.LPWStr)] string screen);
            [return: MarshalAs(UnmanagedType.LPWStr)] string GetMonitorDevicePathAt(uint index);
            uint GetMonitorDevicePathCount();
            [PreserveSig] int GetMonitorRECT([MarshalAs(UnmanagedType.LPWStr)] string screen, out Rect at);
        }

        public static void Set(Rect screen, string file)
        {
            var all = (IDesktopWallpaper)new Maker();
            for (uint i = 0; i < all.GetMonitorDevicePathCount(); i++)
            {
                string name = all.GetMonitorDevicePathAt(i);
                Rect at;
                if (all.GetMonitorRECT(name, out at) == 0 && at.Equals(screen)) all.SetWallpaper(name, file); // screens that are switched off have no place
            }
        }
    }
}
