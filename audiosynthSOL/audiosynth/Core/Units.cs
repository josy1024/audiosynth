using System;
using System.Globalization;

namespace audiosynth.Core
{
    /// <summary>Readable units for knobs (docs/specs/ui-cleanup.md D27): "2 ms", "0.36 s", "1.4 kHz".</summary>
    public static class Units
    {
        private static readonly CultureInfo En = CultureInfo.InvariantCulture;

        /// <summary>Seconds: below 1 s in ms (with one decimal below 10 ms), else in s.</summary>
        public static string Seconds(double seconds)
        {
            double ms = seconds * 1000.0;
            if (Math.Abs(ms) < 9.95) return ms.ToString("0.#", En) + " ms";
            if (Math.Abs(ms) < 999.5) return ms.ToString("0", En) + " ms";
            return seconds.ToString("0.##", En) + " s";
        }

        /// <summary>Hertz: below 1 kHz in Hz, else in kHz with one decimal.</summary>
        public static string Hertz(double hz)
        {
            if (Math.Abs(hz) < 999.5) return hz.ToString("0", En) + " Hz";
            return (hz / 1000.0).ToString("0.#", En) + " kHz";
        }
    }
}
