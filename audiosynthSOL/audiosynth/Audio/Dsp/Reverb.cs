using System;

namespace audiosynth.Core
{
    /// <summary>Phase 2.1 ROOM (D29, named ROOM by josy 2026-12-19): a small Schroeder reverb
    /// behind one knob 0-100. Four damped combs into two allpasses; the right channel uses
    /// slightly longer delays (channel 1) so the room is stereo.
    /// At 0 the input passes untouched; turning it to 0 fades the room out over ~20 ms and
    /// then empties it, so an old tail never comes back when the knob goes up again.</summary>
    public sealed class Reverb
    {
        private static readonly int[] CombTuning = { 1557, 1617, 1491, 1422 };
        private static readonly int[] AllpassTuning = { 556, 441 };
        private const int StereoSpread = 23;
        private const float Damping = 0.25f;  // highs fade faster than lows: less metallic ring
        private const float MaxMix = 0.45f;
        private const float Tiny = 1e-18f;    // below this a value is set to 0 (no denormals)

        // ROOM details (D37). Defaults = the room as it was: size 50, decay 50, pre-delay 0.
        public const double DefaultSize = 50, DefaultDecay = 50, MaxPredelayMs = 100;
        private const double MinSizeScale = 0.5, MaxSizeScale = 1.5;
        private readonly int[] combBase = new int[4];
        private readonly int[] allpassBase = new int[2];
        private readonly int[] combLen = new int[4];
        private readonly int[] allpassLen = new int[2];
        private readonly float[] predelay;
        private int predelayPos;
        private readonly int sampleRate;
        private double appliedSize = -1;

        /// <summary>0-100: a smaller or bigger room (delay lengths x0.5 … x1.5); 50 = the original room.</summary>
        public double Size { get; set; } = DefaultSize;

        /// <summary>0-100: shorter or longer tail; 50 = the original tail.</summary>
        public double Decay { get; set; } = DefaultDecay;

        /// <summary>Gap before the room starts, 0-100 ms.</summary>
        public double PredelayMs { get; set; }

        private readonly float[][] combs = new float[4][];
        private readonly int[] combPos = new int[4];
        private readonly float[] combLowpass = new float[4];
        private readonly float[][] allpasses = new float[2][];
        private readonly int[] allpassPos = new int[2];
        private readonly float mixStep;
        private float mix;
        private bool empty = true;

        /// <summary>0-100 (ROOM). Set from the UI thread, read on the audio thread.</summary>
        public double Amount { get; set; }

        public Reverb(int sampleRate = 44100, int channel = 0)
        {
            this.sampleRate = sampleRate;
            int spread = channel == 0 ? 0 : StereoSpread;
            for (int i = 0; i < combs.Length; i++)
            {
                combBase[i] = Math.Max(1, (CombTuning[i] + spread) * sampleRate / 44100);
                combs[i] = new float[(int)Math.Ceiling(combBase[i] * MaxSizeScale) + 1];
            }
            for (int i = 0; i < allpasses.Length; i++)
            {
                allpassBase[i] = Math.Max(1, (AllpassTuning[i] + spread) * sampleRate / 44100);
                allpasses[i] = new float[(int)Math.Ceiling(allpassBase[i] * MaxSizeScale) + 1];
            }
            predelay = new float[(int)(MaxPredelayMs / 1000.0 * sampleRate) + 2];
            ApplySize();
            mixStep = (float)(1.0 - Math.Exp(-1.0 / (0.02 * sampleRate))); // ~20 ms glide
        }

        public float Process(float input)
        {
            float wet = ProcessCore(input, out float mixNow, out bool passthrough);
            return passthrough ? input : input * (1f - mixNow) + wet * mixNow;
        }

