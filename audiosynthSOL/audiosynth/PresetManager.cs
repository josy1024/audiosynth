using System;
using System.IO;
using System.Text.Json;

namespace audiosynth
{
    /// <summary>
    /// Everything you hear: knobs, bypasses, toggles, patterns (notes + gates), drum grid, BPM, octave.
    /// Used for the session file, the full state of own recipes (D22) and the built-in sounds.
    /// </summary>
    public class GrooveboxPreset
    {
        public const int CurrentVersion = 3;

        /// <summary>1 = up to v0.1.x (no gates, no drum/chorus bypass, no octave); 2 = complete state; 3 = acid core (accent/slide/octave per step, swing, drive).</summary>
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

        // Acid core (v3)
        public bool[]? PatternAAccents { get; set; }
        public bool[]? PatternASlides { get; set; }
        public int[]? PatternAOctaves { get; set; }
        public bool[]? PatternBAccents { get; set; }
        public bool[]? PatternBSlides { get; set; }
        public int[]? PatternBOctaves { get; set; }
        /// <summary>SWING, 50 (straight) … 75 %.</summary>
        public float Swing { get; set; } = 50f;
        public bool SwingBypassed { get; set; } = false;
        /// <summary>DRIVE, 0 … 100 %.</summary>
        public float Drive { get; set; } = 0f;
        public bool DriveBypassed { get; set; } = false;
        /// <summary>ACCENT (extra filter envelope on accented steps), 0 … 100 %.</summary>
        public float AccentAmount { get; set; } = 50f;
        public bool AccentBypassed { get; set; } = false;
        /// <summary>SLIDE glide time, 10 … 200 ms.</summary>
        public float SlideTimeMs { get; set; } = 60f;
        /// <summary>SEQ VOL: bass line level, 0 … 100 %.</summary>
        public float SeqVol { get; set; } = 100f;
        public bool SeqVolBypassed { get; set; } = false;
        /// <summary>KEYS/MIDI: level of live-played notes, 0 … 100 %.</summary>
        public float KeysVol { get; set; } = 100f;
        public bool KeysVolBypassed { get; set; } = false;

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
        /// <summary>D25: 16 open-hat flags; null (older presets) = steps 3/7/11/15.</summary>
        public bool[]? DrumOpenHat { get; set; }
        /// <summary>Drum kit id (D21); null or unknown = "standard" (presets before the kits).</summary>
        public string? DrumKit { get; set; }
        /// <summary>Natural drums amount 0-100 (D28); 0 = today's sound (older presets).</summary>
        public float NaturalAmount { get; set; } = 0f;
        public bool NaturalBypassed { get; set; } = false;
        /// <summary>HIGH Vox line and sound (D25); null (older presets, no HIGH) = silent.</summary>
        public Core.HighVoxPreset? HighVox { get; set; }
        /// <summary>VOX VOL in the mixer (D26); 50 = the level before the knob.</summary>
        public float VoxVolume { get; set; } = 50f;
        public bool VoxBypassed { get; set; } = false;

        // FX & Chords
        public bool ChorusEnabled { get; set; } = false;
        public float ChorusWet { get; set; } = 50f;
        public bool ChorusWetBypassed { get; set; } = false;
        /// <summary>ROOM reverb 0-100 (D29); 0 in presets from before the reverb.</summary>
        public float ReverbAmount { get; set; } = 0f;
        public bool ReverbBypassed { get; set; } = false;
        /// <summary>ROOM details (D37); defaults = the room before the details.</summary>
        public float ReverbSize { get; set; } = 50f;
        public float ReverbDecay { get; set; } = 50f;
        public float ReverbPredelayMs { get; set; } = 0f;
        /// <summary>ECHO 0-100 (D35); 0 in presets from before the echo.</summary>
        public float EchoAmount { get; set; } = 0f;
        public bool EchoBypassed { get; set; } = false;
        /// <summary>Echo time in sixteenths, set by the style (3 = 3/16).</summary>
        public double EchoSixteenths { get; set; } = 3;
        /// <summary>METAL 0-100 (D36); 0 in presets from before it. Ratio from the style.</summary>
        public float MetalAmount { get; set; } = 0f;
        public bool MetalBypassed { get; set; } = false;
        public double MetalRatio { get; set; } = 3.5;
        /// <summary>Noise lane amount 0-100 (Phase 2.2, D29); 0 in older presets.</summary>
        public float NoiseAmount { get; set; } = 0f;
        public bool NoiseBypassed { get; set; } = false;
        /// <summary>Noise type rain/wind/air/metal; null/unknown loads as wind, so the default is wind too
        /// (a fresh state must survive save → load unchanged).</summary>
        public string? NoiseType { get; set; } = "wind";
        public float NoiseFilterHz { get; set; } = 1100f;
        public float NoiseMovement { get; set; } = 50f;
        public float NoiseVolumeDb { get; set; } = -26f;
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
        /// <summary>Note key layout chosen with the ⌨ button ("NoteNames" / "PianoRow"); null = use the setting.</summary>
        public string? KeyLayout { get; set; }
        /// <summary>Main output picked in the app: "" = Windows default (followed), null = never picked.</summary>
        public string? OutputDevice { get; set; }
        /// <summary>Monitor device picked in the app: "" = first headset, null = never picked.</summary>
        public string? MonitorDevice { get; set; }
        /// <summary>True when the crash handler wrote this session (D17); the next start says so.</summary>
        public bool Crashed { get; set; }
        /// <summary>D27: the name in the title bar, and whether the sound changed since it was opened or saved.</summary>
        public string? SoundName { get; set; }
        public bool SoundChanged { get; set; }

