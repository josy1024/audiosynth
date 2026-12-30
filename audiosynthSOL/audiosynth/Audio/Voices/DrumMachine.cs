using System;
using audiosynth.Core;
using NAudio.Wave;

namespace audiosynth
{
    public enum DrumInstrument
    {
        Kick = 0,
        Snare = 1,
        HiHat = 2,
        Clap = 3
    }

    public enum DrumPatternType
    {
        House = 0,
        AcidElectro = 1,
        Breakbeat = 2,
        HalfTime = 3,
        Minimal = 4,
        Custom = 5,
        // D25 (#47): more built-in grooves. After Custom, so saved presets keep their numbers.
        Disco = 6,
        HipHop = 7,
        Reggaeton = 8,
        Techno = 9,
        Rock = 10,
        Shuffle = 11,
        // D49: DnB pack.
        DnbTwoStep = 12,
        DnbRolling = 13
    }

    public static class DrumPatterns
    {
        /// <summary>The highest groove number; loading a sound keeps every groove up to here.</summary>
        public const DrumPatternType Last = DrumPatternType.DnbRolling;
    }

    /// <summary>
    /// Synthesized 808/PO-32 style drum machine engine.
    /// Provides punchy Kick, snappy Snare, Closed/Open Hi-Hats, and Multi-Burst Clap,
    /// with a 4x16 editable step grid for PO-32 style step recording.
    /// </summary>
    public class DrumMachine : ISampleProvider
    {
        private readonly int sampleRate;
        private readonly Random random = new Random();

        public WaveFormat WaveFormat { get; }

        public bool IsEnabled { get; set; } = true;

        private DrumPatternType _pattern = DrumPatternType.House;
        public DrumPatternType Pattern
        {
            get => _pattern;
            set
            {
                _pattern = value;
                if (value != DrumPatternType.Custom)
                {
                    LoadPatternPreset(value);
                }
            }
        }

        public float MasterVolume { get; set; } = 0.8f;
        public float KickVolume { get; set; } = 1.0f;
        public float SnareVolume { get; set; } = 0.8f;
        public float HatVolume { get; set; } = 0.65f;
        public float ClapVolume { get; set; } = 0.85f;

        /// <summary>The kit coefficients for this sample rate. Swapped as one immutable
        /// object, so the audio thread always reads a complete kit (D21).</summary>
        private sealed class KitCoefficients
        {
            public KitCoefficients(DrumKit source, double tune, double decay, int sampleRate)
            {
                Source = source;
                var kit = source.Varied(tune, decay); // D84
                Kit = kit;
                TuneFactor = Math.Pow(2, tune / 12);
                SnareAttackStep = kit.SnareAttackMs > 0 ? 1000.0 / (kit.SnareAttackMs * sampleRate) : 0;
                KickSweep = DrumKits.SweepPerSample(kit.KickStartHz, kit.KickEndHz, kit.KickSweepMs, sampleRate);
                KickDecay = DrumKits.DecayPerSample(kit.KickDecayMs, sampleRate);
                KickClickDecay = DrumKits.DecayPerSample(10.36, sampleRate);
                SnareDecay = DrumKits.DecayPerSample(kit.SnareDecayMs, sampleRate);
                HatClosedDecay = DrumKits.DecayPerSample(kit.HatClosedMs, sampleRate);
                HatOpenDecay = DrumKits.DecayPerSample(kit.HatOpenMs, sampleRate);
                ClapBurstSamples = Math.Max(1, (int)(kit.ClapBurstMs * sampleRate / 1000.0));
                ClapBurstDecay = DrumKits.DecayPerSample(783, sampleRate);
                ClapTailDecay = DrumKits.DecayPerSample(kit.ClapTailMs, sampleRate);
            }
            /// <summary>The kit as picked; <see cref="Kit"/> has TUNE and DECAY applied.</summary>
            public DrumKit Source { get; }
            public DrumKit Kit { get; }
            public double SnareAttackStep { get; }
            /// <summary>TUNE as a frequency factor, for the NATURAL 0 hat, which keeps its own pitch (D28).</summary>
            public double TuneFactor { get; }
            public double KickSweep { get; }
            public double KickDecay { get; }
            public double KickClickDecay { get; }
            public double SnareDecay { get; }
            public double HatClosedDecay { get; }
            public double HatOpenDecay { get; }
            public int ClapBurstSamples { get; }
            public double ClapBurstDecay { get; }
            public double ClapTailDecay { get; }
        }

        private volatile KitCoefficients kit;

        /// <summary>Natural amount 0-100 (D28): 0 = today's sound exactly (every
        /// natural path below is skipped), more = Feel, real filters, 808 hat,
        /// stereo + room, drum bus + sidechain. Clamped; NaN reads as 0.</summary>
        public double NaturalAmount
        {
            get => naturalAmount;
            set => naturalAmount = double.IsFinite(value) ? Math.Clamp(value, 0.0, 100.0) : 0.0;
        }
        private double naturalAmount;
        private double Natural01 => NaturalDrums.Amount01(naturalAmount);
        private int hitCount;
        private double Variation() => NaturalAmount<=0?1.0:1.0+(((hitCount++*37)%21)-10)/10.0*0.12*(NaturalAmount/100.0);

