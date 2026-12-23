using System;

namespace audiosynth.Core
{
    /// <summary>
    /// The HIGH track panel logic (#95, moved out of KeyPlayerForm.HighTrack.cs): which edit a click
    /// or drag on a step makes per lane, the step labels, the preview pitch, and the Vox knobs ↔ settings
    /// mapping. Window-free, so tested; the window keeps the controls and engine calls.
    /// </summary>
    public static class HighTrackPanel
    {
        private static readonly string[] NoteNames = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };
        private static readonly string[] HarmonyNames = { "Unison", "+3rd", "+5th", "Triad" };

        /// <summary>The HIGH line follows the BASS | HIGH | DRUMS switch: HIGH only when the drums aren't shown.</summary>
        public static bool IsHighShown(bool isHighTrack, bool isDrumStepMode) => isHighTrack && !isDrumStepMode;

        /// <summary>Click on step <paramref name="index"/> in <paramref name="lane"/>: left or right button.</summary>
        public static HighStep[]? Click(HighStep[]? line, StepLane lane, int index, bool left) => lane switch
        {
            StepLane.Note => left ? HighLineEdit.ToggleActive(line, index) : HighLineEdit.CycleNote(line, index),
            StepLane.Gate => HighLineEdit.CycleGate(line, index, left ? +1 : -1),
            StepLane.Accent => HighLineEdit.SetAccent(line, index),
            StepLane.Octave => HighLineEdit.ShiftOctave(line, index, left ? +1 : -1),
            _ => line, // SLIDE: the Vox voice does not slide
        };

        /// <summary>Drag on a step: one notch up (+1) or down (−1) in the lane.</summary>
        public static HighStep[]? Drag(HighStep[]? line, StepLane lane, int index, int dir) => lane switch
        {
            StepLane.Note => HighLineEdit.NudgeNote(line, index, dir),
            StepLane.Gate => HighLineEdit.CycleGate(line, index, dir),
            StepLane.Accent => HighLineEdit.SetAccent(line, index, dir > 0),
            StepLane.Octave => HighLineEdit.ShiftOctave(line, index, dir),
            _ => line,
        };

        /// <summary>A left click that switched a NOTE step on plays a short taste of it.</summary>
        public static bool PlaysPreview(StepLane lane, bool left, HighStep[]? line, int index) =>
            left && lane == StepLane.Note && line != null && line[index].Active;

        /// <summary>Pitch of a HIGH step: the bass root plus the step offset and the transposition.</summary>
        public static double StepHz(double rootHz, int noteOffset, int transposeSemitones) =>
            rootHz * Math.Pow(2.0, (noteOffset + transposeSemitones) / 12.0);

        /// <summary>Note name of an offset from the root A1 (MIDI 33), e.g. 24 → "A3".</summary>
        public static string NoteName(int offset, int transposeSemitones)
        {
            int midi = Math.Clamp(33 + offset + transposeSemitones, 0, 127);
            return $"{NoteNames[midi % 12]}{midi / 12 - 1}";
        }

        /// <summary>The second line of a step button: what the selected lane holds for this step.</summary>
        public static string StepValue(HighStep s, StepLane lane, int transposeSemitones) => !s.Active ? "·" : lane switch
        {
            StepLane.Gate => $"{s.Gate * 100:0}%",
            StepLane.Accent => HighLineEdit.IsAccent(s) ? "A" : "·",
            StepLane.Slide => "–",
            StepLane.Octave => $"{(int)Math.Floor(s.NoteOffset / 12.0):+0;-0;0}",
            _ => NoteName(s.NoteOffset, transposeSemitones),
        };

        public static VoxHarmony NextHarmony(VoxHarmony harmony) => (VoxHarmony)(((int)harmony + 1) % 4);

        public static string HarmonyName(VoxHarmony harmony) => HarmonyNames[(int)harmony];

        /// <summary>D91: which knobs do something for this sound. An E-Piano note has no vowel and starts by itself.</summary>
        public static bool UsesVowelAndAttack(VoxTone tone) => tone != VoxTone.EPiano;

        /// <summary>Title of box 1 on the HIGH track.</summary>
        public static string BoxTitle(VoxTone tone) => tone == VoxTone.EPiano ? "1. HIGH E-Piano" : "1. HIGH Vox";

        /// <summary>Vox settings from the knobs (VOWEL, VIBRATO, BRIGHTNESS in %, ATTACK, RELEASE in ms); harmony stays.</summary>
        public static VoxSettings FromKnobs(VoxSettings current, float vowelPercent, float vibratoPercent,
            float brightnessPercent, float attackMs, float releaseMs) => current with
        {
            Vowel = vowelPercent / 100f,
            Vibrato = vibratoPercent / 100f,
            Brightness = brightnessPercent / 100f,
            AttackMs = attackMs,
            ReleaseMs = releaseMs,
        };

        /// <summary>Knob values for the Vox settings, the reverse of <see cref="FromKnobs"/>.</summary>
        public static (float vowel, float vibrato, float brightness, float attackMs, float releaseMs) ToKnobs(VoxSettings s) =>
            (s.Vowel * 100f, s.Vibrato * 100f, s.Brightness * 100f, s.AttackMs, s.ReleaseMs);

        /// <summary>VOX VOL knob to the voice volume; right-click (bypass) = mute.</summary>
        public static float Volume(float knobPercent, bool bypassed) => bypassed ? 0f : knobPercent / 100f;
    }
}
