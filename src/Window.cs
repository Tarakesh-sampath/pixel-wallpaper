using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    delegate IntPtr WndProc(IntPtr h, int msg, IntPtr w, IntPtr l);
    delegate void TimerProc(IntPtr h, int msg, IntPtr id, uint time);

    /// <summary>A plain Windows window. Used instead of Windows Forms, which costs about 12 MB.</summary>
    abstract class Window : IDisposable
    {
        const string ClassName = "PixelDesk.Window";
        const int WmNcDestroy = 0x82, ArrowCursor = 32512;
        static readonly Dictionary<IntPtr, Window> open = new Dictionary<IntPtr, Window>();
        static readonly WndProc route = Route; // kept here so that it is not collected while Windows still calls it
        static bool registered;

        public IntPtr Handle { get; private set; }
        public bool Alive { get { return Handle != IntPtr.Zero && Native.IsWindow(Handle); } }

        protected void Create(string title, int style, int exStyle, Rect at, IntPtr parent)
        {
            if (!registered)
            {
                var c = new WindowClass { Proc = Marshal.GetFunctionPointerForDelegate(route), Cursor = Native.LoadCursor(IntPtr.Zero, (IntPtr)ArrowCursor), Name = ClassName };
                registered = Native.RegisterClass(ref c) != 0;
            }
            Handle = Native.CreateWindowEx(exStyle, ClassName, title, style, at.Left, at.Top, at.Width, at.Height, parent, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
            if (Handle != IntPtr.Zero) open[Handle] = this;
        }

        static IntPtr Route(IntPtr h, int msg, IntPtr w, IntPtr l)
        {
            Window window;
            if (!open.TryGetValue(h, out window)) return Native.DefWindowProc(h, msg, w, l);
            if (msg == WmNcDestroy) { open.Remove(h); window.Handle = IntPtr.Zero; return Native.DefWindowProc(h, msg, w, l); }
            IntPtr result = IntPtr.Zero;
            return window.Handled(msg, w, l, ref result) ? result : Native.DefWindowProc(h, msg, w, l);
        }

        /// <summary>Returns true if the message needs no default handling.</summary>
        protected abstract bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result);

        public virtual void Dispose() { if (Alive) Native.DestroyWindow(Handle); }
    }

    /// <summary>Calls Tick on the main thread after each interval.</summary>
    sealed class Ticker : IDisposable
    {
        readonly TimerProc call;
        IntPtr id;

        public Ticker(Action tick) { call = delegate { tick(); }; }

        public bool Running { get { return id != IntPtr.Zero; } }

        public void Start(int ms) { Stop(); id = Native.SetTimer(IntPtr.Zero, IntPtr.Zero, ms, call); }

        public void Stop()
        {
            if (Running) Native.KillTimer(IntPtr.Zero, id);
            id = IntPtr.Zero;
        }

        public void Dispose() { Stop(); }
    }
}
