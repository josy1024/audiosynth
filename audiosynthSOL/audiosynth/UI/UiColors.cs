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
        public static readonly Color ButtonOff = Color.FromArgb(55, 60, 70);
    }
}
