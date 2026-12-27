using System.Text.Json;
using System.Text.Json.Nodes;

namespace audiosynth
{
    public sealed class StartupSettings
    {
        public bool RestoreLastSession { get; set; } = true;
        public bool LoadDefaultPreset { get; set; } = true;
        public bool AutoStartSequencer { get; set; } = false;
        public int StartOctaveOffset { get; set; } = 0;
    }

    public sealed class AudioSettings
    {
        /// <summary>Main mix device; "" = the Windows default, followed live. The in-app picker
        /// (saved in the session) wins over this start value.</summary>
        public string OutputDeviceName { get; set; } = "";
        /// <summary>Mic monitor device; "" = the first headset. Never the speakers.</summary>
        public string MonitorDeviceName { get; set; } = "";
        public int SampleRateHz { get; set; } = 44100;
        public int LatencyMs { get; set; } = 30;
        /// <summary>Mic loop timing correction on top of the automatic latency compensation (-200 … 200 ms).</summary>
        public int MicOffsetMs { get; set; } = 0;
    }

    public sealed class MouseSettings
    {
        /// <summary>Knobs: drag down / wheel down = more (josy 2026-12-19). false = up = more.</summary>
        public bool InvertKnobs { get; set; } = true;
    }

    public sealed class UserInterfaceSettings
    {
        public bool RestoreWindowPosition { get; set; } = false;

        /// <summary>"Dark", "Light" or "Windows" (D120). A string, so a typo gives one warning instead of resetting every setting.</summary>
        public string Theme { get; set; } = nameof(AppTheme.Dark);

        /// <summary><see cref="Theme"/> parsed; anything unknown is Dark.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public AppTheme ChosenTheme =>
            Enum.TryParse(Theme, ignoreCase: true, out AppTheme t) && Enum.IsDefined(t) && !int.TryParse(Theme, out _) ? t : AppTheme.Dark;
    }

    /// <summary>The look of the window (D120).</summary>
    public enum AppTheme
    {
        Dark,
        Light,
        /// <summary>What Windows uses for apps.</summary>
        Windows,
    }

    /// <summary>Which computer-key list plays the notes.</summary>
    public enum KeyboardLayout
    {
        /// <summary>The letter is the note name: C D E F G A B, sharps Q W V T U (<see cref="ComputerKeyboardSettings.NoteBindings"/>).</summary>
        NoteNames,
        /// <summary>Keys sit like a piano: A S D F G H J K, black keys W E T Z U (<see cref="ComputerKeyboardSettings.PianoBindings"/>).</summary>
        PianoRow
    }

    public sealed class ComputerKeyboardSettings
    {
        /// <summary>Start layout ("NoteNames" or "PianoRow") when no session brings its own; the ⌨ button switches it live.
        /// A string, so a typo gives one warning instead of resetting every setting.</summary>
        public string Layout { get; set; } = nameof(KeyboardLayout.NoteNames);

        /// <summary><see cref="Layout"/> parsed; valid after <see cref="AppSettings.Sanitize"/>.</summary>
        [System.Text.Json.Serialization.JsonIgnore]
        public KeyboardLayout StartLayout =>
            Enum.TryParse(Layout, ignoreCase: true, out KeyboardLayout l) && Enum.IsDefined(l) && !int.TryParse(Layout, out _)
                ? l : KeyboardLayout.NoteNames;
        public Dictionary<string, int> NoteBindings { get; set; } = new();
        public Dictionary<string, int> PianoBindings { get; set; } = new();
    }

    public sealed class MidiSettings
    {
        public string InputDeviceName { get; set; } = "";
        public string Channel { get; set; } = "Omni";
        public int PitchBendRangeSemitones { get; set; } = 2;
        public string VelocityCurve { get; set; } = "Linear";
    }

    public sealed class ToolsSettings
    {
        /// <summary>Explicit JsonConfigEditor.exe; empty = bundled or downloaded (see <see cref="ConfigEditorTool"/>).</summary>
        public string ConfigEditorPath { get; set; } = "";
        /// <summary>json-config-editor release loaded from GitHub on demand (pinned, like PraxisRecorder).</summary>
        public string ConfigEditorVersion { get; set; } = "0.5.1";
        /// <summary>SHA256 of the release zip; a download that does not match is discarded.</summary>
        public string ConfigEditorSha256 { get; set; } = "2c39dc9c25d1fcfc747301c13ea5b846acca3e3efd8e6a405d341f1837eff307";
        /// <summary>false = never download (IT); then only a bundled editor or the text editor.</summary>
        public bool AllowDownload { get; set; } = true;
    }

