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
    public void Armed_states_blink_and_recording_is_red()
    {
        // LOOP 1 keeps its old look; only the mic got its own (D68 – D69).
        Assert.NotEqual(LoopPanel.Look(LoopState.ArmedRec, "LOOP 1", true).color, LoopPanel.Look(LoopState.ArmedRec, "LOOP 1", false).color);
        Assert.Equal(LoopPanel.Look(LoopState.Recording, "LOOP 1", true), LoopPanel.Look(LoopState.Recording, "LOOP 1", false));
        Assert.Equal((Color.Crimson, "● REC"), LoopPanel.Look(LoopState.Recording, "LOOP 1", false));
        Assert.Equal("● LOOP 1", LoopPanel.Look(LoopState.Empty, "LOOP 1", false).text);
    }

    // ── D68 – D69: clear MIC states ────────────────────────────────────────

    [Fact]
    public void Every_mic_state_has_its_word_picture_and_colour()
    {
        var empty = LoopPanel.MicLook(LoopState.Empty, 4, 1, 2);
        Assert.Equal(("Sing!", "click = record", MicPicture.Microphone),
            (empty.big, empty.small, empty.picture));
        Assert.Equal(LoopPanel.MicEmptyColor, empty.color);

        foreach (var armed in new[] { LoopState.ArmedRec, LoopState.ArmedDub })
        {
            var look = LoopPanel.MicLook(armed, 3, 1, 2);
            Assert.Equal(("Ready… 3", "not recording yet", MicPicture.Microphone),
                (look.big, look.small, look.picture));
            Assert.Equal(LoopPanel.MicArmedColor, look.color);
        }

        var recording = LoopPanel.MicLook(LoopState.Recording, 4, 2, 4);
        Assert.Equal(("RECORDING", "2 / 4", MicPicture.MicrophoneDot),
            (recording.big, recording.small, recording.picture));

        var playing = LoopPanel.MicLook(LoopState.Playing, 4, 1, 2);
        Assert.Equal(("Playing", "not recording", MicPicture.Speaker),
            (playing.big, playing.small, playing.picture));
        Assert.Equal(LoopPanel.MicPlayingColor, playing.color);

        var dubbing = LoopPanel.MicLook(LoopState.Dubbing, 4, 1, 2);
        Assert.Equal(("RECORDING", "on top", MicPicture.MicrophonePlus),
            (dubbing.big, dubbing.small, dubbing.picture));
    }

    [Fact]
    public void Red_means_recording_always_and_only_and_orange_is_gone()
    {
        foreach (LoopState state in Enum.GetValues<LoopState>())
        {
            var color = LoopPanel.MicLook(state, 2, 1, 2).color;
            bool recording = state is LoopState.Recording or LoopState.Dubbing;
            Assert.Equal(recording, color == LoopPanel.MicRecordingColor);
            Assert.NotEqual(Color.DarkOrange, color);
            Assert.NotEqual(Color.Orange, color);
        }
        // REC and DUB are the same solid red.
        Assert.Equal(LoopPanel.MicLook(LoopState.Recording, 2, 1, 2).color,
            LoopPanel.MicLook(LoopState.Dubbing, 2, 1, 2).color);
    }

    [Theory]
    [InlineData(0, 4)] [InlineData(3, 4)] [InlineData(4, 3)] [InlineData(7, 3)]
    [InlineData(8, 2)] [InlineData(11, 2)] [InlineData(12, 1)] [InlineData(15, 1)]
    [InlineData(-1, 4)] // stopped
    public void Countdown_counts_the_beats_left_until_step_1(int step, int expected) =>
        Assert.Equal(expected, LoopPanel.MicCountdown(step));

    [Fact]
    public void Countdown_is_never_0_or_5()
    {
        for (int step = -2; step <= 17; step++)
            Assert.InRange(LoopPanel.MicCountdown(step), 1, 4);
        Assert.Equal("Ready… 4", LoopPanel.MicLook(LoopState.ArmedRec, 5, 1, 2).big);
        Assert.Equal("Ready… 1", LoopPanel.MicLook(LoopState.ArmedDub, 0, 1, 2).big);
    }

    [Fact]
    public void Recording_progress_and_level_dot_stay_inside_the_tile()
    {
        Assert.Equal(0, LoopPanel.MicProgress(0, 4000));
        Assert.Equal(0.5, LoopPanel.MicProgress(2000, 4000));
        Assert.Equal(1, LoopPanel.MicProgress(9999, 4000));
        Assert.Equal(0, LoopPanel.MicProgress(100, 0));
        Assert.Equal(0f, LoopPanel.MicLevelFraction(0f)); // dead mic: dot at the left edge
        Assert.True(LoopPanel.MicLevelFraction(0.5f) > LoopPanel.MicLevelFraction(0.05f));
    }

    [Fact]
    public void The_slot_lives_in_the_group_title()
    {
        Assert.Equal("5. MIC LOOP · A", LoopPanel.MicGroupTitle("A"));
        Assert.Equal("5. MIC LOOP · B", LoopPanel.MicGroupTitle("B"));
    }

    [Fact]
    public void A_cancelled_press_neither_clears_nor_toggles()
    {
        var sw = new HoldSwitch();
        sw.Down();
        sw.Cancel(); // the tile hid under the finger (D70 split)
        Assert.False(sw.IsDown);
        Assert.False(sw.HoldElapsed());
        Assert.False(sw.Up());
        Assert.True(sw.Down()); // the next press counts again
        Assert.True(sw.Up());
    }

    [Fact]
    public void Holding_clears_once_even_when_buttons_share_the_switch()
    {
        var sw = new HoldSwitch();
        sw.Down();
        Assert.True(sw.HoldElapsed());
        Assert.False(sw.HoldElapsed()); // a second clear would snapshot the empty loop
        Assert.False(sw.Up());
    }

    [Fact]
    public void Every_loop_state_has_a_status_message()
    {
        foreach (LoopState state in Enum.GetValues<LoopState>())
        {
            Assert.False(string.IsNullOrEmpty(LoopPanel.BassLoopMessage(state)), state.ToString());
            Assert.Contains(" A", LoopPanel.MicLoopMessage(state, "A", 2, simple: true));
        }
        Assert.Contains("1 bar it", LoopPanel.MicLoopMessage(LoopState.Recording, "A", 1, simple: true));
        Assert.Contains("2 bars", LoopPanel.MicLoopMessage(LoopState.Recording, "A", 2, simple: true));
        // The two buttons exist only in SIMPLE, so ADVANCED does not talk about them.
        Assert.Contains("+ On top", LoopPanel.MicLoopMessage(LoopState.Playing, "A", 2, simple: true));
        Assert.DoesNotContain("+ On top", LoopPanel.MicLoopMessage(LoopState.Playing, "A", 2, simple: false));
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
