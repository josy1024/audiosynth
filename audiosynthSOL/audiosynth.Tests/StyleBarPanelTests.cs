using System.Drawing;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#95 part 4: the style bar and style popup logic, moved out of KeyPlayerForm.StyleBar.cs.</summary>
public sealed class StyleBarPanelTests
{
    private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();

    // ── Snapshot before a preview (Back restores what you heard, #18) ───────

    [Fact]
    public void The_snapshot_holds_every_registered_setting_chorus_included()
    {
        var values = StyleBarPanel.SnapshotValues(Registry, _ => 42, _ => false);
        Assert.Equal(Registry.All.Count, values.Count);
        // The old hand-written list had no chorus: Back after a style restored a stale CHORUS WET.
        Assert.Equal(42, values[DefaultParameters.ChorusMix]);
    }

    [Theory]
    [InlineData(DefaultParameters.ChorusMix)]
    [InlineData(DefaultParameters.ReverbAmount)]
    [InlineData(DefaultParameters.DelayAmount)]
    [InlineData(DefaultParameters.BassMetal)]
    [InlineData(DefaultParameters.NoiseAmount)]
    [InlineData(DefaultParameters.BassWobble)]
    [InlineData(DefaultParameters.DrumDrive)]
    public void A_bypassed_amount_knob_counts_as_off(string address)
    {
        var values = StyleBarPanel.SnapshotValues(Registry, _ => 42, a => a == address);
        Assert.Equal(0, values[address]);
    }

    /// <summary>#223: 💾 Save writes the snapshot back to the knobs. An amount knob that is off counts as 0 there,
    /// and only SetAmount leaves its own value alone. The window is not opened here, so this reads the code.</summary>
    [Fact]
    public void Saving_leaves_amount_knobs_that_are_off_alone()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "AGENTS.md"))) dir = dir.Parent;
        var window = File.ReadAllText(Path.Combine(dir!.FullName, "audiosynthSOL", "audiosynth", "UI", "KeyPlayerForm.cs"));
        foreach (var address in StyleBarPanel.AmountAddresses)
            Assert.Contains($"{ParameterKnobs.KnobFields[address]}.SetAmount(value);", window);
        Assert.DoesNotContain("if (value > 0) knob", window); // a knob switched on by its value belongs in AmountAddresses
    }

    [Fact]
    public void Other_bypassed_knobs_keep_their_value()
    {
        // MASTER right-click is mute and DRUM VOL right-click is drums off: the value itself stays.
        var values = StyleBarPanel.SnapshotValues(Registry, _ => 42, _ => true);
        Assert.Equal(42, values[DefaultParameters.MasterVolume]);
        Assert.Equal(42, values[DefaultParameters.DrumsVolume]);
    }

    // ── Popup pages and cards ───────────────────────────────────────────────

    [Theory]
    [InlineData(0, 1)]
    [InlineData(15, 1)]
    [InlineData(16, 2)]
    [InlineData(31, 3)]
    public void Fifteen_cards_per_page(int entries, int pages) => Assert.Equal(pages, StyleBarPanel.PageCount(entries));

    [Fact]
    public void Page_range_covers_the_last_partial_page()
    {
        Assert.Equal((0, 15), StyleBarPanel.PageRange(0, 17));
        Assert.Equal((15, 2), StyleBarPanel.PageRange(1, 17));
        Assert.Equal((0, 0), StyleBarPanel.PageRange(0, 0));
    }

    [Fact]
    public void Cards_sit_in_three_rows_of_five()
    {
        Assert.Equal(new Point(24, 72), StyleBarPanel.CardLocation(0));
        Assert.Equal(new Point(24 + 4 * 208, 72), StyleBarPanel.CardLocation(4));
        Assert.Equal(new Point(24, 72 + 2 * 168), StyleBarPanel.CardLocation(10));
    }

    [Fact]
    public void Card_text_colour_and_page_label()
    {
        Assert.Equal("Dino\r\n82 BPM · Style", StyleBarPanel.CardText("Dino", 82, "Style"));
        Assert.Equal("Mine\r\n · Own", StyleBarPanel.CardText("Mine", null, "Own"));
        Assert.NotEqual(StyleBarPanel.CardColor("kids"), StyleBarPanel.CardColor("beginner"));
        Assert.Equal(StyleBarPanel.CardColor("pro"), StyleBarPanel.CardColor("beginner"));
        Assert.Equal("Page 2 of 3", StyleBarPanel.PageLabel(1, 3));
        Assert.Equal("A / B: B", StyleBarPanel.AbLabel(true));
    }

    // ── Recipe → engine ─────────────────────────────────────────────────────

    [Fact]
    public void Root_midi_to_hz()
    {
        Assert.Equal(440.0, StyleBarPanel.MidiToHz(69), 6);
        Assert.Equal(55.0, StyleBarPanel.MidiToHz(33), 6);
    }

    [Fact]
    public void Bass_lane_rests_are_empty_and_gate_defaults_to_65_percent()
    {
        var lane = new RecipeStepLane(true, new[]
        {
            new RecipeStep(3, null, true, false, null),
            new RecipeStep(null, null, false, false, null),
            new RecipeStep(7, 0.4, false, true, null),
        });
        var steps = StyleBarPanel.BassSteps(lane);
        Assert.Equal(3, steps.Length);
        Assert.True(steps[0].Active);
        Assert.Equal(3, steps[0].NoteOffset);
        Assert.Equal(0.65f, steps[0].GateLength, 4);
        Assert.True(steps[0].Accent);
        Assert.False(steps[1].Active);
        Assert.Equal(0.4f, steps[2].GateLength, 4);
        Assert.True(steps[2].Slide);
    }

    [Fact]
    public void Quiet_ghost_notes_stay_in_the_drum_lane()
    {
        Assert.Equal(new[] { true, true, false, false }, StyleBarPanel.DrumSteps(new[] { 1.0, 0.05, 0.04, 0.0 }));
    }
}
