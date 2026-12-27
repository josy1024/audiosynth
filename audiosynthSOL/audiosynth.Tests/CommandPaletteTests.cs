using System.Reflection;
using System.Windows.Forms;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>docs/specs/command-palette.md, stage 1: every control is found by its names and exists in the window.</summary>
public sealed class CommandPaletteTests
{
    private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();

    // The field name stands in for the title on the screen: no window is opened here.
    private static readonly IReadOnlyList<PaletteEntry> Entries = PaletteControls.Build(Registry, name => name);

    private static IEnumerable<string> Find(string text) => PaletteSearch.Find(Entries, text).Select(e => e.Id);

    [Fact]
    public void Every_knob_setting_is_found_by_its_technical_and_its_german_name()
    {
        foreach (var (address, knob) in ParameterKnobs.KnobFields)
        {
            var d = Registry.All.Single(x => x.Address == address);
            Assert.Contains(knob, Find(d.TechnicalName));
            Assert.Contains(knob, Find(d.PlainName));
            Assert.Contains(knob, Find(knob));
        }
    }

    [Fact]
    public void Every_registered_setting_has_a_place_or_is_left_out_on_purpose()
    {
        foreach (var d in Registry.All)
        {
            int places = (ParameterKnobs.KnobFields.ContainsKey(d.Address) ? 1 : 0)
                + (PaletteControls.OtherSettings.ContainsKey(d.Address) ? 1 : 0)
                + (PaletteControls.NoControl.Contains(d.Address) ? 1 : 0);
            Assert.True(places == 1, $"{d.Address}: add it to PaletteControls.OtherSettings or NoControl");
        }
    }

