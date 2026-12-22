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
    /// mouse on top) and Export WAV contains the effect, because it exports the
    /// recorded loop.
    ///
    /// Hall reuses <see cref="Reverb"/> (the ROOM room), Echo reuses
    /// <see cref="Echo"/> tempo-synced at 3/16, Robot is a ring modulator, and
    /// Monster / Mouse are a small two-tap delay-line pitch shifter (10 ms
    /// window, no big FFT): the window stays small so a click still lands on its
    /// step after the reported delay is compensated (±5 ms, tested).
    ///
    /// Delay: Normal, Hall, Echo and Robot report 0 — their dry path carries the
    /// onset, the hall tail and the echo repeats are the effect itself, not
    /// latency to compensate (compensating them would pull the dry voice early).
    /// Monster and Mouse report half the pitch window (5 ms); the UI adds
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
        public const double PitchWindowMs = 10;    // two-tap window, Monster + Mouse
        public const float MonsterRatio = 0.5f;    // deep
        public const float MouseRatio = 2.0f;      // high
        public const double RampMs = 5;            // crossfade on switching, no click

        private const float SoftLimit = 1.15f;     // Hall / Echo ceiling, see class summary

        private readonly Reverb hall;
        private readonly Echo echo;
        private readonly float[] pitchLine;
        private readonly int pitchWindow;
        private readonly int rampLength;
        private readonly float robotStep;
        private readonly float monsterLowpass;

        private int pitchWrite;
        private float monsterPhase;
        private float mousePhase;
        private float monsterLow;
        private float robotPhase;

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
            pitchWindow = Math.Max(16, (int)Math.Round(PitchWindowMs / 1000.0 * sampleRate));
            pitchLine = new float[pitchWindow + 4];
            rampLength = Math.Max(1, (int)Math.Round(RampMs / 1000.0 * sampleRate));
            robotStep = 2f * MathF.PI * RobotCarrierHz / sampleRate;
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

        /// <summary>Tempo the Echo voice follows (set on the audio thread).</summary>
        public double Bpm { set => echo.Bpm = value; }

        /// <summary>Delay this effect adds, in samples: half the pitch window
        /// for Monster / Mouse, 0 for the rest (dry onset, see class summary).</summary>
        public int DelaySamplesFor(VoiceEffect effect) =>
            effect is VoiceEffect.Monster or VoiceEffect.Mouse ? pitchWindow / 2 : 0;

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
            float robotOut = input * (0.15f + 0.85f * MathF.Cos(robotPhase));
            robotPhase += robotStep;
            if (robotPhase >= 2f * MathF.PI) robotPhase -= 2f * MathF.PI;
            pitchLine[pitchWrite] = input;
            float monsterOut = Pitch(MonsterRatio, ref monsterPhase);
            monsterLow += (monsterOut - monsterLow) * monsterLowpass;
            monsterOut = monsterLow;
            float mouseOut = Pitch(MouseRatio, ref mousePhase);
            pitchWrite = pitchWrite + 1 == pitchLine.Length ? 0 : pitchWrite + 1;

            float now = Pick(current, input, hallOut, echoOut, robotOut, monsterOut, mouseOut);
            if (rampLeft <= 0) return now;
            float before = Pick(previous, input, hallOut, echoOut, robotOut, monsterOut, mouseOut);
            float t = 1f - rampLeft / (float)rampLength; // 0 → 1 over about 5 ms
            rampLeft--;
            return before * (1f - t) + now * t;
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

        /// <summary>Two-tap delay-line pitch shifter: two reads of the same line,
        /// half a window apart, crossfaded with sin²/cos² (the gains always sum
        /// to 1, so the output never exceeds the input level). The read delay
        /// drifts at (1 − ratio), which is what shifts the pitch; when a tap
        /// wraps its gain is 0, so the wrap does not click.</summary>
        private float Pitch(float ratio, ref float phase)
        {
            float p = phase;
            float s = MathF.Sin(MathF.PI * p);
            float c = MathF.Cos(MathF.PI * p);
            float y = s * s * ReadDelay(p * pitchWindow)
                    + c * c * ReadDelay((p < 0.5f ? p + 0.5f : p - 0.5f) * pitchWindow);
            phase = p + (1f - ratio) / pitchWindow;
            if (phase >= 1f) phase -= 1f;
            else if (phase < 0f) phase += 1f;
            return y;
        }

        private float ReadDelay(float delay)
        {
            float pos = pitchWrite - delay;
            while (pos < 0f) pos += pitchLine.Length;
            int i0 = (int)pos;
            float frac = pos - i0;
            int i1 = i0 + 1 == pitchLine.Length ? 0 : i0 + 1;
            return pitchLine[i0] * (1f - frac) + pitchLine[i1] * frac;
        }
    }
}
