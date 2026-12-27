using System;

namespace PixelDesk
{
    /// <summary>An invisible strip at the edge of the screen that feels the cursor and clicks.</summary>
    sealed class EdgeStrip : Window
    {
        const int WmErase = 0x14, WmMouseMove = 0x200, WmLeftUp = 0x202, WmMouseLeave = 0x2A3, WmMouseActivate = 0x21, KeepFocus = 3;
        const byte AlmostClear = 1; // at 0, Windows would send the mouse to the window below
        readonly Action entered, left, clicked;
        bool inside;

        public EdgeStrip(string title, Action entered, Action left, Action clicked)
        {
            this.entered = entered; this.left = left; this.clicked = clicked;
            Create(title, EdgePanel.Popup, EdgePanel.Floating, Rect.At(0, 0, 1, 1), IntPtr.Zero);
            Native.SetLayeredWindowAttributes(Handle, 0, AlmostClear, EdgePanel.ByAlpha);
        }

        public void Put(Rect at) { EdgePanel.Float(Handle, at); }

        public void Off() { inside = false; Native.ShowWindow(Handle, 0); }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            switch (msg)
            {
                case WmMouseActivate: result = (IntPtr)KeepFocus; return true;
                case WmErase: result = (IntPtr)1; return true;
                case WmMouseMove:
                    if (inside) return true;
                    inside = true;
                    Native.TellWhenCursorLeaves(Handle);
                    entered();
                    return true;
                case WmMouseLeave: inside = false; left(); return true;
                case WmLeftUp: clicked(); return true;
                default: return false;
            }
        }
    }
}
