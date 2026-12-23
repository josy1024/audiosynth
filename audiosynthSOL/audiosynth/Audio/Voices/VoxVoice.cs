using System;
using System.Threading;

namespace audiosynth
{
    /// <summary>Extra voices a HIGH note sings (loop-pedal spec Q3 proposal, the recipe enum).</summary>
    public enum VoxHarmony { Unison, Third, Fifth, Triad }

    /// <summary>The HIGH voice's tone: the formant "Vox" choir, a plain sine / triangle ("pling"), or the E-Piano (D91).</summary>
    public enum VoxTone { Vox, Sine, Triangle, EPiano }

    /// <summary>One step of the HIGH line: semitones from the root (like BASS, D12), gate 0-1 of the step, velocity 0-1.</summary>
    public readonly record struct HighStep(bool Active, int NoteOffset, float Gate, float Velocity);

    /// <summary>Sound of the HIGH voice (D18). Vowel 0 = A … 1 = U; vibrato and brightness 0-1.</summary>
    public sealed record VoxSettings(
        VoxTone Tone = VoxTone.Vox,
        float Vowel = 0.2f,
        float Vibrato = 0.25f,
        float Brightness = 0.4f,
        VoxHarmony Harmony = VoxHarmony.Unison,
        bool MajorThird = false,
        float AttackMs = 120f,
        float DecayMs = 600f,
        float Sustain = 0.6f,
        float ReleaseMs = 300f)
    {
        public static VoxSettings Default { get; } = new();
    }

    /// <summary>
    /// HIGH Vox voice (loop-pedal spec D18, first slice D25): up to three harmony notes, each two
    /// slightly detuned saws, through three band-pass formants that morph A → E → I → O → U, with
    /// vibrato, a little breath noise and an ensemble chorus. The HIGH line (16 steps) is set from
    /// the UI thread as a whole and triggered by the sequencer clock on the audio thread.
    /// </summary>
    public sealed class VoxVoice
    {
        public const int StepCount = 16;
        private const int MaxNotes = 3;

        // Formants (Hz) of A, E, I, O, U (Peterson & Barney, adult voice).
        private static readonly float[,] Formants =
        {
            { 730f, 1090f, 2440f },
            { 530f, 1840f, 2480f },
            { 270f, 2290f, 3010f },
            { 570f, 840f, 2410f },
            { 300f, 870f, 2240f },
        };
        private const float FormantDamping = 0.12f; // band width of each formant (Chamberlin q)
        private const float Tiny = 1e-18f;

        private readonly int sampleRate;
        private readonly PolyBlepOscillator[] sawA = new PolyBlepOscillator[MaxNotes];
        private readonly PolyBlepOscillator[] sawB = new PolyBlepOscillator[MaxNotes];
        private readonly PolyBlepOscillator[] plain = new PolyBlepOscillator[MaxNotes];
        private readonly ADSR[] envs = new ADSR[MaxNotes];
        private readonly double[] baseHz = new double[MaxNotes];
        private readonly float[] velocity = new float[MaxNotes];
        private readonly float[] bandLow = new float[3];
        private readonly float[] band = new float[3];
        private readonly StereoChorus ensemble;
        private HighStep[]? line;
        private VoxSettings settings = VoxSettings.Default;
        private VoxSettings? envSettings;
        private long gateRemaining;
        private double vibratoPhase;
        private int controlCounter;
        private float vibratoRatio = 1f;
        private uint noiseSeed = 22222;

        // E-Piano (D91): several keys at once; the line has its own notes, so it plays on under your keys.
        private const long LineOwner = long.MinValue, PreviewOwner = long.MinValue + 1;
        private const float PianoGain = 0.28f; // about as loud as Vox
        private readonly EPianoKeys piano;
        private long pianoGate;
        private float tremolo = 1f, tremoloTarget = 1f;

        /// <summary>Output level 0-1 (VOX VOL in the mixer, D26).</summary>
        public float Volume { get; set; } = 0.5f;

