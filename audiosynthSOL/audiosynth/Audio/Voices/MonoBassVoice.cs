using System;
using NAudio.Wave;

namespace audiosynth
{
    public class MonoBassVoice : ISampleProvider
    {
        private readonly PolyBlepOscillator oscillator;
        private readonly StateVariableFilter filter;
        private readonly ADSR filterAdsr;
        private readonly ADSR ampAdsr;

        public WaveFormat WaveFormat { get; }

        public WaveType Waveform
        {
            get => oscillator.Waveform;
            set => oscillator.Waveform = value;
        }

        public bool UseAntiAliasing
        {
            get => oscillator.UsePolyBlep;
            set => oscillator.UsePolyBlep = value;
        }

        public bool SoundShapingEnabled { get; set; } = true;

        // Individual knob bypass flags (toggled on right-click)
        public bool CutoffBypassed { get; set; } = false;
        public bool ResonanceBypassed { get; set; } = false;
        public bool EnvModBypassed { get; set; } = false;
        public bool Sub1Bypassed { get; set; } = false;
        public bool Sub2Bypassed { get; set; } = false;

        // Filter parameters
        public double BaseCutoff { get; set; } = 850.0;
        public double Resonance { get; set; } = 1.0;     // Flat initial resonance (Q=1.0)
        public double FilterEnvAmount { get; set; } = 3.5;
        public float MasterGain { get; set; } = 0.85f;

        private volatile float volume = 1f;
        /// <summary>BASS knob: level of the sequencer / note loop bass line, 0…1 (live keys use <see cref="KeysVolume"/>).</summary>
        public float Volume
        {
            get => volume;
            set => volume = Math.Clamp(value, 0f, 1f);
        }

        public bool IsFilter24dB
        {
            get => filter.Is24dB;
            set => filter.Is24dB = value;
        }

        // Live telemetry for Spectrum Cutoff Marker & Envelope Meter
        public double CurrentModulatedCutoff { get; private set; } = 850.0;
        public float CurrentFilterEnvLevel { get; private set; } = 0f;
        public float CurrentAmpEnvLevel { get; private set; } = 0f;

        // 2 Independent Sub-Oscillators.
        // The user's mix level is kept here; Read() hands the effective level (0 while bypassed)
        // to the oscillator, so bypass never overwrites the knob value.
        private volatile float sub1Mix = 0f;
        private volatile float sub2Mix = 0f;

        public float Sub1Mix
        {
            get => sub1Mix;
            set => sub1Mix = Math.Clamp(value, 0f, 1f);
        }

        public float Sub2Mix
        {
            get => sub2Mix;
            set => sub2Mix = Math.Clamp(value, 0f, 1f);
        }

        public SubOscWaveType Sub1Waveform
        {
            get => oscillator.Sub1Waveform;
            set => oscillator.Sub1Waveform = value;
        }

        public SubOscWaveType Sub2Waveform
        {
            get => oscillator.Sub2Waveform;
            set => oscillator.Sub2Waveform = value;
        }

        // Sub pitch offsets in semitones (-24..+24)
        public float Sub1PitchSemitones
        {
            get => oscillator.Sub1PitchSemitones;
            set => oscillator.Sub1PitchSemitones = Math.Clamp(value, -24f, 24f);
        }

        public float Sub2PitchSemitones
        {
            get => oscillator.Sub2PitchSemitones;
            set => oscillator.Sub2PitchSemitones = Math.Clamp(value, -24f, 24f);
        }

        // Envelope timings
        public float FilterAttack
        {
            get => filterAdsr.AttackTime;
            set => filterAdsr.AttackTime = value;
        }

        /// <summary>The knob value; an accented note uses 60 % of it (like a 303).</summary>
        public float FilterDecay
        {
            get => filterDecayKnob;
            set
            {
                filterDecayKnob = Math.Max(0.001f, value);
                filterAdsr.DecayTime = accentActive ? filterDecayKnob * AccentDecayFactor : filterDecayKnob;
            }
        }

        public float FilterSustain
        {
            get => filterAdsr.SustainLevel;
            set => filterAdsr.SustainLevel = value;
        }

        public float FilterRelease
        {
            get => filterAdsr.ReleaseTime;
            set => filterAdsr.ReleaseTime = value;
        }

        public float AmpAttack
        {
            get => ampAdsr.AttackTime;
            set => ampAdsr.AttackTime = value;
        }

        public float AmpDecay
        {
            get => ampAdsr.DecayTime;
            set => ampAdsr.DecayTime = value;
        }

        public float AmpSustain
        {
            get => ampAdsr.SustainLevel;
            set => ampAdsr.SustainLevel = value;
        }

        public float AmpRelease
        {
            get => ampAdsr.ReleaseTime;
            set => ampAdsr.ReleaseTime = value;
        }