        /// <summary>Wet signal only, for a send (Natural drums room send, D28):
        /// feed the send level in, add the return to the mix. At Amount 0 this
        /// returns exactly 0 and the room empties, like <see cref="Process"/>.</summary>
        public float ProcessWetOnly(float input)
        {
            float wet = ProcessCore(input, out float mixNow, out bool passthrough);
            return passthrough ? 0f : wet * mixNow;
        }

        private float ProcessCore(float input, out float mixNow, out bool passthrough)
        {
            float amount = (float)Math.Clamp(Amount, 0.0, 100.0) / 100f;
            float target = amount * MaxMix;
            mix += (target - mix) * mixStep;
            mixNow = mix;
            if (target <= 0f && mix < 1e-4f)
            {
                mix = 0f;
                mixNow = 0f;
                if (!empty) Clear();
                passthrough = true;
                return 0f;
            }
            passthrough = false;
            empty = false;
            if (Size != appliedSize) ApplySize();

            // Pre-delay (D37): the room hears the input a little later; 0 = straight through.
            int pre = (int)(Math.Clamp(PredelayMs, 0, MaxPredelayMs) / 1000.0 * sampleRate);
            if (pre > 0)
            {
                predelay[predelayPos] = input;
                int read = predelayPos - pre;
                if (read < 0) read += predelay.Length;
                predelayPos = predelayPos + 1 == predelay.Length ? 0 : predelayPos + 1;
                input = predelay[read];
            }

            // Feedback follows the knob, but not to 0 while the room fades out; DECAY shifts it (D37).
            float feedback = 0.55f + Math.Max(amount, mix / MaxMix) * 0.35f;
            float decayShift = (float)((Math.Clamp(Decay, 0, 100) - DefaultDecay) / 50.0);
            if (decayShift != 0f) feedback = Math.Clamp(feedback + decayShift * 0.08f, 0.3f, 0.97f);
            float wet = 0f;
            for (int i = 0; i < combs.Length; i++)
            {
                var buf = combs[i];
                int p = combPos[i];
                float y = buf[p];
                float lp = y * (1f - Damping) + combLowpass[i] * Damping;
                if (Math.Abs(lp) < Tiny) lp = 0f;
                combLowpass[i] = lp;
                float v = input + lp * feedback;
                buf[p] = Math.Abs(v) < Tiny ? 0f : v;
                combPos[i] = p + 1 >= combLen[i] ? 0 : p + 1;
                wet += y;
            }
            wet *= 0.25f;

            for (int i = 0; i < allpasses.Length; i++)
            {
                var buf = allpasses[i];
                int p = allpassPos[i];
                float stored = buf[p];
                float v = wet + stored * 0.5f;
                buf[p] = Math.Abs(v) < Tiny ? 0f : v;
                allpassPos[i] = p + 1 >= allpassLen[i] ? 0 : p + 1;
                wet = stored - wet;
            }

            return wet;
        }

        /// <summary>Delay lengths for the current SIZE. The tail carries on (no gap while turning the knob).</summary>
        private void ApplySize()
        {
            double size = Math.Clamp(Size, 0, 100);
            double scale = MinSizeScale + (MaxSizeScale - MinSizeScale) * size / 100.0;
            for (int i = 0; i < combs.Length; i++) combLen[i] = Math.Clamp((int)Math.Round(combBase[i] * scale), 1, combs[i].Length);
            for (int i = 0; i < allpasses.Length; i++) allpassLen[i] = Math.Clamp((int)Math.Round(allpassBase[i] * scale), 1, allpasses[i].Length);
            for (int i = 0; i < combPos.Length; i++) if (combPos[i] >= combLen[i]) combPos[i] = 0;
            for (int i = 0; i < allpassPos.Length; i++) if (allpassPos[i] >= allpassLen[i]) allpassPos[i] = 0;
            appliedSize = Size;
        }

        private void Clear()
        {
            Array.Clear(predelay);
            foreach (var b in combs) Array.Clear(b);
            foreach (var b in allpasses) Array.Clear(b);
            Array.Clear(combLowpass);
            empty = true;
        }
    }
}