        public VoxVoice(int sampleRate = 44100)
        {
            this.sampleRate = Math.Max(1, sampleRate);
            for (int i = 0; i < MaxNotes; i++)
            {
                sawA[i] = new PolyBlepOscillator(this.sampleRate) { Waveform = WaveType.Saw, UsePolyBlep = true };
                sawB[i] = new PolyBlepOscillator(this.sampleRate) { Waveform = WaveType.Saw, UsePolyBlep = true };
                plain[i] = new PolyBlepOscillator(this.sampleRate) { Waveform = WaveType.Sine, UsePolyBlep = true };
                envs[i] = new ADSR(this.sampleRate, 0.12f, 0.6f, 0.6f, 0.3f, startActive: false);
            }
            piano = new EPianoKeys(this.sampleRate);
            ensemble = new StereoChorus(this.sampleRate) { IsEnabled = true, WetMix = 0.35f };
        }

        /// <summary>The HIGH line, 16 steps; null = no HIGH line (silent). Copied on the way in and out.</summary>
        public HighStep[]? Line
        {
            get { var l = Volatile.Read(ref line); return l == null ? null : (HighStep[])l.Clone(); }
            set
            {
                HighStep[]? copy = null;
                if (value != null && Array.Exists(value, s => s.Active))
                {
                    copy = new HighStep[StepCount];
                    Array.Copy(value, copy, Math.Min(StepCount, value.Length));
                }
                Volatile.Write(ref line, copy);
            }
        }

        public VoxSettings Settings
        {
            get => Volatile.Read(ref settings);
            set => Volatile.Write(ref settings, value ?? VoxSettings.Default);
        }

        /// <summary>Semitones above the note for each harmony voice.</summary>
        public static int[] Intervals(VoxHarmony harmony, bool majorThird)
        {
            int third = majorThird ? 4 : 3;
            return harmony switch
            {
                VoxHarmony.Third => new[] { 0, third },
                VoxHarmony.Fifth => new[] { 0, 7 },
                VoxHarmony.Triad => new[] { 0, third, 7 },
                _ => new[] { 0 },
            };
        }

        /// <summary>Formant frequencies for a vowel position 0 (A) … 1 (U), linearly morphed.</summary>
        public static (float F1, float F2, float F3) FormantsFor(float vowel)
        {
            float pos = Math.Clamp(vowel, 0f, 1f) * 4f;
            int a = Math.Min(3, (int)pos);
            float t = pos - a;
            float F(int k) => Formants[a, k] + (Formants[a + 1, k] - Formants[a, k]) * t;
            return (F(0), F(1), F(2));
        }

        /// <summary>Audio thread, from the sequencer clock: start this step's note(s).</summary>
        public void TriggerStep(int stepIndex, double rootHz, int transposition, long stepSamples)
        {
            var l = Volatile.Read(ref line);
            if (l == null) return;
            var s = l[((stepIndex % StepCount) + StepCount) % StepCount];
            if (!s.Active) return;

            var set = Settings;
            if (set.Tone == VoxTone.EPiano)
            {
                PianoStrike(LineOwner, rootHz * Math.Pow(2.0, (s.NoteOffset + transposition) / 12.0), s.Velocity, set);
                pianoGate = Math.Max(1, (long)(Math.Clamp(s.Gate, 0.05f, 1f) * stepSamples));
                return;
            }
            ApplyEnvelope(set);
            var intervals = Intervals(set.Harmony, set.MajorThird);
            float level = Math.Clamp(s.Velocity, 0f, 1f) / MathF.Sqrt(intervals.Length);
            for (int i = 0; i < MaxNotes; i++)
            {
                if (i < intervals.Length)
                {
                    double hz = rootHz * Math.Pow(2.0, (s.NoteOffset + transposition + intervals[i]) / 12.0);
                    baseHz[i] = Math.Clamp(hz, 20.0, sampleRate * 0.45);
                    velocity[i] = level;
                    envs[i].Trigger();
                }
                else envs[i].Release();
            }
            controlCounter = 0;
            gateRemaining = Math.Max(1, (long)(Math.Clamp(s.Gate, 0.05f, 1f) * stepSamples));
        }