        /// <summary>Set the pitch at once (cancels a running glide).</summary>
        public double Frequency
        {
            get => oscillator.Frequency;
            set
            {
                glideSamplesLeft = 0;
                oscillator.Frequency = value;
            }
        }

        public bool IsActive => ampAdsr.State != ADSR.EnvelopeState.Idle;

        public ADSR.EnvelopeState AmpEnvelopeState => ampAdsr.State;
        public ADSR.EnvelopeState FilterEnvelopeState => filterAdsr.State;

        // ── Acid core (v0.3.0): accent, slide, drive ──────────────────────────

        /// <summary>Accented notes: amp ×2 (+6 dB) and this much extra filter envelope (octaves) at ACCENT 100 %.</summary>
        public const double AccentDepthOctaves = 2.0;
        public const float AccentAmpGain = 2.0f;
        public const float AccentDecayFactor = 0.6f;
        /// <summary>Each accent adds this to the sweep; the sweep falls with <see cref="AccentSweepTimeSeconds"/>.</summary>
        public const double AccentSweepStep = 0.5;
        public const double AccentSweepMax = 2.0;
        public const double AccentSweepTimeSeconds = 0.3;

        private volatile float accentAmount = 0.5f;
        private volatile float drive = 0f;
        private volatile float slideTimeMs = 60f;

        /// <summary>ACCENT knob, 0…1: extra filter envelope on accented steps.</summary>
        public float AccentAmount
        {
            get => accentAmount;
            set => accentAmount = Math.Clamp(value, 0f, 1f);
        }

        /// <summary>ACCENT knob bypassed: accented steps play like normal steps.</summary>
        public bool AccentBypassed { get; set; }

        /// <summary>DRIVE knob, 0…1: saturation before the filter.</summary>
        public float Drive
        {
            get => drive;
            set => drive = Math.Clamp(value, 0f, 1f);
        }

        public bool DriveBypassed { get; set; }

        /// <summary>SLIDE knob: glide time in milliseconds (10…200), the same for any interval.</summary>
        public float SlideTimeMs
        {
            get => slideTimeMs;
            set => slideTimeMs = Math.Clamp(value, 10f, 200f);
        }

        /// <summary>Current accent sweep (0 … 2); grows on runs of accents. Telemetry / tests.</summary>
        public double AccentSweep => accentSweep;

        /// <summary>The note playing now is accented.</summary>
        public bool IsAccented => accentActive;

        private float filterDecayKnob;
        private bool accentActive;
        private double accentSweep;
        private readonly double accentSweepDecay;
        private float noteGain = 1f;

        // KEYS/MIDI level: notes played live (computer keys, later MIDI) can sit at another level than the sequencer.
        private volatile float keysVolume = 1f;
        private volatile bool liveSource;
        private float sourceGain = 1f;
        private const float SourceGainSmoothing = 0.005f; // ~5 ms at 44.1 kHz: no click when the source changes

        /// <summary>KEYS/MIDI knob: level of live-played notes, 0…1 (the sequencer is not affected).</summary>
        public float KeysVolume
        {
            get => keysVolume;
            set => keysVolume = Math.Clamp(value, 0f, 1f);
        }

        /// <summary>Who starts the next note: true = live keys / MIDI, false = sequencer or note loop.</summary>
        public void MarkSource(bool live) => liveSource = live;
        private readonly int sampleRate;

        // Glide: linear in log2(frequency) over exactly SlideTimeMs, so every interval takes the same time
        private double glideLog2;
        private double glideLog2Step;
        private int glideSamplesLeft;

        // METAL (D36): an FM layer on the bass. A sine carrier at the note, phase-modulated by a
        // sine at Ratio x the note; the modulation starts strong on each note and settles
        // (a metallic strike). At 0 nothing is computed, so today's bass is unchanged.
        public const double MetalDefaultRatio = 3.5;
        private const double MetalMaxIndex = 6.0;
        private const double MetalStrikeSeconds = 0.12;
        private float metalAmount;
        private double metalRatio = MetalDefaultRatio;
        private double fmCarrierPhase, fmModPhase;
        private float fmStrike;
        private float fmStrikeDecay = 0.9998f;

        /// <summary>METAL knob 0-1 (D36): blend from the bass oscillator to the FM tone.</summary>
        public float MetalAmount { get => metalAmount; set => metalAmount = Math.Clamp(value, 0f, 1f); }

        /// <summary>Modulator / carrier ratio; non-whole ratios (3.5, 2.99) sound bell- and metal-like.</summary>
        public double MetalRatio { get => metalRatio; set => metalRatio = double.IsFinite(value) ? Math.Clamp(value, 0.5, 12.0) : MetalDefaultRatio; }

