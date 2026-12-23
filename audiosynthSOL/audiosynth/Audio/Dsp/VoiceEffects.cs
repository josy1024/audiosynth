using System;

namespace audiosynth.Core
{
    /// <summary>The voice effects (D75, #128), in picker order: one click goes
    /// Normal → Hall → Echo → Robot → Monster → Mouse → Normal.</summary>
    public enum VoiceEffect { Normal, Hall, Echo, Robot, Monster, Mouse }

    /// <summary>
    /// Voice effects for the microphone (D75, #128): one effect at a time, picked
    /// with a picture button, default <see cref="VoiceEffect.Normal"/>.
    ///
    /// The effect sits before the loop recorder, the headset monitor and the
    /// KARAOKE live path (see MasterGrooveboxProvider.Read): what you hear is
    /// what is recorded, so every layer can have its own voice (a robot below, a
    /// mouse on top) and Export voice contains the effect, because it exports the
    /// recorded loop.
    ///
    /// Hall reuses <see cref="Reverb"/> (the ROOM room), Echo reuses
    /// <see cref="Echo"/> tempo-synced at 3/16, Robot is a ring modulator, and
    /// Monster / Mouse are a <see cref="PitchShifter"/> on a short delay line (no big
    /// FFT): the delay stays small so a click still lands on its step after the
    /// reported delay is compensated (±5 ms, tested).
    ///
    /// Delay: Normal, Hall, Echo and Robot report 0 — their dry path carries the
    /// onset, the hall tail and the echo repeats are the effect itself, not
    /// latency to compensate (compensating them would pull the dry voice early).
    /// Monster and Mouse report the middle of their delay range (5.5 ms); the UI adds
    /// <see cref="DelaySamples"/> to MicLoop.LatencySamples.
    ///
    /// Normal is a true bypass: the input sample comes back exactly, so with
    /// KARAOKE off the output stays bit-identical to before. The other effects
    /// still run warm behind the bypass (a few comb and delay lines), so
    /// switching mid-song has its tail ready and the ~5 ms crossfade between
    /// the old and the new voice does not click. No allocation, no locks:
    /// audio thread. Hall and Echo pass a soft limiter, so even a loud,
    /// dense input stays bounded (below 1.15); Robot and the pitch shifter
    /// can never exceed the input level.
    /// </summary>
    public sealed class VoiceEffects
    {
        public const double HallAmount = 60;       // on the ROOM 0-100 scale
        public const double EchoAmount = 55;       // on the ECHO 0-100 scale
        public const double EchoSixteenths = 3;    // 3/16, tempo-synced like ECHO (D35)
        public const float RobotCarrierHz = 55f;   // ring modulator carrier
        public const int MinLevel = 1, MaxLevel = 5; // D77: effect strength, 5 = full = default
        /// <summary>Semitones per level 1 to 5 (D76, D77). Monster stops at a fifth down: the
        /// octave it had before was much too deep (josy 2026-12-23). Mouse still reaches the octave.</summary>
        private static readonly int[] MonsterSemitones = { -2, -3, -4, -5, -7 };
        private static readonly int[] MouseSemitones = { 3, 5, 7, 9, 12 };
        public const double RampMs = 5;            // crossfade on switching, no click

        private const float RobotFullDepth = 0.85f;
        private const float SoftLimit = 1.15f;     // Hall / Echo ceiling, see class summary

        private readonly Reverb hall;
        private readonly Echo echo;
        private readonly PitchShifter monster;
        private readonly PitchShifter mouse;
        private readonly int pitchDelay;
        private readonly int rampLength;
        private readonly float robotStep;
        private readonly float monsterLowpass;

        private float monsterLow;
        private float robotPhase;
        private float robotDepth = RobotFullDepth;
        private readonly float depthStep;

        private volatile int level = MaxLevel;     // 1 to 5, set from the UI thread
        private int appliedLevel = MaxLevel;       // audio thread
        private volatile int requested;            // VoiceEffect, set from the UI thread
        private VoiceEffect current = VoiceEffect.Normal;
        private VoiceEffect previous = VoiceEffect.Normal;
        private int rampLeft;

