using System;
using Windows.Devices.Radios;

namespace PixelDesk
{
    /// <summary>Our own quick settings. It reads the PC once a second, but only while it is open.</summary>
    sealed class QuickSettings : Flyout
    {
        const int WmChar = 0x102, Escape = 27, RadiosChanged = 0x8003, ReadMs = 1000, DarkestLight = 1, SearchEvery = 10;
        readonly Radios radios;
        readonly Ticker read;
        readonly QuickState state = new QuickState();
        QuickView view;
        int dragging, seconds;

        public QuickSettings(Action<string> record) : base("PixelDesk quick settings")
        {
            radios = new Radios(delegate { Native.PostMessage(Handle, RadiosChanged, IntPtr.Zero, IntPtr.Zero); }, record);
            read = new Ticker(Tick);
        }

        protected override PanelView Begin()
        {
            state.ShowNetworks = false;
            dragging = seconds = 0;
            view = new QuickView
            {
                OnMute = delegate { Sound.Mute(!state.Muted); Again(); },
                OnWifi = delegate { if (state.Radios != null && state.Radios.Wifi != null) radios.Switch(RadioKind.WiFi, state.Radios.Wifi == false); },
                OnBluetooth = delegate { if (state.Radios != null && state.Radios.Bluetooth != null) radios.Switch(RadioKind.Bluetooth, state.Radios.Bluetooth == false); },
                OnNetworks = delegate { state.ShowNetworks = !state.ShowNetworks; if (state.ShowNetworks) radios.Refresh(true); Again(); },
                OnNetwork = delegate(WifiNetwork n) { if (n.Connected) return; if (n.Profile != "") radios.Connect(n); else OpenSettings("network-wifi"); }, // a new network needs its password, which only Windows should ask for
                OnPower = delegate { OpenSettings("powersleep"); },
                OnSettings = delegate { OpenSettings(""); }
            };
            ReadFast();
            view.Draw(state);
            return view;
        }

        protected override void Opened() { radios.Refresh(false); read.Start(ReadMs); }
        protected override void Closing() { read.Stop(); }

        void OpenSettings(string page) { DockApps.Start("ms-settings:" + page, null); Close(false); }

        void ReadFast()
        {
            state.Volume = Sound.Read(out state.Muted);
            state.Light = Brightness.Read();
            PowerStatus p;
            bool battery = Native.GetSystemPowerStatus(out p) && p.BatteryPercent <= 100 && (p.BatteryFlag & 128) == 0;
            state.Battery = battery ? p.BatteryPercent : -1;
            state.Charging = battery && p.AcLine == 1;
            state.SecondsLeft = battery ? p.LifeTime : -1;
            state.Radios = radios.State;
        }

        void Again() { if (dragging == 0) ReadFast(); view.Draw(state); Show(); }

        void Tick()
        {
            seconds++;
            radios.Refresh(state.ShowNetworks && seconds % SearchEvery == 0);
            Again();
        }

        protected override bool MouseDown(int x, int y)
        {
            dragging = view.SliderAt(x, y);
            if (dragging > 0) Drag(x);
            return dragging > 0;
        }

        protected override void MouseAt(int x, int y) { if (dragging > 0) Drag(x); }
        protected override void MouseReleased() { dragging = 0; }

        void Drag(int x)
        {
            int value = QuickView.ValueAt(x);
            if (dragging == 1) { if (value == state.Volume) return; state.Volume = value; state.Muted = false; Sound.Set(value); }
            else { value = Math.Max(DarkestLight, value); if (value == state.Light) return; state.Light = value; Brightness.Set(value); }
            view.Draw(state);
            Show();
        }

        protected override bool Handled(int msg, IntPtr w, IntPtr l, ref IntPtr result)
        {
            if (msg == WmChar && (int)w == Escape) { Close(true); return true; }
            if (msg == RadiosChanged) { Again(); return true; }
            return base.Handled(msg, w, l, ref result);
        }

        public override void Dispose() { base.Dispose(); read.Dispose(); }
    }
}