        // WOBBLE (D130): a slow wave (LFO) opens and closes the filter around CUTOFF, in time with the beat.
        // At 0 nothing is computed, so the bass is unchanged.
        public const double WobbleDepthOctaves = 2.0;
        private const double WobbleSmoothSeconds = 0.002; // a click on the speed or a turn of the knob must not click
        private readonly double wobbleStep;
        private float wobbleAmount;
        private double wobbleOctaves;

        /// <summary>WOBBLE knob 0-1; 1 = two octaves up and down.</summary>
        public float WobbleAmount { get => wobbleAmount; set => wobbleAmount = Math.Clamp(value, 0f, 1f); }

        /// <summary>Speed: 0 = 1/4, 1 = 1/8, 2 = 1/16.</summary>
        public int WobbleRate { get; set; } = 1;

        /// <summary>Position in beats, set by the mixer for every sample. A whole beat = filter open.</summary>
        public double Beat { get; set; }

        /// <summary>How far the wave moves the cutoff at a position, in octaves.</summary>
        public static double WobbleAt(double beat, int rate, double amount) =>
            WobbleDepthOctaves * amount * Math.Cos(2 * Math.PI * beat * (1 << Math.Clamp(rate, 0, 2)));

        private float MixMetal(float raw, float metal)
        {
            double f = oscillator.Frequency;
            fmModPhase += f * metalRatio / sampleRate;
            fmModPhase -= Math.Floor(fmModPhase);
            fmCarrierPhase += f / sampleRate;
            fmCarrierPhase -= Math.Floor(fmCarrierPhase);
            double index = MetalMaxIndex * metal * (0.3 + 0.7 * fmStrike);
            float fm = (float)Math.Sin(2 * Math.PI * fmCarrierPhase + index * Math.Sin(2 * Math.PI * fmModPhase));
            fmStrike *= fmStrikeDecay;
            return raw * (1f - metal) + fm * metal * 0.9f;
        }

        public MonoBassVoice(int sampleRate = 44100)
        {
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);

            oscillator = new PolyBlepOscillator(sampleRate)
            {
                Waveform = WaveType.Saw,
                UsePolyBlep = true, // anti-aliased by default (spec v0.1.1, Decision 8)
                Sub1Mix = 0.0f,     // 0% on startup
                Sub2Mix = 0.0f      // 0% on startup
            };

            filter = new StateVariableFilter(sampleRate)
            {
                Is24dB = true
            };

            filterAdsr = new ADSR(sampleRate, attackTime: 0.002f, decayTime: 0.22f, sustainLevel: 0.15f, releaseTime: 0.15f, startActive: false);
            ampAdsr = new ADSR(sampleRate, attackTime: 0.002f, decayTime: 0.35f, sustainLevel: 0.45f, releaseTime: 0.12f, startActive: false);
            filterDecayKnob = filterAdsr.DecayTime;
            this.sampleRate = sampleRate;
            fmStrikeDecay = (float)Math.Exp(-1.0 / (MetalStrikeSeconds * sampleRate));
            wobbleStep = 1 - Math.Exp(-1.0 / (WobbleSmoothSeconds * sampleRate));
            accentSweepDecay = Math.Exp(-1.0 / (AccentSweepTimeSeconds * sampleRate));
        }

        /// <summary>
        /// Start a note: both envelopes retrigger. <paramref name="velocity"/> scales the level (1 = as before);
        /// <paramref name="accent"/> adds +6 dB, extra filter envelope (ACCENT knob, growing on runs) and a shorter filter decay.
        /// MIDI velocity can later map onto the same path.
        /// </summary>
        public void NoteOn(double freq, float velocity = 1.0f, bool accent = false)
        {
            glideSamplesLeft = 0;
            oscillator.Frequency = freq;
            fmStrike = 1f; // METAL strike (D36)

            accentActive = accent && !AccentBypassed;
            if (accentActive) accentSweep = Math.Min(accentSweep + AccentSweepStep, AccentSweepMax);
            filterAdsr.DecayTime = accentActive ? filterDecayKnob * AccentDecayFactor : filterDecayKnob;
            noteGain = Math.Clamp(velocity, 0f, 1f) * (accentActive ? AccentAmpGain : 1f);
            // A note from silence starts at its own level (BASS or KEYS/MIDI) instead of ramping from the last one
            if (ampAdsr.State == ADSR.EnvelopeState.Idle) sourceGain = liveSource ? keysVolume : volume;

            filterAdsr.Trigger();
            ampAdsr.Trigger();
        }

        /// <summary>
        /// Slide: glide from the current pitch to <paramref name="freq"/> in <see cref="SlideTimeMs"/>, without retriggering
        /// the envelopes. If the note is already released there is nothing to tie to, so a new note starts.
        /// </summary>
        public void GlideTo(double freq)
        {
            if (freq <= 0) return;
            if (ampAdsr.State == ADSR.EnvelopeState.Idle || ampAdsr.State == ADSR.EnvelopeState.Release)
            {
                NoteOn(freq);
                return;
            }

            double from = Math.Log2(Math.Max(1.0, oscillator.Frequency));
            double to = Math.Log2(freq);
            int samples = Math.Max(1, (int)(SlideTimeMs * 0.001 * sampleRate));
            glideLog2 = from;
            glideLog2Step = (to - from) / samples;
            glideSamplesLeft = samples;
        }