        public VoiceEffects(int sampleRate, double minBpm = 40)
        {
            hall = new Reverb(sampleRate, channel: 0)
            {
                Amount = HallAmount,
                Size = 70,
                Decay = 65,
            };
            echo = new Echo(sampleRate, minBpm)
            {
                Amount = EchoAmount,
                Sixteenths = EchoSixteenths,
            };
            monster = new PitchShifter(sampleRate, PitchRatio(VoiceEffect.Monster, MaxLevel));
            mouse = new PitchShifter(sampleRate, PitchRatio(VoiceEffect.Mouse, MaxLevel));
            pitchDelay = (int)Math.Round(PitchShifter.DelayMs / 1000.0 * sampleRate);
            rampLength = Math.Max(1, (int)Math.Round(RampMs / 1000.0 * sampleRate));
            robotStep = 2f * MathF.PI * RobotCarrierHz / sampleRate;
            depthStep = (float)(1.0 - Math.Exp(-1.0 / (0.02 * sampleRate))); // ~20 ms, like Reverb and Echo
            // Monster gets a little darker (one pole, about 1.8 kHz); its delay
            // is a couple of samples and inside the ±5 ms the click test allows.
            monsterLowpass = 1f - MathF.Exp(-2f * MathF.PI * 1800f / sampleRate);
        }

        /// <summary>The picked effect. Set from the UI thread, read on the audio
        /// thread; the switch crossfades over about 5 ms.</summary>
        public VoiceEffect Effect
        {
            get => (VoiceEffect)requested;
            set => requested = (int)value;
        }

        /// <summary>Effect strength 1 to 5 (D77), 5 = full. Set from the UI thread; the audio thread
        /// picks it up, Hall / Echo / Robot glide over about 20 ms, the pitch voices change their speed.</summary>
        public int Level
        {
            get => level;
            set => level = Math.Clamp(value, MinLevel, MaxLevel);
        }

        /// <summary>Pitch factor of Monster / Mouse at a level; 1 for the other voices.</summary>
        public static float PitchRatio(VoiceEffect effect, int level)
        {
            int i = Math.Clamp(level, MinLevel, MaxLevel) - 1;
            int semitones = effect switch
            {
                VoiceEffect.Monster => MonsterSemitones[i],
                VoiceEffect.Mouse => MouseSemitones[i],
                _ => 0,
            };
            return MathF.Pow(2f, semitones / 12f);
        }

        private void ApplyLevel(int value)
        {
            appliedLevel = value;
            hall.Amount = HallAmount * value / MaxLevel;
            echo.Amount = EchoAmount * value / MaxLevel;
            monster.Ratio = PitchRatio(VoiceEffect.Monster, value);
            mouse.Ratio = PitchRatio(VoiceEffect.Mouse, value);
        }

        /// <summary>Tempo the Echo voice follows (set on the audio thread).</summary>
        public double Bpm { set => echo.Bpm = value; }

        /// <summary>Delay this effect adds, in samples: 5.5 ms
        /// for Monster / Mouse, 0 for the rest (dry onset, see class summary).</summary>
        public int DelaySamplesFor(VoiceEffect effect) =>
            effect is VoiceEffect.Monster or VoiceEffect.Mouse ? pitchDelay : 0;

        /// <summary>Delay of the picked effect; added to MicLoop.LatencySamples.</summary>
        public int DelaySamples => DelaySamplesFor(Effect);

        /// <summary>The English word on the picker button.</summary>
        public static string Name(VoiceEffect effect) => effect switch
        {
            VoiceEffect.Hall => "Hall",
            VoiceEffect.Echo => "Echo",
            VoiceEffect.Robot => "Robot",
            VoiceEffect.Monster => "Monster",
            VoiceEffect.Mouse => "Mouse",
            _ => "Normal",
        };