    /// <summary>App behavior on this PC. Sound state lives in <see cref="GrooveboxPreset"/>.</summary>
    public sealed class AppSettings
    {
        public int AppSettingsVersion { get; set; } = 1;
        public StartupSettings Startup { get; set; } = new();
        public AudioSettings Audio { get; set; } = new();
        public UserInterfaceSettings UserInterface { get; set; } = new();
        public MouseSettings Mouse { get; set; } = new();
        public ComputerKeyboardSettings ComputerKeyboard { get; set; } = new();
        public MidiSettings Midi { get; set; } = new();
        public ToolsSettings Tools { get; set; } = new();
        public GrooveboxPreset? DefaultPreset { get; set; }

        public static readonly int[] SupportedSampleRates = { 44100, 48000 };

        /// <summary>Keys that already have another job; they cannot be note keys.</summary>
        public static readonly Keys[] ReservedKeys =
        {
            Keys.Tab, Keys.D1, Keys.D2, Keys.D3, Keys.D4, Keys.D5, Keys.NumPad1, Keys.NumPad2, Keys.NumPad3, Keys.NumPad4, Keys.NumPad5, Keys.Space, Keys.Oemplus, Keys.OemMinus, Keys.Add, Keys.Subtract,
            Keys.MediaNextTrack, Keys.MediaPreviousTrack
        };

        /// <summary>The default C3..B3 layout (same notes as the old hardcoded frequency table).</summary>
        public static Dictionary<string, int> DefaultNoteBindings() => new()
        {
            ["C"] = 48, ["Q"] = 49, ["D"] = 50, ["W"] = 51, ["E"] = 52, ["F"] = 53,
            ["V"] = 54, ["G"] = 55, ["T"] = 56, ["A"] = 57, ["U"] = 58, ["B"] = 59
        };

        /// <summary>The piano-row layout on a German QWERTZ keyboard: C3..F4, up to Ö Ä with O P Ü above (D92).</summary>
        public static Dictionary<string, int> DefaultPianoBindings() => new()
        {
            ["A"] = 48, ["W"] = 49, ["S"] = 50, ["E"] = 51, ["D"] = 52, ["F"] = 53, ["T"] = 54,
            ["G"] = 55, ["Z"] = 56, ["H"] = 57, ["U"] = 58, ["J"] = 59, ["K"] = 60,
            ["O"] = 61, ["L"] = 62, ["P"] = 63, ["Ö"] = 64, ["Ä"] = 65, ["Ü"] = 66
        };

        /// <summary>Key name in the settings → key. The umlaut keys go by the letter printed on them (German keyboard),
        /// not by their Windows names Oemtilde / OemQuotes / OemSemicolon, which work too.</summary>
        private static bool TryParseKey(string name, out Keys key)
        {
            switch (name.ToUpperInvariant())
            {
                case "Ö": key = Keys.Oemtilde; return true;
                case "Ä": key = Keys.OemQuotes; return true;
                case "Ü": key = Keys.OemSemicolon; return true;
                default: return Enum.TryParse(name, ignoreCase: true, out key) && !int.TryParse(name, out _);
            }
        }

