using System.Drawing;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#95: the loop pedal panel logic, moved out of the window (KeyPlayerForm.Loops.cs).</summary>
public sealed class LoopPanelTests
{
    // ── Hold-to-clear switch ────────────────────────────────────────────────

    [Fact]
    public void A_tap_toggles_on_release()
    {
        var sw = new HoldSwitch();
        Assert.True(sw.Down());
        Assert.True(sw.Up());
        Assert.False(sw.IsDown);
    }

    [Fact]
    public void Holding_one_second_clears_and_the_release_does_not_toggle()
    {
        var sw = new HoldSwitch();
        sw.Down();
        Assert.True(sw.HoldElapsed());
        Assert.False(sw.Up());
    }

    [Fact]
    public void Key_auto_repeat_does_not_restart_the_hold()
    {
        var sw = new HoldSwitch();
        Assert.True(sw.Down());
        Assert.False(sw.Down());
        Assert.False(sw.Down());
        Assert.True(sw.Up());
    }

    [Fact]
    public void A_late_timer_after_release_clears_nothing()
    {
        var sw = new HoldSwitch();
        sw.Down();
        sw.Up();
        Assert.False(sw.HoldElapsed());
        Assert.False(sw.Up()); // a second release is ignored too
    }

    [Fact]
    public void After_a_hold_the_next_tap_toggles_again()
    {
        var sw = new HoldSwitch();
        sw.Down(); sw.HoldElapsed(); sw.Up();
        sw.Down();
        Assert.True(sw.Up());
    }

    // ── Targets, bars, texts ────────────────────────────────────────────────

    [Theory]
    [InlineData(LoopTarget.BassLoop, false, LoopTarget.BassLoop)]
    [InlineData(LoopTarget.BassLoop, true, LoopTarget.HighLoop)]
    [InlineData(LoopTarget.MicLoop, true, LoopTarget.MicLoop)]
    public void Loop_1_follows_the_selected_track(LoopTarget target, bool high, LoopTarget expected) =>
        Assert.Equal(expected, LoopPanel.Retarget(target, high));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(-1, 2)]
    public void Mic_bar_dropdown_maps_to_bars(int index, int bars) => Assert.Equal(bars, LoopPanel.MicBars(index));

    [Theory]
    [InlineData(0, 4, 1)]
    [InlineData(1000, 4, 2)]   // bar length 1000 of 4000
    [InlineData(3999, 4, 4)]
    [InlineData(9999, 4, 4)]   // clamped
    public void Mic_bar_now_counts_from_one(int position, int bars, int expected) =>
        Assert.Equal(expected, LoopPanel.MicBarNow(position, 4000, bars));

    [Fact]
    public void Mic_button_shows_slot_and_recording_bar()
    {
        Assert.Equal("● MIC A", LoopPanel.MicButtonText(LoopState.Empty, "● MIC", "A", 1, 2));
        Assert.Equal("● REC 2/4", LoopPanel.MicButtonText(LoopState.Recording, "● REC", "B", 2, 4));
        Assert.Equal("▶ PLAY B", LoopPanel.MicButtonText(LoopState.Playing, "▶ PLAY", "B", 1, 2));
    }

    [Fact]
    public void Armed_states_blink_and_recording_is_red()
    {
        Assert.NotEqual(LoopPanel.Look(LoopState.ArmedRec, "MIC", true).color, LoopPanel.Look(LoopState.ArmedRec, "MIC", false).color);
        Assert.Equal(LoopPanel.Look(LoopState.Recording, "MIC", true), LoopPanel.Look(LoopState.Recording, "MIC", false));
        Assert.Equal((Color.Crimson, "● REC"), LoopPanel.Look(LoopState.Recording, "LOOP 1", false));
        Assert.Equal("● LOOP 1", LoopPanel.Look(LoopState.Empty, "LOOP 1", false).text);
    }

    [Fact]
    public void Every_loop_state_has_a_status_message()
    {
        foreach (LoopState state in Enum.GetValues<LoopState>())
        {
            Assert.False(string.IsNullOrEmpty(LoopPanel.BassLoopMessage(state)), state.ToString());
            Assert.Contains(" A", LoopPanel.MicLoopMessage(state, "A", 2));
        }
        Assert.Contains("1 bar it", LoopPanel.MicLoopMessage(LoopState.Recording, "A", 1));
        Assert.Contains("2 bars", LoopPanel.MicLoopMessage(LoopState.Recording, "A", 2));
    }

    [Fact]
    public void Clear_messages_name_the_loop()
    {
        Assert.StartsWith("HIGH loop", LoopPanel.ClearedMessage(LoopTarget.HighLoop));
        Assert.StartsWith("Note loop", LoopPanel.ClearedMessage(LoopTarget.BassLoop));
        Assert.StartsWith("Mic loop", LoopPanel.ClearedMessage(LoopTarget.MicLoop));
    }

    // ── Mic sums ────────────────────────────────────────────────────────────

    [Fact]
    public void Db_to_gain()
    {
        Assert.Equal(1f, LoopPanel.DbToGain(0f), 4);
        Assert.Equal(0.5012f, LoopPanel.DbToGain(-6f), 3);
    }

    [Fact]
    public void Latency_adds_output_capture_and_offset_and_never_goes_negative()
    {
        Assert.Equal(4800, LoopPanel.LatencySamples(30, 50, 20, 48000));
        Assert.Equal(0, LoopPanel.LatencySamples(10, 10, -100, 48000));
    }

    [Fact]
    public void Meter_colour_warns_near_clipping()
    {
        Assert.Equal(Color.SpringGreen, LoopPanel.MeterColor(0.1f));
        Assert.Equal(Color.Gold, LoopPanel.MeterColor(0.5f));
        Assert.Equal(Color.Red, LoopPanel.MeterColor(0.99f));
    }
}