        /// <summary>One click on the picker: the next voice, Mouse wraps to Normal.</summary>
        public static VoiceEffect Next(VoiceEffect effect) =>
            effect >= VoiceEffect.Mouse ? VoiceEffect.Normal : effect + 1;

        /// <summary>One microphone sample through the picked voice.</summary>
        public float Process(float input)
        {
            int wantLevel = level;
            if (wantLevel != appliedLevel) ApplyLevel(wantLevel);
            robotDepth += (RobotFullDepth * appliedLevel / MaxLevel - robotDepth) * depthStep;

            var want = (VoiceEffect)requested;
            if (want != current)
            {
                previous = current;
                current = want;
                rampLeft = rampLength;
            }

            // Every voice runs warm (see class summary), so a switch finds its
            // tail ready; Normal still returns the input exactly.
            float hallOut = Soft(hall.Process(input));
            float echoL = input, echoR = input;
            echo.Process(ref echoL, ref echoR);
            float echoOut = Soft(echoL + echoR - input); // mono sum of the ping-pong
            float robotOut = input * (1f - robotDepth + robotDepth * MathF.Cos(robotPhase));
            robotPhase += robotStep;
            if (robotPhase >= 2f * MathF.PI) robotPhase -= 2f * MathF.PI;
            float monsterOut = Shift(monster, VoiceEffect.Monster, input);
            monsterLow += (monsterOut - monsterLow) * monsterLowpass;
            monsterOut = monsterLow;
            float mouseOut = Shift(mouse, VoiceEffect.Mouse, input);

            float now = Pick(current, input, hallOut, echoOut, robotOut, monsterOut, mouseOut);
            if (rampLeft <= 0) return now;
            float before = Pick(previous, input, hallOut, echoOut, robotOut, monsterOut, mouseOut);
            float t = 1f - rampLeft / (float)rampLength; // 0 → 1 over about 5 ms
            rampLeft--;
            return before * (1f - t) + now * t;
        }

        /// <summary>The search costs a little, so only the voice you hear does it.</summary>
        private float Shift(PitchShifter shifter, VoiceEffect effect, float input)
        {
            if (current == effect || (previous == effect && rampLeft > 0)) return shifter.Process(input);
            shifter.Feed(input);
            return 0f;
        }

        private static float Pick(VoiceEffect effect, float input, float hall, float echo,
            float robot, float monster, float mouse) => effect switch
            {
                VoiceEffect.Hall => hall,
                VoiceEffect.Echo => echo,
                VoiceEffect.Robot => robot,
                VoiceEffect.Monster => monster,
                VoiceEffect.Mouse => mouse,
                _ => input, // Normal: true bypass, the sample itself
            };

        private static float Soft(float x) => SoftLimit * MathF.Tanh(x / SoftLimit);
    }

    /// <summary>
    /// Pitch shifter for Monster / Mouse: one tap reads the delay line faster or slower than it is
    /// written, which is what shifts the pitch. When the tap gets too close or too far it jumps by whole
    /// periods of the voice (the lag where the signal looks most like itself) with a 1.5 ms crossfade, so
    /// the waves line up: the tone stays exactly on the shifted note. Two fixed taps cancelled some notes
    /// (300 Hz in, no 150 or 600 Hz out). The delay stays between 0 and about 11 ms, so a click still
    /// lands on its step. No allocation, no locks: audio thread.
    /// </summary>
    public sealed class PitchShifter
    {
        public const double MinLagMs = 2.5;  // 400 Hz
        public const double MaxLagMs = 9;    // about 110 Hz: children and most grown-ups
        public const double FadeMs = 1.5;
        public const double CompareMs = 9;
        public const double DelayMs = 5.5;   // middle of the range, reported for the latency compensation

        private float ratio;
        private readonly float[] line;
        private readonly int minLag, maxLag, fade, compare;
        private readonly float far;
        private float near;
        private int write;
        private float delay;
        private float oldDelay;
        private int fadeLeft;

