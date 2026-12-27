using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>Our own notification list and calendar. It asks Windows every two seconds, but only while it is open.</summary>
    sealed class NoticePanel : Flyout
    {
        const int WmChar = 0x102, WmWheel = 0x20A, Escape = 27, NoticesChanged = 0x8003, ReadMs = 2000;
        readonly Notices notices;
        readonly AppList apps;
        readonly Ticker read;
        NoticeView view;
        DateTime month;
        int first;

        public NoticePanel(AppList apps, Action<string> record) : base("PixelDesk notifications")
        {
            this.apps = apps;
            notices = new Notices(delegate { Native.PostMessage(Handle, NoticesChanged, IntPtr.Zero, IntPtr.Zero); }, record);
            read = new Ticker(notices.Refresh);
        }

        protected override PanelView Begin()
        {
            month = DateTime.Today;
            first = 0;
            notices.List = null; // do not show what was there last time
            view = new NoticeView { OnClear = notices.Clear, OnSettings = delegate { DockApps.Start("ms-settings:notifications", null); Close(false); }, OnRemove = delegate(Notice n) { notices.Remove(n.Id); }, OnNotice = Open, OnMonth = Turn };
            Draw();
            return view;
        }

        protected override void Opened() { apps.Load(); notices.Refresh(); read.Start(ReadMs); }
        protected override void Closing() { read.Stop(); }

        void Draw()
        {
            List<Notice> list = notices.List;
            first = Math.Max(0, Math.Min(list == null ? 0 : list.Count - NoticeView.Most, first));
            string problem = Notices.Off ? "Notifications are off in Windows" : notices.Refused ? "Programs may not read them" : null;
            view.Draw(list, problem, first, month, DateTime.Now);
        }

        void Turn(int by)
        {
            month = by == 0 ? DateTime.Today : new DateTime(month.Year, month.Month, 1).AddMonths(by);
            Draw(); Show();
        }

        /// <summary>Opens the app that sent it. Windows does not tell other programs which page of the app was meant.</summary>
        void Open(Notice n)
        {
            StartApp app = apps.Apps.Find(delegate(StartApp a) { return string.Equals(a.Id, n.AppId, StringComparison.OrdinalIgnoreCase); });
            if (app == null) return; // parts of Windows itself send notifications too, and cannot be opened
            DockApps.Start(app.Launch, null);
            notices.Remove(n.Id);
            Close(false);
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            switch (msg)
            {
                case NoticesChanged: Draw(); Show(); return true;
                case WmWheel: first += (short)((long)w >> 16 & 0xFFFF) > 0 ? -1 : 1; Draw(); Show(); return true;
                case WmChar: if ((int)w == Escape) Close(true); return true;
                default: return base.Handled(msg, w, l, ref result);
            }
        }

        public override void Dispose() { base.Dispose(); read.Dispose(); }
    }
}
