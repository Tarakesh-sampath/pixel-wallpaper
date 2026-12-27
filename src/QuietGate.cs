namespace PixelDesk
{
    /// <summary>Decides when to animate: 10 quiet seconds to start, 3 busy checks in a row to stop.</summary>
    sealed class QuietGate
    {
        public const long QuietMs = 10000;
        public const int BusyChecksToStop = 3;
        public const double BusyPercent = 20;

        long quietSince = -1;
        int busyChecks;

        public bool Running { get; private set; }

        /// <param name="blocked">Desktop covered, PC locked, screen off, energy saver on, or paused by hand.</param>
        public bool Update(long nowMs, bool blocked, double cpu, double gpu)
        {
            bool busy = cpu > BusyPercent || gpu > BusyPercent;
            if (blocked) { Stop(); return false; }
            if (Running)
            {
                busyChecks = busy ? busyChecks + 1 : 0;
                if (busyChecks >= BusyChecksToStop) Stop();
                return Running;
            }
            if (busy) { quietSince = -1; return false; }
            if (quietSince < 0) quietSince = nowMs;
            if (nowMs - quietSince >= QuietMs) { Running = true; busyChecks = 0; }
            return Running;
        }

        void Stop() { Running = false; quietSince = -1; busyChecks = 0; }
    }
}
