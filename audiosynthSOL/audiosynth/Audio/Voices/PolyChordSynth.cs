using System;

namespace audiosynth
{
    public enum ChordProgressionType
    {
        MinorPad = 0,
        AcidFifths = 1,
        Deep7th = 2,
        OctaveUnison = 3
    }

    /// <summary>Chord sound (D87): the held saw pad, or the struck E-Piano.</summary>
    public enum ChordSound
    {
        Pad = 0,
        EPiano = 1
    }

    /// <summary>When the chord plays inside the bar (D88). Held = once per bar and it stays, as before.</summary>
    public enum ChordRhythm
    {
        Held = 0,
        Charleston = 1,
        Offbeats = 2,
        Quarters = 3
    }

    /// <summary>
    /// 4-voice polyphonic chord / pad synthesizer layer.
    /// Automatically follows sequencer transposition and bar progression
    /// to layer warm chords behind the monophonic bassline.
    /// </summary>
    public class PolyChordSynth
    {
        private readonly PolyBlepOscillator[] oscs = new PolyBlepOscillator[4];
        private readonly ADSR[] envs = new ADSR[4];
        private readonly StateVariableFilter filter;
        private readonly EPianoVoice piano;
        private const float PianoGain = 0.21f; // about as loud as the pad
        private int bar;
        private long gateSamples; // samples until the running hit is let go, 0 = no gate

        private static readonly double[] DetuneRatios = { 0.9965, 0.9988, 1.0012, 1.0035 };

        public bool IsEnabled { get; set; } = false;
        public float Volume { get; set; } = 0.45f;
        public double CutoffHz { get; set; } = 1500.0;
        public ChordProgressionType Progression { get; set; } = ChordProgressionType.MinorPad;
        public ChordSound Sound { get; set; } = ChordSound.Pad;
        public ChordRhythm Rhythm { get; set; } = ChordRhythm.Held;

        /// <summary>One chord hit inside the bar: on which step, how many steps long, how hard.</summary>
        public readonly record struct Hit(int Step, double Steps, double Velocity);

        private static readonly Hit[] NoHits = Array.Empty<Hit>();
        private static readonly Hit[] CharlestonHits = { new(0, 5.0, 1.0), new(6, 1.5, 0.8) };
        private static readonly Hit[] OffbeatHits = { new(2, 1.5, 0.85), new(6, 1.5, 0.85), new(10, 1.5, 0.85), new(14, 1.5, 0.85) };
        private static readonly Hit[] QuarterHits = { new(0, 3.0, 0.9), new(4, 3.0, 0.75), new(8, 3.0, 0.85), new(12, 3.0, 0.75) };

        /// <summary>The hits of a rhythm; empty for Held, which plays with the bar.</summary>
        public static Hit[] Hits(ChordRhythm rhythm) => rhythm switch
        {
            ChordRhythm.Charleston => CharlestonHits,
            ChordRhythm.Offbeats => OffbeatHits,
            ChordRhythm.Quarters => QuarterHits,
            _ => NoHits,
        };

        public PolyChordSynth(int sampleRate = 44100)
        {
            filter = new StateVariableFilter(sampleRate) { Is24dB = false }; // Smooth 12dB pad LPF
            piano = new EPianoVoice(sampleRate);

            for (int i = 0; i < 4; i++)
            {
                oscs[i] = new PolyBlepOscillator(sampleRate)
                {
                    Waveform = WaveType.Saw,
                    UsePolyBlep = true
                };
                envs[i] = new ADSR(sampleRate, attackTime: 0.06f, decayTime: 0.45f, sustainLevel: 0.60f, releaseTime: 0.40f, startActive: false);
            }
        }

        public void TriggerProgressionChord(double bassRootHz, int transpositionSemitones, int barIndex)
        {
            bar = barIndex;
            if (!IsEnabled || Rhythm != ChordRhythm.Held) return;
            gateSamples = 0;
            Play(bassRootHz, transpositionSemitones, 1.0);
        }

        /// <summary>Every sequencer step: plays the hits of the picked rhythm (D88). Held does nothing here.</summary>
        public void TriggerStep(int step, double bassRootHz, int transpositionSemitones, long stepSamples)
        {
            if (!IsEnabled) return;
            foreach (var hit in Hits(Rhythm))
            {
                if (hit.Step != step) continue;
                Play(bassRootHz, transpositionSemitones, hit.Velocity);
                gateSamples = Math.Max(1, (long)(hit.Steps * stepSamples));
            }
        }

        private void Play(double bassRootHz, int transpositionSemitones, double velocity)
        {
            // Pitch chords 1 octave above the deep bass root (2x)
            double chordBaseHz = bassRootHz * 2.0 * Math.Pow(2.0, transpositionSemitones / 12.0);
            int[] intervals = GetIntervals(bar);

            if (Sound == ChordSound.EPiano)
            {
                ReleasePad(); // a pad from before the switch fades out
                for (int i = 0; i < 4; i++) piano.SetNote(i, chordBaseHz * Math.Pow(2.0, intervals[i] / 12.0));
                piano.Strike(velocity);
                return;
            }
            piano.Release();
            for (int i = 0; i < 4; i++)
            {
                double freq = chordBaseHz * Math.Pow(2.0, intervals[i] / 12.0) * DetuneRatios[i];
                oscs[i].Frequency = freq;
                envs[i].Trigger();
            }
        }

        public void ReleaseAll()
        {
            ReleasePad();
            piano.Release();
        }

        private void ReleasePad()
        {
            for (int i = 0; i < 4; i++)
                envs[i].Release();
        }

        public void StopAll()
        {
            for (int i = 0; i < 4; i++)
                envs[i].Reset();
            filter.Reset();
            piano.Reset();
            gateSamples = 0;
        }

        private int[] GetIntervals(int barIndex)
        {
            int bar = ((barIndex % 4) + 4) % 4;
            switch (Progression)
            {
                case ChordProgressionType.AcidFifths:
                    return new[] { 0, 7, 12, 19 };

                case ChordProgressionType.Deep7th:
                    return bar switch
                    {
                        1 => new[] { -4, 0, 3, 7 },   // VI maj7-ish
                        2 => new[] { 5, 8, 12, 15 },  // iv7
                        3 => new[] { -2, 2, 5, 10 },  // VII
                        _ => new[] { 0, 3, 7, 10 }    // i7
                    };

                case ChordProgressionType.OctaveUnison:
                    return new[] { 0, 12, 0, 12 };

                case ChordProgressionType.MinorPad:
                default:
                    return bar switch
                    {
                        1 => new[] { -4, 0, 3, 7 },   // VI
                        2 => new[] { 3, 7, 10, 15 },  // III
                        3 => new[] { -2, 2, 5, 10 },  // VII
                        _ => new[] { 0, 3, 7, 12 }    // i
                    };
            }
        }

        public float GetNextSample()
        {
            if (!IsEnabled) return 0f;
            if (gateSamples > 0 && --gateSamples == 0) ReleaseAll();
            float struck = piano.IsActive ? piano.GetNextSample() * PianoGain * Volume : 0f;

            float sum = 0f;
            bool anyActive = false;
            for (int i = 0; i < 4; i++)
            {
                if (envs[i].State == ADSR.EnvelopeState.Idle) continue;
                anyActive = true;
                sum += oscs[i].GetNextSample() * envs[i].GetNextSample();
            }

            if (!anyActive) return struck;

            float filtered = filter.Process(sum * 0.28f, CutoffHz, 0.8);
            return filtered * Volume + struck;
        }
    }
}
