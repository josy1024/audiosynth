using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#95 part 2: the HIGH track panel logic, moved out of KeyPlayerForm.HighTrack.cs.</summary>
public sealed class HighTrackPanelTests
{
    private static HighStep[] Line(params (int i, int offset)[] on)
    {
        var l = HighLineEdit.Copy(null);
        foreach (var (i, offset) in on) l[i] = new HighStep(true, offset, 0.8f, HighLineEdit.NormalVelocity);
        return l;
    }

    [Theory]
    [InlineData(true, false, true)]
    [InlineData(true, true, false)]
    [InlineData(false, false, false)]
    public void High_is_shown_only_when_the_drums_are_not(bool high, bool drums, bool shown) =>
        Assert.Equal(shown, HighTrackPanel.IsHighShown(high, drums));

    [Fact]
    public void Left_click_on_note_switches_the_step_on_and_off()
    {
        var on = HighTrackPanel.Click(null, StepLane.Note, 3, left: true)!;
        Assert.True(on[3].Active);
        var off = HighTrackPanel.Click(on, StepLane.Note, 3, left: true)!;
        Assert.False(off[3].Active);
    }

    [Fact]
    public void Right_click_on_note_steps_through_the_pentatonic()
    {
        var line = HighTrackPanel.Click(Line((0, 24)), StepLane.Note, 0, left: false)!;
        Assert.Equal(27, line[0].NoteOffset); // A → C (minor third)
    }

    [Fact]
    public void Clicks_on_gate_and_octave_go_up_with_left_and_down_with_right()
    {
        var l = Line((0, 24));
        Assert.Equal(36, HighTrackPanel.Click(l, StepLane.Octave, 0, left: true)![0].NoteOffset);
        Assert.Equal(12, HighTrackPanel.Click(l, StepLane.Octave, 0, left: false)![0].NoteOffset);
        Assert.NotEqual(l[0].Gate, HighTrackPanel.Click(l, StepLane.Gate, 0, left: true)![0].Gate);
    }

    [Fact]
    public void Slide_leaves_the_line_alone()
    {
        var l = Line((0, 24));
        Assert.Same(l, HighTrackPanel.Click(l, StepLane.Slide, 0, left: true));
        Assert.Same(l, HighTrackPanel.Drag(l, StepLane.Slide, 0, +1));
    }

    [Fact]
    public void Drag_on_note_moves_one_semitone()
    {
        var l = Line((0, 24));
        Assert.Equal(25, HighTrackPanel.Drag(l, StepLane.Note, 0, +1)![0].NoteOffset);
        Assert.Equal(23, HighTrackPanel.Drag(l, StepLane.Note, 0, -1)![0].NoteOffset);
    }

    [Fact]
    public void Drag_on_accent_sets_it_up_and_clears_it_down()
    {
        var up = HighTrackPanel.Drag(Line((0, 24)), StepLane.Accent, 0, +1)!;
        Assert.True(HighLineEdit.IsAccent(up[0]));
        Assert.False(HighLineEdit.IsAccent(HighTrackPanel.Drag(up, StepLane.Accent, 0, -1)![0]));
    }

    [Fact]
    public void Only_a_left_click_that_switches_a_note_on_plays_the_preview()
    {
        var on = Line((0, 24));
        Assert.True(HighTrackPanel.PlaysPreview(StepLane.Note, true, on, 0));
        Assert.False(HighTrackPanel.PlaysPreview(StepLane.Note, false, on, 0));
        Assert.False(HighTrackPanel.PlaysPreview(StepLane.Gate, true, on, 0));
        Assert.False(HighTrackPanel.PlaysPreview(StepLane.Note, true, on, 1));
        Assert.False(HighTrackPanel.PlaysPreview(StepLane.Note, true, null, 0));
    }

    [Fact]
    public void Step_pitch_and_note_names_follow_root_and_transposition()
    {
        Assert.Equal(220.0, HighTrackPanel.StepHz(55.0, 24, 0), 6);
        Assert.Equal(440.0, HighTrackPanel.StepHz(55.0, 24, 12), 6);
        Assert.Equal("A3", HighTrackPanel.NoteName(24, 0));
        Assert.Equal("C4", HighTrackPanel.NoteName(27, 0));
        Assert.Equal("B3", HighTrackPanel.NoteName(24, 2));
    }

    [Fact]
    public void Step_labels_show_the_selected_lane()
    {
        var s = new HighStep(true, 36, 0.8f, HighLineEdit.AccentVelocity);
        Assert.Equal("A4", HighTrackPanel.StepValue(s, StepLane.Note, 0));
        Assert.Equal("80%", HighTrackPanel.StepValue(s, StepLane.Gate, 0));
        Assert.Equal("A", HighTrackPanel.StepValue(s, StepLane.Accent, 0));
        Assert.Equal("–", HighTrackPanel.StepValue(s, StepLane.Slide, 0));
        Assert.Equal("+3", HighTrackPanel.StepValue(s, StepLane.Octave, 0));
        Assert.Equal("·", HighTrackPanel.StepValue(default, StepLane.Note, 0));
    }

    [Fact]
    public void Harmony_cycles_through_all_four_and_wraps()
    {
        var h = VoxHarmony.Unison;
        var names = new List<string>();
        for (int i = 0; i < 4; i++) { names.Add(HighTrackPanel.HarmonyName(h)); h = HighTrackPanel.NextHarmony(h); }
        Assert.Equal(new[] { "Unison", "+3rd", "+5th", "Triad" }, names);
        Assert.Equal(VoxHarmony.Unison, h);
    }

    [Fact]
    public void Vox_knobs_round_trip_and_keep_the_harmony()
    {
        var start = VoxSettings.Default with { Harmony = VoxHarmony.Fifth };
        var set = HighTrackPanel.FromKnobs(start, 40f, 25f, 70f, 120f, 900f);
        Assert.Equal(VoxHarmony.Fifth, set.Harmony);
        Assert.Equal(0.4f, set.Vowel, 4);
        var k = HighTrackPanel.ToKnobs(set);
        Assert.Equal((40f, 25f, 70f, 120f, 900f), (MathF.Round(k.vowel, 3), MathF.Round(k.vibrato, 3), MathF.Round(k.brightness, 3), k.attackMs, k.releaseMs));
    }

    [Fact]
    public void Vox_volume_is_muted_by_bypass()
    {
        Assert.Equal(0.5f, HighTrackPanel.Volume(50f, false));
        Assert.Equal(0f, HighTrackPanel.Volume(50f, true));
    }
}
