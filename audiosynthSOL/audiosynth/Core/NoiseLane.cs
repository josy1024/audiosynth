using System;

namespace audiosynth.Core
{
    /// <summary>Noise types a recipe can ask for (lanes.noise.type). The index is the
    /// registry value of fx.noise.type, so the order is stable.</summary>
    public enum NoiseType { Rain = 0, Wind = 1, Air = 2, Metal = 3 }

    /// <summary>
    /// Phase 2.2 noise lane (D29: type + amount). A continuous filtered-noise bed
    /// behind one amount knob: rain = band-pass patter with droplet movement,
    /// wind = low-pass swept by a slow LFO, air = soft band-pass breathing,
    /// metal = two resonant band-passes (filterHz and 1.51x) that ring.
    /// Deterministic: seeded xorshift per channel, same seed/settings = same
    /// render, no Random in the audio path, no allocations per sample.
    /// Amount 0 (or a closed transport gate, after the fade) is exact silence,
    /// so the legacy mix is unchanged. Level: amount x volumeDb x 4, with a
    /// per-type trim so all types sit at the same RMS (~0.28 before the lane
    /// gain, simulation-matched); a recipe at amount 0.42 / -26 dB lands near
    /// RMS 0.024 in the mix, a bed under the drums, not a second lead.
    /// </summary>
    public sealed class NoiseLane
    {
        public const uint DefaultSeed = 0x2545F491u;

        private readonly int sampleRate;
        private readonly Channel left;
        private readonly Channel right;
        private readonly double gainStep;   // ~30 ms amount/gate glide, click-free
        private readonly double paramStep;  // ~80 ms type/filter glide

        private double gain;                // smoothed lane gain, 0 = exact silence
        private double smoothLogHz;         // smoothed log(filterHz)
        private double smoothMovement;
        private double phase;               // LFO phase in cycles

        /// <summary>Knob percent 0-100. Set from the UI thread, read on the audio thread.</summary>
        public double AmountPercent { get; set; }
        public NoiseType Type { get; set; } = NoiseType.Wind;
        /// <summary>Recipe filter centre in Hz (rain 3800, wind 900-1100, air 700, metal 5200-6500).</summary>
        public double FilterHz { get; set; } = 1100;
        /// <summary>Recipe movement 0..1: how much the filter/gain wanders.</summary>
        public double Movement { get; set; } = 0.5;
        /// <summary>Recipe lane level in dB (styles use -24..-30).</summary>
        public double VolumeDb { get; set; } = -26;

        public NoiseLane(int sampleRate = 44100, uint seed = DefaultSeed)
        {
            this.sampleRate = sampleRate;
            left = new Channel(sampleRate, seed);
            right = new Channel(sampleRate, seed ^ 0x9E3779B9u); // decorrelated, mono-safe
            gainStep = 1.0 - Math.Exp(-1.0 / (0.03 * sampleRate));
            paramStep = 1.0 - Math.Exp(-1.0 / (0.08 * sampleRate));
            smoothLogHz = Math.Log(FilterHz);
            smoothMovement = Movement;
        }

        public static bool TryParseType(string? name, out NoiseType type)
        {
            switch (name?.Trim().ToLowerInvariant())
            {
                case "rain": type = NoiseType.Rain; return true;
                case "wind": type = NoiseType.Wind; return true;
                case "air": type = NoiseType.Air; return true;
                case "metal": type = NoiseType.Metal; return true;
                default: type = NoiseType.Wind; return false;
            }
        }

        public static string TypeName(NoiseType type) => type switch
        {
            NoiseType.Rain => "rain",
            NoiseType.Air => "air",
            NoiseType.Metal => "metal",
            _ => "wind",
        };

        /// <summary>Target lane gain before smoothing; 0 at amount 0 or closed gate.</summary>
        public static double TargetGain(double amountPercent, double volumeDb, bool gateOpen)
        {
            if (!gateOpen || !double.IsFinite(amountPercent) || amountPercent <= 0) return 0;
            var amount = Math.Clamp(amountPercent, 0, 100) / 100.0;
            var db = double.IsFinite(volumeDb) ? Math.Clamp(volumeDb, -60, 0) : -26;
            return amount * Math.Pow(10, db / 20.0) * 4.0;
        }

