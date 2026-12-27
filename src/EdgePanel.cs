using System;

namespace PixelDesk
{
    /// <summary>
    /// A panel that floats at the top or bottom edge, over other windows.
    /// It is open while the desktop is empty. When a window is open it collapses; dots at the edge bring it back. It is off while something is fullscreen.
    /// </summary>
    abstract class EdgePanel : Window
    {
        enum Shape { Open, Collapsed, Dots, Off }

        const int WmPaint = 0xF, WmErase = 0x14, WmMouseMove = 0x200, WmMouseLeave = 0x2A3, WmLeftUp = 0x202, WmRightUp = 0x205, WmMouseActivate = 0x21, KeepFocus = 3;
        const int Gap = 8, StripW = 320, StripH = 4;
        const uint ByColour = 1;
        const byte Alpha = 240;
        public const uint ByAlpha = 2;
        public const int Popup = unchecked((int)0x80000000);
        /// <summary>See-through, never takes the keyboard when clicked, not in Alt+Tab, always on top.</summary>
        public const int Floating = 0x80000 | 0x8000000 | 0x80 | 0x8;

        /// <summary>The user right-clicked: show the program's menu.</summary>
        public Action OnMenu;

        readonly PanelView view;
        readonly bool atBottom;
        readonly int closeAfterMs;
        readonly Ticker close;
        readonly EdgeStrip edge;
        ScreenUse use = ScreenUse.Fullscreen;
        Shape shape = Shape.Off;
        bool resting, ignoreUntilLeft;
        int scale;

        /// <param name="closeAfterMs">While a window is open, an open panel collapses this long after the cursor leaves it. 0: only when clicked.</param>
        protected EdgePanel(string title, PanelView view, bool atBottom, int closeAfterMs)
        {
            this.closeAfterMs = closeAfterMs;
            close = new Ticker(CloseUnused);
            this.view = view;
            this.atBottom = atBottom;
            Create(title, Popup, Floating, Rect.At(0, 0, 1, 1), IntPtr.Zero);
            Native.SetLayeredWindowAttributes(Handle, PanelView.Clear, Alpha, ByColour | ByAlpha); // this colour reads the same in either byte order
            edge = new EdgeStrip(title + " edge", EdgeEntered, CursorLeft, EdgeClicked);
        }

        /// <summary>Draws the open panel into the view.</summary>
        protected abstract void Draw();

        /// <summary>The panel is no longer open: stop timers and forget what was being typed.</summary>
        protected virtual void Closed() { }

        /// <summary>The cursor is on the open panel, at this pixel of ours.</summary>
        protected virtual void MouseAt(int x, int y) { }
        protected virtual void MouseGone() { }
        /// <summary>The open panel is about to act on a click.</summary>
        protected virtual void Pressed() { }
        /// <summary>Something that belongs to the panel is in use, so the panel must stay.</summary>
        protected virtual bool InUse { get { return false; } }
        protected int Scale { get { return scale; } }
        /// <summary>Where the panel is on the screen.</summary>
        protected Rect Place { get; private set; }

        protected bool IsOpen { get { return shape == Shape.Open && !resting; } }

        /// <summary>The panel changes only when the kind of screen use changes.</summary>
        public void Follow(ScreenUse now)
        {
            if (now == use) return;
            use = now;
            if (use == ScreenUse.Windows && closeAfterMs > 0 && shape == Shape.Open && CursorOver)
            {
                Refresh(); // the user just opened something from here: close once the cursor leaves
                CloseLater();
            }
            else Turn(use == ScreenUse.Fullscreen ? Shape.Off : use == ScreenUse.Windows ? Shape.Collapsed : Shape.Open);
        }

        /// <summary>No drawing while the PC is locked or the screen is off.</summary>
        public virtual void Rest() { resting = true; }

        /// <summary>After unlocking, or when the screen size changed.</summary>
        public void Wake() { resting = false; Turn(shape); }

        /// <summary>Draws once. Does nothing unless the panel is open.</summary>
        public void Refresh()
        {
            if (!IsOpen) return;
            Draw();
            Rect at = Present();
            if (use == ScreenUse.Windows) edge.Put(AtEdge(at.Left, at.Width, Gap)); // click here to collapse
            else edge.Off();
        }

        void Turn(Shape next)
        {
            shape = next;
            close.Stop();
            Rect area = Native.WorkArea;
            int left = area.Left + (area.Width - StripW) / 2;
            scale = Math.Max(1, (int)Math.Round(Native.Screen.Height / 540.0)); // half the size of a wallpaper pixel
            if (shape != Shape.Open) Closed();
            switch (shape)
            {
                case Shape.Open: Refresh(); break;
                case Shape.Dots:
                    view.DrawDots();
                    Present();
                    edge.Put(AtEdge(left, StripW, Gap));
                    break;
                case Shape.Collapsed:
                    Native.ShowWindow(Handle, 0);
                    edge.Put(AtEdge(left, StripW, StripH));
                    break;
                case Shape.Off: Native.ShowWindow(Handle, 0); edge.Off(); break;
            }
        }

