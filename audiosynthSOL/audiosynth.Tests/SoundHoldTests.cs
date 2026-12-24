using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#149: a sound on trial (style preview) is never saved as the own session.</summary>
public sealed class SoundHoldTests
{
    private static SessionState Session(int bpm, string? name = "Mine", bool changed = true, string? style = "nachtzug") =>
        new() { State = new GrooveboxPreset { Bpm = bpm }, SoundName = name, SoundChanged = changed, StyleId = style };

    [Fact]
    public void While_held_the_own_sound_is_saved_not_the_one_on_trial()
    {
        var hold = new SoundHold();
        hold.Hold(Session(108));

        var saved = hold.Keep(Session(82, "Dino Stampfen", false, "dino-stampfen"));

        Assert.True(hold.Active);
        Assert.Equal(108, saved.State.Bpm);
        Assert.Equal("Mine", saved.SoundName);
        Assert.True(saved.SoundChanged);
        Assert.Equal("nachtzug", saved.StyleId);
    }

    [Fact]
    public void Window_and_devices_stay_the_current_ones()
    {
        var hold = new SoundHold();
        hold.Hold(Session(108));
        var live = Session(82);
        live.OutputDevice = "speakers";
        live.WindowBounds = new[] { 1, 2, 3, 4 };

        var saved = hold.Keep(live);

        Assert.Equal("speakers", saved.OutputDevice);
        Assert.Equal(new[] { 1, 2, 3, 4 }, saved.WindowBounds);
    }

    [Fact]
    public void After_release_the_current_sound_is_saved_again()
    {
        var hold = new SoundHold();
        hold.Hold(Session(108));
        hold.Release();

        Assert.False(hold.Active);
        Assert.Equal(82, hold.Keep(Session(82)).State.Bpm);
    }

    [Fact]
    public void A_second_hold_keeps_the_first_own_sound()
    {
        var hold = new SoundHold();
        hold.Hold(Session(108));
        hold.Hold(Session(82));

        Assert.Equal(108, hold.Keep(Session(60)).State.Bpm);
    }
}
