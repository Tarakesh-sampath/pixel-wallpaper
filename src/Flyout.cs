using System;

namespace PixelDesk
{
    /// <summary>A window that opens on top for a moment, such as a menu. It closes when the user goes elsewhere. Its window and picture exist only while it is open.</summary>
    abstract class Flyout : Window
    {
        const int WmActivate = 0x6, WmErase = 0x14, WmPaint = 0xF, WmMouseMove = 0x200, WmLeftUp = 0x202, WmRightUp = 0x205, CloseSoon = 0x8004;
        const int Style = 0x80000 | 0x80 | 0x8; // see-through, not in Alt+Tab, always on top
        const byte Alpha = 246;
        const int Insist = 100, MostTries = 6;
        static Flyout current;

        readonly string title;
        PanelView view;
        IntPtr before;
        int scale, tries;

        /// <summary>The cursor when this opened. It decides the screen.</summary>
        protected Pt At;
        readonly Ticker focus;

        protected Flyout(string title) { this.title = title; focus = new Ticker(TakeFocus); }

        /// <summary>Makes the view and draws it for the first time.</summary>
        protected abstract PanelView Begin();
        protected abstract void MouseAt(int x, int y);
        protected abstract void Clicked(int x, int y);
        protected abstract Rect Place(int w, int h);

        protected void Open()
        {
            if (current != null) current.Close(false); // one panel at a time
            current = this;
            before = Native.GetForegroundWindow();
            Native.GetCursorPos(out At);
            scale = Math.Max(1, (int)Math.Round(Native.ScreenAt(At).Screen.Height / 540.0));
            view = Begin();
            Create(title, EdgePanel.Popup, Style, Place(view.W * scale, view.H * scale), IntPtr.Zero);
            Native.SetLayeredWindowAttributes(Handle, PanelView.Clear, Alpha, 1 | EdgePanel.ByAlpha);
            Show();
            Native.SetForegroundWindow(Handle);
            Native.SetFocus(Handle);
            tries = 0;
            focus.Start(Insist);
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
                case WmLeftUp:
                case WmRightUp: Clicked(x, y); return true;
                default: return false;
            }
        }

        public override void Dispose() { Close(false); focus.Dispose(); }
    }
}
