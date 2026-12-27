using System;

namespace PixelDesk
{
    /// <summary>A panel that opens above the dock, or a menu at the cursor. It closes when the user goes elsewhere. Its window and picture exist only while it is open.</summary>
    abstract class Flyout : Window
    {
        const int WmActivate = 0x6, WmErase = 0x14, WmPaint = 0xF, WmMouseMove = 0x200, WmLeftDown = 0x201, WmCaptureLost = 0x215, WmLeftUp = 0x202, WmRightUp = 0x205, CloseSoon = 0x8004;
        const int Style = 0x80000 | 0x80 | 0x8; // see-through, not in Alt+Tab, always on top
        const int AboveEdge = 8 + 58 + 8;
        const byte Alpha = 246;
        const int Insist = 100, MostTries = 6;
        static Flyout current;
        public static bool AnyOpen { get { return current != null; } }

        readonly string title;
        PanelView view;
        IntPtr before;
        int scale, middle;
        bool dragging;
        int tries;
        readonly Ticker focus;

        /// <summary>Screen pixels per pixel of ours.</summary>
        protected int Scale { get { return scale; } }

        protected Flyout(string title) { this.title = title; focus = new Ticker(TakeFocus); }

        /// <summary>Makes the view and draws it for the first time.</summary>
        protected abstract PanelView Begin();
        protected virtual void Opened() { }
        protected virtual void Closing() { }
        protected virtual void MouseAt(int x, int y) { }
        protected virtual void NothingClicked() { }
        /// <summary>Returns true if the panel handles all clicks itself.</summary>
        protected virtual bool Clicked(int x, int y) { return false; }
        /// <summary>Returns true to start dragging: then MouseAt also hears about the mouse outside the panel, until MouseReleased.</summary>
        protected virtual bool MouseDown(int x, int y) { return false; }
        protected virtual void MouseReleased() { }

        /// <param name="middle">Where the panel should be centred, or -1 for the middle of the screen.</param>
        public void Toggle(int middle)
        {
            if (Alive) { Close(true); return; }
            if (current != null) current.Close(false); // one panel at a time
            current = this;
            before = Native.GetForegroundWindow();
            scale = Math.Max(1, (int)Math.Round(Native.Screen.Height / 540.0));
            Rect area = Native.WorkArea;
            this.middle = middle < 0 ? area.Left + area.Width / 2 : middle;
            view = Begin();
            Create(title, EdgePanel.Popup, Style, Place(view.W * scale, view.H * scale), IntPtr.Zero);
            Native.SetLayeredWindowAttributes(Handle, PanelView.Clear, Alpha, 1 | EdgePanel.ByAlpha);
            Show();
            Native.SetForegroundWindow(Handle);
            Native.SetFocus(Handle);
            tries = 0;
            focus.Start(Insist);
            Opened();
        }

        /// <summary>
        /// Windows Search and Start do not give up the keyboard. Without it this panel would never hear that the user went elsewhere, and would stay open.
        /// So close them first; if that does not help either, close this panel.
        /// </summary>
        void TakeFocus()
        {
            IntPtr front = Native.GetForegroundWindow();
            if (front == Handle) { focus.Stop(); return; }
            if (++tries > MostTries) { Close(false); return; }
            if (tries == 1 && Native.ClassOf(front) == "Windows.UI.Core.CoreWindow") Native.PressEscape();
            Native.SetForegroundWindow(Handle);
            Native.SetFocus(Handle);
        }

        protected virtual Rect Place(int w, int h)
        {
            Rect area = Native.WorkArea;
            return Rect.At(Math.Max(area.Left + 8, Math.Min(area.Right - 8 - w, middle - w / 2)), Math.Max(area.Top, area.Bottom - AboveEdge - h), w, h);
        }

        /// <summary>Puts what the view has drawn on the screen.</summary>
        protected void Show()
        {
            EdgePanel.Float(Handle, Place(view.W * scale, view.H * scale));
            IntPtr dc = Native.GetDC(Handle);
            if (dc == IntPtr.Zero) return;
            view.Sheet.CopyTo(dc, view.W, view.H, scale);
            Native.ReleaseDC(Handle, dc);
        }

        /// <param name="goBack">Give the keyboard back to the program that had it.</param>
        protected void Close(bool goBack)
        {
            if (!Alive) return;
            focus.Stop();
            if (current == this) current = null;
            Closing();
            bool front = Native.GetForegroundWindow() == Handle;
            base.Dispose();
            view.Sheet.Dispose();
            if (goBack && front) Native.SetForegroundWindow(before);
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            int x = (short)((long)l & 0xFFFF) / scale, y = (short)((long)l >> 16 & 0xFFFF) / scale;
            switch (msg)
            {
                case WmErase: result = (IntPtr)1; return true;
                case WmPaint:
                    PaintStruct ps;
                    view.Sheet.CopyTo(Native.BeginPaint(Handle, out ps), view.W, view.H, scale);
                    Native.EndPaint(Handle, ref ps);
                    return true;
                case WmActivate:
                    if (((long)w & 0xFFFF) == 0) Native.PostMessage(Handle, CloseSoon, IntPtr.Zero, IntPtr.Zero); // the user went elsewhere
                    return false;
                case CloseSoon: if (!focus.Running) Close(false); return true; // do not ask Windows which window is in front: after a click on the desktop it still says this one
                case WmMouseMove: MouseAt(x, y); return true;
                case WmLeftDown: if (MouseDown(x, y)) { dragging = true; Native.SetCapture(Handle); } return true;
                case WmCaptureLost: if (dragging) { dragging = false; MouseReleased(); } return true;
                case WmLeftUp:
                case WmRightUp:
                    if (dragging) { if (msg == WmLeftUp) Native.ReleaseCapture(); return true; }
                    if (Clicked(x, y)) return true;
                    Hit hit = view.Hits.Find(delegate(Hit h) { return h.Area.Has(x, y); });
                    if (msg == WmRightUp) { if (hit.Menu != null) hit.Menu(); }
                    else if (hit.Click != null) hit.Click();
                    else NothingClicked();
                    return true;
                default: return false;
            }
        }

        public override void Dispose() { Close(false); focus.Dispose(); }
    }
}
