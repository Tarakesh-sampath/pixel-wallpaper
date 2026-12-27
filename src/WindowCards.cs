using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    sealed class TaskCard
    {
        public AppWindow Window;
        public int[] Icon;
        public bool Minimized;
        /// <summary>Where the live picture goes, in our pixels.</summary>
        public Rect Preview;
    }

    /// <summary>Draws cards with a window's name, a cross, and room for its live picture. Task View and the dock's previews both use them.</summary>
    abstract class CardView : PanelView
    {
        protected const int HeadH = 24, Icon = DockView.Icon, Light = 0xF6EAD2, Dim = 0xA79DBB, Marked = 0x37325A;
        static readonly string[] cross = { "#.....#", ".#...#.", "..#.#..", "...#...", "..#.#..", ".#...#.", "#.....#" };

        public Action<TaskCard> OnOpen, OnClose;

        protected CardView(int mostW, int mostH) : base(mostW, mostH) { }

        public static List<TaskCard> CardsOf(List<AppWindow> windows, int most)
        {
            var cards = new List<TaskCard>();
            foreach (AppWindow w in windows)
                if (cards.Count < most) cards.Add(new TaskCard { Window = w, Icon = DockApps.IconOf(w.Program), Minimized = Native.IsIconic(w.Handle) });
            return cards;
        }

        /// <summary>True if the cards show these windows, in any order.</summary>
        public static bool Shows(List<TaskCard> cards, List<AppWindow> windows, int most)
        {
            return Math.Min(windows.Count, most) == cards.Count && cards.TrueForAll(delegate(TaskCard c) { return windows.Exists(delegate(AppWindow w) { return w.Handle == c.Window.Handle; }); });
        }

        protected void DrawCard(TaskCard c, bool chosen)
        {
            Rect p = c.Preview;
            int top = p.Top - HeadH;
            if (chosen) Sheet.Box(p.Left - 3, top - 3, p.Width + 6, p.Height + HeadH + 6, Accent);
            Sheet.Box(p.Left, top, p.Width, HeadH, Marked);
            Sheet.Box(p.Left, p.Top, p.Width, p.Height, Back);
            DrawIcon(c.Icon, p.Left + 2, top + 2);
            Sheet.Text(c.Window.Title, p.Left + 26, top, p.Width - 46, HeadH - 1, Light);
            Sheet.Icon(p.Right - 14, top + 8, cross, Dim);
            Click(p.Right - 20, top, 20, HeadH, delegate { OnClose(c); });
            Click(p.Left, top, p.Width, HeadH + p.Height, delegate { OnOpen(c); });
            if (!c.Minimized) return; // Windows keeps no live picture of a minimized window
            DrawIcon(c.Icon, p.Left + (p.Width - Icon) / 2, p.Top + p.Height / 2 - Icon);
            int w = Sheet.WidthOf("Minimized");
            Sheet.Text("Minimized", p.Left + (p.Width - w) / 2, p.Top + p.Height / 2 + 2, w + 1, 16, Dim);
        }

        void DrawIcon(int[] icon, int x, int y)
        {
            if (icon != null) for (int i = 0; i < icon.Length; i++) if (icon[i] != Clear) Sheet.Set(x + i % Icon, y + i / Icon, icon[i]);
        }

        public static int CardAt(int x, int y, List<TaskCard> cards) { return cards.FindIndex(delegate(TaskCard c) { return x >= c.Preview.Left && x < c.Preview.Right && y >= c.Preview.Top - HeadH && y < c.Preview.Bottom; }); }
    }

    /// <summary>Windows draws the live pictures straight into our window, so this program never sees what they show.</summary>
    sealed class LivePictures
    {
        const int HasPlace = 1, HasVisible = 8;

        [StructLayout(LayoutKind.Sequential)] struct Picture { public int Flags; public Rect Place, Source; public byte Solid; public int Visible, OnlyClient; }
        [DllImport("dwmapi.dll")] static extern int DwmRegisterThumbnail(IntPtr to, IntPtr from, out IntPtr id);
        [DllImport("dwmapi.dll")] static extern int DwmUnregisterThumbnail(IntPtr id);
        [DllImport("dwmapi.dll")] static extern int DwmQueryThumbnailSourceSize(IntPtr id, out Pt size);
        [DllImport("dwmapi.dll")] static extern int DwmUpdateThumbnailProperties(IntPtr id, ref Picture p);

        readonly List<IntPtr> pictures = new List<IntPtr>();

        public void Hide()
        {
            foreach (IntPtr p in pictures) DwmUnregisterThumbnail(p);
            pictures.Clear();
        }

        public void Show(IntPtr into, List<TaskCard> cards, int scale)
        {
            Hide();
            foreach (TaskCard c in cards)
            {
                IntPtr id;
                Pt size;
                if (c.Minimized || DwmRegisterThumbnail(into, c.Window.Handle, out id) != 0) continue;
                pictures.Add(id);
                if (DwmQueryThumbnailSourceSize(id, out size) != 0 || size.X <= 0 || size.Y <= 0) continue;
                int w = c.Preview.Width * scale, h = c.Preview.Height * scale;
                double fit = Math.Min(1, Math.Min((double)w / size.X, (double)h / size.Y));
                int pw = (int)(size.X * fit), ph = (int)(size.Y * fit);
                var p = new Picture { Flags = HasPlace | HasVisible, Visible = 1, Place = Rect.At(c.Preview.Left * scale + (w - pw) / 2, c.Preview.Top * scale + (h - ph) / 2, pw, ph) };
                DwmUpdateThumbnailProperties(id, ref p);
            }
        }
    }
}
