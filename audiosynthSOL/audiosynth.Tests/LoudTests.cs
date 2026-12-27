using System.Drawing;
using System.Text.Json;
using System.Windows.Forms;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>LOUD (D127, D128): loud from the next bar, back again, never saved.</summary>
public sealed class LoudTests
{
    [Fact]
    public void It_waits_for_the_bar_and_goes_back_at_a_bar()
    {
        var loud = new LoudSwitch();
        int changes = 0;
        loud.Changed += () => changes++;
        loud.Press(playing: true);
        Assert.Equal(LoudState.Arming, loud.State);
        Assert.False(loud.IsLoud);
        loud.OnBarStarted();
        Assert.True(loud.IsLoud);
        loud.OnBarStarted();
        Assert.True(loud.IsLoud); // stays until the next press
        loud.Press(playing: true);
        Assert.True(loud.IsLoud); // to the end of the bar
        loud.OnBarStarted();
        Assert.Equal(LoudState.Off, loud.State);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void Two_presses_in_one_bar_change_nothing()
    {
        var loud = new LoudSwitch();
        int changes = 0;
        loud.Changed += () => changes++;
        loud.Press(true); loud.Press(true); loud.OnBarStarted();
        Assert.Equal(LoudState.Off, loud.State);
        Assert.Equal(0, changes);

        loud.Press(playing: false); // stopped: at once
        Assert.Equal(LoudState.On, loud.State);
        loud.Press(true); loud.Press(true); loud.OnBarStarted();
        Assert.Equal(LoudState.On, loud.State);
        loud.Cancel();
        Assert.Equal(LoudState.Off, loud.State);
        Assert.Equal(2, changes);
    }

    [Fact]
    public void The_hats_open_on_the_first_step_of_the_bar_and_the_grid_stays()
    {
        var box = new MasterGrooveboxProvider(44100) { MasterVolume = 0.5f };
        var hits = new bool[64];
        for (int s = 0; s < 16; s++) hits[32 + s] = s % 4 == 0;
        box.Drums.IsEnabled = true;
        box.Drums.MasterVolume = 1f;
        box.Drums.ImportGridFlat(hits);
        box.Drums.ImportOpenHats(new bool[16]);
        box.Drums.NaturalAmount = 0;
        box.BassVoice.Volume = 0;
        box.Sequencer.BPM = 120; // a bar = 2 s
        box.Sequencer.Start();
        double closed = Tail(box);
        box.Loud.Press(playing: true);
        double stillClosed = Tail(box), open = Tail(box);
        box.Loud.Press(playing: true);
        double stillOpen = Tail(box), closedAgain = Tail(box);

        Assert.InRange(stillClosed, closed * 0.5, closed * 2);
        Assert.True(open > closed * 4, $"open {open}, closed {closed}");
        Assert.True(stillOpen > closed * 4);
        Assert.InRange(closedAgain, closed * 0.5, closed * 2);
        Assert.All(box.Drums.ExportOpenHats(), Assert.False);
    }

    /// <summary>Energy of the bar from 120 to 240 ms after each hit: there only an open hat still rings.</summary>
    private static double Tail(MasterGrooveboxProvider box)
    {
        int channels = box.WaveFormat.Channels;
        var bar = new float[44100 * 2 * channels];
        for (int at = 0; at < bar.Length; at += 840) box.Read(bar, at, 840); // small blocks like the sound card
        double sum = 1e-9;
        for (int beat = 0; beat < 4; beat++)
            for (int i = 5292; i < 10584; i++) { double v = bar[(beat * 22050 + i) * channels]; sum += v * v; }
        return sum;
    }

    [Fact]
    public void A_save_while_loud_holds_the_quiet_sound()
    {
        var registry = DefaultParameters.CreateRegistry();
        var quiet = new GrooveboxPreset { DrumDriveBypassed = true };
        PresetParameters.Write(quiet, registry.Get(DefaultParameters.DrumDrive), 35);
        PresetParameters.Write(quiet, registry.Get(DefaultParameters.DrumDecay), 80);
        string before = JsonSerializer.Serialize(quiet);
        double Read(string a) => PresetParameters.Read(quiet, registry.Get(a));
        bool Off(string a) => a == DefaultParameters.DrumDrive && quiet.DrumDriveBypassed;

        var sound = new LoudSound(registry, new[] { DefaultParameters.DrumDrive, DefaultParameters.DrumDecay }, Read, Off);
        PresetParameters.Write(quiet, registry.Get(DefaultParameters.DrumDrive), 70);
        PresetParameters.Write(quiet, registry.Get(DefaultParameters.DrumDecay), 150);
        quiet.DrumDriveBypassed = false;
        sound.LoudIsSet(Read, Off);

        var saved = JsonSerializer.Deserialize<GrooveboxPreset>(JsonSerializer.Serialize(quiet))!;
        sound.LetGoOfTouched(Read, Off);
        sound.WriteQuiet(saved);
        Assert.Equal(before, JsonSerializer.Serialize(saved));

        // Turned by hand while loud: that value stays, now and when LOUD ends.
        PresetParameters.Write(quiet, registry.Get(DefaultParameters.DrumDecay), 120);
        sound.LetGoOfTouched(Read, Off);
        Assert.Equal(new[] { DefaultParameters.DrumDrive }, sound.Quiet.Select(q => q.Address));
    }

    [Fact]
    public void Key_4_is_taken()
    {
        Assert.Contains(Keys.D4, AppSettings.ReservedKeys);
        Assert.Contains(Keys.NumPad4, AppSettings.ReservedKeys);
    }

    [Fact]
    public void In_simple_it_has_its_own_row_between_clear_and_mic()
    {
        var reset = SimplePanel.ResetDrumsBounds;
        var clear = SimplePanel.ClearAllBounds;
        var loud = SimplePanel.LoudBounds;
        Assert.Equal(reset.Top, clear.Top);
        Assert.True(reset.Right < clear.Left);
        Assert.True(loud.Top > clear.Bottom && loud.Bottom < SimplePanel.MicLoopBounds.Top);
        Assert.Equal((SimplePanel.MicLoopBounds.Left, SimplePanel.MicLoopBounds.Right), (loud.Left, loud.Right));
        Assert.Equal((loud.Left, loud.Right), (reset.Left, clear.Right));
    }
}
