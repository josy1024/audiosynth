namespace audiosynth
{
    /// <summary>
    /// One color per sound source, used the same way on knobs, step buttons and the mixer:
    /// bass voice orange, acid yellow, drums red, chords / keys teal, effects purple, mic pink, global gray.
    /// </summary>
    public static class UiColors
    {
        public static readonly Color Bass = Color.FromArgb(240, 140, 40);
        public static readonly Color BassStep = Color.FromArgb(245, 155, 45);
        public static readonly Color BassStepBeat = Color.FromArgb(215, 130, 35);
        public static readonly Color Acid = Color.FromArgb(240, 190, 30);
        public static readonly Color Drums = Color.FromArgb(226, 75, 74);
        public static readonly Color Keys = Color.FromArgb(29, 158, 117);
        public static readonly Color Fx = Color.FromArgb(127, 119, 221);
        /// <summary>HIGH track and Vox (D19, D26): the FX violet, a beat step a little darker.</summary>
        public static readonly Color High = Color.FromArgb(127, 119, 221);
        public static readonly Color HighBeat = Color.FromArgb(104, 96, 196);
        public static readonly Color Mic = Color.FromArgb(212, 83, 126);
        public static readonly Color Global = Color.FromArgb(140, 150, 165);
        public static readonly Color Playing = Color.FromArgb(80, 255, 120);

        // ---- D114: the greys, for window, buttons and borders in both views ----
        public static readonly Color Window = Color.FromArgb(20, 25, 34);
        public static readonly Color Panel = Color.FromArgb(36, 40, 48);
        /// <summary>A step that starts a beat, and is off.</summary>
        public static readonly Color Beat = Color.FromArgb(50, 56, 65);
        public static readonly Color ButtonOff = Color.FromArgb(55, 60, 70);
        public static readonly Color Border = Color.FromArgb(70, 80, 95);
        /// <summary>The main action of a view: Styles, Play, Apply.</summary>
        public static readonly Color Go = Color.FromArgb(38, 92, 64);
        /// <summary>The same button while the loop plays.</summary>
        public static readonly Color Stop = Color.FromArgb(178, 34, 52);

        public static readonly Color Text = Color.White;
        public static readonly Color TextQuiet = Color.FromArgb(159, 179, 200);
        public static readonly Color TextDark = Color.FromArgb(20, 22, 28);

        /// <summary>WCAG: normal text needs at least this contrast.</summary>
        public const double Readable = 4.5;

        /// <summary>White where it can be read, else dark (all source colours need dark).</summary>
        public static Color TextOn(Color back) => Contrast(Text, back) >= Readable ? Text : TextDark;

        /// <summary>WCAG contrast of two colours, 1 to 21.</summary>
        public static double Contrast(Color a, Color b)
        {
            double x = Luminance(a), y = Luminance(b);
            return (Math.Max(x, y) + 0.05) / (Math.Min(x, y) + 0.05);
        }

        private static double Luminance(Color c)
        {
            static double Part(byte v) => v / 255.0 <= 0.04045 ? v / 255.0 / 12.92 : Math.Pow((v / 255.0 + 0.055) / 1.055, 2.4);
            return 0.2126 * Part(c.R) + 0.7152 * Part(c.G) + 0.0722 * Part(c.B);
        }
    }
}
