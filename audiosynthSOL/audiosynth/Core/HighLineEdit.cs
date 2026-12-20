using System;

namespace audiosynth.Core
{
    /// <summary>
    /// Step editing on the HIGH track (D19), on a copy of the 16-step HIGH line. Same lanes as the
    /// bass: NOTE (click = on/off, right-click = next note of the minor pentatonic, drag = ±1
    /// semitone), GATE (cycle 10 … 95 %), ACCENT (loud / normal), OCT (±12). SLIDE has no meaning
    /// for the Vox voice and leaves the line alone. Every call returns a new array.
    /// </summary>
    public static class HighLineEdit
    {
        /// <summary>A new HIGH note: two octaves above the bass root (A1 → A3).</summary>
        public const int DefaultOffset = 24;
        public const float DefaultGate = 0.8f;
        public const float NormalVelocity = 0.8f;
        public const float AccentVelocity = 1.0f;
        public const float MinGate = 0.1f, MaxGate = 0.95f;
        private static readonly int[] Pentatonic = { 0, 3, 5, 7, 10 };

        public static HighStep[] Copy(HighStep[]? line)
        {
            var copy = new HighStep[VoxVoice.StepCount];
            if (line != null) Array.Copy(line, copy, Math.Min(line.Length, copy.Length));
            return copy;
        }

        /// <summary>Click on NOTE: on/off. A new note takes the note of the nearest active step before it.</summary>
        public static HighStep[] ToggleActive(HighStep[]? line, int i)
        {
            var l = Copy(line);
            var s = l[i];
            if (s.Active) l[i] = s with { Active = false };
            else
            {
                bool fresh = s.Gate <= 0f; // never used: give it the defaults
                int offset = fresh ? NeighbourOffset(l, i) : s.NoteOffset;
                l[i] = new HighStep(true, offset, fresh ? DefaultGate : s.Gate, fresh ? NormalVelocity : s.Velocity);
            }
            return l;
        }

        /// <summary>Right-click on NOTE: next note of the minor pentatonic in the step's octave, wrapping.</summary>
        public static HighStep[] CycleNote(HighStep[]? line, int i)
        {
            var l = Copy(line);
            var s = Ensure(l[i], l, i);
            int octave = (int)Math.Floor(s.NoteOffset / 12.0) * 12;
            int within = s.NoteOffset - octave;
            int next = Pentatonic[0];
            foreach (var p in Pentatonic) if (p > within) { next = p; break; }
            l[i] = s with { NoteOffset = octave + next };
            return l;
        }

        /// <summary>Drag on NOTE: one semitone up or down (−24 … +48).</summary>
        public static HighStep[] NudgeNote(HighStep[]? line, int i, int dir)
        {
            var l = Copy(line);
            var s = Ensure(l[i], l, i);
            l[i] = s with { NoteOffset = Math.Clamp(s.NoteOffset + Math.Sign(dir), HighLoopRecorder.MinOffset, HighLoopRecorder.MaxOffset) };
            return l;
        }

        /// <summary>GATE: up by 10 % (wraps to the shortest after the longest) or down.</summary>
        public static HighStep[] CycleGate(HighStep[]? line, int i, int dir)
        {
            var l = Copy(line);
            var s = l[i];
            if (!s.Active) return l;
            float g = s.Gate;
            float next = dir >= 0
                ? (g >= MaxGate - 0.001f ? MinGate : Math.Min(g + 0.1f, MaxGate))
                : (g <= MinGate + 0.001f ? MaxGate : Math.Max(g - 0.1f, MinGate));
            l[i] = s with { Gate = next };
            return l;
        }

        /// <summary>ACCENT: loud or normal; on = true sets it, null toggles.</summary>
        public static HighStep[] SetAccent(HighStep[]? line, int i, bool? on = null)
        {
            var l = Copy(line);
            var s = l[i];
            if (!s.Active) return l;
            bool accent = on ?? !IsAccent(s);
            l[i] = s with { Velocity = accent ? AccentVelocity : NormalVelocity };
            return l;
        }

        /// <summary>OCT: one octave up or down, inside −24 … +48.</summary>
        public static HighStep[] ShiftOctave(HighStep[]? line, int i, int dir)
        {
            var l = Copy(line);
            var s = l[i];
            if (!s.Active) return l;
            int to = s.NoteOffset + 12 * Math.Sign(dir);
            if (to >= HighLoopRecorder.MinOffset && to <= HighLoopRecorder.MaxOffset) l[i] = s with { NoteOffset = to };
            return l;
        }

        public static bool IsAccent(HighStep s) => s.Velocity >= AccentVelocity - 0.001f;

        private static HighStep Ensure(HighStep s, HighStep[] l, int i) =>
            s.Active ? s : new HighStep(true, s.Gate > 0 ? s.NoteOffset : NeighbourOffset(l, i), s.Gate > 0 ? s.Gate : DefaultGate, s.Velocity > 0 ? s.Velocity : NormalVelocity);

        private static int NeighbourOffset(HighStep[] l, int i)
        {
            for (int k = 1; k < l.Length; k++)
            {
                var s = l[(i - k + l.Length) % l.Length];
                if (s.Active) return s.NoteOffset;
            }
            return DefaultOffset;
        }
    }
}
