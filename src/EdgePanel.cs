using System;
using System.Collections.Generic;

namespace PixelDesk
{
    /// <summary>
    /// A panel that floats at the top edge of the screen that the user went to last, over other windows.
    /// It opens when that screen becomes empty and collapses when a window opens. A click in the gap above it collapses it until the user clicks the dots at the edge. It is off while something is fullscreen.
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
        readonly EdgeStrip edge;
        readonly List<Rect> closedByHand = new List<Rect>(); // screens where the user closed the panel; it stays closed there until they click the dots
        ScreenUse use = ScreenUse.Fullscreen;
        Shape shape = Shape.Off;
        bool resting, ignoreUntilLeft;
        int scale;
        Pt spot; // a point on the panel's screen; it stays right when screens are added or removed

        protected EdgePanel(string title, PanelView view)
        {
            this.view = view;
            Create(title, Popup, Floating, Rect.At(0, 0, 1, 1), IntPtr.Zero);
            Native.SetLayeredWindowAttributes(Handle, PanelView.Clear, Alpha, ByColour | ByAlpha); // this colour reads the same in either byte order
            edge = new EdgeStrip(title + " edge", EdgeEntered, CursorLeft, EdgeClicked);
        }

        /// <summary>Draws the open panel into the view.</summary>
        protected abstract void Draw();

        /// <summary>The panel is no longer open: stop timers and forget what was being typed.</summary>
        protected virtual void Closed() { }

        protected bool IsOpen { get { return shape == Shape.Open && !resting; } }

        Display Here { get { return Native.ScreenAt(spot); } }

        /// <summary>The panel changes only when the user went to another screen, or when the kind of screen use changes.</summary>
        public void Follow(Pt to)
        {
            Display next = Native.ScreenAt(to);
            ScreenUse now = Look(next);
            bool moved = !next.Screen.Equals(Here.Screen);
            spot = to;
            if (now == use && !moved) return;
            use = now;
            Turn(use == ScreenUse.Fullscreen ? Shape.Off : use == ScreenUse.Windows || closedByHand.Contains(next.Screen) ? Shape.Collapsed : Shape.Open);
        }

        /// <summary>The user clicked the dots on another screen.</summary>
        public void OpenAt(Pt to)
        {
            Follow(to);
            OpenByHand();
        }

        void OpenByHand()
        {
            closedByHand.Remove(Here.Screen);
            Turn(Shape.Open);
        }

        protected virtual ScreenUse Look(Display screen) { return DesktopView.Use(screen); }

        /// <summary>The user clicked the dots, or the gap beside them.</summary>
        protected virtual void Asked() { OpenByHand(); }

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
            edge.Put(AtEdge(at.Left, at.Width, Gap)); // click here to collapse
        }

        void Turn(Shape next)
        {
            shape = next;
            Display here = Here;
            Rect area = here.Work;
            int left = area.Left + (area.Width - StripW) / 2;
            scale = Math.Max(1, (int)Math.Round(here.Screen.Height / 540.0)); // half the size of a wallpaper pixel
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
            return Rect.At(left, Here.Work.Top, w, h);
        }

        void EdgeEntered()
        {
            if (shape == Shape.Collapsed && !ignoreUntilLeft) Turn(Shape.Dots);
        }

        void EdgeClicked()
        {
            if (shape != Shape.Open) { Asked(); return; }
            ignoreUntilLeft = true; // the cursor is still at the edge, so do not show the dots straight away
            if (!closedByHand.Contains(Here.Screen)) closedByHand.Add(Here.Screen);
            Turn(Shape.Collapsed);
        }

        /// <summary>The cursor left the strip or the dots; it may only have moved from one to the other.</summary>
        void CursorLeft()
        {
            ignoreUntilLeft = false;
            if (shape == Shape.Dots && !CursorOver) Turn(Shape.Collapsed);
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

        /// <summary>Puts the picture on the screen, with a gap between it and the edge.</summary>
        Rect Present()
        {
            Rect area = Here.Work;
            int w = view.W * scale, h = view.H * scale;
            Rect at = Rect.At(area.Left + (area.Width - w) / 2, area.Top + Gap, w, h);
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
                case WmMouseActivate: result = (IntPtr)KeepFocus; return true; // or a click here would take the keyboard from the user's program
                case WmErase: result = (IntPtr)1; return true;
                case WmPaint:
                    PaintStruct ps;
                    IntPtr dc = Native.BeginPaint(Handle, out ps);
                    if (shape == Shape.Open || shape == Shape.Dots) view.Sheet.CopyTo(dc, view.W, view.H, scale);
                    Native.EndPaint(Handle, ref ps);
                    return true;
                case WmMouseMove:
                    Native.TellWhenCursorLeaves(Handle);
                    return true;
                case WmMouseLeave: CursorLeft(); return true;
                case WmRightUp: OnMenu(); return true;
                case WmLeftUp:
                    if (shape == Shape.Dots) Asked();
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

        public override void Dispose()
        {
            edge.Dispose();
            base.Dispose();
            view.Sheet.Dispose();
        }
    }
}
