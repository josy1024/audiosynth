using System;

namespace audiosynth.Core
{
    /// <summary>
    /// Display-only auto-gain for the oscilloscope and spectrum (#54, josy:
    /// "normalize display, level not to max. Display gain only.").
    ///
    /// Feed it the peak of what is about to be drawn, in display units where
    /// 1.0 is full height, plus the seconds since the last frame. It returns
    /// a smoothed gain that aims that peak at <see cref="TargetPeak"/> of the
    /// height, so a quiet style and a loud one both use the picture. The
    /// audio signal, master volume, limiter, recording and WAV export never
    /// see this gain; it only scales pixels.
    ///
    /// Behaviour:
    /// - Gain is clamped to [<see cref="MinGain"/>, <see cref="MaxGain"/>].
    /// - Attack (gain down, signal got loud) is fast, release (gain up,
    ///   signal got quiet) is slow, so the picture does not pump per beat
    ///   and a loud hit does not pin the gain low.
    /// - Below <see cref="SilenceFloor"/> the gain eases back to its rest
    ///   value instead of chasing noise up, so silence stays flat.
    /// </summary>
    public sealed class DisplayGain
    {
        public const float MinGain = 0.2f;
        public const float MaxGain = 20f;

        /// <summary>Peaks below this (about -48 dBFS) count as silence.</summary>
        public const float SilenceFloor = 0.004f;

        /// <summary>Time constant for turning the gain down (loud signal).</summary>
        public const double AttackSeconds = 0.05;

        /// <summary>Time constant for turning the gain up (quiet signal).</summary>
        public const double ReleaseSeconds = 0.5;

        // A long pause (window hidden, device restart) must not make the
        // gain jump in one frame when frames resume.
        private const double MaxStepSeconds = 0.25;

        private readonly float restGain;

        /// <summary>Where the peak should land, 0..1 of the display height.</summary>
        public float TargetPeak { get; }

        public float Gain { get; private set; }

        public DisplayGain(float targetPeak = 0.85f, float initialGain = 1.0f)
        {
            TargetPeak = Math.Clamp(targetPeak, 0.1f, 1.0f);
            Gain = restGain = Math.Clamp(initialGain, MinGain, MaxGain);
        }

        /// <summary>Advance one frame and return the gain to draw with.</summary>
        public float Update(float peak, double elapsedSeconds)
        {
            if (!float.IsFinite(peak) || !double.IsFinite(elapsedSeconds) || elapsedSeconds <= 0)
                return Gain;

            float p = Math.Abs(peak);
            float desired = p < SilenceFloor
                ? restGain
                : Math.Clamp(TargetPeak / p, MinGain, MaxGain);

            double tau = desired < Gain ? AttackSeconds : ReleaseSeconds;
            double step = Math.Min(elapsedSeconds, MaxStepSeconds);
            double alpha = 1.0 - Math.Exp(-step / tau);
            Gain = Math.Clamp((float)(Gain + (desired - Gain) * alpha), MinGain, MaxGain);
            return Gain;
        }
    }
}
