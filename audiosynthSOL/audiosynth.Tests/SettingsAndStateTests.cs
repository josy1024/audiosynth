using System.Text.Json;
using System.Windows.Forms;
using audiosynth;
using Xunit;

namespace audiosynth.Tests;

public sealed class SettingsAndStateTests : IDisposable
{
    private readonly string dir = Path.Combine(Path.GetTempPath(), "audiosynth-tests-" + Guid.NewGuid().ToString("N"));
    private string BaseFile => Path.Combine(dir, "appsettings.json");
    private string MachineFile => Path.Combine(dir, "machine", "appsettings.json");
    private string UserFile => Path.Combine(dir, "user", "appsettings.local.json");
    private SettingsPaths Paths => new(BaseFile, MachineFile, UserFile);

    public SettingsAndStateTests() => Directory.CreateDirectory(dir);

    public void Dispose()
    {
        try { Directory.Delete(dir, true); } catch (IOException) { }
    }

    private static void Write(string path, string json)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, json);
    }

    // ── Settings layers ─────────────────────────────────────────────────────

    [Fact]
    public void Layers_apply_in_order_and_Locked_wins_over_user()
    {
        Write(BaseFile, """{ "Audio": { "LatencyMs": 30, "SampleRateHz": 44100 }, "Startup": { "AutoStartSequencer": false } }""");
        Write(MachineFile, """{ "Audio": { "LatencyMs": 50 }, "Locked": { "Audio": { "SampleRateHz": 48000 } } }""");
        Write(UserFile, """{ "audio": { "latencyMs": 20, "SampleRateHz": 44100 }, "Startup": { "AutoStartSequencer": true } }""");

        var r = AppSettingsLoader.Load(Paths);

        Assert.Empty(r.Warnings);
        Assert.Equal(20, r.Settings.Audio.LatencyMs);          // user over machine
        Assert.Equal(48000, r.Settings.Audio.SampleRateHz);    // machine lock over user
        Assert.True(r.Settings.Startup.AutoStartSequencer);
    }

    [Fact]
    public void Comments_and_trailing_commas_are_allowed()
    {
        Write(BaseFile, "{\n // comment\n \"Audio\": { \"LatencyMs\": 40, },\n}");
        var r = AppSettingsLoader.Load(Paths);
        Assert.Empty(r.Warnings);
        Assert.Equal(40, r.Settings.Audio.LatencyMs);
    }

    [Fact]
    public void Broken_user_file_is_skipped_with_line_number_and_base_still_applies()
    {
        Write(BaseFile, """{ "Audio": { "LatencyMs": 45 } }""");
        Write(UserFile, "{\n  \"Audio\": { \"LatencyMs\": 20 \n");

        var r = AppSettingsLoader.Load(Paths);

        Assert.Equal(45, r.Settings.Audio.LatencyMs);
        var w = Assert.Single(r.Warnings);
        Assert.Contains("user settings", w);
        Assert.Contains("line ", w);
    }

    [Fact]
    public void Missing_files_give_defaults_without_warnings()
    {
        var r = AppSettingsLoader.Load(Paths);
        Assert.Empty(r.Warnings);
        Assert.Equal(30, r.Settings.Audio.LatencyMs);
        Assert.Equal(12, r.Settings.ComputerKeyboard.NoteBindings.Count);
    }

    [Fact]
    public void Out_of_range_values_are_clamped_with_warnings()
    {
        Write(BaseFile, """{ "Audio": { "LatencyMs": 5, "SampleRateHz": 22050 }, "Startup": { "StartOctaveOffset": 9 } }""");
        var r = AppSettingsLoader.Load(Paths);
        Assert.Equal(10, r.Settings.Audio.LatencyMs);
        Assert.Equal(44100, r.Settings.Audio.SampleRateHz);
        Assert.Equal(4, r.Settings.Startup.StartOctaveOffset);
        Assert.Equal(3, r.Warnings.Count);
    }

    [Fact]
    public void Wrong_value_type_falls_back_to_defaults_with_warning()
    {
        Write(BaseFile, """{ "Audio": { "LatencyMs": "fast" } }""");
        var r = AppSettingsLoader.Load(Paths);
        Assert.Equal(30, r.Settings.Audio.LatencyMs);
        Assert.Single(r.Warnings);
    }

    [Fact]
    public void Key_map_skips_unknown_reserved_and_out_of_range_keys()
    {
        var s = new AppSettings();
        s.ComputerKeyboard.NoteBindings = new() { ["C"] = 48, ["tab"] = 50, ["Banana"] = 51, ["K"] = 200, ["oemcomma"] = 60 };
        var warnings = new List<string>();

        var map = s.BuildKeyMap(warnings);

        Assert.Equal(48, map[Keys.C]);
        Assert.Equal(60, map[Keys.Oemcomma]);
        Assert.Equal(2, map.Count);
        Assert.Equal(3, warnings.Count);
    }

    [Fact]
    public void X_is_free_for_notes_and_Tab_is_reserved()
    {
        var s = new AppSettings();
        s.ComputerKeyboard.NoteBindings = new() { ["X"] = 48, ["Tab"] = 49 };
        var warnings = new List<string>();
        var map = s.BuildKeyMap(warnings);
        Assert.Equal(48, map[Keys.X]);
        Assert.Single(map);
        Assert.Single(warnings);
    }

    [Fact]
    public void Piano_row_layout_runs_from_C3_to_F4_like_a_piano()
    {
        var s = new AppSettings();
        s.Sanitize(new());
        var warnings = new List<string>();
        var map = s.BuildKeyMap(KeyboardLayout.PianoRow, warnings);
        Assert.Empty(warnings);
        Assert.Equal(19, map.Count);
        Assert.Equal(48, map[Keys.A]);   // C3
        Assert.Equal(49, map[Keys.W]);   // C#3
        Assert.Equal(56, map[Keys.Z]);   // G#3 (QWERTZ)
        Assert.Equal(60, map[Keys.K]);   // C4
        Assert.Equal(61, map[Keys.O]);
        Assert.Equal(62, map[Keys.L]);
        Assert.Equal(63, map[Keys.P]);
        Assert.Equal(64, map[Keys.Oemtilde]);     // the Ö key on a German keyboard
        Assert.Equal(65, map[Keys.OemQuotes]);    // Ä
        Assert.Equal(66, map[Keys.OemSemicolon]); // Ü = F#4
        Assert.False(map.ContainsKey(Keys.C));
        Assert.False(map.ContainsKey(Keys.X));
    }

    [Fact]
    public void Layout_setting_picks_the_start_list_and_a_typo_falls_back_with_one_warning()
    {
        var s = new AppSettings();
        s.ComputerKeyboard.Layout = "pianorow";
        var warnings = new List<string>();
        s.Sanitize(warnings);
        Assert.Empty(warnings);
        Assert.Equal(KeyboardLayout.PianoRow, s.ComputerKeyboard.StartLayout);
        Assert.Equal(60, s.BuildKeyMap(new())[Keys.K]);

        var typo = new AppSettings();
        typo.ComputerKeyboard.Layout = "Piano";
        var typoWarnings = new List<string>();
        typo.Sanitize(typoWarnings);
        Assert.Single(typoWarnings);
        Assert.Equal(KeyboardLayout.NoteNames, typo.ComputerKeyboard.StartLayout);
        Assert.Equal(48, typo.BuildKeyMap(new())[Keys.C]);
    }

    [Fact]
    public void Default_key_map_matches_old_frequency_table()
    {
        var map = new AppSettings { ComputerKeyboard = { NoteBindings = AppSettings.DefaultNoteBindings() } }.BuildKeyMap(new());
        Assert.Equal(130.81, AppSettings.MidiNoteToFrequency(map[Keys.C]), 2);
        Assert.Equal(220.00, AppSettings.MidiNoteToFrequency(map[Keys.A]), 2);
        Assert.Equal(246.94, AppSettings.MidiNoteToFrequency(map[Keys.B]), 2);
    }

    [Fact]
    public void Shipped_appsettings_json_loads_without_warnings()
    {
        string shipped = FindRepoFile(Path.Combine("audiosynthSOL", "audiosynth", "appsettings.json"));
        var r = AppSettingsLoader.Load(new SettingsPaths(shipped, MachineFile, UserFile));
        Assert.Empty(r.Warnings);
        Assert.NotNull(r.Settings.DefaultPreset);
        Assert.Equal("Clean Raw Saw", r.Settings.DefaultPreset!.Name);
        Assert.Equal(12, r.Settings.BuildKeyMap(new()).Count);
        Assert.Equal(19, r.Settings.BuildKeyMap(KeyboardLayout.PianoRow, new()).Count);
    }

    private static string FindRepoFile(string relative, [System.Runtime.CompilerServices.CallerFilePath] string sourceFile = "")
    {
        // From the test output folder up, then from this source file up (output may live outside the repo)
        foreach (var start in new[] { AppContext.BaseDirectory, Path.GetDirectoryName(sourceFile) ?? "" })
        {
            for (var d = string.IsNullOrEmpty(start) ? null : new DirectoryInfo(start); d != null; d = d.Parent)
            {
                string candidate = Path.Combine(d.FullName, relative);
                if (File.Exists(candidate)) return candidate;
            }
        }
        throw new FileNotFoundException(relative);
    }

    // ── Presets / complete state ────────────────────────────────────────────

    [Fact]
    public void Sanitize_clamps_values_and_drops_wrong_length_arrays()
    {
        var p = new GrooveboxPreset
        {
            Cutoff = 99999f, Resonance = float.NaN, Bpm = 10, Waveform = 42, DrumPattern = -3,
            PatternANotes = new int[15], PatternAActive = new bool[16],
            PatternBGates = Enumerable.Repeat(3f, 16).ToArray(), Octave = 12
        };

        PresetManager.Sanitize(p);

        Assert.Equal(5000f, p.Cutoff);
        Assert.Equal(1f, p.Resonance);
        Assert.Equal(60, p.Bpm);
        Assert.Equal((int)WaveType.Saw, p.Waveform);
        Assert.Equal(0, p.DrumPattern);
        Assert.Null(p.PatternANotes);
        Assert.All(p.PatternBGates!, g => Assert.Equal(0.95f, g));
        Assert.Equal(4, p.Octave);
    }

    [Fact]
    public void V1_preset_loads_with_defaults_for_new_fields()
    {
        string file = Path.Combine(dir, "old.json");
        File.WriteAllText(file, """{ "Name": "Old", "Cutoff": 500, "PatternAActive": [true,false,true,false,true,false,true,false,true,false,true,false,true,false,true,false], "PatternANotes": [0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,0] }""");

        var p = PresetManager.LoadFromFile(file)!;

        Assert.Equal(1, p.PresetVersion);
        Assert.True(p.SoundShapingEnabled);
        Assert.Null(p.Octave);
        Assert.False(p.KickBypassed);
        Assert.Null(p.PatternAGates);
        var steps = PresetManager.BuildSteps(p.PatternAActive, p.PatternANotes, p.PatternAGates, 0.65f)!;
        Assert.All(steps, s => Assert.Equal(0.65f, s.GateLength));
    }

    [Fact]
    public void Broken_preset_throws_PresetLoadException_with_position()
    {
        string file = Path.Combine(dir, "broken.json");
        File.WriteAllText(file, "{ \"Cutoff\": 500,");
        var ex = Assert.Throws<PresetLoadException>(() => PresetManager.LoadFromFile(file));
        Assert.Contains("broken.json", ex.Message);
        Assert.Contains("line ", ex.Message);
    }

    [Fact]
    public void Complete_state_round_trips_through_session_file()
    {
        string file = Path.Combine(dir, "sub", "session.json");
        var state = new GrooveboxPreset
        {
            Name = "Session", SoundShapingEnabled = false, Octave = -2,
            PatternAActive = Enumerable.Repeat(true, 16).ToArray(),
            PatternANotes = Enumerable.Range(0, 16).ToArray(),
            PatternAGates = Enumerable.Repeat(0.3f, 16).ToArray(),
            DrumMasterBypassed = true, KickBypassed = true, SnareBypassed = true,
            HatBypassed = true, ClapBypassed = true, ChorusWetBypassed = true,
            ClapVol = 12f, DrumGridFlat = Enumerable.Range(0, 64).Select(i => i % 3 == 0).ToArray()
        };

        SessionState.Save(file, new SessionState { State = state, WindowBounds = new[] { 10, 20, 1034, 710 }, KeyLayout = "PianoRow" });
        var loaded = SessionState.Load(file)!;

        Assert.Equal(GrooveboxPreset.CurrentVersion, loaded.State.PresetVersion);
        Assert.Equal(JsonSerializer.Serialize(state), JsonSerializer.Serialize(loaded.State));
        Assert.Equal(new[] { 10, 20, 1034, 710 }, loaded.WindowBounds);
        Assert.Equal("PianoRow", loaded.KeyLayout);
        Assert.False(File.Exists(file + ".tmp"));
    }

    [Fact]
    public void Missing_session_returns_null()
    {
        Assert.Null(SessionState.Load(Path.Combine(dir, "none.json")));
    }
}
