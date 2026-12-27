using System;

namespace audiosynth.Core
{
    /// <summary>
    /// Natural drums (D28): the pure math behind the one "Natural" amount knob.
    /// Amount 0 = today's sound everywhere: every function here returns the legacy
    /// value at 0, and the engine skips the natural paths entirely.
    /// Guide numbers (ROADMAP D28): Feel humanize ±2-5 ms, hats band-pass 7-10 kHz,
    /// snare noise high-pass 1-2 kHz, clap band-pass ~1.2 kHz, 808 hat from six
    /// square oscillators, hats a bit right / clap a bit left / kick+snare centred,
    /// short room send, drum bus with the kick ducking the bass.
    /// </summary>
    public static class NaturalDrums
    {
        /// <summary>Knob percent (0-100) to 0..1, clamped; NaN/infinity read as 0.</summary>
        public static double Amount01(double percent) =>
            double.IsFinite(percent) ? Math.Clamp(percent, 0.0, 100.0) / 100.0 : 0.0;

        // --- Feel (humanize) -------------------------------------------------
        // Deterministic per instrument + step: the same groove feels the same on
        // every bar and in every render, no Random in the timing path. There is
        // no lookahead in the sequencer, so a hit can only land late, never early
        // into the previous step: the delay is 0..max instead of ±max around the
        // grid (laid-back, average half the max). Downbeat kicks stay tightest.

        /// <summary>Largest Feel delay for this instrument/step at Natural 100, in ms.
        /// Instrument index: 0 kick, 1 snare, 2 hat, 3 clap (DrumInstrument).</summary>
        public static double FeelMaxMs(int instrument, int step) => instrument switch
        {
            0 => step % 4 == 0 ? 1.2 : 2.5, // kick: downbeats tight
            1 => 3.5,                       // snare
            2 => 5.0,                       // hat: loosest
            _ => 3.5,                       // clap
        };

        /// <summary>Deterministic Feel delay in ms, 0 at Natural 0, at most
        /// <see cref="FeelMaxMs"/> at Natural 100, scaled linearly in between.</summary>
        public static double FeelDelayMs(int instrument, int step, double amount01)
        {
            double a = Math.Clamp(amount01, 0.0, 1.0);
            if (a <= 0.0) return 0.0;
            // Integer hash of (instrument, step): stable across runs and platforms.
            uint h = (uint)(instrument * 374761393 + (step & 15) * 668265263 + 2246822519u);
            h = (h ^ (h >> 13)) * 1274126177u;
            double frac = ((h ^ (h >> 16)) & 0xFFFF) / 65535.0; // 0..1
            return frac * FeelMaxMs(instrument, step) * a;
        }

        // --- Stereo placement ------------------------------------------------

        /// <summary>Equal-power pan gains, normalised so centre is exactly (1, 1)
        /// and the mono sum stays close to the centre level (no mono vanishing).
        /// Pan -1 = left, +1 = right; Natural uses ±0.35 (a bit, not hard).</summary>
        public static void PanGains(double pan, out double left, out double right)
        {
            if (pan == 0.0) { left = 1.0; right = 1.0; return; }
            double angle = (Math.Clamp(pan, -1.0, 1.0) + 1.0) * Math.PI / 4.0;
            left = Math.Cos(angle) * Math.Sqrt(2.0);
            right = Math.Sin(angle) * Math.Sqrt(2.0);
        }

        // --- Drum bus ----------------------------------------------------------

        /// <summary>Gentle bus saturation, blended in with the amount so Natural up
        /// glues instead of just getting louder. Identity at amount 0, monotonic,
        /// peaks pulled down (a 2.5 peak leaves at about 1.9 at Natural 100).</summary>
        public static double DrumBus(double x, double amount01)
        {
            double a = Math.Clamp(amount01, 0.0, 1.0);
            if (a <= 0.0) return x;
            double sat = Math.Tanh(1.25 * x) / 1.25;
            return (x * (1.0 - 0.35 * a) + sat * (0.35 * a)) * (1.0 + 0.04 * a);
        }

        // --- Drum DRIVE (D126) ---------------------------------------------------

        /// <summary>DRUM DRIVE for one knob position: tanh saturation of the whole kit, evened out so it gets
        /// rougher and not louder. The make-up curve is measured over all kits at the NATURAL start value.</summary>
        public sealed class DriveShape
        {
            private readonly double gain, level, wet;

