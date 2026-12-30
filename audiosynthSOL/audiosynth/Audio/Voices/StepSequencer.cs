using System;

namespace audiosynth
{
    public struct SequencerStep
    {
        public const float MinGate = 0.1f;
        public const float MaxGate = 0.95f;

        public bool Active;
        public int NoteOffset; // In semitones from root
        public float GateLength; // 0.1f to 0.95f of step duration
        /// <summary>Louder, brighter, squelchier (v0.3.0).</summary>
        public bool Accent;
        /// <summary>Tie into the next step and glide to its pitch without retriggering (v0.3.0).</summary>
        public bool Slide;
        /// <summary>-1, 0 or +1 octave on top of <see cref="NoteOffset"/> (v0.3.0).</summary>
        public int Octave;

        public SequencerStep(bool active, int noteOffset, float gateLength = 0.65f, bool accent = false, bool slide = false, int octave = 0)
        {
            Active = active;
            NoteOffset = noteOffset;
            GateLength = gateLength;
            Accent = accent;
            Slide = slide;
            Octave = Math.Clamp(octave, -1, 1);
        }

        /// <summary>Semitones from the root, octave included (transposition not included).</summary>
        public readonly int TotalSemitones => NoteOffset + 12 * Octave;

        /// <summary>An empty step: off, root note, default gate.</summary>
        public static SequencerStep Empty => new SequencerStep(false, 0, 0.65f);
    }

    public enum SequencerPatternChoice
    {
        PatternA,
        PatternB
    }

    public enum ArrangementMode
    {
        Manual = 0,
        ChainAB = 1,
        ChainAABB = 2,
        TwelveBarBlues = 3
    }

    /// <summary>
    /// Sample-accurate 16-step sequencer with dual patterns (A/B), real-time global transposition,
    /// swing, and per-step accent / slide / octave / gate (acid core, v0.3.0).
    /// </summary>
    public class StepSequencer
    {
        public const double MinBpm = 60.0;
        public const double MaxBpm = 200.0;
        public const double MinSwing = 0.50;
        public const double MaxSwing = 0.75;

        private readonly MonoBassVoice bassVoice;
        private readonly int sampleRate;

        private readonly SequencerStep[] patternA = new SequencerStep[16];
        private readonly SequencerStep[] patternB = new SequencerStep[16];

        // Written by the audio thread, read by the UI timer
        private volatile int currentStep = -1;
        private long sampleCounter = 0;
        private long stepSampleLength = 0;
        private long currentStepDuration = 0;
        private long gateSamplesRemaining = 0;
        private bool isGateOpen = false;
        private bool tieIntoNextStep = false;
        private double swing = MinSwing;
        private int patternVersion = 0;

        public bool IsRunning { get; set; } = false;
        public double BPM { get; set; } = 125.0;
        public double BaseRootFrequency { get; set; } = 55.0; // A1 (55 Hz)
        public int TranspositionSemitones { get; set; } = 0; // Global pitch offset (e.g. +5 semitones)
        public SequencerPatternChoice CurrentPatternChoice { get; set; } = SequencerPatternChoice.PatternA;
        public ArrangementMode Arrangement { get; set; } = ArrangementMode.Manual;

        /// <summary>
        /// Jazz swing (D89): SWING delays every second 8th instead of every second 16th, 67 % = triplet feel.
        /// A change takes effect on the next beat, so the beats never move.
        /// </summary>
        public bool SwingEighths { get; set; }
        private bool beatEighths;        // what the running beat uses
        private double beatSwing = MinSwing;

        /// <summary>
        /// 0.50 = straight, 0.75 = hard shuffle. Every second 16th starts at 2 × swing of a step;
        /// a pair of steps always lasts two steps, so bars stay the same length.
        /// </summary>
        public double Swing
        {
            get => swing;
            set => swing = double.IsFinite(value) ? Math.Clamp(value, MinSwing, MaxSwing) : MinSwing;
        }

