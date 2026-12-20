using System.Drawing;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#95 part 3: the SIMPLE view logic, moved out of KeyPlayerForm.Simple.cs.</summary>
public sealed class SimplePanelTests
{
    [Fact]
    public void Step_bits_hold_each_step_once()
    {
        int bits = SimplePanel.StepBits(i => i is 0 or 4 or 15);
        Assert.Equal((1 << 0) | (1 << 4) | (1 << 15), bits);
        Assert.True(SimplePanel.IsActive(bits, 4));
        Assert.False(SimplePanel.IsActive(bits, 5));
    }

    [Fact]
    public void The_playhead_shows_only_while_running()
    {
        Assert.Equal(7, SimplePanel.Playhead(true, 7));
        Assert.Equal(-1, SimplePanel.Playhead(false, 7));
    }

    [Theory]
    [InlineData(false, 5, 2, 5, 2, false)] // nothing changed
    [InlineData(true, 5, 2, 5, 2, true)]   // forced
    [InlineData(false, 6, 2, 5, 2, true)]  // a step changed
    [InlineData(false, 5, 3, 5, 2, true)]  // the playhead moved
    public void Redraw_only_on_change(bool force, int bits, int playhead, int drawnBits, int drawnPlayhead, bool expected) =>
        Assert.Equal(expected, SimplePanel.NeedsRedraw(force, bits, playhead, drawnBits, drawnPlayhead));

    [Fact]
    public void Step_look_playhead_wins_over_on_and_off()
    {
        Assert.Equal((SimplePanel.PlayheadColor, Color.Black, "●"), SimplePanel.StepLook(true, true));
        Assert.Equal((SimplePanel.PlayheadColor, Color.Black, "○"), SimplePanel.StepLook(false, true));
        Assert.Equal((SimplePanel.ActiveColor, Color.White, "●"), SimplePanel.StepLook(true, false));
        Assert.Equal((SimplePanel.InactiveColor, Color.White, "○"), SimplePanel.StepLook(false, false));
    }

    [Fact]
    public void Big_steps_sit_in_two_rows_of_eight()
    {
        Assert.Equal(new Point(40, 130), SimplePanel.StepLocation(0));
        Assert.Equal(new Point(40 + 7 * 138, 130), SimplePanel.StepLocation(7));
        Assert.Equal(new Point(40, 268), SimplePanel.StepLocation(8));
    }

    [Theory]
    [InlineData(124.6, 60, 200, 125)]
    [InlineData(250, 60, 200, 200)]
    [InlineData(10, 60, 200, 60)]
    public void Sliders_round_and_clamp_the_knob_value(double knob, int min, int max, int expected) =>
        Assert.Equal(expected, SimplePanel.SliderValue(knob, min, max));

    [Fact]
    public void Volume_label_says_mute_in_red()
    {
        Assert.Equal(("Volume — MUTE", SimplePanel.MutedColor), SimplePanel.VolumeLabel("Volume", true));
        Assert.Equal(("Volume", Color.White), SimplePanel.VolumeLabel("Volume", false));
    }
}