        /// <summary>One stereo frame. <paramref name="gateOpen"/> follows the transport
        /// (sequencer running or drums free-running); closing it fades the bed out
        /// over ~30 ms instead of blasting on after Stop.</summary>
        public void Process(out float sampleL, out float sampleR, bool gateOpen)
        {
            var target = TargetGain(AmountPercent, VolumeDb, gateOpen);
            gain += (target - gain) * gainStep;
            if (target == 0 && gain < 1e-5) gain = 0;
            if (gain == 0)
            {
                // Exact silence and the RNG does not advance: amount 0 leaves
                // the legacy mix bit-identical and renders reproducible.
                sampleL = 0f;
                sampleR = 0f;
                return;
            }

            var hz = double.IsFinite(FilterHz) ? Math.Clamp(FilterHz, 60, 12000) : 1100;
            smoothLogHz += (Math.Log(hz) - smoothLogHz) * paramStep;
            var movement = double.IsFinite(Movement) ? Math.Clamp(Movement, 0, 1) : 0.5;
            smoothMovement += (movement - smoothMovement) * paramStep;

            var (lfoHz, sweepDepth, swellDepth, trim) = Type switch
            {
                NoiseType.Rain => (7.0, 0.0, 0.0, 1.0),
                NoiseType.Air => (0.05, 0.5, 0.10, 1.8),
                NoiseType.Metal => (0.3, 0.03, 0.30, 0.38),
                _ => (0.11, 0.9, 0.25, 1.25), // wind
            };
            phase += lfoHz / sampleRate;
            if (phase >= 1) phase -= 1;
            var lfo = Math.Sin(2 * Math.PI * phase);
            var centre = Math.Exp(smoothLogHz) * (1 + sweepDepth * smoothMovement * lfo);
            var swell = 1 + swellDepth * smoothMovement * Math.Sin(2 * Math.PI * phase * 0.63 + 1.0);
            var g = gain * trim * swell;

            sampleL = (float)(left.Next(Type, centre, smoothMovement) * g);
            sampleR = (float)(right.Next(Type, centre, smoothMovement) * g);
        }

        private sealed class Channel
        {
            private readonly StateVariableFilter filter;
            private readonly StateVariableFilter ring;
            private uint rng;
            private double patter;

            public Channel(int sampleRate, uint seed)
            {
                filter = new StateVariableFilter(sampleRate);
                ring = new StateVariableFilter(sampleRate);
                rng = seed == 0 ? 0x1234567u : seed;
            }

            private double White()
            {
                // xorshift32: deterministic, allocation-free, period ~4e9 samples.
                rng ^= rng << 13;
                rng ^= rng >> 17;
                rng ^= rng << 5;
                return (rng >> 8) * (1.0 / 8388608.0) - 1.0; // -1..1
            }

            public double Next(NoiseType type, double centreHz, double movement)
            {
                var white = White();
                filter.ProcessMulti(white, centreHz, type switch
                {
                    NoiseType.Metal => 6.0,
                    NoiseType.Air => 0.5,
                    NoiseType.Wind => 0.8,
                    _ => 0.7, // rain
                }, out var low, out var band, out var high);
                switch (type)
                {
                    case NoiseType.Rain:
                        // Droplet patter: seeded random ticks (~11/s) with a 45 ms
                        // decay lift the bed; depth follows movement.
                        if (White() > 0.9995) patter = 1;
                        patter *= 0.9995;
                        return (band * 1.2 + high * 0.35) * (1 + movement * 0.8 * patter);
                    case NoiseType.Air:
                        return band * 1.6;
                    case NoiseType.Metal:
                        ring.ProcessMulti(white, centreHz * 1.51, 8.0, out _, out var ringBand, out _);
                        return band + ringBand;
                    default: // wind
                        return low * 1.4 + band * 0.4;
                }
            }
        }
    }
}