    [Fact]
    public void Every_entry_names_a_control_of_the_window()
    {
        foreach (var id in Entries.Select(e => e.Id))
        {
            if (id.StartsWith("lane:")) { Assert.InRange(int.Parse(id[5..]), 0, 4); continue; }
            var field = typeof(KeyPlayerForm).GetField(id, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.True(field != null && typeof(Control).IsAssignableFrom(field.FieldType), id);
        }
        Assert.Equal(Entries.Count, Entries.Select(e => (e.Id, e.Label)).Distinct().Count());
    }

    [Theory]
    [InlineData("reso", "knobResonance")]
    [InlineData("HELL", "knobCutoff")]
    [InlineData("Größe", "knobRoomSize")]
    [InlineData("raumgrosse", "knobRoomSize")]
    [InlineData("vowel", "knobVoxVowel")]
    [InlineData("chord rhythm", "btnChordSound")]
    [InlineData("volume snare", "knobSnareVol")] // word order does not matter
    public void Everyday_words_find_the_control(string text, string id) =>
        Assert.Contains(id, Find(text));

    [Theory]
    [InlineData("noise filter")]
    [InlineData("noise movement")]
    [InlineData("zzz")]
    [InlineData("")]
    [InlineData("   ")]
    public void Settings_without_a_control_and_nonsense_find_nothing(string text) => Assert.Empty(Find(text));

    [Fact]
    public void The_name_on_the_screen_comes_first_then_other_names_then_words_inside()
    {
        var entries = new PaletteEntry[]
        {
            new("inside", "ZECHO", Array.Empty<string>()),
            new("word", "ROOM", new[] { "Big echo" }),
            new("other", "DELAY", new[] { "Echo amount" }),
            new("label", "ECHO TIME", Array.Empty<string>()),
            new("exact", "ECHO", Array.Empty<string>()),
        };
        Assert.Equal(new[] { "exact", "label", "other", "word", "inside" }, PaletteSearch.Find(entries, "echo").Select(e => e.Id));
    }

    [Fact]
    public void At_most_eight_results() => Assert.Equal(PaletteSearch.MaxResults, Find("a").Count());

    [Fact]
    public void The_last_five_jumps_are_kept_newest_first_without_repeats()
    {
        var recent = new RecentJumps();
        foreach (var id in new[] { "a", "b", "c", "a", "d", "e", "f" }) recent.Add(id);
        Assert.Equal(new[] { "f", "e", "d", "a", "c" }, recent.Ids);
    }

    /// <summary>The frame was open but never drawn: a layered window needs an opacity below 1 (see RingWindow.Shown).</summary>
    [Fact]
    public void The_jump_frame_is_drawn_by_windows()
    {
        using var ring = new ClickFlash.RingWindow(LearnOverlay.FrameColor, 4);
        Assert.True(ring.AllowTransparency);
        Assert.InRange(ring.Opacity, 0.9, 0.999);
    }

    [Fact]
    public void The_help_names_the_key() => Assert.Contains("| find a control or a setting", KeysHelpTests.Page);

    // ---------------- settings (D107) ----------------

    private static readonly IReadOnlyList<SettingEntry> Settings =
        SettingsSearch.Read(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "appsettings.editor.json")));

    [Fact]
    public void Every_visible_setting_is_found_by_its_label_and_by_a_german_word()
    {
        var entries = Entries.Concat(SettingsSearch.Entries(Settings)).ToList();
        Assert.Contains(Settings, s => s.Key == "Audio:LatencyMs");
        foreach (var s in Settings)
        {
            var words = SettingsSearch.WordsFor(s.Key);
            Assert.True(words.Count > 0, $"{s.Key}: add its German words to SettingsSearch");
            foreach (var text in words.Append(s.Label))
                Assert.Contains(s.Id, PaletteSearch.Find(entries, text, int.MaxValue).Select(e => e.Id));
        }
    }

    [Fact]
    public void Hidden_settings_and_the_values_of_the_start_sound_are_left_out()
    {
        Assert.DoesNotContain(Settings, s => s.Key is "AppSettingsVersion" or "Tools:ConfigEditorSha256");
        Assert.Equal(SettingsSearch.StartSound, Assert.Single(Settings, s => s.Section == SettingsSearch.StartSound).Key);
    }

    [Theory]
    [InlineData("Audio:LatencyMs", "30 ms")]
    [InlineData("Audio:SampleRateHz", "44.1 kHz")]
    [InlineData("Audio:OutputDeviceName", "automatic")]
    [InlineData("Mouse:InvertKnobs", "on")]
    [InlineData("DefaultPreset", "")]
    public void A_setting_shows_its_value_like_the_editor(string key, string text) =>
        Assert.Equal(text, SettingsSearch.ValueText(Settings.Single(s => s.Key == key),
            System.Text.Json.JsonSerializer.SerializeToNode(new AppSettings())));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("{ broken")]
    [InlineData("[]")]
    [InlineData("{\"fields\":{\"A:B\":{\"label\":5,\"hidden\":\"x\"}}}")]
    public void A_broken_descriptor_never_throws(string? json) => Assert.InRange(SettingsSearch.Read(json).Count, 0, 1);

    [Fact]
    public void The_editor_opens_at_the_section_of_the_setting()
    {
        var args = ConfigEditorTool.StartInfo("e.exe", "d.json", 7, "Audio").ArgumentList;
        Assert.Equal(new[] { "d.json", "--owner-pid", "7", "--section", "Audio" }, args);
        Assert.DoesNotContain("--section", ConfigEditorTool.StartInfo("e.exe", "d.json", 7).ArgumentList);
    }

    [Fact]
    public void The_field_is_handed_over_as_one_argument() =>
        Assert.Equal("--search=MIDI channel", ConfigEditorTool.StartInfo("e.exe", "d.json", 7, "Midi", "MIDI channel").ArgumentList[^1]);

    /// <summary>An editor before 0.5.0 stops with an error at --search.</summary>
    [Theory]
    [InlineData("0.4.6", false)]
    [InlineData("0.5.0", true)]
    [InlineData("1.0.0", true)]
    public void Only_a_new_editor_gets_the_search(string version, bool supported) =>
        Assert.Equal(supported, ConfigEditorTool.SupportsSearch(new Version(version)));

    [Fact]
    public void An_exe_that_is_not_there_gets_no_search() => Assert.False(ConfigEditorTool.SupportsSearch(@"C:\not\there.exe"));

    /// <summary>The editor frames the field whose label (or key) is exactly the text, within the section.</summary>
    [Fact]
    public void Every_search_text_means_exactly_one_field_of_its_section()
    {
        foreach (var s in Settings.Where(s => s.Key != SettingsSearch.StartSound))
        {
            Assert.False(string.IsNullOrWhiteSpace(s.SearchText), s.Key);
            Assert.Equal(s, Assert.Single(Settings, o => o.Section == s.Section && o.SearchText == s.SearchText));
        }
        Assert.Null(Settings.Single(s => s.Key == SettingsSearch.StartSound).SearchText);
    }

    [Fact]
    public void A_field_without_a_label_is_searched_by_its_key() =>
        Assert.Equal("A:B", Assert.Single(SettingsSearch.Read("{\"fields\":{\"A:B\":{}}}")).SearchText);
}