        Rect AtEdge(int left, int w, int h)
        {
            Rect area = Native.WorkArea;
            return Rect.At(left, atBottom ? area.Bottom - h : area.Top, w, h);
        }

        void EdgeEntered()
        {
            close.Stop();
            if (shape == Shape.Collapsed && !ignoreUntilLeft) Turn(Shape.Dots);
        }

        void EdgeClicked()
        {
            if (shape != Shape.Open) { OpenByClick(); return; }
            ignoreUntilLeft = true; // the cursor is still at the edge, so do not show the dots straight away
            Turn(Shape.Collapsed);
        }

        /// <summary>The cursor left the strip or the dots; it may only have moved from one to the other.</summary>
        void CursorLeft()
        {
            ignoreUntilLeft = false;
            if (shape == Shape.Open) CloseLater(); // checked again then, because the cursor may only have crossed to the strip
            else if (shape == Shape.Dots && !CursorOver) Turn(Shape.Collapsed);
        }

        bool CursorOver
        {
            get
            {
                Pt p;
                Native.GetCursorPos(out p);
                IntPtr under = Native.WindowFromPoint(p);
                return under == Handle || under == edge.Handle;
            }
        }

        void OpenByClick()
        {
            Turn(Shape.Open);
            CloseLater(); // the cursor may never enter the panel
        }

        void CloseLater() { if (closeAfterMs > 0 && use == ScreenUse.Windows) close.Start(closeAfterMs); }

        void CloseUnused()
        {
            close.Stop();
            if (Flyout.AnyOpen || InUse) CloseLater(); // a menu or panel is open, probably from here
            else if (CursorOver) Native.TellWhenCursorLeaves(Handle);
            else Turn(Shape.Collapsed);
        }

        /// <summary>Puts the picture on the screen, with a gap between it and the edge.</summary>
        Rect Present()
        {
            Rect area = Native.WorkArea;
            int w = view.W * scale, h = view.H * scale;
            Rect at = Rect.At(area.Left + (area.Width - w) / 2, atBottom ? area.Bottom - Gap - h : area.Top + Gap, w, h);
            Place = at;
            Float(Handle, at);
            IntPtr dc = Native.GetDC(Handle);
            if (dc != IntPtr.Zero) { view.Sheet.CopyTo(dc, view.W, view.H, scale); Native.ReleaseDC(Handle, dc); }
            return at;
        }

        /// <summary>Shows a window on top of the others without giving it the keyboard.</summary>
        public static void Float(IntPtr h, Rect at) { Native.SetWindowPos(h, (IntPtr)(-1), at.Left, at.Top, at.Width, at.Height, 0x10 | 0x40); }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            switch (msg)
            {
                case WmMouseActivate: result = (IntPtr)KeepFocus; return true; // or a click here would take the focus from our own Start menu
                case WmErase: result = (IntPtr)1; return true;
                case WmPaint:
                    PaintStruct ps;
                    IntPtr dc = Native.BeginPaint(Handle, out ps);
                    if (shape == Shape.Open || shape == Shape.Dots) view.Sheet.CopyTo(dc, view.W, view.H, scale);
                    Native.EndPaint(Handle, ref ps);
                    return true;
                case WmMouseMove:
                    close.Stop();
                    Native.TellWhenCursorLeaves(Handle);
                    if (shape == Shape.Open) MouseAt((short)((long)l & 0xFFFF) / scale, (short)((long)l >> 16 & 0xFFFF) / scale);
                    return true;
                case WmMouseLeave: MouseGone(); CursorLeft(); return true;
                case WmRightUp:
                    Pressed();
                    RightClicked((short)((long)l & 0xFFFF) / scale, (short)((long)l >> 16 & 0xFFFF) / scale);
                    return true;
                case WmLeftUp:
                    Pressed();
                    if (shape == Shape.Dots) OpenByClick();
                    else Clicked((short)((long)l & 0xFFFF) / scale, (short)((long)l >> 16 & 0xFFFF) / scale);
                    return true;
                default: return false;
            }
        }

        void Clicked(int x, int y)
        {
            foreach (Hit h in view.Hits)
                if (h.Area.Has(x, y)) { h.Click(); Refresh(); return; }
        }

        void RightClicked(int x, int y)
        {
            Hit hit = view.Hits.Find(delegate(Hit h) { return h.Menu != null && h.Area.Has(x, y); });
            if (hit.Menu != null) hit.Menu(); else OnMenu();
        }

        public override void Dispose()
        {
            close.Dispose(); edge.Dispose();
            base.Dispose();
            view.Sheet.Dispose();
        }
    }
}