        // Natural voices (D28): one SVF per filtered voice, state kept across hits
        // like an analog filter; only fed while Natural > 0, so 0 stays legacy.
        private readonly StateVariableFilter snareFilter;
        private readonly StateVariableFilter hatFilter;
        private readonly StateVariableFilter clapFilterSvf;
        private readonly double[] hat808Phase = new double[NaturalDrums.Hat808Partials.Length];
        private readonly SidechainDucker ducker;

        /// <summary>Bass gain from the kick sidechain (D28), advanced per drum
        /// sample; exactly 1 while Natural is 0 or no kick has ducked.</summary>
        public double SidechainGain { get; private set; } = 1.0;

        // Feel (humanize) queue: hits waiting out their deterministic delay.
        // Fixed size, no allocation in the audio path; a full queue drops the oldest.
        private struct PendingHit { public int DelaySamples; public DrumInstrument Instrument; public bool OpenHat; public double Velocity; }
        private readonly PendingHit[] pending = new PendingHit[64];
        private int pendingCount;
        public DrumKit Kit
        {
            get => kit.Source;
            set => kit = new KitCoefficients(value ?? DrumKits.Standard, tune, decay, sampleRate);
        }

        private double tune, decay = 100;

        /// <summary>TUNE (D84): the whole kit up or down, −12 to +12 semitones, 0 = the kit itself.</summary>
        public double Tune
        {
            get => tune;
            set
            {
                tune = double.IsFinite(value) ? Math.Clamp(value, -12, 12) : 0;
                kit = new KitCoefficients(kit.Source, tune, decay, sampleRate);
            }
        }

        /// <summary>DECAY (D84): how long the whole kit rings, 25 to 175 %, 100 = the kit itself.</summary>
        public double Decay
        {
            get => decay;
            set
            {
                decay = double.IsFinite(value) ? Math.Clamp(value, 25, 175) : 100;
                kit = new KitCoefficients(kit.Source, tune, decay, sampleRate);
            }
        }

        private double drive;
        private volatile NaturalDrums.DriveShape? driveShape; // null = off, the stage is skipped

        /// <summary>DRUM DRIVE (D126): 0 to 100 %, 0 = the sound as before, more = crunch at about the same loudness.</summary>
        public double Drive
        {
            get => drive;
            set
            {
                drive = double.IsFinite(value) ? Math.Clamp(value, 0, 100) : 0;
                driveShape = drive > 0 ? new NaturalDrums.DriveShape(drive / 100) : null;
            }
        }

        /// <summary>D82: the kit's own filters are fully in from here on, so the start value 10 % already has them.</summary>
        private const double FullVoicingAt = 0.10;
        private double Voicing01 => Math.Min(1.0, Natural01 / FullVoicingAt);

        // D83: ride cymbal partials (Hz, inharmonic) and their share; brush swell; 8-bit hold.
        private static readonly double[] PingPartials = { 2650, 3420, 4310, 5870 };
        private static readonly double[] PingShare = { 0.4, 0.28, 0.2, 0.12 };
        private readonly double[] pingPhase = new double[4];
        private double snareSwell = 1.0;
        private double crushPhase = 1.0, crushL, crushR;
        private const double CrushSteps = 32;

        // Metallic hat partials (inharmonic square waves), Hz.
        private static readonly double[] HatPartials = { 540, 800, 1157, 1505 };
        private readonly double[] hatPartialPhase = new double[4];
        private double snareRingPhase;

        // 4 instruments x 16 steps PO-32 editable grid
        private readonly bool[,] stepGrid = new bool[4, 16];

        /// <summary>D111: strength of the hit on each step, 1 = full. Steps switched on by hand are full.</summary>
        private readonly double[,] stepLevel = FullLevels();
        public const double MinStepLevel = 0.05;

        private static double[,] FullLevels()
        {
            var levels = new double[4, 16];
            for (int r = 0; r < 4; r++) for (int s = 0; s < 16; s++) levels[r, s] = 1.0;
            return levels;
        }

        /// <summary>D25: the hi-hat on this step plays open. Default = steps 3/7/11/15 (the sound before 0.4).</summary>
        private readonly bool[] openHat = DefaultOpenHats();

        /// <summary>The open hats every groove had before D25: the off-beats 3, 7, 11, 15.</summary>
        public static bool[] DefaultOpenHats()
        {
            var lane = new bool[16];
            for (int s = 0; s < 16; s++) lane[s] = s % 4 == 2;
            return lane;
        }

        // --- Natural rest (D28, D40). Only touched while Natural > 0, so 0 stays bit-exact. ---
        private int varCount;                     // running hit number for pitch/decay variation
        private double kickDecayCoef, snareDecayCoef, snareToneDecay, snareTone2Decay, hatDecayVar = 1.0, clapTailCoef;
        private double snareToneHz, snarePitchEnv, snareToneAmp, snareTone2Amp, snareTone2Phase;
        private readonly double snarePitchDecay;
        private int kickHold;
        private double kickBlipPhase;
        private readonly int[] clapEdges = new int[9];
        private readonly double[] lastVoice = new double[4];
        private readonly double[] declickOffset = new double[4];
        private readonly double[] declickFade = new double[4];
        private readonly bool[] declickArm = new bool[4];
        private readonly double declickStep;

