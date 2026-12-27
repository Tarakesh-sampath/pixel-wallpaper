using System;
using System.Collections.Generic;
using System.Threading;
using Windows.Foundation;
using Windows.UI.Notifications;
using Windows.UI.Notifications.Management;
using Microsoft.Win32;

namespace PixelDesk
{
    sealed class Notice { public uint Id; public string App = "", AppId = "", Title = "", Text = ""; public DateTime Time; }

    /// <summary>The notifications that Windows keeps in its list. Read on a background thread, only when asked; nothing is stored or sent.</summary>
    sealed class Notices
    {
        const int LongestWaitMs = 5000;
        readonly object turn = new object();
        readonly Action changed;
        readonly Action<string> record;

        /// <summary>Newest first. Null until the first answer. Never changed after it is made.</summary>
        public volatile List<Notice> List;
        /// <summary>The user has switched off notification access for programs.</summary>
        public volatile bool Refused;

        /// <summary>The user has switched off all notifications in Windows, so no new ones can arrive.</summary>
        public static bool Off
        {
            get
            {
                using (RegistryKey k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\PushNotifications"))
                    return k != null && k.GetValue("ToastEnabled") is int && (int)k.GetValue("ToastEnabled") == 0;
            }
        }

        /// <param name="changed">Called from a background thread.</param>
        public Notices(Action changed, Action<string> record) { this.changed = changed; this.record = record; }

        public void Refresh() { Later(Read); }
        public void Remove(uint id) { Later(delegate { UserNotificationListener.Current.RemoveNotification(id); Read(); }); }
        public void Clear() { Later(delegate { UserNotificationListener.Current.ClearNotifications(); Read(); }); }

        void Later(Action work)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { lock (turn) work(); }
                catch (Exception e) { record("notifications: " + e.GetType().Name + " " + e.HResult.ToString("X")); } // never write down what a notification says
            });
        }

        void Read()
        {
            UserNotificationListener from = UserNotificationListener.Current;
            var list = new List<Notice>();
            Refused = from.GetAccessStatus() != UserNotificationListenerAccessStatus.Allowed;
            if (!Refused)
                foreach (UserNotification n in Wait(from.GetNotificationsAsync(NotificationKinds.Toast))) list.Add(Describe(n));
            list.Sort(delegate(Notice a, Notice b) { return b.Time.CompareTo(a.Time); });
            List = list;
            changed();
        }

        static Notice Describe(UserNotification n)
        {
            var notice = new Notice { Id = n.Id, Time = n.CreationTime.LocalDateTime };
            try { notice.AppId = n.AppInfo.AppUserModelId; notice.App = n.AppInfo.DisplayInfo.DisplayName; }
            catch (Exception) { notice.App = "Unknown app"; } // the app was removed after it sent this
            NotificationBinding words = n.Notification.Visual.GetBinding(KnownNotificationBindings.ToastGeneric);
            if (words == null) return notice;
            var rest = new List<string>();
            foreach (AdaptiveNotificationText t in words.GetTextElements())
            {
                string line = (t.Text ?? "").Replace("\r", " ").Replace("\n", " ").Trim();
                if (line == "") continue;
                if (notice.Title == "") notice.Title = line; else rest.Add(line);
            }
            notice.Text = string.Join("  ", rest.ToArray());
            return notice;
        }

        static T Wait<T>(IAsyncOperation<T> work)
        {
            using (var done = new ManualResetEvent(false))
            {
                work.Completed = delegate { try { done.Set(); } catch (ObjectDisposedException) { } }; // it may finish after we gave up
                if (!done.WaitOne(LongestWaitMs)) { work.Cancel(); throw new TimeoutException("no answer from Windows"); }
            }
            return work.GetResults();
        }
    }
}
