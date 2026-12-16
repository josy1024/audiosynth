using System;
using NAudio.Wave;

namespace audiosynth
{
    public enum DrumInstrument
    {
        Kick = 0,
        Snare = 1,
        HiHat = 2,
        Clap = 3
    }

    public enum DrumPatternType
    {
        House = 0,
        AcidElectro = 1,
        Breakbeat = 2,
        HalfTime = 3,
        Minimal = 4,
        Custom = 5
    }

    /// <summary>
    /// Synthesized 808/PO-32 style drum machine engine.
    /// Provides punchy Kick, snappy Snare, Closed/Open Hi-Hats, and Multi-Burst Clap,
    /// with a 4x16 editable step grid for PO-32 style step recording.
    /// </summary>
    public class DrumMachine : ISampleProvider
    {
        private readonly int sampleRate;
        private readonly Random random = new Random();

        public WaveFormat WaveFormat { get; }

        public bool IsEnabled { get; set; } = true;

        private DrumPatternType _pattern = DrumPatternType.House;
        public DrumPatternType Pattern
        {
            get => _pattern;
            set
            {
                _pattern = value;
                if (value != DrumPatternType.Custom)
                {
                    LoadPatternPreset(value);
                }
            }
        }

        public float MasterVolume { get; set; } = 0.8f;
        public float KickVolume { get; set; } = 1.0f;
        public float SnareVolume { get; set; } = 0.8f;
        public float HatVolume { get; set; } = 0.65f;
        public float ClapVolume { get; set; } = 0.85f;

        // 4 instruments x 16 steps PO-32 editable grid
        private readonly bool[,] stepGrid = new bool[4, 16];

        // --- Kick Voice State ---
        private double kickPhase;
        private double kickCurrentFreq;
        private double kickAmp;
        private double kickClickAmp;

        // --- Snare Voice State ---
        private double snareTonePhase;
        private double snareAmp;
        private double snareNoiseFilter;

        // --- Hi-Hat Voice State ---
        private double hatAmp;
        private double hatNoiseFilter;
        private double hatDecayRate = 0.9975;

        // --- Clap Voice State (808/PO-32 3-burst handclap) ---
        private double clapAmp;
        private int clapSampleCounter;
        private double clapFilter;

        public DrumMachine(int sampleRate = 44100)
        {
            this.sampleRate = sampleRate;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
            LoadPatternPreset(DrumPatternType.House);
        }

        public void LoadPatternPreset(DrumPatternType preset)
        {
            Array.Clear(stepGrid, 0, stepGrid.Length);
            for (int s = 0; s < 16; s++)
            {
                switch (preset)
                {
                    case DrumPatternType.AcidElectro:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s == 0 || s == 6 || s == 8 || s == 14);
                        stepGrid[(int)DrumInstrument.Snare, s] = (s == 4 || s == 12);
                        stepGrid[(int)DrumInstrument.HiHat, s] = true;
                        stepGrid[(int)DrumInstrument.Clap, s] = (s == 12);
                        break;

                    case DrumPatternType.Breakbeat:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s == 0 || s == 3 || s == 10);
                        stepGrid[(int)DrumInstrument.Snare, s] = (s == 4 || s == 12 || s == 15);
                        stepGrid[(int)DrumInstrument.HiHat, s] = (s % 2 == 0 || s == 7);
                        stepGrid[(int)DrumInstrument.Clap, s] = (s == 4);
                        break;

                    case DrumPatternType.HalfTime:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s == 0 || s == 10);
                        stepGrid[(int)DrumInstrument.Snare, s] = (s == 8);
                        stepGrid[(int)DrumInstrument.HiHat, s] = (s % 2 == 0);
                        stepGrid[(int)DrumInstrument.Clap, s] = (s == 8);
                        break;

                    case DrumPatternType.Minimal:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s % 4 == 0);
                        stepGrid[(int)DrumInstrument.HiHat, s] = (s % 4 == 2);
                        break;