        /// <summary>Clamp values into their valid ranges; every correction is added to <paramref name="warnings"/>.</summary>
        public void Sanitize(List<string> warnings)
        {
            Startup ??= new();
            Audio ??= new();
            UserInterface ??= new();
            Mouse ??= new();
            ComputerKeyboard ??= new();
            Midi ??= new();
            Tools ??= new();
            Audio.OutputDeviceName ??= "";
            Audio.MonitorDeviceName ??= "";
            Tools.ConfigEditorPath ??= "";
            Tools.ConfigEditorVersion ??= "";
            Tools.ConfigEditorSha256 ??= "";

            int octave = Math.Clamp(Startup.StartOctaveOffset, -3, 4);
            if (octave != Startup.StartOctaveOffset)
            {
                warnings.Add($"Startup:StartOctaveOffset {Startup.StartOctaveOffset} → {octave} (range -3…4)");
                Startup.StartOctaveOffset = octave;
            }

            if (!SupportedSampleRates.Contains(Audio.SampleRateHz))
            {
                warnings.Add($"Audio:SampleRateHz {Audio.SampleRateHz} not supported → 44100");
                Audio.SampleRateHz = 44100;
            }

            int latency = Math.Clamp(Audio.LatencyMs, 10, 200);
            if (latency != Audio.LatencyMs)
            {
                warnings.Add($"Audio:LatencyMs {Audio.LatencyMs} → {latency} (range 10…200)");
                Audio.LatencyMs = latency;
            }

            int micOffset = Math.Clamp(Audio.MicOffsetMs, -200, 200);
            if (micOffset != Audio.MicOffsetMs)
            {
                warnings.Add($"Audio:MicOffsetMs {Audio.MicOffsetMs} → {micOffset} (range -200…200)");
                Audio.MicOffsetMs = micOffset;
            }

            if (ComputerKeyboard.NoteBindings == null || ComputerKeyboard.NoteBindings.Count == 0)
                ComputerKeyboard.NoteBindings = DefaultNoteBindings();
            if (ComputerKeyboard.PianoBindings == null || ComputerKeyboard.PianoBindings.Count == 0)
                ComputerKeyboard.PianoBindings = DefaultPianoBindings();
            string layoutName = ComputerKeyboard.Layout ?? "";
            if (!string.Equals(ComputerKeyboard.StartLayout.ToString(), layoutName, StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add($"ComputerKeyboard:Layout \"{layoutName}\" unknown → NoteNames (or PianoRow)");
                ComputerKeyboard.Layout = nameof(KeyboardLayout.NoteNames);
            }

            if (!string.Equals(UserInterface.ChosenTheme.ToString(), UserInterface.Theme ?? "", StringComparison.OrdinalIgnoreCase))
            {
                warnings.Add($"UserInterface:Theme \"{UserInterface.Theme}\" unknown → Dark (or Light, Windows)");
                UserInterface.Theme = nameof(AppTheme.Dark);
            }

            if (DefaultPreset != null) PresetManager.Sanitize(DefaultPreset);
        }

        /// <summary>Parse the start layout's bindings into WinForms keys → MIDI notes.</summary>
        public Dictionary<Keys, int> BuildKeyMap(List<string> warnings) => BuildKeyMap(ComputerKeyboard.StartLayout, warnings);

        /// <summary>Parse one layout's bindings into WinForms keys → MIDI notes. Invalid or reserved keys are skipped with a warning.</summary>
        public Dictionary<Keys, int> BuildKeyMap(KeyboardLayout layout, List<string> warnings)
        {
            var (list, bindings) = layout == KeyboardLayout.PianoRow
                ? ("PianoBindings", ComputerKeyboard.PianoBindings)
                : ("NoteBindings", ComputerKeyboard.NoteBindings);
            var map = new Dictionary<Keys, int>();
            foreach (var (name, note) in bindings ?? new())
            {
                if (!TryParseKey(name, out Keys key))
                {
                    warnings.Add($"ComputerKeyboard:{list}: unknown key \"{name}\"");
                    continue;
                }
                if (ReservedKeys.Contains(key))
                {
                    warnings.Add($"ComputerKeyboard:{list}: key \"{name}\" is reserved (wave/loop/drum/octave), ignored");
                    continue;
                }
                if (note < 0 || note > 127)
                {
                    warnings.Add($"ComputerKeyboard:{list}: note {note} for \"{name}\" outside 0…127, ignored");
                    continue;
                }
                map[key] = note;
            }
            return map;
        }

        public static double MidiNoteToFrequency(int note) => 440.0 * Math.Pow(2.0, (note - 69) / 12.0);
    }

    /// <summary>Where the settings files live. Tests pass their own paths.</summary>
    public sealed record SettingsPaths(string BaseFile, string MachineFile, string UserFile)
    {
        public const string AppName = "AudioSynth";

