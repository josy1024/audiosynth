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

        private static readonly double[] DetuneRatios = { 0.9965, 0.9988, 1.0012, 1.0035 };

        public bool IsEnabled { get; set; } = false;
        public float Volume { get; set; } = 0.45f;
        public double CutoffHz { get; set; } = 1500.0;
        public ChordProgressionType Progression { get; set; } = ChordProgressionType.MinorPad;

        public PolyChordSynth(int sampleRate = 44100)
        {
            filter = new StateVariableFilter(sampleRate) { Is24dB = false }; // Smooth 12dB pad LPF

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
            if (!IsEnabled) return;

            // Pitch chords 1 octave above the deep bass root (2x)
            double chordBaseHz = bassRootHz * 2.0 * Math.Pow(2.0, transpositionSemitones / 12.0);
            int[] intervals = GetIntervals(barIndex);

            for (int i = 0; i < 4; i++)
            {
                double freq = chordBaseHz * Math.Pow(2.0, intervals[i] / 12.0) * DetuneRatios[i];
                oscs[i].Frequency = freq;
                envs[i].Trigger();
            }
        }

        public void ReleaseAll()
        {
            for (int i = 0; i < 4; i++)
                envs[i].Release();
        }

        public void StopAll()
        {
            for (int i = 0; i < 4; i++)
                envs[i].Reset();
            filter.Reset();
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

            float sum = 0f;
            bool anyActive = false;
            for (int i = 0; i < 4; i++)
            {
                if (envs[i].State == ADSR.EnvelopeState.Idle) continue;
                anyActive = true;
                sum += oscs[i].GetNextSample() * envs[i].GetNextSample();
            }

            if (!anyActive) return 0f;

            float filtered = filter.Process(sum * 0.28f, CutoffHz, 0.8);
            return filtered * Volume;
        }
    }
}
