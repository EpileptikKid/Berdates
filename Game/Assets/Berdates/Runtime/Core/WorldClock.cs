using System;

namespace Berdates.Core
{
    // Only the street supplies elapsed time. Reading and pausing never create time debt.
    public sealed class WorldClock
    {
        public const int SecondsPerDay = 24 * 60 * 60;
        private double remainder;
        public long TotalSeconds { get; private set; }
        public long Day => 1 + TotalSeconds / SecondsPerDay;
        public int SecondOfDay => (int)(TotalSeconds % SecondsPerDay);
        public int MinutesPerDay { get; private set; } = 12;

        public void TogglePace() => MinutesPerDay = MinutesPerDay == 12 ? 24 : 12;

        public void Advance(double elapsedSeconds)
        {
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));
            double scaled = remainder + elapsedSeconds * (SecondsPerDay / (60 * MinutesPerDay));
            long whole = checked((long)scaled);
            AdvanceTo(checked(TotalSeconds + whole));
            remainder = scaled - whole;
        }

        public void AdvanceTo(long target)
        {
            if (target < TotalSeconds) throw new ArgumentOutOfRangeException(nameof(target));
            if (target == TotalSeconds) return;
            TotalSeconds = target;
            remainder = 0;
        }
    }
}