        public static SettingsPaths Default() => new(
            Path.Combine(AppContext.BaseDirectory, "appsettings.json"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), AppName, "appsettings.json"),
            Path.Combine(UserDataFolder, "appsettings.local.json"));

        public static string UserDataFolder =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), AppName);

        public string DescriptorFile => Path.Combine(Path.GetDirectoryName(BaseFile) ?? "", "appsettings.editor.json");
    }

    public sealed class SettingsLoadResult
    {
        public AppSettings Settings { get; init; } = new();
        public List<string> Warnings { get; } = new();
    }

    /// <summary>
    /// Layered settings as json-config-editor writes them:
    /// base &lt; machine (%ProgramData%) &lt; user (%APPDATA%) &lt; machine "Locked".
    /// A missing or broken layer is skipped with a warning; the app always gets usable settings.
    /// </summary>
    public static class AppSettingsLoader
    {
        internal static readonly JsonDocumentOptions DocOptions = new()
        {
            CommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        private static readonly JsonSerializerOptions SerializerOptions = new()
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        public static SettingsLoadResult Load(SettingsPaths paths)
        {
            var warnings = new List<string>();
            var merged = new JsonObject();

            var baseLayer = ReadLayer(paths.BaseFile, "appsettings.json", warnings);
            if (baseLayer != null) Merge(merged, baseLayer);

            var machine = ReadLayer(paths.MachineFile, "machine settings", warnings);
            JsonObject? locked = null;
            if (machine != null)
            {
                if (machine["Locked"] is JsonObject l) locked = (JsonObject)l.DeepClone();
                machine.Remove("Locked");
                Merge(merged, machine);
            }

            var user = ReadLayer(paths.UserFile, "user settings", warnings);
            if (user != null)
            {
                user.Remove("Locked");                 // a user cannot lock anything
                user.Remove("_jsonConfigEditor");      // editor metadata (favorites)
                Merge(merged, user);
            }

            if (locked != null) Merge(merged, locked);

            AppSettings settings;
            try
            {
                settings = merged.Deserialize<AppSettings>(SerializerOptions) ?? new AppSettings();
            }
            catch (JsonException ex)
            {
                warnings.Add($"Settings have a wrong value type, using defaults: {Describe(ex)}");
                settings = new AppSettings();
            }

            settings.Sanitize(warnings);
            var result = new SettingsLoadResult { Settings = settings };
            result.Warnings.AddRange(warnings);
            return result;
        }

        private static JsonObject? ReadLayer(string path, string what, List<string> warnings)
        {
            try
            {
                if (!File.Exists(path)) return null;
                string text = File.ReadAllText(path);
                if (string.IsNullOrWhiteSpace(text)) return null;
                var node = JsonNode.Parse(text, documentOptions: DocOptions);
                if (node is JsonObject obj) return obj;
                warnings.Add($"{what} ({path}) is not a JSON object, skipped");
            }
            catch (JsonException ex)
            {
                warnings.Add($"{what} ({path}) is broken, skipped {Describe(ex)}");
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                warnings.Add($"{what} ({path}) cannot be read: {ex.Message}");
            }
            return null;
        }

        /// <summary>Objects merge key by key (case-insensitive like IConfiguration); everything else replaces.</summary>
        internal static void Merge(JsonObject target, JsonObject source)
        {
            foreach (var (key, value) in source.ToList())
            {
                string existingKey = target.Select(kv => kv.Key)
                    .FirstOrDefault(k => string.Equals(k, key, StringComparison.OrdinalIgnoreCase)) ?? key;

                if (value is JsonObject srcObj && target[existingKey] is JsonObject dstObj)
                {
                    Merge(dstObj, srcObj);
                }
                else
                {
                    target.Remove(existingKey);
                    target[key] = value?.DeepClone();
                }
            }
        }

        /// <summary>"(line N, position M): message" with 1-based numbers.</summary>
        public static string Describe(JsonException ex)
        {
            string msg = ex.Message;
            int cut = msg.IndexOf(" LineNumber:", StringComparison.Ordinal);
            if (cut > 0) msg = msg[..cut].TrimEnd();
            return ex.LineNumber.HasValue
                ? $"(line {ex.LineNumber + 1}, position {ex.BytePositionInLine + 1}): {msg}"
                : msg;
        }
    }
}