        /// <summary>Audio thread: a key played live on the HIGH track (D19); held until <see cref="LiveNoteOff"/>.
        /// Harmony voices follow the settings, like the line.</summary>
        public void LiveNoteOn(double hz, float velocityLevel = 0.9f)
        {
            var set = Settings;
            if (set.Tone == VoxTone.EPiano) { PianoStrike(PreviewOwner, hz, velocityLevel, set); return; }
            ApplyEnvelope(set);
            var intervals = Intervals(set.Harmony, set.MajorThird);
            float level = Math.Clamp(velocityLevel, 0f, 1f) / MathF.Sqrt(intervals.Length);
            for (int i = 0; i < MaxNotes; i++)
            {
                if (i < intervals.Length)
                {
                    baseHz[i] = Math.Clamp(hz * Math.Pow(2.0, intervals[i] / 12.0), 20.0, sampleRate * 0.45);
                    velocity[i] = level;
                    envs[i].Trigger();
                }
                else envs[i].Release();
            }
            controlCounter = 0;
            gateRemaining = 0; // no gate: the key decides
        }

        /// <summary>True when each key has its own note (E-Piano); the sung voice has one for all keys.</summary>
        public bool IsPolyphonic => Settings.Tone == VoxTone.EPiano;

        /// <summary>Audio thread: key <paramref name="id"/> goes down.</summary>
        public void LiveKeyOn(int id, double hz)
        {
            var set = Settings;
            if (set.Tone == VoxTone.EPiano) PianoStrike(id, hz, 0.9f, set);
            else LiveNoteOn(hz);
        }

        /// <summary>Audio thread: key <paramref name="id"/> goes up. Ends its E-Piano notes, also after a switch to Vox.</summary>
        public void LiveKeyOff(int id) => piano.Release(id, DampSeconds(Settings));

        private void PianoStrike(long owner, double hz, float velocityLevel, VoxSettings set)
        {
            piano.Release(owner, EPianoNote.DefaultDampSeconds); // the same key again: the old strike makes room
            var intervals = Intervals(set.Harmony, set.MajorThird);
            double level = Math.Clamp(velocityLevel, 0f, 1f) / Math.Sqrt(intervals.Length);
            // 40 %, where the knob starts, is the sound of the chords.
            double brightness = 0.2 + 2.0 * Math.Clamp(set.Brightness, 0f, 1f);
            foreach (int i in intervals) piano.Strike(owner, hz * Math.Pow(2.0, i / 12.0), level, brightness);
        }

        /// <summary>RELEASE is the time until it is nearly silent, about four time constants.</summary>
        private static double DampSeconds(VoxSettings set) => Math.Max(5f, set.ReleaseMs) / 4000.0;

        /// <summary>All live keys are up.</summary>
        public void LiveNoteOff()
        {
            piano.Release(PreviewOwner, DampSeconds(Settings));
            foreach (var e in envs) e.Release();
        }

        /// <summary>Sequencer stopped: let the notes ring out.</summary>
        public void ReleaseAll()
        {
            gateRemaining = 0;
            pianoGate = 0;
            piano.ReleaseAll(DampSeconds(Settings));
            foreach (var e in envs) e.Release();
        }

        private void ApplyEnvelope(VoxSettings set)
        {
            if (ReferenceEquals(set, envSettings)) return;
            envSettings = set;
            foreach (var e in envs)
            {
                e.AttackTime = Math.Max(1f, set.AttackMs) / 1000f;
                e.DecayTime = Math.Max(1f, set.DecayMs) / 1000f;
                e.SustainLevel = Math.Clamp(set.Sustain, 0f, 1f);
                e.ReleaseTime = Math.Max(5f, set.ReleaseMs) / 1000f;
            }
        }

