using System;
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
    /// Puts a still picture of the chosen scene on Windows' lock screen. Nothing of ours runs there: Windows shows a picture file.
    /// A second copy of this program makes the picture and ends, because the drawing library would otherwise stay in memory.
    /// </summary>
    static class LockPicture
    {
        const string Word = "--lock-screen", TurnOn = "on", TurnOff = "off", Follow = "follow";
        const int Moment = 250, LongestWaitMs = 10000;
        static readonly string home = AppDomain.CurrentDomain.BaseDirectory, folder = Path.Combine(home, "lock");
        static readonly string original = Path.Combine(folder, "original.txt"), originalCopy = Path.Combine(folder, "original.jpg"); // the first exists while our picture is in use, and names the user's own

        public static bool On { get { return File.Exists(original); } }

        public static void Toggle() { Start(On ? TurnOff : TurnOn); }
        public static void SceneChanged() { if (On) Start(Follow); }
        static void Start(string what) { Native.Run(typeof(LockPicture).Assembly.Location, Word + " " + what); }

        /// <summary>The second copy's whole work. Returns false if this copy is not for the lock screen.</summary>
        /// <param name="chosen">Finds the scene that is chosen now, so that after quick changes the last one wins.</param>
        public static bool Helper(string[] args, Func<Scene> chosen)
        {
            if (args.Length != 2 || args[0] != Word) return false;
            using (var turn = new Mutex(false, "PixelDesk.LockScreen"))
            {
                try { turn.WaitOne(); } catch (AbandonedMutexException) { } // the copy before was stopped; the turn is ours
                try
                {
                    Directory.CreateDirectory(folder);
                    if (args[1] == TurnOff) PutBack();
                    else { if (!On) Remember(); Use(Draw(chosen())); }
                }
                catch (Exception e) { File.WriteAllText(Path.Combine(folder, "error.txt"), DateTime.Now + " " + e); } // no window to show it in
                finally { turn.ReleaseMutex(); }
            }
            return true;
        }

        static void Remember()
        {
            Uri now = LockScreen.OriginalImageFile;
            string file = now != null && now.IsFile && File.Exists(now.LocalPath) ? now.LocalPath : "";
            if (file != "") File.Copy(file, originalCopy, true); // in case that file is deleted later
            File.WriteAllText(original, file);
        }

        static void PutBack()
        {
            if (!On) return;
            string file = File.ReadAllText(original).Trim();
            if (!File.Exists(file)) file = originalCopy;
            if (!File.Exists(file)) file = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Web\Screen\img100.jpg"); // Windows' own first picture
            Use(file);
            File.Delete(original);
        }

        /// <summary>One frame of the scene, enlarged by a whole number and cropped evenly, just as the wallpaper is.</summary>
        static string Draw(Scene scene)
        {
            var player = new ScenePlayer();
            player.Load(scene);
            player.Step(Moment);
            Rect screen = Native.Screen;
            int scale = Math.Max((screen.Width + Canvas.W - 1) / Canvas.W, (screen.Height + Canvas.H - 1) / Canvas.H), left = (Canvas.W * scale - screen.Width) / 2, top = (Canvas.H * scale - screen.Height) / 2;
            string file = Path.Combine(folder, scene.Name + ".png"); // a name per scene, because Windows may not notice new contents in the same file
            using (var picture = new Bitmap(screen.Width, screen.Height, PixelFormat.Format32bppRgb))
            {
                BitmapData data = picture.LockBits(new Rectangle(0, 0, screen.Width, screen.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppRgb);
                var row = new int[screen.Width];
                for (int y = 0; y < screen.Height; y++)
                {
                    int from = (y + top) / scale * Canvas.W;
                    for (int x = 0; x < row.Length; x++) row[x] = (int)player.Pixels[from + (x + left) / scale];
                    Marshal.Copy(row, 0, IntPtr.Add(data.Scan0, y * data.Stride), row.Length);
                }
                picture.UnlockBits(data);
                picture.Save(file, ImageFormat.Png);
            }
            return file;
        }

        static void Use(string file)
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
}
