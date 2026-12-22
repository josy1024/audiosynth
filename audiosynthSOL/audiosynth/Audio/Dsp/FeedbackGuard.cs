using System;

namespace audiosynth.Core
{
    /// <summary>
    /// KARAOKE feedback guard (D73, #127): the live mic path to the speakers.
    /// A high-pass at about 120 Hz takes the rumble out (the part that howls
    /// first through laptop speakers), then a level watch: loud without a
    /// break for about 400 ms ramps the live mic down by 12 dB within 50 ms,
    /// again if it stays loud, down to a floor. When it is quiet again the
    /// level recovers slowly, so a howl does not pump straight back up.
    /// Normal singing has breaks, so it stays untouched. Tune by ear; the
    /// closed-loop test is the bar. No allocation, no locks: audio thread.
    /// </summary>
    public sealed class FeedbackGuard
    {
        public const float HighPassHz = 120f;
        /// <summary>Envelope above this (after MIC GAIN) counts as loud.</summary>
        public const float LoudThreshold = 0.45f;
        public const int LoudMs = 400;
        public const float DuckDb = -12f;
        public const int DuckMs = 50;
        /// <summary>Deepest the guard turns the live mic down (about -30 dB).</summary>
        public const float FloorGain = 0.03f;
        public const int QuietBeforeRecoverMs = 300;
        /// <summary>Recovery time constant: still slow against the 50 ms duck, but
        /// even after two ducks (-24 dB, gain about 0.063) the level is back
        /// above 0.9 within about 3.5 s of quiet.</summary>
        public const double RecoverTauSeconds = 1.2;

        private static readonly float DuckFactor = MathF.Pow(10f, DuckDb / 20f);

        private readonly float hpAlpha;
        private readonly float envelopeRelease;
        private readonly float duckStep;
        private readonly float recoverStep;
        private readonly int loudLimit;
        private readonly int quietLimit;

        private float hpPrevIn;
        private float hpPrevOut;
        private float envelope;
        private int loudSamples;
        private int quietSamples;
        private float gain = 1f;
        private float targetGain = 1f;
        private volatile int duckCount;

        public FeedbackGuard(int sampleRate)
        {
            hpAlpha = MathF.Exp(-2f * MathF.PI * HighPassHz / sampleRate);
            envelopeRelease = MathF.Exp(-1f / (0.050f * sampleRate));
            duckStep = MathF.Exp(MathF.Log(DuckFactor) / (DuckMs / 1000f * sampleRate));
            recoverStep = MathF.Exp(1f / (float)(RecoverTauSeconds * sampleRate));
            loudLimit = LoudMs * sampleRate / 1000;
            quietLimit = QuietBeforeRecoverMs * sampleRate / 1000;
        }

        /// <summary>How often the guard has turned the live mic down (UI status bar).</summary>
        public int DuckCount => duckCount;

        /// <summary>Live gain right now: 1 = untouched, 0.25 = ducked once.</summary>
        public float Gain => gain;

        /// <summary>Fresh start when KARAOKE goes on again; the duck count stays for the UI.</summary>
        public void Reset()
        {
            hpPrevIn = hpPrevOut = envelope = 0f;
            loudSamples = quietSamples = 0;
            gain = targetGain = 1f;
        }

        /// <summary>One live mic sample through high-pass and guard.</summary>
        public float Process(float input)
        {
            float hp = hpAlpha * (hpPrevOut + input - hpPrevIn);
            hpPrevIn = input;
            hpPrevOut = hp;

            float level = Math.Abs(hp);
            envelope = level > envelope ? level : envelope * envelopeRelease;

            if (envelope > LoudThreshold)
            {
                quietSamples = 0;
                if (++loudSamples >= loudLimit)
                {
                    loudSamples = 0;
                    if (targetGain > FloorGain + 0.001f)
                    {
                        targetGain = Math.Max(FloorGain, targetGain * DuckFactor);
                        duckCount++;
                    }
                }
            }
            else
            {
                // A break ends the "loud without a break" count quickly.
                loudSamples = Math.Max(0, loudSamples - 4);
                if (++quietSamples > quietLimit && targetGain < 1f)
                    targetGain = Math.Min(1f, targetGain * recoverStep);
            }

            // Down fast (12 dB within DuckMs), up only as fast as the target recovers.
            gain = gain > targetGain ? Math.Max(targetGain, gain * duckStep) : targetGain;
            return hp * gain;
        }
    }
}
