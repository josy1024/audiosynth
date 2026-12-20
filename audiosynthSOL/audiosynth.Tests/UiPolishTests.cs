using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#48 / ui-cleanup D26 (English UI) and D27 (status history, units, bypass, title).</summary>
public sealed class UiPolishTests
{
    [Theory]
    [InlineData(0.002, "2 ms")]
    [InlineData(0.0005, "0.5 ms")]
    [InlineData(0.36, "360 ms")]
    [InlineData(0.9996, "1 s")]
    [InlineData(1.2, "1.2 s")]
    public void Seconds_read_as_ms_or_s(double seconds, string text) => Assert.Equal(text, Units.Seconds(seconds));

    [Theory]
    [InlineData(80, "80 Hz")]
    [InlineData(999, "999 Hz")]
    [InlineData(1400, "1.4 kHz")]
    [InlineData(5000, "5 kHz")]
    public void Hertz_read_as_Hz_or_kHz(double hz, string text) => Assert.Equal(text, Units.Hertz(hz));

    [Fact]
    public void Status_history_keeps_the_last_30_newest_first_without_repeats()
    {
        var h = new StatusHistory();
        var t = new DateTime(2026, 12, 19, 21, 0, 0);
        h.Add("Saved", t);
        h.Add("Saved", t.AddSeconds(1));
        h.Add("  ", t.AddSeconds(2));
        Assert.Single(h.Entries);

        for (int i = 0; i < 40; i++) h.Add($"msg {i}", t.AddSeconds(10 + i));
        Assert.Equal(StatusHistory.MaxEntries, h.Entries.Count);
        Assert.Equal("msg 39", h.Entries[0].Text);
        Assert.Equal("msg 10", h.Entries[^1].Text);
    }

    [Fact]
    public void A_bypassed_knob_can_still_be_turned_and_keeps_the_new_value()
    {
        using var knob = new KnobControl { CanBypass = true, Minimum = 0, Maximum = 100 };
        knob.Value = 50;
        knob.IsBypassed = true;

        knob.Nudge(120); // one wheel notch up

        Assert.True(knob.Value > 50);
        Assert.True(knob.IsBypassed);
        var turned = knob.Value;
        knob.IsBypassed = false;
        Assert.Equal(turned, knob.Value);
    }

    [Fact]
    public void A_knob_with_a_formatter_shows_readable_units()
    {
        string? shown = null;
        using var knob = new KnobControl { Minimum = 0, Maximum = 5000, Title = "CUTOFF", ValueFormatter = v => Units.Hertz(v) };
        knob.DescriptionHovered += (_, text) => shown = text;
        knob.Value = 1400;
        knob.CanBypass = true;
        knob.IsBypassed = true; // raises the status text

        Assert.StartsWith("CUTOFF: 1.4 kHz (OFF", shown);
    }

    [Theory]
    [InlineData(null, false, "AudioSynth")]
    [InlineData("Mein Loop 2", false, "AudioSynth — Mein Loop 2")]
    [InlineData("Mein Loop 2", true, "AudioSynth — Mein Loop 2 •")]
    [InlineData("", true, "AudioSynth •")]
    public void The_title_bar_shows_the_sound_and_a_dot_when_changed(string? name, bool changed, string title)
    {
        Assert.Equal(title, KeyPlayerForm.TitleText(name, changed));
    }

    [Fact]
    public void The_title_fields_survive_the_session_file()
    {
        var json = SessionState.Serialize(new SessionState { SoundName = "Acid Dub", SoundChanged = true });
        var back = System.Text.Json.JsonSerializer.Deserialize<SessionState>(json, PresetManager.JsonOptions)!;
        Assert.Equal("Acid Dub", back.SoundName);
        Assert.True(back.SoundChanged);
    }

    [Fact]
    public void Import_rename_and_crash_texts_are_english()
    {
        Assert.Equal("\"Mein Dub\" already existed: saved as \"Mein Dub 2\".", UiText.AlreadyExisted("Mein Dub", "Mein Dub 2"));
        Assert.Equal("Own", RecipeSourceNames.Label(RecipeSource.Own));
        Assert.StartsWith("AudioSynth had an error", UiText.CrashHeadline);
    }

    /// <summary>D26: no German app texts left in the UI code (recipes and styles are content and may stay German).</summary>
    [Theory]
    [InlineData("Program.cs")]
    [InlineData("KeyPlayerForm.Simple.cs")]
    [InlineData("KeyPlayerForm.Audio.cs")]
    [InlineData("KeyPlayerForm.Settings.cs")]
    [InlineData("SynthEngine.cs")]
    public void Ui_code_has_no_german_strings(string file)
    {
        // By name anywhere in the app project (#96 sorted the sources into Audio/, UI/, Core/).
        var path = Directory.GetFiles(Path.Combine(RepoRoot(), "audiosynthSOL", "audiosynth"), file, SearchOption.AllDirectories)
            .Single(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}")
                      && !f.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}"));
        var german = new[] { "ä", "ö", "ü", "ß", " nicht ", "Absturz", "Sitzung", "Kopfhörer", "Lautstärke", "Einfach", "Erweitert", "Klang" };
        var lines = File.ReadAllLines(path)
            .Where(l => !l.TrimStart().StartsWith("//") && l.Contains('"'))
            .Where(l => german.Any(g => l.Contains(g)))
            .ToList();
        Assert.Empty(lines);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("repo root");
    }

    /// <summary>from #28</summary>
    [Theory]
    [InlineData(40)]
    [InlineData(440)]
    [InlineData(1200)]
    [InlineData(5000)]
    public void KlangSliderRoundTrips(double hz)
    {
        var back = SimpleScale.ToHz(SimpleScale.ToPosition(hz));
        Assert.InRange(back, hz * 0.995, hz * 1.005);
    }

    /// <summary>from #28</summary>
    [Fact]
    public void KlangSliderIsLogarithmic()
    {
        // The middle of the slider is ~447 Hz, not 2520 Hz (linear).
        Assert.InRange(SimpleScale.ToHz(SimpleScale.Steps / 2), 430, 460);
    }

    /// <summary>from #28</summary>
    [Fact]
    public void ClickFlashAttachDoesNotThrow()
    {
        // #33 crashed in the KeyPlayerForm constructor right here.
        using var form = new Form();
        form.Controls.Add(new Button());
        var ex = Record.Exception(() => ClickFlash.Attach(form));
        Assert.Null(ex);
    }

    /// <summary>from #28</summary>
    [Fact]
    public void ClickFlashRingSurroundsTheControl()
    {
        var ring = ClickFlash.RingBounds(new Rectangle(100, 50, 40, 20));
        var grow = ClickFlash.Gap + ClickFlash.Thickness;
        Assert.Equal(new Rectangle(100 - grow, 50 - grow, 40 + 2 * grow, 20 + 2 * grow), ring);
    }
}
