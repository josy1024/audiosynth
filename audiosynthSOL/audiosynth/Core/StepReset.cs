using System;

namespace audiosynth.Core
{
    /// <summary>
    /// Long press on a lane or track button (D93): what "reset" means per lane, on a copy of the 16 steps.
    /// NOTE empties the steps; the other lanes go back to their start value and keep the notes.
    /// </summary>
    public static class StepReset
    {
        public const string DrumsTip = "Drums on the 16 steps. Hold 1 s = empty all drums.";
        public const string BassTip = "Bass on the 16 steps. Hold 1 s = empty this bass pattern (A or B).";

        public static string LaneName(StepLane lane) => lane == StepLane.Octave ? "OCT" : lane.ToString().ToUpperInvariant();

        public static string LaneTip(StepLane lane) => lane == StepLane.Note
            ? "Steps edit the notes. Hold 1 s = remove all notes."
            : $"Steps edit {LaneName(lane)}. Hold 1 s = reset {LaneName(lane)} on all 16 steps, the notes stay.";

        /// <summary>One lane of a bass pattern back to its start value.</summary>
        public static SequencerStep[] Lane(SequencerStep[] steps, StepLane lane)
        {
            var copy = (SequencerStep[])steps.Clone();
            for (int i = 0; i < copy.Length; i++)
            {
                switch (lane)
                {
                    case StepLane.Note: copy[i].Active = false; copy[i].NoteOffset = SequencerStep.Empty.NoteOffset; break;
                    case StepLane.Gate: copy[i].GateLength = SequencerStep.Empty.GateLength; break;
                    case StepLane.Accent: copy[i].Accent = false; break;
                    case StepLane.Slide: copy[i].Slide = false; break;
                    case StepLane.Octave: copy[i].Octave = 0; break;
                }
            }
            return copy;
        }

        /// <summary>One lane of the HIGH line back to its start value. NOTE empties the line (gate and accent
        /// of an empty HIGH step mean nothing); OCT keeps the note name; HIGH has no slide.</summary>
        public static HighStep[]? Lane(HighStep[]? line, StepLane lane)
        {
            if (line == null || lane == StepLane.Note) return null;
            var copy = HighLineEdit.Copy(line);
            for (int i = 0; i < copy.Length; i++)
            {
                var s = copy[i];
                if (!s.Active) continue;
                copy[i] = lane switch
                {
                    StepLane.Gate => s with { Gate = HighLineEdit.DefaultGate },
                    StepLane.Accent => s with { Velocity = HighLineEdit.NormalVelocity },
                    StepLane.Octave => s with { NoteOffset = HighLineEdit.DefaultOffset + (s.NoteOffset % 12 + 12) % 12 },
                    _ => s,
                };
            }
            return copy;
        }
    }
}