        /// <summary>Re-trigger without a click (D28): the jump from the old voice to the new hit
        /// fades out over 2.5 ms instead of snapping. Natural &gt; 0 only.</summary>
        private double Declick(int voice, double v)
        {
            if (declickArm[voice]) { declickOffset[voice] = lastVoice[voice] - v; declickFade[voice] = 1.0; declickArm[voice] = false; }
            if (declickFade[voice] > 0.0)
            {
                v += declickOffset[voice] * declickFade[voice];
                declickFade[voice] = Math.Max(0.0, declickFade[voice] - declickStep);
            }
            lastVoice[voice] = v;
            return v;
        }

        private double Vary(int salt, double depth) =>
            1.0 + NaturalDrums.HitVariation(varCount, salt) * depth * Natural01;

        // --- Kick Voice State ---
        private double kickPhase;
        private double kickCurrentFreq;
        private double kickAmp;
        private double kickClickAmp;

        // --- Snare Voice State ---
        private double snareTonePhase;
        private double snareAmp;
        private double snareNoiseFilter;

        // --- Hi-Hat Voice State ---
        private double hatAmp;
        private double hatNoiseFilter;
        private bool hatOpen;

        // --- Clap Voice State (808/PO-32 3-burst handclap) ---
        private double clapAmp;
        private int clapSampleCounter;
        private double clapFilter;

        public DrumMachine(int sampleRate = 44100)
        {
            this.sampleRate = sampleRate;
            snareFilter = new StateVariableFilter(sampleRate);
            hatFilter = new StateVariableFilter(sampleRate);
            clapFilterSvf = new StateVariableFilter(sampleRate);
            ducker = new SidechainDucker(sampleRate);
            declickStep = 1.0 / (0.0025 * sampleRate);
            snarePitchDecay = Math.Exp(-1.0 / (0.015 * sampleRate));
            kit = new KitCoefficients(DrumKits.Standard, 0, 100, sampleRate);
            WaveFormat = WaveFormat.CreateIeeeFloatWaveFormat(sampleRate, 1);
            LoadPatternPreset(DrumPatternType.House);
        }

        public void LoadPatternPreset(DrumPatternType preset)
        {
            Array.Clear(stepGrid, 0, stepGrid.Length);
            ImportLevels(null);
            Array.Copy(DefaultOpenHats(), openHat, 16);
            if (LoadNewGroove(preset)) return;
            for (int s = 0; s < 16; s++)
            {
                switch (preset)
                {
                    case DrumPatternType.AcidElectro:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s == 0 || s == 6 || s == 8 || s == 14);
                        stepGrid[(int)DrumInstrument.Snare, s] = (s == 4 || s == 12);
                        stepGrid[(int)DrumInstrument.HiHat, s] = true;
                        stepGrid[(int)DrumInstrument.Clap, s] = (s == 12);
                        break;

                    case DrumPatternType.Breakbeat:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s == 0 || s == 3 || s == 10);
                        stepGrid[(int)DrumInstrument.Snare, s] = (s == 4 || s == 12 || s == 15);
                        stepGrid[(int)DrumInstrument.HiHat, s] = (s % 2 == 0 || s == 7);
                        stepGrid[(int)DrumInstrument.Clap, s] = (s == 4);
                        break;

                    case DrumPatternType.HalfTime:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s == 0 || s == 10);
                        stepGrid[(int)DrumInstrument.Snare, s] = (s == 8);
                        stepGrid[(int)DrumInstrument.HiHat, s] = (s % 2 == 0);
                        stepGrid[(int)DrumInstrument.Clap, s] = (s == 8);
                        break;

                    case DrumPatternType.Minimal:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s % 4 == 0);
                        stepGrid[(int)DrumInstrument.HiHat, s] = (s % 4 == 2);
                        break;

