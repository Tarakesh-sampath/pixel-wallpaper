using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace PixelDesk
{
    /// <summary>CPU and GPU use by other programs, in percent. This program's own use is left out.</summary>
    sealed class LoadMeter : IDisposable
    {
        const uint PdhDouble = 0x200;
        const int PdhMoreData = unchecked((int)0x800007D2), ItemSize = 24;
        const long FreshMs = 2500;

        readonly string ownTag, dwmTag;
        IntPtr query, counter;
        long sampledAt = -FreshMs, lastIdle, lastTotal, lastOwn;

        public double Cpu { get; private set; }
        public double Gpu { get; private set; }
        public bool GpuReadable { get; private set; }

        public LoadMeter()
        {
            ownTag = "pid_" + Native.GetCurrentProcessId() + "_";
            // The desktop compositor's GPU use includes showing this wallpaper, so it would count as our own load.
            int dwm;
            Native.GetWindowThreadProcessId(Native.FindWindow("Dwm", null), out dwm);
            dwmTag = "pid_" + dwm + "_";
            if (Native.PdhOpenQuery(IntPtr.Zero, IntPtr.Zero, out query) != 0) query = IntPtr.Zero;
            else if (Native.PdhAddEnglishCounter(query, @"\GPU Engine(*)\Utilization Percentage", IntPtr.Zero, out counter) != 0) counter = IntPtr.Zero;
            Sample();
        }

        /// <summary>False after a long gap: the next sample would then average over load that has already ended.</summary>
        public bool Fresh { get { return Native.GetTickCount64() - sampledAt <= FreshMs; } }

        public void Sample() { SampleCpu(); SampleGpu(); sampledAt = Native.GetTickCount64(); }

        void SampleCpu()
        {
            long idle, kernel, user, created, exited, ownKernel, ownUser;
            if (!Native.GetSystemTimes(out idle, out kernel, out user) || !Native.GetProcessTimes((IntPtr)(-1), out created, out exited, out ownKernel, out ownUser)) return;
            long total = kernel + user, own = ownKernel + ownUser; // kernel time already includes idle time
            long span = total - lastTotal;
            if (lastTotal != 0 && span > 0)
                Cpu = Math.Max(0, 100.0 * (span - (idle - lastIdle) - (own - lastOwn)) / span);
            lastIdle = idle; lastTotal = total; lastOwn = own;
        }

        /// <summary>Adds up each GPU engine across programs and keeps the busiest engine, as Task Manager does.</summary>
        void SampleGpu()
        {
            GpuReadable = false;
            if (counter == IntPtr.Zero || Native.PdhCollectQueryData(query) != 0) return;
            int bytes = 0, count;
            if (Native.PdhGetFormattedCounterArray(counter, PdhDouble, ref bytes, out count, IntPtr.Zero) != PdhMoreData) return;
            IntPtr buffer = Marshal.AllocHGlobal(bytes);
            try
            {
                if (Native.PdhGetFormattedCounterArray(counter, PdhDouble, ref bytes, out count, buffer) != 0) return;
                var engines = new Dictionary<string, double>();
                double top = 0;
                for (int i = 0; i < count; i++)
                {
                    IntPtr item = IntPtr.Add(buffer, i * ItemSize);
                    double value = BitConverter.Int64BitsToDouble(Marshal.ReadInt64(item, 16));
                    if (Marshal.ReadInt32(item, 8) != 0 || value <= 0) continue;
                    string name = Marshal.PtrToStringUni(Marshal.ReadIntPtr(item));
                    int engine = name.IndexOf("_luid_", StringComparison.Ordinal);
                    if (engine < 0 || name.StartsWith(ownTag, StringComparison.Ordinal) || name.StartsWith(dwmTag, StringComparison.Ordinal)) continue;
                    string key = name.Substring(engine);
                    double sum;
                    engines.TryGetValue(key, out sum);
                    engines[key] = sum += value;
                    if (sum > top) top = sum;
                }
                Gpu = Math.Min(100, top);
                GpuReadable = true;
            }
            finally { Marshal.FreeHGlobal(buffer); }
        }

        public void Dispose()
        {
            if (query != IntPtr.Zero) Native.PdhCloseQuery(query);
            query = counter = IntPtr.Zero;
        }
    }
}