        /// <summary>One stereo sample (audio thread).</summary>
        public void Process(out float left, out float right)
        {
            if (pianoGate > 0 && --pianoGate == 0) piano.Release(LineOwner, DampSeconds(Settings));
            float struck = piano.IsActive ? NextPianoSample() : 0f;

            bool any = false;
            for (int i = 0; i < MaxNotes; i++)
                if (envs[i].State != ADSR.EnvelopeState.Idle) { any = true; break; }
            if (!any)
            {
                ensemble.Process(struck * Volume, out left, out right); // lets the chorus tail fade
                return;
            }

            if (gateRemaining > 0 && --gateRemaining == 0)
                foreach (var e in envs) e.Release();

            var set = Settings;
            if (controlCounter-- <= 0)
            {
                controlCounter = 32;
                vibratoPhase += 2 * Math.PI * 5.0 * 32 / sampleRate;
                if (vibratoPhase > 2 * Math.PI) vibratoPhase -= 2 * Math.PI;
                float cents = Math.Clamp(set.Vibrato, 0f, 1f) * 40f * (float)Math.Sin(vibratoPhase);
                vibratoRatio = MathF.Pow(2f, cents / 1200f);
                var wave = set.Tone == VoxTone.Triangle ? WaveType.Triangle : WaveType.Sine;
                for (int i = 0; i < MaxNotes; i++)
                {
                    double hz = baseHz[i] * vibratoRatio;
                    sawA[i].Frequency = hz * 0.996;
                    sawB[i].Frequency = hz * 1.004;
                    plain[i].Frequency = hz;
                    plain[i].Waveform = wave;
                }
            }

            float sum = 0f, envPeak = 0f;
            for (int i = 0; i < MaxNotes; i++)
            {
                if (envs[i].State == ADSR.EnvelopeState.Idle) continue;
                float env = envs[i].GetNextSample() * velocity[i];
                envPeak = Math.Max(envPeak, env);
                float osc = set.Tone == VoxTone.Vox
                    ? (sawA[i].GetNextSample() + sawB[i].GetNextSample()) * 0.5f
                    : plain[i].GetNextSample();
                sum += osc * env;
            }

            float output;
            if (set.Tone == VoxTone.Vox)
            {
                float brightness = Math.Clamp(set.Brightness, 0f, 1f);
                noiseSeed = noiseSeed * 1664525u + 1013904223u;
                float noise = ((noiseSeed >> 9) / 4194304f - 1f) * brightness * 0.25f * envPeak;
                var (f1, f2, f3) = FormantsFor(set.Vowel);
                float src = sum + noise;
                output = Formant(0, src, f1) * 1.0f + Formant(1, src, f2) * 0.6f
                       + Formant(2, src, f3) * (0.15f + 0.45f * brightness);
                output *= FormantDamping * 1.6f; // back to about the input level
            }
            else output = sum * 0.5f; // plain tones have all their energy in one partial

            ensemble.Process((output + struck) * Volume, out left, out right);
        }

        /// <summary>E-Piano with its tremolo: VIBRATO makes the loudness swing, like the knob on a real one.</summary>
        private float NextPianoSample()
        {
            if (controlCounter-- <= 0)
            {
                controlCounter = 32;
                vibratoPhase += 2 * Math.PI * 5.0 * 32 / sampleRate;
                if (vibratoPhase > 2 * Math.PI) vibratoPhase -= 2 * Math.PI;
                tremoloTarget = 1f - Math.Clamp(Settings.Vibrato, 0f, 1f) * 0.6f * (0.5f + 0.5f * (float)Math.Sin(vibratoPhase));
            }
            tremolo += (tremoloTarget - tremolo) * 0.01f; // smooth, no steps
            return piano.GetNextSample() * PianoGain * tremolo;
        }

        private float Formant(int k, float input, float hz)
        {
            float f = 2f * MathF.Sin(MathF.PI * Math.Min(hz, sampleRate / 6f) / sampleRate);
            float low = bandLow[k] + f * band[k];
            float high = input - low - FormantDamping * band[k];
            float b = band[k] + f * high;
            bandLow[k] = Math.Abs(low) < Tiny ? 0f : low;
            band[k] = Math.Abs(b) < Tiny ? 0f : b;
            return band[k];
        }
    }
}