        public static string DefaultPath => Path.Combine(SettingsPaths.UserDataFolder, "session.json");

        /// <summary>The last good session, kept by every save (D17): "session.bak" next to the session.</summary>
        public static string BackupPath(string path) => Path.ChangeExtension(path, ".bak");

        public static string Serialize(SessionState session)
        {
            session.State.PresetVersion = GrooveboxPreset.CurrentVersion;
            return JsonSerializer.Serialize(session, PresetManager.JsonOptions);
        }

        public static void Save(string path, SessionState session) => SaveJson(path, Serialize(session));

        /// <summary>Write session JSON; the file it replaces becomes <see cref="BackupPath"/>.</summary>
        public static void SaveJson(string path, string json) =>
            PresetManager.WriteAtomic(path, json, BackupPath(path));

        /// <summary>What the start found: the session (or null), a status line, and whether the crash handler saved it.</summary>
        public sealed record LoadResult(SessionState? Session, string? Message, bool AfterCrash);

        /// <summary>
        /// Load the session at start (D17). A broken file is renamed to "session.broken-&lt;time&gt;.json",
        /// never overwritten, and the backup is loaded instead. Read errors (locked, no access) are reported
        /// and nothing is renamed.
        /// </summary>
        public static LoadResult LoadWithRecovery(string path, DateTime now)
        {
            PresetManager.DeleteStaleTemps(path);
            try
            {
                var s = Load(path);
                return new LoadResult(s, null, s?.Crashed == true);
            }
            catch (PresetLoadException ex)
            {
                string dir = Path.GetDirectoryName(Path.GetFullPath(path)) ?? "";
                string keptName = $"{Path.GetFileNameWithoutExtension(path)}.broken-{now:yyyy-MM-dd_HH-mm-ss}.json";
                try
                {
                    File.Move(path, Path.Combine(dir, keptName), overwrite: false);
                }
                catch (Exception moveEx) when (moveEx is IOException or UnauthorizedAccessException)
                {
                    return new LoadResult(null, $"Last session not restored: {ex.Message} (could not keep a copy: {moveEx.Message})", false);
                }

                string backup = BackupPath(path);
                try
                {
                    var b = Load(backup);
                    if (b != null)
                        return new LoadResult(b, $"{ex.Message} — kept as {keptName}, loaded {Path.GetFileName(backup)} (last good save)", b.Crashed);
                }
                catch (Exception bex) when (bex is PresetLoadException or IOException or UnauthorizedAccessException)
                {
                    return new LoadResult(null, $"{ex.Message} — kept as {keptName}; {Path.GetFileName(backup)} is broken too", false);
                }
                return new LoadResult(null, $"{ex.Message} — kept as {keptName}, no backup yet", false);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return new LoadResult(null, $"Last session not restored: {ex.Message}", false);
            }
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

        /// <summary>
        /// Write to a unique temp file, flush it to the disk, then replace the target: a crash or a power
        /// cut never leaves half a file or an empty one (D17). With <paramref name="backupPath"/> the file
        /// being replaced is kept there.
        /// </summary>
        internal static void WriteAtomic(string filePath, string content, string? backupPath = null)
        {
            string full = Path.GetFullPath(filePath);
            string? dir = Path.GetDirectoryName(full);
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            string tmp = $"{full}.{Guid.NewGuid():N}.tmp";
            try
            {
                using (var fs = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                using (var writer = new StreamWriter(fs, new System.Text.UTF8Encoding(false)))
                {
                    writer.Write(content);
                    writer.Flush();
                    fs.Flush(flushToDisk: true);
                }

                if (backupPath != null && File.Exists(full))
                {
                    try
                    {
                        File.Replace(tmp, full, Path.GetFullPath(backupPath), ignoreMetadataErrors: true);
                        return;
                    }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or PlatformNotSupportedException)
                    {
                        // Some drives cannot replace (e.g. network shares): copy the backup, then move.
                        File.Copy(full, Path.GetFullPath(backupPath), overwrite: true);
                    }
                }
                File.Move(tmp, full, overwrite: true);
            }
            finally
            {
                try { if (File.Exists(tmp)) File.Delete(tmp); }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
            }
        }

        /// <summary>Remove temp files a crash left next to <paramref name="filePath"/> (old and new names).</summary>
        internal static void DeleteStaleTemps(string filePath)
        {
            try
            {
                string full = Path.GetFullPath(filePath);
                string? dir = Path.GetDirectoryName(full);
                if (string.IsNullOrEmpty(dir) || !Directory.Exists(dir)) return;
                foreach (var f in Directory.GetFiles(dir, Path.GetFileName(full) + ".*tmp"))
                {
                    try { File.Delete(f); }
                    catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { }
        }

        /// <summary>
        /// Steps from preset arrays; gates fall back to <paramref name="defaultGate"/> for v1 presets,
        /// accents/slides/octaves to off/off/0 for v1 and v2 presets.
        /// </summary>
        public static SequencerStep[]? BuildSteps(bool[]? active, int[]? notes, float[]? gates, float defaultGate,
            bool[]? accents = null, bool[]? slides = null, int[]? octaves = null)
        {
            if (active is not { Length: 16 } || notes is not { Length: 16 }) return null;
            return Enumerable.Range(0, 16)
                .Select(i => new SequencerStep(
                    active[i], notes[i],
                    gates is { Length: 16 } ? gates[i] : defaultGate,
                    accents is { Length: 16 } && accents[i],
                    slides is { Length: 16 } && slides[i],
                    octaves is { Length: 16 } ? octaves[i] : 0))
                .ToArray();
        }

        /// <summary>Write a pattern into the preset's A or B arrays (all v3 fields).</summary>
        public static void StoreSteps(GrooveboxPreset p, SequencerPatternChoice choice, SequencerStep[] steps)
        {
            var active = steps.Select(s => s.Active).ToArray();
            var notes = steps.Select(s => s.NoteOffset).ToArray();
            var gates = steps.Select(s => s.GateLength).ToArray();
            var accents = steps.Select(s => s.Accent).ToArray();
            var slides = steps.Select(s => s.Slide).ToArray();
            var octaves = steps.Select(s => s.Octave).ToArray();
            if (choice == SequencerPatternChoice.PatternA)
            {
                p.PatternAActive = active; p.PatternANotes = notes; p.PatternAGates = gates;
                p.PatternAAccents = accents; p.PatternASlides = slides; p.PatternAOctaves = octaves;
            }
            else
            {
                p.PatternBActive = active; p.PatternBNotes = notes; p.PatternBGates = gates;
                p.PatternBAccents = accents; p.PatternBSlides = slides; p.PatternBOctaves = octaves;
            }
        }

        public static SequencerStep[]? StepsA(GrooveboxPreset p) =>
            BuildSteps(p.PatternAActive, p.PatternANotes, p.PatternAGates, 0.65f, p.PatternAAccents, p.PatternASlides, p.PatternAOctaves);

        public static SequencerStep[]? StepsB(GrooveboxPreset p) =>
            BuildSteps(p.PatternBActive, p.PatternBNotes, p.PatternBGates, 0.55f, p.PatternBAccents, p.PatternBSlides, p.PatternBOctaves);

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

            p.Bpm = Math.Clamp(p.Bpm, (int)StepSequencer.MinBpm, (int)StepSequencer.MaxBpm);
            p.PatternChoice = Math.Clamp(p.PatternChoice, 0, 1);
            p.TranspositionSemitones = Math.Clamp(p.TranspositionSemitones, -24, 24);
            p.Arrangement = Math.Clamp(p.Arrangement, 0, 3);
            p.PatternAActive = Length(p.PatternAActive, 16);
            p.PatternANotes = ClampNotes(Length(p.PatternANotes, 16));
            p.PatternAGates = ClampGates(Length(p.PatternAGates, 16));
            p.PatternBActive = Length(p.PatternBActive, 16);
            p.PatternBNotes = ClampNotes(Length(p.PatternBNotes, 16));
            p.PatternBGates = ClampGates(Length(p.PatternBGates, 16));
            p.PatternAAccents = Length(p.PatternAAccents, 16);
            p.PatternASlides = Length(p.PatternASlides, 16);
            p.PatternAOctaves = Length(p.PatternAOctaves, 16)?.Select(v => Math.Clamp(v, -1, 1)).ToArray();
            p.PatternBAccents = Length(p.PatternBAccents, 16);
            p.PatternBSlides = Length(p.PatternBSlides, 16);
            p.PatternBOctaves = Length(p.PatternBOctaves, 16)?.Select(v => Math.Clamp(v, -1, 1)).ToArray();
            p.Swing = Clamp(p.Swing, 50f, 75f, 50f);
            p.Drive = Clamp(p.Drive, 0f, 100f, 0f);
            p.AccentAmount = Clamp(p.AccentAmount, 0f, 100f, 50f);
            p.SlideTimeMs = Clamp(p.SlideTimeMs, 10f, 200f, 60f);
            p.SeqVol = Clamp(p.SeqVol, 0f, 100f, 100f);
            p.KeysVol = Clamp(p.KeysVol, 0f, 100f, 100f);

            p.DrumPattern = Math.Clamp(p.DrumPattern, 0, (int)DrumPatternType.Shuffle);
            p.DrumMasterVol = Clamp(p.DrumMasterVol, 0f, 100f, 80f);
            p.KickVol = Clamp(p.KickVol, 0f, 100f, 100f);
            p.SnareVol = Clamp(p.SnareVol, 0f, 100f, 80f);
            p.HatVol = Clamp(p.HatVol, 0f, 100f, 65f);
            p.ClapVol = Clamp(p.ClapVol, 0f, 100f, 85f);
            p.DrumGridFlat = Length(p.DrumGridFlat, 64);
            p.DrumOpenHat = Length(p.DrumOpenHat, 16);
            p.DrumKit = Core.DrumKits.Find(p.DrumKit)?.Id; // unknown → null = "standard"
            p.NaturalAmount = Clamp(p.NaturalAmount, 0f, 100f, 0f);

            p.ChorusWet = Clamp(p.ChorusWet, 0f, 100f, 50f);
            p.ReverbAmount = Clamp(p.ReverbAmount, 0f, 100f, 0f);
            p.ReverbSize = Clamp(p.ReverbSize, 0f, 100f, 50f);
            p.ReverbDecay = Clamp(p.ReverbDecay, 0f, 100f, 50f);
            p.ReverbPredelayMs = Clamp(p.ReverbPredelayMs, 0f, 100f, 0f);
            p.EchoAmount = Clamp(p.EchoAmount, 0f, 100f, 0f);
            p.MetalAmount = Clamp(p.MetalAmount, 0f, 100f, 0f);
            p.MetalRatio = double.IsFinite(p.MetalRatio) ? Math.Clamp(p.MetalRatio, 0.5, 12) : 3.5;
            p.EchoSixteenths = double.IsFinite(p.EchoSixteenths) ? Math.Clamp(p.EchoSixteenths, 0.5, 8) : 3;
            p.NoiseAmount = Clamp(p.NoiseAmount, 0f, 100f, 0f);
            p.NoiseType = Core.NoiseLane.TryParseType(p.NoiseType, out var noiseType)
                ? Core.NoiseLane.TypeName(noiseType) : "wind";
            p.NoiseFilterHz = Clamp(p.NoiseFilterHz, 60f, 12000f, 1100f);
            p.NoiseMovement = Clamp(p.NoiseMovement, 0f, 100f, 50f);
            p.NoiseVolumeDb = Clamp(p.NoiseVolumeDb, -60f, 0f, -26f);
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
                    // A real acid line: accents on 1/5/11, slides into 4 and 12, octave jump on 7
                    PatternAActive = new[] { true, true, true, true, true, false, true, true, true, true, true, true, true, true, true, false },
                    PatternANotes = new[] { 0, 0, 12, 3, 0, 0, 0, 10, 0, 0, 12, 7, 3, 5, 7, 0 },
                    PatternAGates = new[] { 0.5f, 0.4f, 0.6f, 0.5f, 0.5f, 0.5f, 0.6f, 0.4f, 0.5f, 0.4f, 0.6f, 0.5f, 0.4f, 0.4f, 0.7f, 0.5f },
                    PatternAAccents = Enumerable.Range(0, 16).Select(i => i is 0 or 4 or 10).ToArray(),
                    PatternASlides = Enumerable.Range(0, 16).Select(i => i is 2 or 10).ToArray(),
                    PatternAOctaves = Enumerable.Range(0, 16).Select(i => i == 6 ? 1 : 0).ToArray(),
                    PatternChoice = 0,
                    AccentAmount = 70f,
                    SlideTimeMs = 60f,
                    Swing = 54f,
                    Drive = 20f,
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
