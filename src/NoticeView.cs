using System;
using System.Collections.Generic;
using System.Globalization;

namespace PixelDesk
{
    /// <summary>Lays out and draws the notifications, and a month below them.</summary>
    sealed class NoticeView : PanelView
    {
        public const int Most = 4;
        const int Width = 232, Pad = 8, HeadH = 20, CardH = 38, CellW = (Width - 2 * Pad) / 7, CellH = 17, Weeks = 6, Light = 0xF6EAD2, Dim = 0xA79DBB, Marked = 0x37325A, Dark = 0x1D1B30;
        static readonly string[] cross = { "#...#", ".#.#.", "..#..", ".#.#.", "#...#" };
        static readonly string[] back = { "...#", "..##", ".###", "####", ".###", "..##", "...#" };
        static readonly string[] forward = { "#...", "##..", "###.", "####", "###.", "##..", "#..." };

        public Action OnClear, OnSettings;
        public Action<Notice> OnNotice, OnRemove;
        /// <summary>-1, 0 (this month) or 1.</summary>
        public Action<int> OnMonth;

        public NoticeView() : base(Width, 2 * Pad + 2 * HeadH + Most * CardH + 6 + HeadH + CellH + Weeks * CellH) { }

        /// <param name="list">Null while it is being read.</param>
        /// <param name="problem">Why there may be no notifications, or null. A click on it opens the settings.</param>
        /// <param name="first">The first notification shown.</param>
        /// <param name="month">Any day in the month to show.</param>
        public void Draw(List<Notice> list, string problem, int first, DateTime month, DateTime now)
        {
            Hits.Clear();
            int cards = list == null ? 0 : Math.Min(Most, list.Count - first);
            W = Width; H = 2 * Pad + HeadH + (cards > 0 ? cards * CardH : problem == null ? HeadH : 0) + (problem != null ? HeadH : 0) + 6 + HeadH + CellH + Weeks * CellH;
            Sheet.Box(0, 0, W, H, Clear);
            Panel(0, 0, W, H);
            int y = Pad;
            int count = list == null ? 0 : list.Count;
            Sheet.Text(count > Most ? "Notifications (" + count + ")" : "Notifications", Pad + 4, y, 130, HeadH - 1, Light);
            if (count > 0)
            {
                int w = Sheet.WidthOf("Clear all");
                Sheet.Text("Clear all", W - Pad - w - 4, y, w + 1, HeadH - 1, Accent);
                Click(W - Pad - w - 8, y, w + 8, HeadH, OnClear);
            }
            y += HeadH;
            if (problem != null)
            {
                int w = Sheet.WidthOf("Settings");
                Sheet.Text(problem, Pad + 4, y, W - 2 * Pad - w - 14, HeadH - 1, Dim);
                Sheet.Text("Settings", W - Pad - w - 4, y, w + 1, HeadH - 1, Accent);
                Click(Pad, y, W - 2 * Pad, HeadH, OnSettings);
                y += HeadH;
            }
            else if (cards == 0) { Sheet.Text(list == null ? "Reading..." : "Nothing new", Pad + 4, y, W - 2 * Pad, HeadH - 1, Dim); y += HeadH; }
            for (int i = first; i < first + cards; i++) { Card(list[i], y, now); y += CardH; }
            y += 6;
            Sheet.Box(Pad, y - 4, W - 2 * Pad, 1, Edge);
            Month(month, now.Date, y);
        }

        void Card(Notice n, int y, DateTime now)
        {
            Sheet.Box(Pad, y, W - 2 * Pad, CardH - 3, Marked);
            string time = n.Time.Date == now.Date ? n.Time.ToString("h:mm tt", CultureInfo.InvariantCulture) : n.Time.ToString("d MMM", CultureInfo.InvariantCulture);
            int timeW = Sheet.WidthOf(time) + 1;
            Sheet.Text(n.App, Pad + 6, y + 1, W - 2 * Pad - timeW - 34, 16, Accent);
            Sheet.Text(time, W - Pad - 20 - timeW, y + 1, timeW, 16, Dim);
            string words = n.Title == "" ? n.Text : n.Text == "" ? n.Title : n.Title + ":  " + n.Text;
            Sheet.Text(words, Pad + 6, y + 16, W - 2 * Pad - 12, 17, Light);
            Click(Pad, y, W - 2 * Pad - 18, CardH - 3, delegate { OnNotice(n); });
            Sheet.Icon(W - Pad - 12, y + 6, cross, Dim);
            Click(W - Pad - 18, y, 18, 18, delegate { OnRemove(n); });
        }

        void Month(DateTime month, DateTime today, int y)
        {
            string name = month.ToString("MMMM yyyy", CultureInfo.InvariantCulture);
            Sheet.Text(name, Pad + 4, y, 130, HeadH - 1, Light);
            Click(Pad, y, 130, HeadH, delegate { OnMonth(0); });
            Sheet.Icon(W - Pad - 38, y + 6, back, Accent); Click(W - Pad - 48, y, 24, HeadH, delegate { OnMonth(-1); });
            Sheet.Icon(W - Pad - 14, y + 6, forward, Accent); Click(W - Pad - 24, y, 24, HeadH, delegate { OnMonth(1); });
            y += HeadH;
            DateTime day = FirstShown(month);
            for (int i = 0; i < 7; i++) Middle(day.AddDays(i).ToString("ddd", CultureInfo.InvariantCulture).Substring(0, 2), Pad + i * CellW, y, Dim);
            y += CellH;
            for (int i = 0; i < Weeks * 7; i++, day = day.AddDays(1))
            {
                int x = Pad + i % 7 * CellW, row = y + i / 7 * CellH;
                if (day == today) Sheet.Box(x + 4, row, CellW - 8, CellH - 1, Accent);
                Middle(day.Day.ToString(), x, row, day == today ? Dark : day.Month == month.Month ? Light : Edge);
            }
        }

        void Middle(string text, int x, int y, int colour)
        {
            int w = Sheet.WidthOf(text);
            Sheet.Text(text, x + (CellW - w) / 2, y, w + 1, CellH - 1, colour);
        }

        /// <summary>The first day of the week, as the user's region has it, that holds the first of the month.</summary>
        public static DateTime FirstShown(DateTime month)
        {
            var first = new DateTime(month.Year, month.Month, 1);
            int since = ((int)first.DayOfWeek - (int)CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek + 7) % 7;
            return first.AddDays(-since);
        }
    }
}