        /// <summary>
        /// A live note is held on the bass lane: the sequencer leaves the bass voice alone
        /// (loop pedal D13). Set by the audio thread only.
        /// </summary>
        public bool LiveNoteHeld { get; set; }

        private int barCount = 0;

        public int CurrentStepIndex => currentStep;

        /// <summary>Bars since start (0 = first bar). Audio thread.</summary>
        public int BarCount => barCount;

        /// <summary>Position in steps, e.g. 3.4 = 40 % into step 4 (index 3). Audio thread only.</summary>
        public double CurrentStepPosition =>
            currentStep < 0 ? 0.0 : currentStep + Math.Clamp(sampleCounter / (double)Math.Max(1, currentStepDuration), 0.0, 0.999);

        /// <summary>Nominal (unswung) length of a 16th note in samples.</summary>
        public long StepSampleLength => stepSampleLength;

        private int arrangementVersion = 0;

        /// <summary>Increases whenever the arrangement switches pattern or transposition. Read by the UI timer.</summary>
        public int ArrangementVersion => System.Threading.Volatile.Read(ref arrangementVersion);

        /// <summary>Increases whenever a pattern is changed (steps edited, recorded, imported). Read by the UI timer.</summary>
        public int PatternVersion => System.Threading.Volatile.Read(ref patternVersion);

        /// <summary>Raised on the audio thread. Only for audio-side listeners (drums, chords), never for UI code.</summary>
        public event Action<int>? StepTriggered;
        /// <summary>Raised on the audio thread. Only for audio-side listeners (drums, chords), never for UI code.</summary>
        public event Action<int>? BarStarted;

        public StepSequencer(MonoBassVoice bassVoice, int sampleRate = 44100)
        {
            this.bassVoice = bassVoice;
            this.sampleRate = sampleRate;
            InitializeDefaultPatterns();
            RecalculateStepLength();
        }

        private void InitializeDefaultPatterns()
        {
            // Pattern A: Classic Acid / Bass groove (Root A1)
            int[] offsetsA = { 0, 0, 12, 0, 3, 0, 7, 10, 0, 0, 12, 0, 3, 5, 7, 0 };
            bool[] activeA = { true, true, true, false, true, false, true, true, true, true, true, false, true, true, true, false };
            for (int i = 0; i < 16; i++)
            {
                patternA[i] = new SequencerStep(activeA[i], offsetsA[i], 0.65f);
            }

            // Pattern B: Bouncy syncopated Funk/Techno groove
            int[] offsetsB = { 0, 12, 0, 10, 12, 0, 7, 0, 0, 12, 10, 0, 5, 7, 8, 7 };
            bool[] activeB = { true, true, false, true, true, false, true, false, true, true, true, false, true, true, true, true };
            for (int i = 0; i < 16; i++)
            {
                patternB[i] = new SequencerStep(activeB[i], offsetsB[i], 0.55f);
            }
        }

        public void RecalculateStepLength()
        {
            // 1 sixteenth note = (60 / (BPM * 4)) seconds
            double secondsPerStep = 60.0 / (Math.Clamp(BPM, 30.0, 400.0) * 4.0);
            stepSampleLength = Math.Max(2, (long)(secondsPerStep * sampleRate));
        }

        /// <summary>Length of step <paramref name="stepIndex"/> with swing: even steps get 2 × swing, odd steps the rest of the pair.</summary>
        public static long SwungStepLength(int stepIndex, long nominalLength, double swing)
        {
            long pair = nominalLength * 2;
            long first = (long)Math.Round(pair * Math.Clamp(swing, MinSwing, MaxSwing));
            return (stepIndex % 2 == 0) ? first : pair - first;
        }

