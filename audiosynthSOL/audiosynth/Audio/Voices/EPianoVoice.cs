using System;

namespace audiosynth
{
    /// <summary>
    /// E-Piano chord sound (D87): four FM notes in the manner of a Rhodes. A sine is phase-modulated by
    /// a sine at the same pitch whose strength fades after the strike (bright attack, round tail), plus a
    /// short high tine. A note dies away by itself; <see cref="Release"/> damps it like letting go of the key.
    /// </summary>
    public sealed class EPianoVoice
    {
        public const int Notes = 4;
        private const double AttackSeconds = 0.002;   // no click, also when a ringing note is struck again
        private const double DampSeconds = 0.07;
        private const double BarkSeconds = 0.25;
        private const double TineSeconds = 0.05;
        private const double TineRatio = 14.0;
        private const double BarkIndex = 1.3;
        private const double RestIndex = 0.35;

        private readonly int sampleRate;
        private readonly double[] phase = new double[Notes];
        private readonly double[] tinePhase = new double[Notes];
        private readonly double[] step = new double[Notes];
        private readonly double[] amp = new double[Notes];
        private readonly double[] target = new double[Notes]; // above 0 while the attack still rises
        private readonly double[] ringDecay = new double[Notes];
        private double bark, tine;
        private bool damped;
        private readonly double attackStep, dampDecay, barkDecay, tineDecay;

        public EPianoVoice(int sampleRate)
        {
            this.sampleRate = sampleRate;
            attackStep = 1.0 / (AttackSeconds * sampleRate);
            dampDecay = PerSample(DampSeconds);
            barkDecay = PerSample(BarkSeconds);
            tineDecay = PerSample(TineSeconds);
        }

        private double PerSample(double seconds) => Math.Exp(-1.0 / (seconds * sampleRate));

        public bool IsActive { get; private set; }

        /// <summary>Strike note <paramref name="index"/>; call <see cref="Strike"/> once after all notes are set.</summary>
        public void SetNote(int index, double hz)
        {
            step[index] = Math.Clamp(hz, 10.0, sampleRate * 0.4) / sampleRate;
            ringDecay[index] = PerSample(Math.Clamp(1.5 * Math.Sqrt(220.0 / Math.Max(20.0, hz)), 0.5, 2.5)); // low notes ring longer
        }

        public void Strike(double velocity)
        {
            for (int i = 0; i < Notes; i++) target[i] = velocity;
            bark = velocity; // a harder strike is brighter, not only louder
            tine = velocity;
            damped = false;
            IsActive = true;
        }

        public void Release() => damped = true;

        public void Reset()
        {
            Array.Clear(amp);
            Array.Clear(target);
            bark = tine = 0;
            IsActive = false;
        }

        public float GetNextSample()
        {
            if (!IsActive) return 0f;
            double sum = 0, loudest = 0;
            double index = RestIndex + BarkIndex * bark;
            for (int i = 0; i < Notes; i++)
            {
                if (target[i] > 0)
                {
                    // Glide to the strike level from wherever the note was, so nothing jumps.
                    double diff = target[i] - amp[i];
                    if (Math.Abs(diff) <= attackStep) { amp[i] = target[i]; target[i] = 0; }
                    else amp[i] += Math.Sign(diff) * attackStep;
                }
                else amp[i] *= damped ? dampDecay : ringDecay[i];

                double angle = 2.0 * Math.PI * phase[i];
                double tone = Math.Sin(angle + index * Math.Sin(angle));
                double tineStep = step[i] * TineRatio;
                if (tine > 0.001 && tineStep < 0.45) // above that it would alias
                {
                    tone += 0.12 * tine * Math.Sin(2.0 * Math.PI * tinePhase[i]);
                    tinePhase[i] += tineStep;
                    if (tinePhase[i] >= 1.0) tinePhase[i] -= 1.0;
                }
                sum += tone * amp[i];
                if (amp[i] > loudest) loudest = amp[i];
                phase[i] += step[i];
                if (phase[i] >= 1.0) phase[i] -= 1.0;
            }
            bark *= barkDecay;
            tine *= tineDecay;
            if (loudest < 0.0001 && target[0] <= 0) Reset();
            return (float)sum;
        }
    }
}
