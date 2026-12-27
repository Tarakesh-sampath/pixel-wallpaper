using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using Windows.Devices.Radios;
using Windows.Foundation;

namespace PixelDesk
{
    /// <summary>The main volume of the sound output that is in use.</summary>
    static class Sound
    {
        [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevices { void EnumAudioEndpoints(); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IDevice device); }
        [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IDevice { [PreserveSig] int Activate([MarshalAs(UnmanagedType.LPStruct)] Guid id, int context, IntPtr options, out IVolume volume); }
        [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IVolume
        {
            void Register(); void Unregister(); void Channels(); void SetDecibels();
            [PreserveSig] int SetLevel(float level, IntPtr source);
            void GetDecibels();
            [PreserveSig] int GetLevel(out float level);
            void SetChannelDecibels(); void SetChannelLevel(); void GetChannelDecibels(); void GetChannelLevel();
            [PreserveSig] int SetMute([MarshalAs(UnmanagedType.Bool)] bool mute, IntPtr source);
            [PreserveSig] int GetMute([MarshalAs(UnmanagedType.Bool)] out bool mute);
        }
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class Devices { }

        /// <summary>Asked for each time, because the user may plug in headphones. False if there is no sound output.</summary>
        static bool With(Action<IVolume> use)
        {
            var all = (IDevices)new Devices();
            IDevice device;
            IVolume volume;
            if (all.GetDefaultAudioEndpoint(0, 1, out device) != 0 || device.Activate(typeof(IVolume).GUID, 23, IntPtr.Zero, out volume) != 0) return false;
            use(volume);
            Marshal.ReleaseComObject(volume); Marshal.ReleaseComObject(device); Marshal.ReleaseComObject(all);
            return true;
        }

        /// <summary>0 to 100, or -1 without a sound output.</summary>
        public static int Read(out bool muted)
        {
            float level = 0;
            bool mute = false;
            bool there = With(delegate(IVolume v) { v.GetLevel(out level); v.GetMute(out mute); });
            muted = mute;
            return there ? (int)Math.Round(level * 100) : -1;
        }

        public static void Set(int percent) { With(delegate(IVolume v) { v.SetLevel(percent / 100f, IntPtr.Zero); if (percent > 0) v.SetMute(false, IntPtr.Zero); }); }
        public static void Mute(bool mute) { With(delegate(IVolume v) { v.SetMute(mute, IntPtr.Zero); }); }
    }

    /// <summary>The brightness of a laptop's own screen.</summary>
    static class Brightness
    {
        const uint Query = 0x230498, Change = 0x23049C, ReadWrite = 0xC0000000;
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern IntPtr CreateFile(string name, uint access, int share, IntPtr security, int how, int flags, IntPtr template);
        [DllImport("kernel32.dll")] static extern bool DeviceIoControl(IntPtr h, uint code, byte[] send, int sendSize, byte[] get, int getSize, out int got, IntPtr overlapped);
        [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);

        static bool Ask(uint code, byte[] send, byte[] get)
        {
            IntPtr screen = CreateFile(@"\\.\LCD", ReadWrite, 3, IntPtr.Zero, 3, 0, IntPtr.Zero);
            if (screen == (IntPtr)(-1)) return false;
            int got;
            bool ok = DeviceIoControl(screen, code, send, send == null ? 0 : send.Length, get, get == null ? 0 : get.Length, out got, IntPtr.Zero);
            CloseHandle(screen);
            return ok && (get == null || got == get.Length);
        }

        static bool OnMains { get { PowerStatus p; return !Native.GetSystemPowerStatus(out p) || p.AcLine == 1; } }

        /// <summary>0 to 100, or -1 if the screen cannot be controlled.</summary>
        public static int Read()
        {
            var now = new byte[3]; // which values follow, on mains, on battery
            return Ask(Query, null, now) ? Math.Min(100, (int)now[OnMains ? 1 : 2]) : -1;
        }

        public static void Set(int percent) { Ask(Change, new[] { (byte)(OnMains ? 1 : 2), (byte)percent, (byte)percent }, null); }
    }

    sealed class WifiNetwork { public string Name, Profile; public int Strength; public bool Connected; }

    /// <summary>What the slow controls said last. Never changed after it is made.</summary>
    sealed class RadioState
    {
        /// <summary>Null if the PC does not have it.</summary>
        public bool? Wifi, Bluetooth;
        public List<WifiNetwork> Networks = new List<WifiNetwork>();
    }

    /// <summary>Wi-Fi and Bluetooth. Windows can take a while to answer, so everything runs on a background thread.</summary>
    sealed class Radios
    {
        const int LongestWaitMs = 8000, NetworkSize = 628, Connected = 1, AnyType = 3;
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)] struct Join { public int Mode; public string Profile; public IntPtr Name, Stations; public int Type, Flags; }
        [DllImport("wlanapi.dll")] static extern int WlanOpenHandle(int version, IntPtr none, out int got, out IntPtr h);
        [DllImport("wlanapi.dll")] static extern int WlanCloseHandle(IntPtr h, IntPtr none);
        [DllImport("wlanapi.dll")] static extern int WlanEnumInterfaces(IntPtr h, IntPtr none, out IntPtr list);
        [DllImport("wlanapi.dll")] static extern int WlanGetAvailableNetworkList(IntPtr h, ref Guid adapter, int flags, IntPtr none, out IntPtr list);
        [DllImport("wlanapi.dll")] static extern int WlanScan(IntPtr h, ref Guid adapter, IntPtr a, IntPtr b, IntPtr none);
        [DllImport("wlanapi.dll")] static extern int WlanConnect(IntPtr h, ref Guid adapter, ref Join join, IntPtr none);
        [DllImport("wlanapi.dll")] static extern void WlanFreeMemory(IntPtr p);