        public PitchShifter(int sampleRate, float ratio)
        {
            int Samples(double ms) => Math.Max(4, (int)Math.Round(ms / 1000.0 * sampleRate));
            minLag = Samples(MinLagMs);
            maxLag = Samples(MaxLagMs);
            fade = Samples(FadeMs);
            compare = Samples(CompareMs);
            Ratio = ratio;
            far = maxLag + 1f;
            delay = ratio > 1f ? far : near;
            line = new float[maxLag * 2 + compare + fade + 16];
        }

        /// <summary>Pitch factor, changed on the audio thread (D77). It must stay on its side of 1:
        /// a deep voice stays deep, a high one high. The tap keeps its place, so nothing clicks.</summary>
        public float Ratio
        {
            get => ratio;
            set
            {
                ratio = value;
                // Mouse eats up to one sample of delay per sample, also during the fade. The same distance
                // at every level keeps the delay range, and so the reported delay, the same.
                near = value > 1f ? fade + 1f : 1f;
            }
        }

        /// <summary>Keeps the line filled while another voice is picked, without the search.</summary>
        public void Feed(float input)
        {
            line[write] = input;
            write = write + 1 == line.Length ? 0 : write + 1;
        }

        public float Process(float input)
        {
            line[write] = input;
            if (fadeLeft == 0 && (ratio > 1f ? delay <= near : delay >= far))
            {
                float lag = BestLag();
                oldDelay = delay;
                delay += ratio > 1f ? lag : -lag;
                fadeLeft = fade;
            }

            float y = Read(delay);
            float drift = 1f - ratio;
            if (fadeLeft > 0)
            {
                float t = fadeLeft / (float)fade; // 1 to 0: the old tap leaves
                y = y * (1f - t) + Read(oldDelay) * t;
                oldDelay = Math.Max(0f, oldDelay + drift);
                fadeLeft--;
            }
            delay = Math.Max(0f, delay + drift);
            write = write + 1 == line.Length ? 0 : write + 1;
            return y;
        }

        /// <summary>The jump that fits best: normalised correlation of the last samples before the
        /// tap with those one lag away, first every second lag, then the neighbours. The top is
        /// interpolated between samples, because rounded jumps would add up to a small detune.</summary>
        private float BestLag()
        {
            int from = (int)delay;
            int best = minLag;
            float top = float.MinValue;
            for (int lag = minLag; lag <= maxLag; lag += 2)
            {
                float score = Score(lag, from);
                if (score > top) { top = score; best = lag; }
            }

            float left = Score(best - 1, from), right = Score(best + 1, from);
            if (left > top) { best--; right = top; top = left; left = Score(best - 1, from); }
            else if (right > top) { best++; left = top; top = right; right = Score(best + 1, from); }
            float bend = left - 2f * top + right;
            float exact = bend < 0f ? best + Math.Clamp(0.5f * (left - right) / bend, -0.5f, 0.5f) : best;
            return Math.Min(exact, maxLag);
        }

        private float Score(int lag, int from)
        {
            int a = Index(from), b = Index(ratio > 1f ? from + lag : from - lag);
            float dot = 0f, energy = 1e-9f;
            for (int k = 0; k < compare; k += 2)
            {
                float x = line[a], z = line[b];
                dot += x * z;
                energy += z * z;
                a -= 2; if (a < 0) a += line.Length;
                b -= 2; if (b < 0) b += line.Length;
            }
            return dot / MathF.Sqrt(energy);
        }

        private int Index(int back)
        {
            int i = write - back;
            return i < 0 ? i + line.Length : i;
        }

        private float Read(float back)
        {
            float pos = write - back;
            if (pos < 0f) pos += line.Length;
            int i0 = (int)pos;
            float frac = pos - i0;
            if (i0 >= line.Length) i0 = 0;
            // At delay 0 there is no newer sample yet: frac is 0 there, so the next cell does not count.
            int i1 = i0 + 1 == line.Length ? 0 : i0 + 1;
            return line[i0] * (1f - frac) + line[i1] * frac;
        }
    }
}
