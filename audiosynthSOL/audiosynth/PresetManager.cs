using System;
using System.IO;
using System.Text.Json;

namespace audiosynth
{
    /// <summary>
    /// Everything you hear: knobs, bypasses, toggles, patterns (notes + gates), drum grid, BPM, octave.
    /// Used for presets, the session file and "Save/Restore State".
    /// </summary>
    public class GrooveboxPreset
    {
        public const int CurrentVersion = 2;

        /// <summary>1 = up to v0.1.x (no gates, no drum/chorus bypass, no octave); 2 = complete state.</summary>
        public int PresetVersion { get; set; } = 1;
        public string Name { get; set; } = "Custom Preset";
        public bool SoundShapingEnabled { get; set; } = true;
        /// <summary>Keyboard octave offset (-3…4); null = leave the current octave alone (factory presets, v1 files).</summary>
        public int? Octave { get; set; }

        // Oscillator & Sub
        public int Waveform { get; set; } = (int)WaveType.Saw;
        public bool UseAntiAliasing { get; set; } = true;
        public float Sub1Mix { get; set; } = 0f;
        public bool Sub1Bypassed { get; set; } = false;
        public float Sub1Pitch { get; set; } = -12f;
        public int Sub1Wave { get; set; } = 0;
        public float Sub2Mix { get; set; } = 0f;
        public bool Sub2Bypassed { get; set; } = false;
        public float Sub2Pitch { get; set; } = -24f;
        public int Sub2Wave { get; set; } = 0;

        // Filter & Envelopes
        public float Cutoff { get; set; } = 1200f;
        public bool CutoffBypassed { get; set; } = false;
        public float Resonance { get; set; } = 1.0f;
        public bool ResonanceBypassed { get; set; } = false;
        public float EnvDepth { get; set; } = 0f;
        public bool EnvModBypassed { get; set; } = false;
        public float FilterAttack { get; set; } = 0.002f;
        public float FilterDecay { get; set; } = 0.22f;
        public float FilterSustain { get; set; } = 15f;
        public bool Filter24dB { get; set; } = true;

        public float AmpAttack { get; set; } = 0.002f;
        public float AmpDecay { get; set; } = 0.35f;
        public float AmpSustain { get; set; } = 45f;
        public float AmpRelease { get; set; } = 0.12f;

        // Sequencer & Arrangement
        public int Bpm { get; set; } = 125;
        public int PatternChoice { get; set; } = 0;
        public int TranspositionSemitones { get; set; } = 0;
        public int Arrangement { get; set; } = 0;
        public bool[]? PatternAActive { get; set; }
        public int[]? PatternANotes { get; set; }
        public float[]? PatternAGates { get; set; }
        public bool[]? PatternBActive { get; set; }
        public int[]? PatternBNotes { get; set; }
        public float[]? PatternBGates { get; set; }

        // Drums
        public bool DrumsEnabled { get; set; } = false;
        public int DrumPattern { get; set; } = 0;
        public float DrumMasterVol { get; set; } = 80f;
        public bool DrumMasterBypassed { get; set; } = false;
        public float KickVol { get; set; } = 100f;
        public bool KickBypassed { get; set; } = false;
        public float SnareVol { get; set; } = 80f;
        public bool SnareBypassed { get; set; } = false;
        public float HatVol { get; set; } = 65f;
        public bool HatBypassed { get; set; } = false;
        public float ClapVol { get; set; } = 85f;
        public bool ClapBypassed { get; set; } = false;
        public bool[]? DrumGridFlat { get; set; }

        // FX & Chords
        public bool ChorusEnabled { get; set; } = false;
        public float ChorusWet { get; set; } = 50f;
        public bool ChorusWetBypassed { get; set; } = false;
        public bool ChordsEnabled { get; set; } = false;
        public int ChordProgression { get; set; } = 0;
        public int ChordVolume { get; set; } = 45;
        public float MasterVol { get; set; } = 100f;
    }

    public sealed class PresetLoadException : Exception
    {
        public PresetLoadException(string message, Exception? inner = null) : base(message, inner) { }
    }

    /// <summary>The automatic session file: complete state plus window position.</summary>
    public sealed class SessionState
    {
        public GrooveboxPreset State { get; set; } = new();
        /// <summary>x, y, width, height of the main window (normal state).</summary>
        public int[]? WindowBounds { get; set; }

        public static string DefaultPath => Path.Combine(SettingsPaths.UserDataFolder, "session.json");

        public static void Save(string path, SessionState session)
        {
            session.State.PresetVersion = GrooveboxPreset.CurrentVersion;
            PresetManager.WriteAtomic(path, JsonSerializer.Serialize(session, PresetManager.JsonOptions));
        }

