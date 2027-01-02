using System;
using System.Collections.Generic;
using System.Globalization;

namespace Berdates.Core
{
    // Each evening can contribute one private memory to this walk.
    public sealed class BankWalk
    {
        private const double DwellSeconds = .75;
        private const float MinimumAlignment = .8660254f; // cos(30 degrees)
        private readonly Dictionary<long, BankMemory> sunsets = new Dictionary<long, BankMemory>();
        private long watchingDay;
        private double watchingSeconds;

        public BankMemory Memory { get; private set; } = BankMemory.Skipped;
        public int SunsetCount => sunsets.Count;

        public void StopWatching() => watchingSeconds = 0;

        public void Observe(long day, bool atBank, bool sunset, float alignment, bool visible, double elapsedSeconds)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            if (double.IsNaN(elapsedSeconds) || double.IsInfinity(elapsedSeconds) || elapsedSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(elapsedSeconds));

            if (atBank && !Memory.VisitedBank) Memory = BankMemory.Daytime;
            if (!atBank || !sunset || !visible || !(alignment >= MinimumAlignment) || sunsets.ContainsKey(day))
            {
                StopWatching();
                return;
            }

            if (watchingDay != day) StopWatching();
            watchingDay = day;
            watchingSeconds += elapsedSeconds;
            if (watchingSeconds < DwellSeconds) return;

            Memory = BankMemory.ObservedSunset("bank.sunset.day" + day.ToString(CultureInfo.InvariantCulture));
            sunsets.Add(day, Memory);
            StopWatching();
        }
    }
}