                    case DrumPatternType.House:
                    default:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s % 4 == 0);
                        stepGrid[(int)DrumInstrument.Snare, s] = (s == 4 || s == 12);
                        stepGrid[(int)DrumInstrument.HiHat, s] = (s % 2 == 0);
                        stepGrid[(int)DrumInstrument.Clap, s] = (s == 12);
                        break;
                }
            }
        }

        public bool GetStep(DrumInstrument inst, int step)
        {
            if (step < 0 || step >= 16) return false;
            return stepGrid[(int)inst, step];
        }

        public void SetStep(DrumInstrument inst, int step, bool active)
        {
            if (step < 0 || step >= 16) return;
            stepGrid[(int)inst, step] = active;
            _pattern = DrumPatternType.Custom;
        }

        public void ToggleStep(DrumInstrument inst, int step)
        {
            if (step < 0 || step >= 16) return;
            stepGrid[(int)inst, step] = !stepGrid[(int)inst, step];
            _pattern = DrumPatternType.Custom;
        }

        /// <summary>The 16 steps of one instrument (copy).</summary>
        public bool[] ExportLane(DrumInstrument inst)
        {
            var lane = new bool[16];
            for (int s = 0; s < 16; s++) lane[s] = stepGrid[(int)inst, s];
            return lane;
        }

        public void ImportLane(DrumInstrument inst, bool[]? lane)
        {
            if (lane is not { Length: 16 }) return;
            for (int s = 0; s < 16; s++) stepGrid[(int)inst, s] = lane[s];
        }

        /// <summary>Empty one instrument's 16 steps (hold key 3).</summary>
        public void ClearLane(DrumInstrument inst)
        {
            for (int s = 0; s < 16; s++) stepGrid[(int)inst, s] = false;
        }

        public bool[] ExportGridFlat()
        {
            bool[] flat = new bool[4 * 16];
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 16; c++)
                    flat[r * 16 + c] = stepGrid[r, c];
            return flat;
        }

        public void ImportGridFlat(bool[] flat)
        {
            if (flat == null || flat.Length != 64) return;
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 16; c++)
                    stepGrid[r, c] = flat[r * 16 + c];
            _pattern = DrumPatternType.Custom;
        }

        public void TriggerInstrument(DrumInstrument inst)
        {
            switch (inst)
            {
                case DrumInstrument.Kick: TriggerKick(); break;
                case DrumInstrument.Snare: TriggerSnare(); break;
                case DrumInstrument.HiHat: TriggerHat(isOpen: false); break;
                case DrumInstrument.Clap: TriggerClap(); break;
            }
        }

        public void TriggerStep(int stepIndex)
        {
            if (!IsEnabled) return;

            int s = stepIndex & 15;
            if (stepGrid[(int)DrumInstrument.Kick, s]) TriggerKick();
            if (stepGrid[(int)DrumInstrument.Snare, s]) TriggerSnare();
            if (stepGrid[(int)DrumInstrument.HiHat, s]) TriggerHat(isOpen: (s % 4 == 2));
            if (stepGrid[(int)DrumInstrument.Clap, s]) TriggerClap();
        }

        public void TriggerKick()
        {
            kickPhase = 0.0;
            kickCurrentFreq = 220.0; // Punchy initial pitch sweep
            kickAmp = 1.0;
            kickClickAmp = 1.0;
        }

        public void TriggerSnare()
        {
            snareTonePhase = 0.0;
            snareAmp = 1.0;
            snareNoiseFilter = 0.0;
        }

        public void TriggerHat(bool isOpen = false)
        {
            hatAmp = isOpen ? 1.0 : 0.85;
            hatNoiseFilter = 0.0;
            hatDecayRate = isOpen ? 0.99925 : 0.9972;
        }

        public void TriggerClap()
        {
            clapAmp = 1.0;
            clapSampleCounter = 0;
            clapFilter = 0.0;
        }

        public float GetNextSample()
        {
            bool anyActive = kickAmp > 0.001 || snareAmp > 0.001 || hatAmp > 0.001 || clapAmp > 0.001;
            if (!IsEnabled && !anyActive) return 0f;

            double mixed = 0.0;

            // 1. Kick synthesis (punchy pitch-dropping sine + warm saturation + attack click)
            if (kickAmp > 0.001)
            {
                double sine = Math.Sin(2.0 * Math.PI * kickPhase);
                // Soft saturation adds audible 2nd/3rd harmonics so kick cuts through on all speakers
                double body = Math.Tanh(sine * 1.8) * kickAmp;
                // Short beater click transient (~4ms)
                double click = kickClickAmp > 0.001 ? (random.NextDouble() * 2.0 - 1.0) * 0.25 * kickClickAmp : 0.0;

                mixed += (body + click) * 1.35 * KickVolume;

                kickPhase += kickCurrentFreq / sampleRate;
                if (kickPhase >= 1.0) kickPhase -= 1.0;

                // Exponential drop from 220 Hz down to 52 Hz
                kickCurrentFreq = Math.Max(52.0, kickCurrentFreq * 0.9982);
                kickAmp *= 0.99965;      // Body decay
                kickClickAmp *= 0.985;   // Fast transient click decay
            }

            // 2. Snare synthesis (180 Hz tone + high-pass white noise burst)
            if (snareAmp > 0.001)
            {
                double whiteNoise = random.NextDouble() * 2.0 - 1.0;
                // Simple high-pass filter for snap
                snareNoiseFilter = whiteNoise - snareNoiseFilter * 0.4;
                double tone = Math.Sin(2.0 * Math.PI * snareTonePhase);

                mixed += (tone * 0.35 + snareNoiseFilter * 0.65) * snareAmp * SnareVolume;

                snareTonePhase += 185.0 / sampleRate;
                if (snareTonePhase >= 1.0) snareTonePhase -= 1.0;

                snareAmp *= 0.9992;
            }

            // 3. Hi-Hat synthesis (high-frequency filtered noise with fast decay)
            if (hatAmp > 0.001)
            {
                double whiteNoise = random.NextDouble() * 2.0 - 1.0;
                // High pass filter for metallic sizzle
                hatNoiseFilter = whiteNoise - hatNoiseFilter * 0.7;

                mixed += hatNoiseFilter * hatAmp * HatVolume;
                hatAmp *= hatDecayRate; // Closed or open hat decay
            }

            // 4. Clap synthesis (3 rapid 10ms micro-bursts + resonant bandpass-like tail)
            if (clapAmp > 0.001)
            {
                double whiteNoise = random.NextDouble() * 2.0 - 1.0;
                clapFilter = (whiteNoise - clapFilter * 0.55) * 0.85;

                // 3-spike envelope during first ~30ms (at 44100 Hz: 441 samples = 10ms)
                int burstSamples = sampleRate / 100; // 10ms
                double burstEnv = 1.0;
                if (clapSampleCounter < burstSamples * 3)
                {
                    int posInBurst = clapSampleCounter % burstSamples;
                    burstEnv = 1.0 - (double)posInBurst / burstSamples;
                }

                mixed += clapFilter * clapAmp * burstEnv * ClapVolume * 1.1;
                clapSampleCounter++;
                clapAmp *= (clapSampleCounter < burstSamples * 3) ? 0.9998 : 0.9991;
            }

            return (float)(mixed * MasterVolume);
        }

        public int Read(float[] buffer, int offset, int count)
        {
            for (int i = 0; i < count; i++)
            {
                buffer[offset + i] = GetNextSample();
            }
            return count;
        }
    }
}
