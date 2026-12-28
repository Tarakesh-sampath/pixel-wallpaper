using System;

namespace PixelDesk
{
    /// <summary>The three dots on a screen that the bar is not on. A click calls the bar to that screen.</summary>
    sealed class ScreenDots : EdgePanel
    {
        sealed class DotsView : PanelView { public DotsView() : base(DotsW, DotsH) { } }

        readonly Pt place;
        readonly Action<Pt> called;
        bool barHere;

        public ScreenDots(Rect screen, Action<Pt> called) : base("PixelDesk dots", new DotsView())
        {
            place = new Pt { X = (screen.Left + screen.Right) / 2, Y = (screen.Top + screen.Bottom) / 2 };
            this.called = called;
        }

        public void Follow(Display bar)
        {
            barHere = bar.Screen.Has(place.X, place.Y);
            Follow(place);
        }

        /// <summary>Never open here, so an empty screen counts as one with windows.</summary>
        protected override ScreenUse Look(Display screen)
        {
            return barHere || DesktopView.Use(screen) == ScreenUse.Fullscreen ? ScreenUse.Fullscreen : ScreenUse.Windows;
        }

        protected override void Asked() { called(place); }
        protected override void Draw() { }
    }
}
