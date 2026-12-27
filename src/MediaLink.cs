using System;
using System.Threading;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Media.Control;
using Windows.Storage.Streams;

namespace PixelDesk
{
    sealed class NowPlaying
    {
        public string Title = "", Artist = "";
        public bool Playing;
        /// <summary>Cover.Side x Cover.Side colours, or null if the player gives no picture.</summary>
        public int[] Cover;

        public NowPlaying With(bool playing) { return new NowPlaying { Title = Title, Artist = Artist, Playing = playing, Cover = Cover }; }
    }

    /// <summary>What Spotify or another player tells Windows it is playing. Windows calls us when it changes; nothing is polled.</summary>
    sealed class MediaLink
    {
        public const int CoverSide = 18;
        const int LongestWaitMs = 5000, SettleMs = 1500;

        readonly object turn = new object(); // Windows calls from several threads; handle one change at a time
        readonly Action changed;
        readonly Action<string> record;
        GlobalSystemMediaTransportControlsSessionManager manager;
        GlobalSystemMediaTransportControlsSession session;
        volatile NowPlaying now;
        volatile bool wanted; // what the last click asked for; believed until the player agrees or SettleMs passes
        long believeUntil;
        readonly Timer settle;

        /// <summary>Null when no player is open.</summary>
        public NowPlaying Now { get { return now; } }

        /// <param name="changed">Called from a background thread.</param>
        public MediaLink(Action changed, Action<string> record)
        {
            this.changed = changed;
            this.record = record;
            settle = new Timer(delegate { Later(ReadState); });
            Later(Connect);
        }

        /// <summary>Shows the new state at once; players take a moment to report it.</summary>
        public void Toggle()
        {
            NowPlaying old = now;
            if (old == null) return;
            wanted = !old.Playing;
            Interlocked.Exchange(ref believeUntil, Native.GetTickCount64() + SettleMs);
            now = old.With(wanted);
            Later(delegate
            {
                if (session == null || !Wait(session.TryTogglePlayPauseAsync())) Interlocked.Exchange(ref believeUntil, 0);
                ReadState();
            });
            settle.Change(SettleMs + 100, Timeout.Infinite); // puts the icon right if the player never obeyed
        }
        public void Next() { Later(delegate { if (session != null) Wait(session.TrySkipNextAsync()); }); }
        public void Previous() { Later(delegate { if (session != null) Wait(session.TrySkipPreviousAsync()); }); }

        void Later(Action work)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { lock (turn) work(); }
                catch (Exception e) { record("media: " + e.GetType().Name + " " + e.Message.Trim()); } // a player can close at any moment
            });
        }

        void Connect()
        {
            manager = Wait(GlobalSystemMediaTransportControlsSessionManager.RequestAsync());
            manager.CurrentSessionChanged += delegate { Later(Switch); };
            Switch();
        }

        void Switch()
        {
            if (session != null)
            {
                session.MediaPropertiesChanged -= SongChanged;
                session.PlaybackInfoChanged -= StateChanged;
            }
            session = manager.GetCurrentSession();
            if (session == null) { now = null; changed(); return; }
            session.MediaPropertiesChanged += SongChanged;
            session.PlaybackInfoChanged += StateChanged;
            ReadSong();
        }

        void SongChanged(GlobalSystemMediaTransportControlsSession s, MediaPropertiesChangedEventArgs e) { Later(ReadSong); }
        void StateChanged(GlobalSystemMediaTransportControlsSession s, PlaybackInfoChangedEventArgs e) { Later(ReadState); }

        void ReadSong()
        {
            if (session == null) return;
            GlobalSystemMediaTransportControlsSessionMediaProperties song = Wait(session.TryGetMediaPropertiesAsync());
            now = new NowPlaying { Title = song.Title ?? "", Artist = song.Artist ?? "", Playing = IsPlaying(), Cover = song.Thumbnail == null ? null : Shrink(song.Thumbnail) };
            changed();
        }

        void ReadState()
        {
            NowPlaying old = now;
            if (session == null || old == null || old.Playing == IsPlaying()) return;
            now = old.With(!old.Playing);
            changed();
        }

        bool IsPlaying()
        {
            bool real = session.GetPlaybackInfo().PlaybackStatus == GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            return Native.GetTickCount64() < Interlocked.Read(ref believeUntil) ? wanted : real;
        }

        /// <summary>Shrinks the cover's middle square to CoverSide x CoverSide, which also turns it into pixel art.</summary>
        static int[] Shrink(IRandomAccessStreamReference source)
        {
            using (IRandomAccessStreamWithContentType stream = Wait(source.OpenReadAsync()))
            {
                BitmapDecoder image = Wait(BitmapDecoder.CreateAsync(stream));
                double scale = (double)CoverSide / Math.Min(image.PixelWidth, image.PixelHeight);
                uint w = Math.Max(CoverSide, (uint)Math.Round(image.PixelWidth * scale)), h = Math.Max(CoverSide, (uint)Math.Round(image.PixelHeight * scale));
                var size = new BitmapTransform
                {
                    ScaledWidth = w, ScaledHeight = h, InterpolationMode = BitmapInterpolationMode.Fant,
                    Bounds = new BitmapBounds { X = (w - CoverSide) / 2, Y = (h - CoverSide) / 2, Width = CoverSide, Height = CoverSide }
                };
                byte[] bgra = Wait(image.GetPixelDataAsync(BitmapPixelFormat.Bgra8, BitmapAlphaMode.Ignore, size, ExifOrientationMode.IgnoreExifOrientation, ColorManagementMode.DoNotColorManage)).DetachPixelData();
                var cover = new int[CoverSide * CoverSide];
                for (int i = 0; i < cover.Length; i++) cover[i] = bgra[i * 4 + 2] << 16 | bgra[i * 4 + 1] << 8 | bgra[i * 4];
                return cover;
            }
        }

        static T Wait<T>(IAsyncOperation<T> work)
        {
            using (var done = new ManualResetEvent(false))
            {
                work.Completed = delegate { try { done.Set(); } catch (ObjectDisposedException) { } }; // it may finish after we gave up
                if (!done.WaitOne(LongestWaitMs)) { work.Cancel(); throw new TimeoutException("no answer from the player"); }
            }
            return work.GetResults();
        }
    }
}
