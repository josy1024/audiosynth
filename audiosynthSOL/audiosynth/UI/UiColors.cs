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

        // ---- D120: dark or light ----
        /// <summary>Controls keep the colours they were made with; <see cref="UiTheme.Switch"/> changes them all.</summary>
        public static bool Light { get; internal set; }

        private static readonly System.Collections.Concurrent.ConcurrentDictionary<int, byte> adapted = new();

        /// <summary>Every colour of the current look with its partner in the other one, for a live switch.</summary>
        internal static Dictionary<int, Color> ToOtherLook()
        {
            var names = new Func<Color>[] { () => Window, () => Panel, () => Beat, () => ButtonOff, () => Border, () => Line, () => Text, () => TextOff, () => TextQuiet };
            var sources = adapted.Keys.Select(argb => (Func<Color>)(() => Adapt(Color.FromArgb(argb)))).Concat(names).ToList(); // a name wins
            bool was = Light;
            var from = sources.Select(c => c().ToArgb()).ToList();
            Light = !was;
            var to = sources.Select(c => c()).ToList();
            Light = was;
            var pairs = new Dictionary<int, Color>();
            for (int i = 0; i < from.Count; i++) pairs[from[i]] = to[i];
            return pairs;
        }

        /// <summary>A colour made for the dark look. In the light look a dark area turns light and a light text
        /// or line turns dark; the hue stays.</summary>
        public static Color Adapt(Color dark)
        {
            adapted.TryAdd(dark.ToArgb(), 0);
            if (!Light) return dark;
            double lightness = dark.GetBrightness();
            return WithLightness(dark, lightness < 0.5 ? 1 - lightness * 0.6 : 0.28);
        }

        /// <summary>The drifting shapes behind SIMPLE: pastel on dark, stronger on light.</summary>
        public static Color Drifting(Color dark) => Light ? WithLightness(dark, Math.Min(0.45, dark.GetBrightness())) : dark;

        private static Color WithLightness(Color c, double lightness)
        {
            double hue = c.GetHue() / 60, chroma = (1 - Math.Abs(2 * lightness - 1)) * c.GetSaturation();
            double second = chroma * (1 - Math.Abs(hue % 2 - 1)), low = lightness - chroma / 2;
            var (r, g, b) = (int)hue switch
            {
                0 => (chroma, second, 0.0), 1 => (second, chroma, 0.0), 2 => (0.0, chroma, second),
                3 => (0.0, second, chroma), 4 => (second, 0.0, chroma), _ => (chroma, 0.0, second),
            };
            int Part(double v) => (int)Math.Round(Math.Clamp(v + low, 0, 1) * 255);
            return Color.FromArgb(c.A, Part(r), Part(g), Part(b));
        }

        // ---- D114: the greys, for window, buttons and borders in both views ----
        public static Color Window => Light ? Color.FromArgb(242, 244, 248) : Color.FromArgb(20, 25, 34);
        public static Color Panel => Light ? Color.FromArgb(228, 232, 238) : Color.FromArgb(36, 40, 48);
        /// <summary>A step that starts a beat, and is off.</summary>
        public static Color Beat => Light ? Color.FromArgb(208, 214, 223) : Color.FromArgb(50, 56, 65);
        public static Color ButtonOff => Light ? Color.FromArgb(213, 219, 228) : Color.FromArgb(55, 60, 70);
        public static Color Border => Light ? Color.FromArgb(160, 170, 184) : Color.FromArgb(70, 80, 95);
        /// <summary>A thin line between two parts.</summary>
        public static Color Line => Light ? Color.FromArgb(168, 178, 192) : Color.FromArgb(190, 196, 206);
        /// <summary>The main action of a view: Styles, Play, Apply.</summary>
        public static readonly Color Go = Color.FromArgb(38, 92, 64);
        /// <summary>The same button while the loop plays.</summary>
        public static readonly Color Stop = Color.FromArgb(178, 34, 52);

        public static Color Text => Light ? TextDark : Color.White;
        /// <summary>A step that is off: there, but quiet.</summary>
        public static Color TextOff => Light ? Color.FromArgb(96, 102, 114) : Color.Gray;
        /// <summary>The dot on the current entry of a list or menu.</summary>
        public static Color Dot => Light ? Color.FromArgb(20, 140, 60) : Playing;
        public static Color TextQuiet => Light ? Color.FromArgb(74, 88, 108) : Color.FromArgb(159, 179, 200);
        public static readonly Color TextDark = Color.FromArgb(20, 22, 28);

        /// <summary>WCAG: normal text needs at least this contrast.</summary>
        public const double Readable = 4.5;

        /// <summary>White where it can be read, else dark (all source colours need dark).</summary>
        public static Color TextOn(Color back) => Contrast(Color.White, back) >= Readable ? Color.White : TextDark;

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