        /// <summary>D89: length of a step when the 8ths swing. The first 8th of a beat gets
        /// <paramref name="swing"/> of the beat, the second the rest; the two 16ths inside share it evenly.</summary>
        public static long SwungEighthStepLength(int stepIndex, long nominalLength, double swing)
        {
            long beat = nominalLength * 4;
            long first = (long)Math.Round(beat * Math.Clamp(swing, MinSwing, MaxSwing));
            long eighth = (stepIndex % 4 < 2) ? first : beat - first;
            return (stepIndex % 2 == 0) ? eighth / 2 : eighth - eighth / 2;
        }

        private SequencerStep[] Pattern(SequencerPatternChoice choice) =>
            choice == SequencerPatternChoice.PatternA ? patternA : patternB;

        private SequencerStep[] CurrentPattern => Pattern(CurrentPatternChoice);

        private void Changed() => System.Threading.Interlocked.Increment(ref patternVersion);

        public SequencerStep GetStep(int stepIndex) =>
            stepIndex is >= 0 and < 16 ? CurrentPattern[stepIndex] : default;

        public SequencerStep GetStep(SequencerPatternChoice choice, int stepIndex) =>
            stepIndex is >= 0 and < 16 ? Pattern(choice)[stepIndex] : default;

        /// <summary>Replace one step of a pattern (loop recorder, audio thread).</summary>
        public void SetStep(SequencerPatternChoice choice, int stepIndex, SequencerStep step)
        {
            if (stepIndex is < 0 or >= 16) return;
            Pattern(choice)[stepIndex] = step;
            Changed();
        }

        public bool IsStepActive(int stepIndex) => GetStep(stepIndex).Active;

        public void ToggleStepActive(int stepIndex)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            var pattern = CurrentPattern;
            pattern[stepIndex].Active = !pattern[stepIndex].Active;
            Changed();
        }

        public int GetStepNoteOffset(int stepIndex) => GetStep(stepIndex).NoteOffset;