                    case DrumPatternType.House:
                    default:
                        stepGrid[(int)DrumInstrument.Kick, s] = (s % 4 == 0);
                        stepGrid[(int)DrumInstrument.Snare, s] = (s == 4 || s == 12);
                        stepGrid[(int)DrumInstrument.HiHat, s] = (s % 2 == 0);
                        stepGrid[(int)DrumInstrument.Clap, s] = (s == 12);
                        break;
                }
            }
        }

        /// <summary>D25 grooves, written as 16 steps per lane: x = hit, o = open hat (hat lane only).</summary>
        private bool LoadNewGroove(DrumPatternType preset)
        {
            var (kick, snare, hat, clap) = preset switch
            {
                DrumPatternType.Disco => ("x...x...x...x...", "....x.......x...", "x.o.x.o.x.o.x.o.", "....x.......x..."),
                DrumPatternType.HipHop => ("x......x..x.....", "....x.......x...", "x.x.x.x.x.x.x.o.", "................"),
                DrumPatternType.Reggaeton => ("x...x...x...x...", "...x..x....x..x.", "x.x.x.x.x.x.x.x.", "................"),
                DrumPatternType.Techno => ("x...x...x...x...", "................", "..o...o...o...o.", "....x.......x..."),
                DrumPatternType.Rock => ("x.......x.x.....", "....x.......x...", "x.x.x.x.x.x.x.o.", "................"),
                DrumPatternType.Shuffle => ("x.......x..x....", "....x.......x...", "x..xx..xx..xx..x", "................"),
                // D49: kick on 1 and the and of 3, snare on 2 and 4; Rolling adds 16th hats and a second kick.
                DrumPatternType.DnbTwoStep => ("x.........x.....", "....x.......x...", "x.x.x.x.x.x.x.o.", "................"),
                DrumPatternType.DnbRolling => ("x.........x..x..", "....x.......x...", "xxxxxxxxxxxxxxo.", "................"),
                _ => (null as string, "", "", ""),
            };
            if (kick == null) return false;
            for (int s = 0; s < 16; s++)
            {
                stepGrid[(int)DrumInstrument.Kick, s] = kick[s] == 'x';
                stepGrid[(int)DrumInstrument.Snare, s] = snare[s] == 'x';
                stepGrid[(int)DrumInstrument.HiHat, s] = hat[s] is 'x' or 'o';
                stepGrid[(int)DrumInstrument.Clap, s] = clap[s] == 'x';
                openHat[s] = hat[s] == 'o';
            }
            return true;
        }

        /// <summary>D25: does the hi-hat on this step play open?</summary>
        public bool IsOpenHat(int step) => step is >= 0 and < 16 && openHat[step];

        public void SetOpenHat(int step, bool open)
        {
            if (step < 0 || step >= 16) return;
            openHat[step] = open;
            _pattern = DrumPatternType.Custom;
        }

        /// <summary>LOUD (D139): true = the hi-hats between the beats (steps 3, 7, 11, 15) play open. All of them open
        /// was one carpet of noise. The grid itself stays as it is.</summary>
        public Func<bool> OffbeatHatsOpen { get; set; } = () => false;

        private bool PlaysOpen(int s) => openHat[s] || (s % 4 == 2 && OffbeatHatsOpen());

        public bool[] ExportOpenHats() => (bool[])openHat.Clone();

        /// <summary>Null (presets before D25) = the old open hats on steps 3/7/11/15, so they sound as before.</summary>
        public void ImportOpenHats(bool[]? lane)
        {
            Array.Copy(lane is { Length: 16 } ? lane : DefaultOpenHats(), openHat, 16);
        }

        public bool GetStep(DrumInstrument inst, int step)
        {
            if (step < 0 || step >= 16) return false;
            return stepGrid[(int)inst, step];
        }

        public void SetStep(DrumInstrument inst, int step, bool active)
        {
            if (step < 0 || step >= 16) return;
            if (!stepGrid[(int)inst, step]) stepLevel[(int)inst, step] = 1.0;
            stepGrid[(int)inst, step] = active;
            _pattern = DrumPatternType.Custom;
        }

        public void ToggleStep(DrumInstrument inst, int step)
        {
            if (step < 0 || step >= 16) return;
            stepLevel[(int)inst, step] = 1.0;
            stepGrid[(int)inst, step] = !stepGrid[(int)inst, step];
            _pattern = DrumPatternType.Custom;
        }

        /// <summary>The 16 steps of one instrument (copy).</summary>
        public bool[] ExportLane(DrumInstrument inst)
        {
            var lane = new bool[16];
            for (int s = 0; s < 16; s++) lane[s] = stepGrid[(int)inst, s];
            return lane;
        }

        /// <summary>Steps of one instrument; without <paramref name="levels"/> every hit is full (D111).</summary>
        public void ImportLane(DrumInstrument inst, bool[]? lane, IReadOnlyList<double>? levels = null)
        {
            if (lane is not { Length: 16 }) return;
            for (int s = 0; s < 16; s++)
            {
                stepLevel[(int)inst, s] = levels is { Count: 16 } ? SafeLevel(levels[s]) : 1.0;
                stepGrid[(int)inst, s] = lane[s];
            }
        }

        public double GetLevel(DrumInstrument inst, int step) => step is >= 0 and < 16 ? stepLevel[(int)inst, step] : 1.0;

        /// <summary>The 16 hit strengths of one instrument (copy).</summary>
        public double[] ExportLaneLevels(DrumInstrument inst)
        {
            var levels = new double[16];
            for (int s = 0; s < 16; s++) levels[s] = stepLevel[(int)inst, s];
            return levels;
        }

        /// <summary>All 64 hit strengths (D111), or null when every hit is full, like in sounds saved before.</summary>
        public double[]? ExportLevels()
        {
            var flat = new double[4 * 16];
            bool quiet = false;
            for (int r = 0; r < 4; r++)
                for (int s = 0; s < 16; s++)
                {
                    flat[r * 16 + s] = stepGrid[r, s] ? stepLevel[r, s] : 1.0;
                    quiet |= flat[r * 16 + s] < 1.0;
                }
            return quiet ? flat : null;
        }

        /// <summary>After <see cref="ImportGridFlat"/>; null = every hit full.</summary>
        public void ImportLevels(double[]? flat)
        {
            for (int r = 0; r < 4; r++)
                for (int s = 0; s < 16; s++)
                    stepLevel[r, s] = flat is { Length: 64 } ? SafeLevel(flat[r * 16 + s]) : 1.0;
        }

        private static double SafeLevel(double level) => double.IsFinite(level) ? Math.Clamp(level, MinStepLevel, 1.0) : 1.0;

        /// <summary>Empty one instrument's 16 steps (hold key 3).</summary>
        public void ClearLane(DrumInstrument inst)
        {
            for (int s = 0; s < 16; s++) stepGrid[(int)inst, s] = false;
        }

        /// <summary>Empty the whole drum grid, open hats too (SIMPLE Reset Drums, #113).
        /// The groove becomes Custom, so no built-in name claims the empty grid.</summary>
        public void ClearAll()
        {
            Array.Clear(stepGrid, 0, stepGrid.Length);
            Array.Clear(openHat, 0, openHat.Length);
            _pattern = DrumPatternType.Custom;
        }

        public bool[] ExportGridFlat()
        {
            bool[] flat = new bool[4 * 16];
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 16; c++)
                    flat[r * 16 + c] = stepGrid[r, c];
            return flat;
        }

        public void ImportGridFlat(bool[] flat)
        {
            if (flat == null || flat.Length != 64) return;
            ImportLevels(null); // the caller brings the strengths, if there are any
            for (int r = 0; r < 4; r++)
                for (int c = 0; c < 16; c++)
                    stepGrid[r, c] = flat[r * 16 + c];
            _pattern = DrumPatternType.Custom;
        }

        public void TriggerInstrument(DrumInstrument inst)
        {
            switch (inst)
            {
                case DrumInstrument.Kick: TriggerKick(); break;
                case DrumInstrument.Snare: TriggerSnare(); break;
                case DrumInstrument.HiHat: TriggerHat(isOpen: false); break;
                case DrumInstrument.Clap: TriggerClap(); break;
            }
        }

        public void TriggerStep(int stepIndex)
        {
            if (!IsEnabled) return;

            int s = stepIndex & 15;
            double a = Natural01;
            if (a <= 0.0)
            {
                // Natural 0: hits land on the grid, exactly as before D28.
                if (stepGrid[(int)DrumInstrument.Kick, s]) TriggerKick(stepLevel[(int)DrumInstrument.Kick, s]);
                if (stepGrid[(int)DrumInstrument.Snare, s]) TriggerSnare(stepLevel[(int)DrumInstrument.Snare, s]);
                if (stepGrid[(int)DrumInstrument.HiHat, s]) TriggerHat(PlaysOpen(s), stepLevel[(int)DrumInstrument.HiHat, s]);
                if (stepGrid[(int)DrumInstrument.Clap, s]) TriggerClap(stepLevel[(int)DrumInstrument.Clap, s]);
                return;
            }
            // Feel (D28): each hit waits its deterministic delay (see NaturalDrums).
            // Manual pad hits (TriggerInstrument) stay immediate: playing is playing.
            // D40: grid hits get accents on the beats, empty steps may get quiet ghost notes
            // (snare and hat only, and only on a lane that plays at all).
            for (int inst = 0; inst < 4; inst++)
            {
                double velocity;
                if (stepGrid[inst, s]) velocity = NaturalDrums.AccentGain(s, a) * stepLevel[inst, s];
                else if (NaturalDrums.Ghost(inst, s, a) && LaneHasHits(inst)) velocity = NaturalDrums.GhostVelocity;
                else continue;
                int delay = (int)Math.Round(NaturalDrums.FeelDelayMs(inst, s, a) * sampleRate / 1000.0);
                EnqueuePending(new PendingHit
                {
                    DelaySamples = delay,
                    Instrument = (DrumInstrument)inst,
                    OpenHat = inst == (int)DrumInstrument.HiHat && stepGrid[inst, s] && PlaysOpen(s),
                    Velocity = velocity,
                });
            }
        }

        private bool LaneHasHits(int inst)
        {
            for (int i = 0; i < 16; i++) if (stepGrid[inst, i]) return true;
            return false;
        }

        private void EnqueuePending(PendingHit hit)
        {
            if (pendingCount == pending.Length)
            {
                Array.Copy(pending, 1, pending, 0, pending.Length - 1); // drop oldest
                pendingCount--;
            }
            pending[pendingCount++] = hit;
        }

        /// <summary>Fire Feel-delayed hits whose time has come (audio thread, per sample).</summary>
        private void ProcessPending()
        {
            for (int i = 0; i < pendingCount; i++)
            {
                if (pending[i].DelaySamples > 0) { pending[i].DelaySamples--; continue; }
                var hit = pending[i];
                Array.Copy(pending, i + 1, pending, i, pendingCount - i - 1);
                pendingCount--;
                i--;
                switch (hit.Instrument)
                {
                    case DrumInstrument.Kick: TriggerKick(hit.Velocity); break;
                    case DrumInstrument.Snare: TriggerSnare(hit.Velocity); break;
                    case DrumInstrument.HiHat: TriggerHat(hit.OpenHat, hit.Velocity); break;
                    case DrumInstrument.Clap: TriggerClap(hit.Velocity); break;
                }
            }
        }

        public void TriggerKick() => TriggerKick(1.0);
        public void TriggerSnare() => TriggerSnare(1.0);
        public void TriggerHat(bool isOpen = false) => TriggerHat(isOpen, 1.0);
        public void TriggerClap() => TriggerClap(1.0);

        private void TriggerKick(double velocity)
        {
            double a = Natural01;
            if (a > 0.0) declickArm[0] = kickAmp > 0.001;
            kickPhase = 0.0;
            kickCurrentFreq = kit.Kit.KickStartHz; // pitch sweep start
            kickAmp = Variation() * velocity;
            kickClickAmp = Math.Min(1.0, velocity); // a quiet kick has a quiet click (D111)
            if (a > 0.0)
            {
                // D28: ±1.5 % pitch and ±5 % decay per hit, a short hold before the decay, a pitched click.
                varCount++;
                kickCurrentFreq *= Vary(1, 0.015);
                kickDecayCoef = Math.Pow(kit.KickDecay, 1.0 / Vary(2, 0.05));
                kickHold = (int)(0.008 * sampleRate * a);
                kickBlipPhase = 0.0;
            }
            ducker.Trigger(Natural01); // sidechain: kick ducks the bass (D28)
        }

        private void TriggerSnare(double velocity)
        {
            double a = Natural01;
            if (a > 0.0) declickArm[1] = snareAmp > 0.001;
            snareTonePhase = 0.0;
            snareRingPhase = 0.0;
            snareAmp = Variation() * velocity;
            snareNoiseFilter = 0.0;
            snareSwell = kit.SnareAttackStep > 0 ? 0.0 : 1.0; // D83 brush
            if (a > 0.0)
            {
                // D28: two tones with their own (shorter) decays, a noise envelope apart from them,
                // a small pitch drop at the start, ±1.5 % pitch and ±5 % decay per hit.
                varCount++;
                snareToneHz = kit.Kit.SnareToneHz * Vary(3, 0.015);
                snareDecayCoef = Math.Pow(kit.SnareDecay, 1.0 / Vary(4, 0.05));
                snareToneDecay = Math.Pow(snareDecayCoef, 1.5);
                snareTone2Decay = Math.Pow(snareDecayCoef, 2.2);
                snareToneAmp = snareAmp;
                snareTone2Amp = snareAmp;
                snareTone2Phase = 0.0;
                snarePitchEnv = 1.0;
            }
        }

        private void TriggerHat(bool isOpen, double velocity)
        {
            double a = Natural01;
            if (a > 0.0) declickArm[2] = hatAmp > 0.001; // a closed hat cuts the open one, without a click
            hatAmp = (isOpen ? 1.0 : 0.85) * Variation() * velocity;
            hatNoiseFilter = 0.0;
            hatOpen = isOpen;
            Array.Clear(pingPhase); // D83: every ding starts the same
            // 808 squares start from fixed phase offsets: same hit, same attack.
            for (int i = 0; i < hat808Phase.Length; i++) hat808Phase[i] = i * 0.137 % 1.0;
            if (a > 0.0) { varCount++; hatDecayVar = Vary(5, 0.05); }
        }

        private void TriggerClap(double velocity)
        {
            double a = Natural01;
            if (a > 0.0) declickArm[3] = clapAmp > 0.001;
            clapAmp = Variation() * velocity;
            clapSampleCounter = 0;
            clapFilter = 0.0;
            if (a > 0.0)
            {
                // D28: uneven, slightly random burst gaps and a tiny room tail.
                varCount++;
                var c = kit;
                int bursts = Math.Clamp(c.Kit.ClapBursts, 1, clapEdges.Length - 1);
                clapEdges[0] = 0;
                for (int b = 1; b <= bursts; b++)
                    clapEdges[b] = clapEdges[b - 1] + Math.Max(8, (int)(c.ClapBurstSamples * Vary(10 + b, 0.3)));
                clapTailCoef = Math.Pow(c.ClapTailDecay, 1.0 / (1.0 + 0.5 * a));
            }
        }

        /// <summary>Mono sample (legacy path). At Natural 0 this is bit-identical
        /// to the pre-D28 machine; above 0 it is the mono sum of the stereo pair.</summary>
        public float GetNextSample()
        {
            GetNextSampleStereo(out float left, out float right);
            return (left + right) * 0.5f;
        }

        /// <summary>Stereo sample (D28): kick/snare centred, hat a bit right, clap a
        /// bit left, all scaled by Natural. At Natural 0 left == right == mono.</summary>
        public void GetNextSampleStereo(out float left, out float right)
        {
            ProcessPending();
            SidechainGain = ducker.Process();
            bool anyActive = kickAmp > 0.001 || snareAmp > 0.001 || hatAmp > 0.001 || clapAmp > 0.001;
            if (!IsEnabled && !anyActive) { left = 0f; right = 0f; return; }

            double a = Natural01, q = Voicing01; // q: how much of the kit's own filters (D82)
            double mixedL = 0.0, mixedR = 0.0;
            var c = kit;      // one complete kit for this sample
            var k = c.Kit;

            double Level(double level, double trim) => level * (1.0 + (trim - 1.0) * q); // D82: equal loudness

            // 1. Kick (pitch-dropping sine + soft saturation + attack click)
            if (kickAmp > 0.001)
            {
                double sine = Math.Sin(2.0 * Math.PI * kickPhase);
                // Soft saturation adds audible 2nd/3rd harmonics so kick cuts through on all speakers
                double body = Math.Tanh(sine * k.KickDrive) * kickAmp;
                double click = kickClickAmp > 0.001 ? (random.NextDouble() * 2.0 - 1.0) * k.KickClick * kickClickAmp : 0.0;
                if (a > 0.0 && kickClickAmp > 0.001)
                {
                    // Pitched click (D28, kit's own pitch D82): a short blip instead of the noise tick.
                    double blip = Math.Sin(2.0 * Math.PI * kickBlipPhase) * k.KickClick * kickClickAmp;
                    click = click * (1.0 - q) + blip * q;
                    kickBlipPhase += k.ClickHz / sampleRate;
                    if (kickBlipPhase >= 1.0) kickBlipPhase -= 1.0;
                }

                double kick = (body + click) * 1.35 * Level(k.KickLevel, k.KickTrim) * KickVolume;
                if (a > 0.0) kick = Declick(0, kick);
                mixedL += kick; mixedR += kick; // centred

                kickPhase += kickCurrentFreq / sampleRate;
                if (kickPhase >= 1.0) kickPhase -= 1.0;

                kickCurrentFreq = Math.Max(k.KickEndHz, kickCurrentFreq * c.KickSweep);
                if (a <= 0.0) kickAmp *= c.KickDecay;
                else if (kickHold > 0) kickHold--;          // short hold before the decay (D28)
                else kickAmp *= kickDecayCoef;
                kickClickAmp *= c.KickClickDecay;
            }

            // 2. Snare (tone + optional inharmonic ring + high-passed noise)
            if (snareAmp > 0.001)
            {
                double whiteNoise = random.NextDouble() * 2.0 - 1.0;
                snareNoiseFilter = whiteNoise - snareNoiseFilter * k.SnareBrightness;
                double noise = snareNoiseFilter;
                if (a > 0.0)
                {
                    // Real filter (D28): snare noise through the kit's high-pass (D82),
                    // gain-matched to the legacy one-pole (simulated RMS/peak).
                    snareFilter.ProcessMulti(whiteNoise, k.SnareNoiseHz, 0.7, out _, out _, out double high);
                    noise = noise * (1.0 - q) + high * 1.1 * q;
                }
                if (snareSwell < 1.0)
                {
                    noise *= snareSwell;
                    snareSwell = Math.Min(1.0, snareSwell + c.SnareAttackStep);
                }
                double tone = Math.Sin(2.0 * Math.PI * snareTonePhase);
                if (k.SnareRing > 0)
                    tone = tone * (1 - k.SnareRing) + Math.Sin(2.0 * Math.PI * snareRingPhase) * k.SnareRing;

                double snare;
                if (a <= 0.0)
                    snare = (tone * k.SnareToneMix + noise * (1 - k.SnareToneMix)) * snareAmp * k.SnareLevel * SnareVolume;
                else
                {
                    // Tone on its own shorter envelope plus a second, higher tone; noise keeps the main one.
                    double toneEnv = snareAmp * (1.0 - a) + snareToneAmp * a;
                    double tone2 = Math.Sin(2.0 * Math.PI * snareTone2Phase) * snareTone2Amp * 0.3 * a;
                    snare = ((tone * toneEnv + tone2) * k.SnareToneMix + noise * snareAmp * (1 - k.SnareToneMix)) * Level(k.SnareLevel, k.SnareTrim) * SnareVolume;
                    snare = Declick(1, snare);
                }
                mixedL += snare; mixedR += snare; // centred

                if (a <= 0.0) snareTonePhase += k.SnareToneHz / sampleRate;
                else
                {
                    double hz = snareToneHz * (1.0 + 0.08 * a * snarePitchEnv); // small pitch drop (D28)
                    snareTonePhase += hz / sampleRate;
                    snareTone2Phase += hz * 1.62 / sampleRate;
                    if (snareTone2Phase >= 1.0) snareTone2Phase -= 1.0;
                    snarePitchEnv *= snarePitchDecay;
                    snareToneAmp *= snareToneDecay;
                    snareTone2Amp *= snareTone2Decay;
                }
                if (snareTonePhase >= 1.0) snareTonePhase -= 1.0;
                snareRingPhase += k.SnareToneHz * 1.47 / sampleRate;
                if (snareRingPhase >= 1.0) snareRingPhase -= 1.0;

                snareAmp *= a <= 0.0 ? c.SnareDecay : snareDecayCoef;
            }

            // 3. Hi-hat (high-passed noise, optionally metallic square partials)
            if (hatAmp > 0.001)
            {
                double whiteNoise = random.NextDouble() * 2.0 - 1.0;
                double source = whiteNoise;
                if (k.HatMetal > 0)
                {
                    double squares = 0;
                    for (int i = 0; i < HatPartials.Length; i++)
                    {
                        hatPartialPhase[i] += HatPartials[i] * c.TuneFactor / sampleRate;
                        if (hatPartialPhase[i] >= 1.0) hatPartialPhase[i] -= 1.0;
                        squares += hatPartialPhase[i] < 0.5 ? 1.0 : -1.0;
                    }
                    source = whiteNoise * (1 - k.HatMetal) + squares / HatPartials.Length * k.HatMetal;
                }
                hatNoiseFilter = source - hatNoiseFilter * k.HatBrightness;

                double hat = hatNoiseFilter;
                if (a > 0.0)
                {
                    // 808 hat (D28): six squares + a little noise for air, through
                    // the kit's band-pass (8 kHz in Standard, D82). Gain x4 matches the legacy hat peak
                    // (simulated), so Natural up is not just louder.
                    double squares = 0;
                    for (int i = 0; i < NaturalDrums.Hat808Partials.Length; i++)
                    {
                        hat808Phase[i] += NaturalDrums.Hat808Partials[i] * k.HatPitch / sampleRate;
                        if (hat808Phase[i] >= 1.0) hat808Phase[i] -= 1.0;
                        squares += hat808Phase[i] < 0.5 ? 1.0 : -1.0;
                    }
                    double raw808 = squares / NaturalDrums.Hat808Partials.Length + whiteNoise * k.HatNoise;
                    hatFilter.ProcessMulti(raw808, k.HatHz, 1.0, out _, out double band, out _);
                    hat = hat * (1.0 - q) + band * 4.0 * q;
                }
                if (k.HatPing > 0)
                {
                    double ping = 0;
                    for (int i = 0; i < PingPartials.Length; i++)
                    {
                        ping += Math.Sin(2.0 * Math.PI * pingPhase[i]) * PingShare[i];
                        pingPhase[i] += PingPartials[i] * k.HatPitch / sampleRate;
                        if (pingPhase[i] >= 1.0) pingPhase[i] -= 1.0;
                    }
                    hat = hat * (1.0 - k.HatPing) + ping * k.HatPing;
                }

                double hatVoice = hat * hatAmp * Level(k.HatLevel, k.HatTrim) * HatVolume;
                if (a > 0.0)
                {
                    hatVoice = Declick(2, hatVoice);
                    NaturalDrums.PanGains(0.35 * a, out double panL, out double panR); // a bit right
                    mixedL += hatVoice * panL; mixedR += hatVoice * panR;
                }
                else { mixedL += hatVoice; mixedR += hatVoice; }

                double decay = hatOpen ? c.HatOpenDecay : c.HatClosedDecay;
                if (a > 0.0)
                {
                    // 808 decay: open rings ~1.6x longer, closed ~1.25x at Natural 100.
                    double stretch = (1.0 + (hatOpen ? 0.6 : 0.25) * a) * hatDecayVar; // ±5 % per hit
                    decay = Math.Pow(decay, 1.0 / stretch);
                }
                hatAmp *= decay;
            }

            // 4. Clap (rapid noise bursts + filtered tail)
            if (clapAmp > 0.001)
            {
                double whiteNoise = random.NextDouble() * 2.0 - 1.0;
                clapFilter = (whiteNoise - clapFilter * k.ClapBrightness) * 0.85;

                int burstSamples = c.ClapBurstSamples;
                bool inBursts;
                double burstEnv = 1.0;
                if (a <= 0.0)
                {
                    inBursts = clapSampleCounter < burstSamples * k.ClapBursts;
                    if (inBursts)
                    {
                        int posInBurst = clapSampleCounter % burstSamples;
                        burstEnv = 1.0 - (double)posInBurst / burstSamples;
                    }
                }
                else
                {
                    // Uneven bursts (D28): each burst its own length, set at the hit.
                    int bursts = Math.Clamp(k.ClapBursts, 1, clapEdges.Length - 1);
                    inBursts = clapSampleCounter < clapEdges[bursts];
                    if (inBursts)
                    {
                        int b = 1;
                        while (clapSampleCounter >= clapEdges[b]) b++;
                        int len = clapEdges[b] - clapEdges[b - 1];
                        burstEnv = 1.0 - (double)(clapSampleCounter - clapEdges[b - 1]) / len;
                    }
                }

                double clap = clapFilter;
                if (a > 0.0)
                {
                    // Real filter (D28): clap through the kit's band-pass (D82),
                    // gain-matched to the legacy one-pole (simulated RMS/peak).
                    clapFilterSvf.ProcessMulti(whiteNoise, k.ClapHz, 1.0, out _, out double band, out _);
                    clap = clap * (1.0 - q) + band * 2.6 * q;
                }

                double clapVoice = clap * clapAmp * burstEnv * Level(k.ClapLevel, k.ClapTrim) * ClapVolume * 1.1;
                if (a > 0.0)
                {
                    clapVoice = Declick(3, clapVoice);
                    NaturalDrums.PanGains(-0.35 * a, out double panL, out double panR); // a bit left
                    mixedL += clapVoice * panL; mixedR += clapVoice * panR;
                }
                else { mixedL += clapVoice; mixedR += clapVoice; }
                clapSampleCounter++;
                clapAmp *= inBursts ? c.ClapBurstDecay : (a <= 0.0 ? c.ClapTailDecay : clapTailCoef); // tiny room tail (D28)
            }

            if (k.CrushHz > 0)
            {
                // D83: hold the mix at a low rate in coarse steps, like an old game console.
                crushPhase += k.CrushHz / sampleRate;
                if (crushPhase >= 1.0)
                {
                    crushPhase -= 1.0;
                    crushL = Math.Round(mixedL * CrushSteps) / CrushSteps;
                    crushR = Math.Round(mixedR * CrushSteps) / CrushSteps;
                }
                mixedL = crushL; mixedR = crushR;
            }

            if (driveShape is { } shape) { mixedL = shape.Process(mixedL); mixedR = shape.Process(mixedR); } // D126

            // Drum bus (D28): gentle saturation glue, identity at Natural 0.
            left = (float)(NaturalDrums.DrumBus(mixedL, a) * MasterVolume);
            right = (float)(NaturalDrums.DrumBus(mixedR, a) * MasterVolume);
        }

        public int Read(float[] buffer, int offset, int count)
        {
            for (int i = 0; i < count; i++)
            {
                buffer[offset + i] = GetNextSample();
            }
            return count;
        }
    }
}