            /// <param name="amount01">Above 0; at 0 the caller skips the stage, so the sound stays bit-identical.</param>
            public DriveShape(double amount01)
            {
                gain = 1.0 + 5.0 * amount01;
                level = Math.Pow(10.0, -(7.5 - 10.8 / gain) / 20.0);
                wet = Math.Min(1.0, 4.0 * amount01); // blends in, so the first percent does not jump
            }

            public double Process(double x) => x * (1.0 - wet) + Math.Tanh(gain * x) * level * wet;
        }

        // --- Accents and ghost notes (D40: automatic, no new clicks) ---------
        /// <summary>Velocity of a ghost note (quiet in-between hit).</summary>
        public const double GhostVelocity = 0.28;

        /// <summary>Velocity factor of a grid hit: beats (steps 1, 5, 9, 13) up to +15 %,
        /// the other steps down to −10 % at Natural 100. Exactly 1 at Natural 0.</summary>
        public static double AccentGain(int step, double amount01)
        {
            double a = Math.Clamp(amount01, 0.0, 1.0);
            if (a <= 0.0) return 1.0;
            return (step & 15) % 4 == 0 ? 1.0 + 0.15 * a : 1.0 - 0.10 * a;
        }

        /// <summary>True when Natural adds a ghost note for this instrument on this (empty) step.
        /// Snare ghosts sit on the "e" and "a" of a beat (steps 2, 4, 6 …), hat ghosts on the
        /// off-sixteenths; a deterministic hash picks some of them, more with more Natural
        /// (up to ~35 % of the candidates). Kick and clap get none.</summary>
        public static bool Ghost(int instrument, int step, double amount01)
        {
            double a = Math.Clamp(amount01, 0.0, 1.0);
            if (a <= 0.0 || instrument == 0 || instrument == 3) return false;
            int s = step & 15;
            if (s % 2 == 0) return false; // only between the eighths
            return Hash01(instrument + 11, s) < 0.35 * a;
        }

        /// <summary>Per-hit variation −1 … +1, deterministic from a running hit number.</summary>
        public static double HitVariation(int hitNumber, int salt)
        {
            return Hash01(salt + 101, hitNumber) * 2.0 - 1.0;
        }

        private static double Hash01(int a, int b)
        {
            uint h = (uint)(a * 374761393 + b * 668265263 + 2246822519u);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xFFFF) / 65535.0;
        }

        /// <summary>808 hat square oscillators (ROADMAP D28), Hz.</summary>
        public static readonly double[] Hat808Partials = { 205, 304, 370, 523, 540, 800 };
    }

    /// <summary>
    /// Sidechain ducker (D28): a kick trigger pulls the bass gain down and lets it
    /// recover. Depth scales with Natural (max 40 % = gain 0.60, about -4.4 dB),
    /// attack ~3 ms (no click, no pumping at low amounts), release ~140 ms.
    /// At Natural 0 nothing ever triggers and the gain stays exactly 1.
    /// </summary>
    public sealed class SidechainDucker
    {
        private readonly double attackCoeff;
        private readonly double releaseCoeff;
        private double env;        // current duck depth 0..0.4
        private double envTarget;  // depth we are heading for (0 while releasing)

        public SidechainDucker(int sampleRate = 44100)
        {
            attackCoeff = 1.0 - Math.Exp(-1.0 / (0.003 * sampleRate));
            releaseCoeff = 1.0 - Math.Exp(-1.0 / (0.140 * sampleRate));
        }

        /// <summary>Bass gain right now, 1 = no ducking.</summary>
        public double Gain => 1.0 - env;

        /// <summary>Kick hit: duck by 40 % × amount. Amount 0 does nothing.</summary>
        public void Trigger(double amount01)
        {
            double depth = 0.40 * Math.Clamp(amount01, 0.0, 1.0);
            if (depth > 0.0) envTarget = depth;
        }

        /// <summary>Advance one sample and return the bass gain.</summary>
        public double Process()
        {
            if (envTarget > 0.0)
            {
                env += (envTarget - env) * attackCoeff;
                if (env >= envTarget * 0.98) envTarget = 0.0; // reached: release from here
            }
            else if (env > 0.0)
            {
                env += (0.0 - env) * releaseCoeff;
                if (env < 1e-4) env = 0.0; // exactly back to no ducking
            }
            return Gain;
        }
    }
}
