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
            int spread = channel == 0 ? 0 : StereoSpread;
            for (int i = 0; i < combs.Length; i++)
                combs[i] = new float[Math.Max(1, (CombTuning[i] + spread) * sampleRate / 44100)];
            for (int i = 0; i < allpasses.Length; i++)
                allpasses[i] = new float[Math.Max(1, (AllpassTuning[i] + spread) * sampleRate / 44100)];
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

            // Feedback follows the knob, but not to 0 while the room fades out.
            float feedback = 0.55f + Math.Max(amount, mix / MaxMix) * 0.35f;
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
                combPos[i] = p + 1 == buf.Length ? 0 : p + 1;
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
                allpassPos[i] = p + 1 == buf.Length ? 0 : p + 1;
                wet = stored - wet;
            }

            return wet;
        }

        private void Clear()
        {
            foreach (var b in combs) Array.Clear(b);
            foreach (var b in allpasses) Array.Clear(b);
            Array.Clear(combLowpass);
            empty = true;
        }
    }
}
