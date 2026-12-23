using System;

namespace audiosynth
{
    /// <summary>
    /// One E-Piano note (D87) in the manner of a Rhodes: a sine, phase-modulated by a sine at the same
    /// pitch whose strength fades after the strike (bright attack, round tail), plus a short high tine.
    /// It dies away by itself; <see cref="Damp"/> is letting go of the key.
    /// </summary>
    public sealed class EPianoNote
    {
        private const double AttackSeconds = 0.002;   // no click, also when a ringing note is struck again
        public const double DefaultDampSeconds = 0.07;
        private const double BarkSeconds = 0.25;
        private const double TineSeconds = 0.05;
        private const double TineRatio = 14.0;
        private const double BarkIndex = 1.3;
        private const double RestIndex = 0.35;

        private readonly int sampleRate;
        private readonly double attackStep, barkDecay, tineDecay;
        private double phase, tinePhase, step, amp, ringDecay, dampDecay;
        private double target; // above 0 while the attack still rises
        private double bark, tine;

        public EPianoNote(int sampleRate)
        {
            this.sampleRate = sampleRate;
            attackStep = 1.0 / (AttackSeconds * sampleRate);
            barkDecay = PerSample(BarkSeconds);
            tineDecay = PerSample(TineSeconds);
        }

        private double PerSample(double seconds) => Math.Exp(-1.0 / (seconds * sampleRate));

        public bool IsActive { get; private set; }
        public bool IsDamped { get; private set; }

        /// <summary>How loud it is now, or is about to be.</summary>
        public double Level => Math.Max(amp, target);

        /// <param name="brightness">1 = the normal bite of the strike; 0 = nearly a plain sine.</param>
        public void Strike(double hz, double velocity, double brightness = 1.0)
        {
            step = Math.Clamp(hz, 10.0, sampleRate * 0.4) / sampleRate;
            ringDecay = PerSample(Math.Clamp(1.5 * Math.Sqrt(220.0 / Math.Max(20.0, hz)), 0.5, 2.5)); // low notes ring longer
            target = velocity;
            bark = velocity * brightness; // a harder strike is brighter, not only louder
            tine = velocity * brightness;
            IsDamped = false;
            IsActive = velocity > 0;
        }

        public void Damp(double seconds = DefaultDampSeconds)
        {
            dampDecay = PerSample(Math.Max(0.002, seconds));
            IsDamped = true;
        }

        public void Reset()
        {
            amp = target = bark = tine = 0;
            IsActive = false;
        }

        public double GetNextSample()
        {
            if (!IsActive) return 0;
            if (target > 0)
            {
                // Glide to the strike level from wherever the note was, so nothing jumps.
                double diff = target - amp;
                if (Math.Abs(diff) <= attackStep) { amp = target; target = 0; }
                else amp += Math.Sign(diff) * attackStep;
            }
            else amp *= IsDamped ? dampDecay : ringDecay;

            double angle = 2.0 * Math.PI * phase;
            double tone = Math.Sin(angle + (RestIndex + BarkIndex * bark) * Math.Sin(angle));
            double tineStep = step * TineRatio;
            if (tine > 0.001 && tineStep < 0.45) // above that it would alias
            {
                tone += 0.12 * tine * Math.Sin(2.0 * Math.PI * tinePhase);
                tinePhase += tineStep;
                if (tinePhase >= 1.0) tinePhase -= 1.0;
            }
            double sample = tone * amp;
            phase += step;
            if (phase >= 1.0) phase -= 1.0;
            bark *= barkDecay;
            tine *= tineDecay;
            if (amp < 0.0001 && target <= 0) Reset();
            return sample;
        }
    }

    /// <summary>The E-Piano as chord sound (D87): four notes struck and damped together.</summary>
    public sealed class EPianoVoice
    {
        public const int Notes = 4;
        private readonly EPianoNote[] notes = new EPianoNote[Notes];
        private readonly double[] hz = new double[Notes];

        public EPianoVoice(int sampleRate)
        {
            for (int i = 0; i < Notes; i++) notes[i] = new EPianoNote(sampleRate);
        }

        public bool IsActive => Array.Exists(notes, n => n.IsActive);

        /// <summary>Pitch of note <paramref name="index"/>; call <see cref="Strike"/> once after all notes are set.</summary>
        public void SetNote(int index, double frequency) => hz[index] = frequency;

        public void Strike(double velocity)
        {
            for (int i = 0; i < Notes; i++) notes[i].Strike(hz[i], velocity);
        }

        public void Release() { foreach (var n in notes) n.Damp(); }

        public void Reset() { foreach (var n in notes) n.Reset(); }

        public float GetNextSample()
        {
            double sum = 0;
            foreach (var n in notes) sum += n.GetNextSample();
            return (float)sum;
        }
    }

    /// <summary>The E-Piano for playing (D91): every key has its own notes, so several keys give a chord.
    /// When all notes are in use, the quietest one (let-go keys first) makes room.</summary>
    public sealed class EPianoKeys
    {
        public const int Notes = 16;
        private readonly EPianoNote[] notes = new EPianoNote[Notes];
        private readonly long[] owners = new long[Notes];

        public EPianoKeys(int sampleRate)
        {
            for (int i = 0; i < Notes; i++) notes[i] = new EPianoNote(sampleRate);
        }

        public bool IsActive
        {
            get
            {
                foreach (var n in notes) if (n.IsActive) return true;
                return false;
            }
        }

        public void Strike(long owner, double hz, double velocity, double brightness)
        {
            int pick = 0;
            double best = double.MaxValue;
            for (int i = 0; i < Notes; i++)
            {
                double cost = !notes[i].IsActive ? -1 : notes[i].Level + (notes[i].IsDamped ? 0 : 10);
                if (cost < best) { best = cost; pick = i; }
            }
            owners[pick] = owner;
            notes[pick].Strike(hz, velocity, brightness);
        }

        /// <summary>The key is up: its notes fade.</summary>
        public void Release(long owner, double seconds)
        {
            for (int i = 0; i < Notes; i++)
                if (owners[i] == owner && !notes[i].IsDamped) notes[i].Damp(seconds);
        }

        public void ReleaseAll(double seconds)
        {
            foreach (var n in notes) if (!n.IsDamped) n.Damp(seconds);
        }

        public float GetNextSample()
        {
            double sum = 0;
            foreach (var n in notes) sum += n.GetNextSample();
            return (float)sum;
        }
    }
}