        readonly object turn = new object();
        readonly Action changed;
        readonly Action<string> record;
        int waiting;

        /// <summary>Null until the first answer.</summary>
        public volatile RadioState State;

        /// <param name="changed">Called from a background thread.</param>
        public Radios(Action changed, Action<string> record) { this.changed = changed; this.record = record; }

        public void Refresh(bool lookForNetworks)
        {
            if (Interlocked.Exchange(ref waiting, 1) == 1 && !lookForNetworks) return; // one is on its way already
            Later(delegate { Interlocked.Exchange(ref waiting, 0); if (lookForNetworks) EachAdapter(delegate(IntPtr h, Guid a) { WlanScan(h, ref a, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero); }); Read(); });
        }

        public void Switch(RadioKind kind, bool on)
        {
            Later(delegate
            {
                foreach (Radio r in Wait(Radio.GetRadiosAsync())) if (r.Kind == kind) Wait(r.SetStateAsync(on ? Windows.Devices.Radios.RadioState.On : Windows.Devices.Radios.RadioState.Off));
                Read();
            });
        }

        public void Connect(WifiNetwork network)
        {
            Later(delegate
            {
                EachAdapter(delegate(IntPtr h, Guid a)
                {
                    var join = new Join { Profile = network.Profile, Type = AnyType };
                    int failed = WlanConnect(h, ref a, ref join, IntPtr.Zero);
                    if (failed != 0) record("Wi-Fi: could not connect, code " + failed);
                });
                Read();
            });
        }

        void Later(Action work)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try { lock (turn) work(); }
                catch (Exception e) { record("radios: " + e.GetType().Name + " " + e.Message.Trim()); } // a radio can be unplugged at any moment
            });
        }

        void Read()
        {
            var now = new RadioState();
            foreach (Radio r in Wait(Radio.GetRadiosAsync()))
            {
                bool on = r.State == Windows.Devices.Radios.RadioState.On;
                if (r.Kind == RadioKind.WiFi) now.Wifi = on;
                else if (r.Kind == RadioKind.Bluetooth) now.Bluetooth = on;
            }
            if (now.Wifi == true) EachAdapter(delegate(IntPtr h, Guid a) { AddNetworks(h, a, now.Networks); });
            now.Networks.Sort(delegate(WifiNetwork a, WifiNetwork b) { return a.Connected != b.Connected ? (a.Connected ? -1 : 1) : b.Strength - a.Strength; });
            State = now;
            changed();
        }

        static void EachAdapter(Action<IntPtr, Guid> use)
        {
            int got;
            IntPtr h, list;
            if (WlanOpenHandle(2, IntPtr.Zero, out got, out h) != 0) return;
            if (WlanEnumInterfaces(h, IntPtr.Zero, out list) == 0)
            {
                for (int i = 0; i < Marshal.ReadInt32(list); i++) use(h, (Guid)Marshal.PtrToStructure(IntPtr.Add(list, 8 + i * 532), typeof(Guid)));
                WlanFreeMemory(list);
            }
            WlanCloseHandle(h, IntPtr.Zero);
        }

        /// <summary>A saved network is listed twice, once with its profile; both become one entry.</summary>
        static void AddNetworks(IntPtr h, Guid adapter, List<WifiNetwork> to)
        {
            IntPtr list;
            if (WlanGetAvailableNetworkList(h, ref adapter, 0, IntPtr.Zero, out list) != 0) return;
            for (int i = 0; i < Marshal.ReadInt32(list); i++)
            {
                IntPtr p = IntPtr.Add(list, 8 + i * NetworkSize);
                var name = new byte[Math.Min(32, Marshal.ReadInt32(p, 512))];
                Marshal.Copy(IntPtr.Add(p, 516), name, 0, name.Length);
                string text = Encoding.UTF8.GetString(name), profile = Marshal.PtrToStringUni(p);
                if (text == "") continue; // a hidden network
                WifiNetwork n = to.Find(delegate(WifiNetwork o) { return o.Name == text; });
                if (n == null) to.Add(n = new WifiNetwork { Name = text, Profile = "" });
                if (profile != "") n.Profile = profile;
                n.Strength = Math.Max(n.Strength, Marshal.ReadInt32(p, 604));
                n.Connected |= (Marshal.ReadInt32(p, 620) & Connected) != 0;
            }
            WlanFreeMemory(list);
        }

        static T Wait<T>(IAsyncOperation<T> work)
        {
            using (var done = new ManualResetEvent(false))
            {
                work.Completed = delegate { try { done.Set(); } catch (ObjectDisposedException) { } }; // it may finish after we gave up
                if (!done.WaitOne(LongestWaitMs)) { work.Cancel(); throw new TimeoutException("no answer from Windows"); }
            }
            return work.GetResults();
        }
    }
}
