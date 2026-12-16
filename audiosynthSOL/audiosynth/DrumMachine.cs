using System;
using NAudio.Wave;

namespace audiosynth
{
    public enum DrumPatternType
    {
        House = 0,
        AcidElectro = 1,
        Breakbeat = 2,
        HalfTime = 3,
        Minimal = 4
    }

    /// <summary>
    /// Synthesized 808-style drum machine engine.
    /// Provides punchy Kick, snappy Snare, and crisp Closed/Open Hi-Hats,
    /// with selectable groove patterns and independent per-instrument volumes.
    /// </summary>
    public class DrumMachine : ISampleProvider
    {
        private readonly int sampleRate;
        private readonly Random random = new Random();

        public WaveFormat WaveFormat { get; }

        public bool IsEnabled { get; set; } = true;
        public DrumPatternType Pattern { get; set; } = DrumPatternType.House;
        public float MasterVolume { get; set; } = 0.8f;
        public float KickVolume { get; set; } = 1.0f;
        public float SnareVolume { get; set; } = 0.8f;
        public float HatVolume { get; set; } = 0.65f;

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

        public DrumMachine(int sampleRate = 44100)
        {
            this.sampleRate = sampleRate;
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
        }

        public void TriggerStep(int stepIndex)
        {
            if (!IsEnabled) return;

            int s = stepIndex & 15;
            switch (Pattern)
            {
                case DrumPatternType.AcidElectro:
                    // Syncopated electro kick, crisp backbeat snare, driving 16th hats + open off-beats
                    if (s == 0 || s == 6 || s == 8 || s == 14) TriggerKick();
                    if (s == 4 || s == 12) TriggerSnare();
                    TriggerHat(isOpen: s == 2 || s == 10);
                    break;

                case DrumPatternType.Breakbeat:
                    // Funky breakbeat kick, backbeat + ghost snare, 8th/16th hats
                    if (s == 0 || s == 3 || s == 10) TriggerKick();
                    if (s == 4 || s == 12 || s == 15) TriggerSnare();
                    if (s % 2 == 0 || s == 7) TriggerHat(isOpen: s == 14);
                    break;

                case DrumPatternType.HalfTime:
                    // Heavy half-time groove: kick on 1 & "and of 3", snare on 3 (step 8)
                    if (s == 0 || s == 10) TriggerKick();
                    if (s == 8) TriggerSnare();
                    if (s % 2 == 0) TriggerHat(isOpen: s == 4 || s == 12);
                    break;

                case DrumPatternType.Minimal:
                    // Clean 4/4 kick + offbeat hats only
                    if (s % 4 == 0) TriggerKick();
                    if (s % 4 == 2) TriggerHat(isOpen: false);
                    break;

                case DrumPatternType.House:
                default:
                    // Four-on-the-floor kick, 2 & 4 snare, 8th hats with open off-beats
                    if (s % 4 == 0) TriggerKick();
                    if (s == 4 || s == 12) TriggerSnare();
                    if (s % 2 == 0) TriggerHat(isOpen: s % 4 == 2);
                    break;
            }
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

        public float GetNextSample()
        {
            if (!IsEnabled) return 0f;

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
