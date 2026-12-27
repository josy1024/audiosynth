using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>A groove for 🎲: 16 bass steps and the four drum lanes (kick, snare, hat, clap).</summary>
    public sealed record SurpriseInput(SequencerStep[] Bass, bool[][] Drums);

    /// <summary>
    /// 🎲 Surprise (D51): a variation of the style's own groove that always sounds good. The base is
    /// always the style's original pattern, so clicks never drift away. Per click the bass changes
    /// 2 – 4 steps (a note from the scale, or on / off) and each drum 1 – 3 steps. The kick on 1 and
    /// snare / clap on 2 and 4 stay when the style has them. HIGH is not touched. Window-free and
    /// seeded, so tested.
    /// </summary>
    public static class SurpriseGroove
    {
        public const int Kick = 0, Snare = 1, Hat = 2, Clap = 3;
        /// <summary>Not too full: at most this many hits per drum lane.</summary>
        public static readonly int[] MaxHits = { 6, 5, 12, 4 };
        public const int MinBassNotes = 3;

        public static SurpriseInput Vary(SurpriseInput style, IReadOnlyList<int> scale, Random random)
        {
            var bass = style.Bass.ToArray();
            var drums = style.Drums.Select(lane => lane.ToArray()).ToArray();
            VaryBass(bass, NotesToUse(style.Bass, scale), random);
            for (int lane = 0; lane < 4; lane++)
                VaryDrum(drums[lane], lane, style.Drums[lane], random);
            return new SurpriseInput(bass, drums);
        }

        /// <summary>Only the bass line (D132): 2 – 4 steps, step 1 stays.</summary>
        public static SequencerStep[] VaryLine(SequencerStep[] line, IReadOnlyList<int> scale, Random random)
        {
            var varied = line.ToArray();
            VaryBass(varied, NotesToUse(line, scale), random);
            return varied;
        }

        /// <summary>A step that keeps the groove: kick on 1, snare / clap on 2 and 4 (only when the style has it there).</summary>
        public static bool IsProtected(int lane, int step, bool[] styleLane) =>
            styleLane[step] && ((lane == Kick && step == 0) || ((lane == Snare || lane == Clap) && step is 4 or 12));

        /// <summary>Notes the bass may take: the scale over two octaves from the style's lowest note,
        /// so a new note never leaves the key (scale lock).</summary>
        public static int[] NotesToUse(SequencerStep[] bass, IReadOnlyList<int> scale)
        {
            var used = bass.Where(s => s.Active).Select(s => s.NoteOffset).ToList();
            int low = used.Count > 0 ? used.Min() : 0;
            int rootOctave = (int)Math.Floor(low / 12.0) * 12;
            var notes = new List<int>();
            foreach (int octave in new[] { rootOctave, rootOctave + 12 })
                foreach (int degree in scale) notes.Add(octave + degree);
            return notes.Distinct().OrderBy(n => n).ToArray();
        }

        /// <summary>D111: strengths for a varied lane: a style hit keeps its own, a new hit is as quiet as the
        /// style's quietest hit in this lane, so it does not stick out.</summary>
        public static double[] LevelsFor(bool[] styleLane, IReadOnlyList<double> styleLevels)
        {
            double quietest = Enumerable.Range(0, 16).Where(s => styleLane[s]).Select(s => styleLevels[s]).DefaultIfEmpty(1.0).Min();
            return Enumerable.Range(0, 16).Select(s => styleLane[s] ? styleLevels[s] : quietest).ToArray();
        }

        private static void VaryBass(SequencerStep[] bass, int[] notes, Random random)
        {
            int changes = random.Next(2, 5); // 2 – 4
            var steps = Enumerable.Range(1, 15).OrderBy(_ => random.Next()).Take(changes); // step 1 (index 0) keeps the root
            foreach (int i in steps)
            {
                var s = bass[i];
                int onCount = bass.Count(b => b.Active);
                bool turnOff = s.Active && onCount > MinBassNotes && random.Next(3) == 0;
                if (turnOff)
                    bass[i] = SequencerStep.Empty;
                else
                {
                    int note = notes[random.Next(notes.Length)];
                    if (s.Active && note == s.NoteOffset) note = notes[(Array.IndexOf(notes, note) + 1) % notes.Length];
                    bass[i] = new SequencerStep(true, note, s.Active ? s.GateLength : 0.5f, s.Accent, s.Slide);
                }
            }
        }

        private static void VaryDrum(bool[] lane, int laneIndex, bool[] styleLane, Random random)
        {
            int changes = random.Next(1, 4); // 1 – 3
            var candidates = Enumerable.Range(0, 16).Where(s => !IsProtected(laneIndex, s, styleLane)).OrderBy(_ => random.Next());
            int done = 0;
            foreach (int step in candidates)
            {
                if (done == changes) break;
                if (!lane[step] && lane.Count(x => x) >= MaxHits[laneIndex]) continue; // not too full
                lane[step] = !lane[step];
                done++;
            }
        }
    }

    /// <summary>
    /// 🎲 in ADVANCED (D132): varies the selected pattern and nothing else. The base is that pattern itself, remembered
    /// per pattern, so clicks never drift away. Any other change (a step, a style, undo) is the new base.
    /// </summary>
    public sealed class SurprisePattern
    {
        private readonly Random random;
        private readonly Dictionary<SequencerPatternChoice, (SequencerStep[] Base, SequencerStep[] Result)> last = new();

        public SurprisePattern(Random random) => this.random = random;

        /// <returns>The pattern it changed; the chain may switch A / B at any moment.</returns>
        public SequencerPatternChoice Apply(StepSequencer sequencer, IReadOnlyList<int> scale)
        {
            var choice = sequencer.CurrentPatternChoice;
            var current = sequencer.ExportPattern(choice);
            var start = last.TryGetValue(choice, out var l) && l.Result.SequenceEqual(current) ? l.Base : current;
            var result = SurpriseGroove.VaryLine(start, scale, random);
            last[choice] = (start, result);
            sequencer.ImportPattern(choice, result);
            return choice;
        }
    }
}
