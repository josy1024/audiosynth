namespace audiosynth.Core
{
    /// <summary>Phase 2.1 RAUM: simple Schroeder reverb, one knob 0-100.
    /// Size/decay/mix/predelay are hover details in Erweitert (D22).</summary>
    public sealed class Reverb
    {
        private readonly float[][] combs = new float[4][];
        private readonly int[] combPos = new int[4];
        private readonly float[] allpass = new float[1024];
        private int apPos;
        public double Amount { get; set; } // 0-100 RAUM
        public Reverb(int sampleRate = 44100)
        {
            int[] lengths = { 1557, 1617, 1491, 1422 };
            for (int i = 0; i < 4; i++) combs[i] = new float[lengths[i] * sampleRate / 44100];
        }
        public float Process(float input)
        {
            if (Amount <= 0) return input;
            float wet = 0;
            float feedback = 0.55f + (float)(Amount / 100.0) * 0.35f;
            for (int i = 0; i < 4; i++)
            {
                var buf = combs[i]; int p = combPos[i];
                float y = buf[p];
                buf[p] = input + y * feedback;
                combPos[i] = (p + 1) % buf.Length;
                wet += y;
            }
            wet *= 0.25f;
            float ap = allpass[apPos];
            float outAp = -wet + ap;
            allpass[apPos] = wet + ap * 0.5f;
            apPos = (apPos + 1) % allpass.Length;
            float mix = (float)(Amount / 100.0) * 0.45f;
            return input * (1 - mix) + outAp * mix;
        }
    }
}