        public void CycleStepNote(int stepIndex)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            var pattern = CurrentPattern;
            // Cycle common bass intervals: 0 (root), 3 (min 3rd), 5 (4th), 7 (5th), 10 (min 7th), 12 (octave)
            int[] scales = { 0, 3, 5, 7, 10, 12 };
            int current = pattern[stepIndex].NoteOffset;
            int nextIdx = 0;
            for (int i = 0; i < scales.Length; i++)
            {
                if (scales[i] == current)
                {
                    nextIdx = (i + 1) % scales.Length;
                    break;
                }
            }
            pattern[stepIndex].NoteOffset = scales[nextIdx];
            Changed();
        }

        /// <summary>GATE lane: +0.1 (wraps 0.95 → 0.1) or -0.1 (wraps 0.1 → 0.95).</summary>
        public void CycleStepGate(int stepIndex, int direction)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            var pattern = CurrentPattern;
            float g = pattern[stepIndex].GateLength;
            float next;
            if (direction >= 0)
                next = g >= SequencerStep.MaxGate - 0.001f ? SequencerStep.MinGate : Math.Min(g + 0.1f, SequencerStep.MaxGate);
            else
                next = g <= SequencerStep.MinGate + 0.001f ? SequencerStep.MaxGate : Math.Max(g - 0.1f, SequencerStep.MinGate);
            pattern[stepIndex].GateLength = MathF.Round(next, 2);
            Changed();
        }

        /// <summary>Mouse wheel / right-drag in the NOTE lane: one semitone up or down (−24 … +36).</summary>
        public void NudgeStepNote(int stepIndex, int direction)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            var pattern = CurrentPattern;
            pattern[stepIndex].NoteOffset = Math.Clamp(pattern[stepIndex].NoteOffset + Math.Sign(direction), -24, 36);
            Changed();
        }

        /// <summary>Mouse wheel / right-drag in the GATE lane: ±0.1, stops at 0.1 and 0.95 (no wrap).</summary>
        public void NudgeStepGate(int stepIndex, int direction)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            var pattern = CurrentPattern;
            float g = pattern[stepIndex].GateLength + 0.1f * Math.Sign(direction);
            pattern[stepIndex].GateLength = MathF.Round(Math.Clamp(g, SequencerStep.MinGate, SequencerStep.MaxGate), 2);
            Changed();
        }

        public void SetStepAccent(int stepIndex, bool on)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            CurrentPattern[stepIndex].Accent = on;
            Changed();
        }

        public void SetStepSlide(int stepIndex, bool on)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            CurrentPattern[stepIndex].Slide = on;
            Changed();
        }

        public void ToggleStepAccent(int stepIndex)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            CurrentPattern[stepIndex].Accent = !CurrentPattern[stepIndex].Accent;
            Changed();
        }

        public void ToggleStepSlide(int stepIndex)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            CurrentPattern[stepIndex].Slide = !CurrentPattern[stepIndex].Slide;
            Changed();
        }

        /// <summary>OCT lane: up (-1 → 0 → +1) or down; stops at the ends.</summary>
        public void CycleStepOctave(int stepIndex, int direction)
        {
            if (stepIndex < 0 || stepIndex >= 16) return;
            var pattern = CurrentPattern;
            pattern[stepIndex].Octave = Math.Clamp(pattern[stepIndex].Octave + Math.Sign(direction), -1, 1);
            Changed();
        }

        public void ApplyCustomPitchSequence(string csvOffsets)
        {
            if (string.IsNullOrWhiteSpace(csvOffsets)) return;

            var parts = csvOffsets.Split(new[] { ',', ';', ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var offsets = new System.Collections.Generic.List<int>();
            foreach (var p in parts)
            {
                if (int.TryParse(p.Trim(), out int val))
                {
                    offsets.Add(val);
                }
            }

            if (offsets.Count == 0) return;

            var pattern = CurrentPattern;
            for (int i = 0; i < 16; i++)
            {
                pattern[i].NoteOffset = offsets[i % offsets.Count];
            }
            Changed();
        }

        public void Start()
        {
            RecalculateStepLength();
            currentStepDuration = stepSampleLength;
            sampleCounter = currentStepDuration; // Force immediate trigger on first sample
            currentStep = -1;
            barCount = 0;
            tieIntoNextStep = false;
            IsRunning = true;
        }

        public SequencerStep[] ExportPattern(SequencerPatternChoice choice)
        {
            var copy = new SequencerStep[16];
            Array.Copy(Pattern(choice), copy, 16);
            return copy;
        }

        public void ImportPattern(SequencerPatternChoice choice, SequencerStep[]? steps)
        {
            if (steps == null || steps.Length != 16) return;
            Array.Copy(steps, Pattern(choice), 16);
            Changed();
        }

        /// <summary>D137: the other pattern becomes a copy of this one, with every accent, slide, octave and gate.</summary>
        public void CopyPattern(SequencerPatternChoice from) => ImportPattern(
            from == SequencerPatternChoice.PatternA ? SequencerPatternChoice.PatternB : SequencerPatternChoice.PatternA, ExportPattern(from));

        /// <summary>Empty a pattern: every step off, root note, default gate, no accent/slide/octave.</summary>
        public void ClearPattern(SequencerPatternChoice choice)
        {
            var p = Pattern(choice);
            for (int i = 0; i < 16; i++) p[i] = SequencerStep.Empty;
            Changed();
        }

        public void Stop()
        {
            IsRunning = false;
            if (isGateOpen)
            {
                if (!LiveNoteHeld) bassVoice.NoteOff();
                isGateOpen = false;
            }
            tieIntoNextStep = false;
            currentStep = -1;
            barCount = 0;
        }

        public double StepFrequency(SequencerStep step) =>
            BaseRootFrequency * Math.Pow(2.0, (step.TotalSemitones + TranspositionSemitones) / 12.0);

        /// <summary>
        /// Advances sequencer timing by 1 sample. Should be called per sample from the audio thread.
        /// </summary>
        public void AdvanceSample()
        {
            if (!IsRunning) return;

            if (LiveNoteHeld)
            {
                // The player owns the voice: forget our gate so we never cut their note off
                isGateOpen = false;
                tieIntoNextStep = false;
            }

            // Handle gate-off for active note
            if (isGateOpen && !tieIntoNextStep)
            {
                gateSamplesRemaining--;
                if (gateSamplesRemaining <= 0)
                {
                    bassVoice.NoteOff();
                    isGateOpen = false;
                }
            }

            sampleCounter++;
            if (sampleCounter >= currentStepDuration)
            {
                sampleCounter = 0;
                bool wrappedToBarStart = (currentStep == 15);
                bool firstBarStart = (currentStep < 0);
                int nextStep = (currentStep + 1) % 16;
                if (nextStep % 4 == 0) { beatEighths = SwingEighths; beatSwing = swing; }
                currentStepDuration = beatEighths
                    ? SwungEighthStepLength(nextStep, stepSampleLength, beatSwing)
                    : SwungStepLength(nextStep, stepSampleLength, swing);
                currentStep = nextStep;

                if (wrappedToBarStart || firstBarStart)
                {
                    if (wrappedToBarStart)
                    {
                        barCount++;
                        ApplyArrangementForBar(barCount);
                    }
                    BarStarted?.Invoke(barCount);
                }

                // Fire event for drums & co.
                StepTriggered?.Invoke(currentStep);

                TriggerBassStep();
            }
        }

        private void TriggerBassStep()
        {
            var pattern = CurrentPattern;
            var step = pattern[currentStep];
            bool tiedFromPrevious = tieIntoNextStep && isGateOpen;
            tieIntoNextStep = false;

            if (LiveNoteHeld) return;

            if (!step.Active)
            {
                if (tiedFromPrevious)
                {
                    // The next step was switched off after the slide was set: end the held note now
                    bassVoice.NoteOff();
                    isGateOpen = false;
                }
                return;
            }

            double stepFreq = StepFrequency(step);
            bassVoice.MarkSource(live: false);
            if (tiedFromPrevious)
                bassVoice.GlideTo(stepFreq);
            else
                bassVoice.NoteOn(stepFreq, 1.0f, step.Accent);
            isGateOpen = true;

            if (step.Slide)
            {
                var next = pattern[(currentStep + 1) % 16];
                if (next.Active)
                {
                    tieIntoNextStep = true; // gate held to the end of the step, the next one glides
                }
                else
                {
                    gateSamplesRemaining = currentStepDuration; // a slide into a rest holds the full step
                }
            }
            else
            {
                gateSamplesRemaining = Math.Max(1, (long)(stepSampleLength * step.GateLength));
            }
        }

        private void ApplyArrangementForBar(int bar)
        {
            switch (Arrangement)
            {
                case ArrangementMode.ChainAB:
                    CurrentPatternChoice = (bar % 2 == 0) ? SequencerPatternChoice.PatternA : SequencerPatternChoice.PatternB;
                    System.Threading.Interlocked.Increment(ref arrangementVersion);
                    break;

                case ArrangementMode.ChainAABB:
                    CurrentPatternChoice = ((bar / 2) % 2 == 0) ? SequencerPatternChoice.PatternA : SequencerPatternChoice.PatternB;
                    System.Threading.Interlocked.Increment(ref arrangementVersion);
                    break;

                case ArrangementMode.TwelveBarBlues:
                    int b = bar % 8;
                    TranspositionSemitones = b switch
                    {
                        4 or 5 => 5, // 4th
                        6 => 7,      // 5th
                        7 => 5,      // 4th turnaround
                        _ => 0       // Root
                    };
                    CurrentPatternChoice = (b == 6 || b == 7) ? SequencerPatternChoice.PatternB : SequencerPatternChoice.PatternA;
                    System.Threading.Interlocked.Increment(ref arrangementVersion);
                    break;

                case ArrangementMode.Manual:
                default:
                    break;
            }
        }
    }
}
