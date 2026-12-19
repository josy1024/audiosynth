using System;

namespace audiosynth.Core
{
    /// <summary>Einfach mode "Klang" slider (#28): logarithmic, so every part of the
    /// slider changes the sound about equally (40 Hz … 5000 Hz on 0 … 1000).</summary>
    public static class SimpleScale
    {
        public const double MinHz = 40;
        public const double MaxHz = 5000;
        public const int Steps = 1000;

        public static double ToHz(int position)
        {
            var t = Math.Clamp(position, 0, Steps) / (double)Steps;
            return MinHz * Math.Pow(MaxHz / MinHz, t);
        }

        public static int ToPosition(double hz)
        {
            var clamped = Math.Clamp(hz, MinHz, MaxHz);
            return (int)Math.Round(Math.Log(clamped / MinHz) / Math.Log(MaxHz / MinHz) * Steps);
        }
    }
}