        /// <summary>Null if there is no session yet; throws <see cref="PresetLoadException"/> if it is broken.</summary>
        public static SessionState? Load(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                var s = JsonSerializer.Deserialize<SessionState>(File.ReadAllText(path), PresetManager.JsonOptions);
                if (s?.State == null) throw new PresetLoadException("session.json has no state");
                PresetManager.Sanitize(s.State);
                if (s.WindowBounds is { Length: not 4 }) s.WindowBounds = null;
                return s;
            }
            catch (JsonException ex)
            {
                throw new PresetLoadException($"session.json is broken {AppSettingsLoader.Describe(ex)}", ex);
            }
        }
    }

    public static class PresetManager
    {
        internal static readonly JsonSerializerOptions JsonOptions = new JsonSerializerOptions
        {
            WriteIndented = true,
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static void SaveToFile(string filePath, GrooveboxPreset preset)
        {
            preset.PresetVersion = GrooveboxPreset.CurrentVersion;
            WriteAtomic(filePath, JsonSerializer.Serialize(preset, JsonOptions));
        }

        /// <summary>Load and clamp a preset. Returns null if the file does not exist; throws <see cref="PresetLoadException"/> if it is broken.</summary>
        public static GrooveboxPreset? LoadFromFile(string filePath)
        {
            if (!File.Exists(filePath)) return null;
            try
            {
                var preset = JsonSerializer.Deserialize<GrooveboxPreset>(File.ReadAllText(filePath), JsonOptions)
                    ?? throw new PresetLoadException($"{Path.GetFileName(filePath)} is empty");
                return Sanitize(preset);
            }
            catch (JsonException ex)
            {
                throw new PresetLoadException($"{Path.GetFileName(filePath)} is broken {AppSettingsLoader.Describe(ex)}", ex);
            }
        }

        /// <summary>Write to a temp file first, then replace: a crash never leaves half a file.</summary>
        internal static void WriteAtomic(string filePath, string content)
        {
            string? dir = Path.GetDirectoryName(Path.GetFullPath(filePath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = filePath + ".tmp";
            File.WriteAllText(tmp, content);
            File.Move(tmp, filePath, overwrite: true);
        }

        /// <summary>Steps from preset arrays; gates fall back to <paramref name="defaultGate"/> for v1 presets.</summary>
        public static SequencerStep[]? BuildSteps(bool[]? active, int[]? notes, float[]? gates, float defaultGate)
        {
            if (active is not { Length: 16 } || notes is not { Length: 16 }) return null;
            return Enumerable.Range(0, 16)
                .Select(i => new SequencerStep(active[i], notes[i], gates is { Length: 16 } ? gates[i] : defaultGate))
                .ToArray();
        }

        /// <summary>Clamp every value into its knob/control range and drop arrays with the wrong length.</summary>
        public static GrooveboxPreset Sanitize(GrooveboxPreset p)
        {
            p.Name = string.IsNullOrWhiteSpace(p.Name) ? "Custom Preset" : p.Name;
            p.Waveform = Enum.IsDefined(typeof(WaveType), p.Waveform) ? p.Waveform : (int)WaveType.Saw;
            if (p.Octave.HasValue) p.Octave = Math.Clamp(p.Octave.Value, -3, 4);

            p.Sub1Mix = Clamp(p.Sub1Mix, 0f, 100f, 0f);
            p.Sub1Pitch = Clamp(p.Sub1Pitch, -24f, 24f, -12f);
            p.Sub1Wave = Math.Clamp(p.Sub1Wave, 0, 2);
            p.Sub2Mix = Clamp(p.Sub2Mix, 0f, 100f, 0f);
            p.Sub2Pitch = Clamp(p.Sub2Pitch, -24f, 24f, -24f);
            p.Sub2Wave = Math.Clamp(p.Sub2Wave, 0, 2);

            p.Cutoff = Clamp(p.Cutoff, 40f, 5000f, 1200f);
            p.Resonance = Clamp(p.Resonance, 0.5f, 14f, 1f);
            p.EnvDepth = Clamp(p.EnvDepth, -6.5f, 6.5f, 0f);
            p.FilterAttack = Clamp(p.FilterAttack, 0.002f, 0.5f, 0.002f);
            p.FilterDecay = Clamp(p.FilterDecay, 0.02f, 1.2f, 0.22f);
            p.FilterSustain = Clamp(p.FilterSustain, 0f, 100f, 15f);
            p.AmpAttack = Clamp(p.AmpAttack, 0.002f, 0.8f, 0.002f);
            p.AmpDecay = Clamp(p.AmpDecay, 0.02f, 1.5f, 0.35f);
            p.AmpSustain = Clamp(p.AmpSustain, 0f, 100f, 45f);
            p.AmpRelease = Clamp(p.AmpRelease, 0.02f, 0.8f, 0.12f);

            p.Bpm = Math.Clamp(p.Bpm, 70, 175);
            p.PatternChoice = Math.Clamp(p.PatternChoice, 0, 1);
            p.TranspositionSemitones = Math.Clamp(p.TranspositionSemitones, -24, 24);
            p.Arrangement = Math.Clamp(p.Arrangement, 0, 3);
            p.PatternAActive = Length(p.PatternAActive, 16);
            p.PatternANotes = ClampNotes(Length(p.PatternANotes, 16));
            p.PatternAGates = ClampGates(Length(p.PatternAGates, 16));
            p.PatternBActive = Length(p.PatternBActive, 16);
            p.PatternBNotes = ClampNotes(Length(p.PatternBNotes, 16));
            p.PatternBGates = ClampGates(Length(p.PatternBGates, 16));

            p.DrumPattern = Math.Clamp(p.DrumPattern, 0, 5);
            p.DrumMasterVol = Clamp(p.DrumMasterVol, 0f, 100f, 80f);
            p.KickVol = Clamp(p.KickVol, 0f, 100f, 100f);
            p.SnareVol = Clamp(p.SnareVol, 0f, 100f, 80f);
            p.HatVol = Clamp(p.HatVol, 0f, 100f, 65f);
            p.ClapVol = Clamp(p.ClapVol, 0f, 100f, 85f);
            p.DrumGridFlat = Length(p.DrumGridFlat, 64);

            p.ChorusWet = Clamp(p.ChorusWet, 0f, 100f, 50f);
            p.ChordProgression = Math.Clamp(p.ChordProgression, 0, 3);
            p.ChordVolume = Math.Clamp(p.ChordVolume, 0, 100);
            p.MasterVol = Clamp(p.MasterVol, 0f, 100f, 100f);
            return p;
        }

        private static float Clamp(float v, float min, float max, float fallback) =>
            float.IsFinite(v) ? Math.Clamp(v, min, max) : fallback;

        private static T[]? Length<T>(T[]? a, int n) => a != null && a.Length == n ? a : null;

        private static int[]? ClampNotes(int[]? a) => a?.Select(v => Math.Clamp(v, -24, 36)).ToArray();

        private static float[]? ClampGates(float[]? a) => a?.Select(v => Clamp(v, 0.1f, 0.95f, 0.65f)).ToArray();

        public static GrooveboxPreset GetFactoryPreset(int index)
        {
            return index switch
            {
                // 1: Classic 303 Acid
                1 => new GrooveboxPreset
                {
                    Name = "Classic 303 Acid",
                    Waveform = (int)WaveType.Saw,
                    UseAntiAliasing = true,
                    Cutoff = 420f,
                    Resonance = 7.5f,
                    EnvDepth = 4.2f,
                    FilterAttack = 0.002f,
                    FilterDecay = 0.24f,
                    FilterSustain = 5f,
                    Filter24dB = true,
                    AmpAttack = 0.002f,
                    AmpDecay = 0.30f,
                    AmpSustain = 25f,
                    AmpRelease = 0.09f,
                    Sub1Mix = 25f,
                    Sub1Pitch = -12f,
                    Sub1Wave = 1, // Square
                    Bpm = 132,
                    DrumsEnabled = true,
                    DrumPattern = (int)DrumPatternType.House,
                    ChorusEnabled = false,
                    ChordsEnabled = false
                },

                // 2: Deep Dub Chords
                2 => new GrooveboxPreset
                {
                    Name = "Deep Dub Chords",
                    Waveform = (int)WaveType.Saw,
                    UseAntiAliasing = true,
                    Cutoff = 320f,
                    Resonance = 3.2f,
                    EnvDepth = 2.6f,
                    FilterAttack = 0.015f,
                    FilterDecay = 0.42f,
                    FilterSustain = 20f,
                    Filter24dB = false,
                    AmpAttack = 0.010f,
                    AmpDecay = 0.45f,
                    AmpSustain = 40f,
                    AmpRelease = 0.28f,
                    Sub1Mix = 40f,
                    Sub1Pitch = -12f,
                    Sub1Wave = 2, // Sine
                    Bpm = 118,
                    DrumsEnabled = true,
                    DrumPattern = (int)DrumPatternType.HalfTime,
                    ChorusEnabled = true,
                    ChorusWet = 55f,
                    ChordsEnabled = true,
                    ChordProgression = (int)ChordProgressionType.Deep7th,
                    ChordVolume = 55,
                    Arrangement = (int)ArrangementMode.ChainAB
                },

                // 3: PO-32 Electro Jam
                3 => new GrooveboxPreset
                {
                    Name = "PO-32 Electro Jam",
                    Waveform = (int)WaveType.Pulse,
                    UseAntiAliasing = true,
                    Cutoff = 680f,
                    Resonance = 5.0f,
                    EnvDepth = 3.5f,
                    FilterAttack = 0.002f,
                    FilterDecay = 0.16f,
                    FilterSustain = 10f,
                    Filter24dB = true,
                    AmpAttack = 0.002f,
                    AmpDecay = 0.22f,
                    AmpSustain = 15f,
                    AmpRelease = 0.08f,
                    Sub1Mix = 35f,
                    Sub1Pitch = -12f,
                    Sub2Mix = 20f,
                    Sub2Pitch = -24f,
                    Bpm = 128,
                    DrumsEnabled = true,
                    DrumPattern = (int)DrumPatternType.AcidElectro,
                    ChorusEnabled = true,
                    ChorusWet = 35f,
                    ChordsEnabled = true,
                    ChordProgression = (int)ChordProgressionType.AcidFifths,
                    ChordVolume = 35,
                    Arrangement = (int)ArrangementMode.TwelveBarBlues
                },

                // 0: Clean Raw Saw (Default)
                _ => new GrooveboxPreset
                {
                    Name = "Clean Raw Saw"
                }
            };
        }
    }
}
