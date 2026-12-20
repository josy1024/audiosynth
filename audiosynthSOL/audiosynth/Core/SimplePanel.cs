using System;
using System.Drawing;

namespace audiosynth.Core
{
    /// <summary>
    /// The SIMPLE view logic (#95, moved out of KeyPlayerForm.Simple.cs): the big step grid
    /// (bits, playhead, when to redraw, look), the slider values that follow the knobs and the
    /// MUTE label. Window-free, so tested; the window keeps the controls and the refresh timer.
    /// </summary>
    public static class SimplePanel
    {
        public const int StepCount = 16;

        public static readonly Color PlayheadColor = Color.FromArgb(80, 255, 120);
        public static readonly Color ActiveColor = Color.FromArgb(46, 125, 82);
        public static readonly Color InactiveColor = Color.FromArgb(42, 48, 60);
        public static readonly Color MutedColor = Color.FromArgb(225, 85, 85);

        /// <summary>The 16 on/off steps as one number, so a redraw check is one compare.</summary>
        public static int StepBits(Func<int, bool> isActive)
        {
            int bits = 0;
            for (int i = 0; i < StepCount; i++)
                if (isActive(i)) bits |= 1 << i;
            return bits;
        }

        public static bool IsActive(int bits, int index) => (bits & (1 << index)) != 0;

        /// <summary>The playhead step while the loop runs, −1 when stopped.</summary>
        public static int Playhead(bool running, int activeStep) => running ? activeStep : -1;

        /// <summary>Redraw only when a step or the playhead changed (or forced).</summary>
        public static bool NeedsRedraw(bool force, int bits, int playhead, int drawnBits, int drawnPlayhead) =>
            force || bits != drawnBits || playhead != drawnPlayhead;

        /// <summary>One big step: lime with black text under the playhead (like the main grid), green when on.</summary>
        public static (Color back, Color fore, string text) StepLook(bool active, bool playhead) => (
            playhead ? PlayheadColor : active ? ActiveColor : InactiveColor,
            playhead ? Color.Black : Color.White,
            active ? "●" : "○");

        /// <summary>Top-left of big step <paramref name="index"/>: two rows of eight.</summary>
        public static Point StepLocation(int index) => new(40 + (index % 8) * 138, 130 + (index / 8) * 138);

        /// <summary>A slider position for a knob value: rounded and kept inside the slider.</summary>
        public static int SliderValue(double knobValue, int min, int max) => Math.Clamp((int)Math.Round(knobValue), min, max);

        /// <summary>The Volume label: red "— MUTE" while MASTER is muted.</summary>
        public static (string text, Color color) VolumeLabel(string volume, bool muted) =>
            muted ? (volume + " — MUTE", MutedColor) : (volume, Color.White);
    }
}