        public void NoteOff()
        {
            filterAdsr.Release();
            ampAdsr.Release();
        }

        public void Stop()
        {
            filterAdsr.Reset();
            ampAdsr.Reset();
            filter.Reset();
        }

        public int Read(float[] buffer, int offset, int count)
        {
            // Effective sub levels: 0 while bypassed, the stored knob level otherwise
            float effectiveSub1 = (Sub1Bypassed || !SoundShapingEnabled) ? 0f : sub1Mix;
            float effectiveSub2 = (Sub2Bypassed || !SoundShapingEnabled) ? 0f : sub2Mix;
            oscillator.Sub1Mix = effectiveSub1;
            oscillator.Sub2Mix = effectiveSub2;

            float driveAmount = (DriveBypassed || !SoundShapingEnabled) ? 0f : drive;
            float driveGain = 1f + 7f * driveAmount;
            float driveNorm = driveAmount > 0f ? 1f / MathF.Tanh(driveGain) / (1f + 0.5f * driveAmount) : 1f;
            double accentDepth = AccentDepthOctaves * accentAmount;

            for (int i = 0; i < count; i++)
            {
                accentSweep *= accentSweepDecay;

                if (glideSamplesLeft > 0)
                {
                    glideLog2 += glideLog2Step;
                    glideSamplesLeft--;
                    oscillator.Frequency = Math.Pow(2.0, glideLog2);
                }

                float wobble = wobbleAmount;
                if (ampAdsr.State == ADSR.EnvelopeState.Idle)
                {
                    wobbleOctaves = wobble > 0f ? WobbleAt(Beat, WobbleRate, wobble) : 0; // the next note starts right on the wave
                    buffer[offset + i] = 0f;
                    CurrentFilterEnvLevel = 0f;
                    CurrentAmpEnvLevel = 0f;
                    CurrentModulatedCutoff = (CutoffBypassed || !SoundShapingEnabled) ? 0.0 : BaseCutoff;
                    continue;
                }

                float rawSample = oscillator.GetNextSample();
                float metal = metalAmount;
                if (metal > 0f) rawSample = MixMetal(rawSample, metal);
                if (driveAmount > 0f)
                {
                    // Drive: gain 1 → 8 into tanh, normalised so it adds colour more than level
                    rawSample = MathF.Tanh(rawSample * driveGain) * driveNorm;
                }
                float processedSample;

                // If Cutoff is bypassed or SoundShaping is disabled -> 100% pure raw wave bypass!
                if (CutoffBypassed || !SoundShapingEnabled)
                {
                    processedSample = rawSample;
                    CurrentFilterEnvLevel = 0f;
                    CurrentModulatedCutoff = 0.0;
                }
                else
                {
                    float envVal = filterAdsr.GetNextSample();
                    double depth = EnvModBypassed ? 0.0 : FilterEnvAmount;
                    if (accentActive) depth += accentDepth * (1.0 + accentSweep);
                    double dynamicCutoff = BaseCutoff * Math.Pow(2.0, envVal * depth);

                    if (wobble > 0f || wobbleOctaves != 0)
                    {
                        wobbleOctaves += (WobbleAt(Beat, WobbleRate, wobble) - wobbleOctaves) * wobbleStep;
                        if (wobble <= 0f && Math.Abs(wobbleOctaves) < 1e-4) wobbleOctaves = 0;
                        dynamicCutoff *= Math.Pow(2.0, wobbleOctaves);
                    }

                    CurrentFilterEnvLevel = envVal;
                    CurrentModulatedCutoff = Math.Clamp(dynamicCutoff, 20.0, 20000.0);

                    double effectiveResonance = ResonanceBypassed ? 0.5 : Resonance;
                    processedSample = filter.Process(rawSample, dynamicCutoff, effectiveResonance);
                }

                float ampVal = ampAdsr.GetNextSample();
                CurrentAmpEnvLevel = ampVal;
                // Live notes follow KEYS/MIDI only, sequencer / note loop notes follow BASS only
                float sourceTarget = liveSource ? keysVolume : volume;
                if (ampAdsr.State == ADSR.EnvelopeState.Idle) sourceGain = sourceTarget; // silent: no ramp needed
                else sourceGain += (sourceTarget - sourceGain) * SourceGainSmoothing;
                float finalSample = processedSample * ampVal * MasterGain * noteGain * sourceGain;

                buffer[offset + i] = finalSample;
            }

            return count;
        }
    }
}
