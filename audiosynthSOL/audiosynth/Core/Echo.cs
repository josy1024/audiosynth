using System;

namespace audiosynth.Core
{
    /// <summary>
    /// ECHO (D35): a tempo-synced stereo echo behind one knob 0-100. The knob sets how much
    /// echo there is: the wet level and the number of repeats rise together. The echo time is
    /// a note length in sixteenths (the style sets it, default 3/16) and follows the tempo.
    /// Repeats get a little darker each time (tape-like) and bounce left/right (ping-pong).
    /// At 0 the input passes untouched; turning it to 0 fades the echo out over ~20 ms and
    /// then empties it, so old repeats never come back when the knob goes up again.
    /// </summary>
    public sealed class Echo
    {
        public const double DefaultSixteenths = 3;
        public const double MaxSixteenths = 8;           // 1/2 note
        public const float MaxMix = 0.45f;
        public const float MinFeedback = 0.18f;
        public const float MaxFeedback = 0.62f;          // < 1: repeats always die out
        private const float Damping = 0.35f;             // one-pole low-pass in the loop
        private const float Tiny = 1e-18f;

        private readonly int sampleRate;
        private readonly float[] left;
        private readonly float[] right;
        private readonly float mixStep;
        private readonly float timeStep;
        private int writePos;
        private float mix;
        private float delaySamples;                      // glides to the target, no clicks on tempo changes
        private float lowL, lowR;
        private bool empty = true;

        /// <summary>0-100 (ECHO knob). Set from the UI thread, read on the audio thread.</summary>
        public double Amount { get; set; }

        /// <summary>Echo time in sixteenths (3 = 3/16). Clamped to 1/32 … 1/2 note.</summary>
        public double Sixteenths { get; set; } = DefaultSixteenths;

        /// <summary>Tempo the echo follows.</summary>
        public double Bpm { get; set; } = 120;

        public Echo(int sampleRate = 44100, double minBpm = 40)
        {
            this.sampleRate = sampleRate;
            int max = (int)Math.Ceiling(MaxSixteenths * 15.0 / minBpm * sampleRate) + 4;
            left = new float[max];
            right = new float[max];
            mixStep = (float)(1.0 - Math.Exp(-1.0 / (0.02 * sampleRate)));  // ~20 ms
            timeStep = (float)(1.0 - Math.Exp(-1.0 / (0.05 * sampleRate))); // ~50 ms
            delaySamples = TargetSamples();
        }

        /// <summary>Echo time in samples for the current tempo and note length.</summary>
        public float TargetSamples()
        {
            double sixteenths = Math.Clamp(Sixteenths, 0.5, MaxSixteenths);
            double bpm = Math.Max(1.0, Bpm);
            double samples = sixteenths * 15.0 / bpm * sampleRate;     // one sixteenth = 60/bpm/4 s
            return (float)Math.Clamp(samples, 1.0, left.Length - 3);
        }

        /// <summary>Note length from a recipe ("3/16", "1/8", "1/4" …) in sixteenths; unknown = 3/16.</summary>
        public static double ParseTime(string? time)
        {
            if (string.IsNullOrWhiteSpace(time)) return DefaultSixteenths;
            var parts = time.Split('/');
            if (parts.Length == 2
                && double.TryParse(parts[0], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var n)
                && double.TryParse(parts[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out var d)
                && n > 0 && d > 0)
                return Math.Clamp(n * 16.0 / d, 0.5, MaxSixteenths);
            return DefaultSixteenths;
        }

        /// <summary>Feedback for a knob position: more knob = more repeats.</summary>
        public static float FeedbackFor(double amount) =>
            MinFeedback + (MaxFeedback - MinFeedback) * (float)Math.Clamp(amount / 100.0, 0, 1);

        public void Clear()
        {
            Array.Clear(left);
            Array.Clear(right);
            lowL = lowR = 0f;
            empty = true;
        }

        /// <summary>Echo on a stereo pair, in place.</summary>
        public void Process(ref float l, ref float r)
        {
            float amount = (float)Math.Clamp(Amount, 0.0, 100.0);
            float target = amount / 100f * MaxMix;
            mix += (target - mix) * mixStep;
            // Glide only while repeats are in the line; an empty echo starts on the right time.
            delaySamples = empty ? TargetSamples() : delaySamples + (TargetSamples() - delaySamples) * timeStep;
            if (target <= 0f && mix < 1e-4f)
            {
                mix = 0f;
                if (!empty) Clear();
                return;
            }
            empty = false;

            float wetL = Read(left, delaySamples);
            float wetR = Read(right, delaySamples);
            float fb = FeedbackFor(amount);
            lowL += (wetL - lowL) * (1f - Damping);
            lowR += (wetR - lowR) * (1f - Damping);
            if (Math.Abs(lowL) < Tiny) lowL = 0f;
            if (Math.Abs(lowR) < Tiny) lowR = 0f;
            float mono = (l + r) * 0.5f;
            // Ping-pong: the input enters on the left, each repeat crosses to the other side.
            left[writePos] = mono + lowR * fb;
            right[writePos] = lowL * fb;
            writePos = (writePos + 1) % left.Length;

            l += wetL * mix;
            r += wetR * mix;
        }

        private float Read(float[] line, float delay)
        {
            float pos = writePos - delay;
            while (pos < 0) pos += line.Length;
            int i0 = (int)pos;
            int i1 = (i0 + 1) % line.Length;
            float frac = pos - i0;
            return line[i0 % line.Length] * (1f - frac) + line[i1] * frac;
        }
    }
}
