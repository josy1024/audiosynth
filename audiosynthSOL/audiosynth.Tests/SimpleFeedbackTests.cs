using System.Drawing;
using System.Windows.Forms;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>ui-cleanup D57 – D60: SIMPLE hand-test feedback (josy 2026-12-20).</summary>
public sealed class SimpleFeedbackTests
{
    private const int Rate = 44100;

    private static float Peak(MasterGrooveboxProvider box, int blocks)
    {
        var buffer = new float[2048];
        float peak = 0f;
        for (int i = 0; i < blocks; i++)
        {
            box.Read(buffer, 0, buffer.Length);
            foreach (var s in buffer) peak = Math.Max(peak, Math.Abs(s));
        }
        return peak;
    }

    private static MasterGrooveboxProvider DrumsAndRain()
    {
        var box = new MasterGrooveboxProvider(Rate);
        box.Drums.IsEnabled = true;
        for (int s = 0; s < 16; s += 2) box.Drums.SetStep(DrumInstrument.Kick, s, true);
        box.Noise.AmountPercent = 100;
        box.Noise.Type = NoiseType.Rain;
        return box;
    }

    // ---------------- D57 Stop stops everything ----------------

    [Fact]
    public void Stopped_drums_and_noise_stay_silent()
    {
        var box = DrumsAndRain();
        Assert.True(Peak(box, 40) < 0.001f, "drums or noise play while stopped"); // ~1.9 s
        Assert.Equal(-1, box.ActiveStepIndex);
    }

    [Fact]
    public void Stop_after_play_goes_silent()
    {
        var box = DrumsAndRain();
        box.Sequencer.Start();
        Assert.True(Peak(box, 40) > 0.01f, "nothing plays while running");
        box.Sequencer.Stop();
        Peak(box, 80);                                                        // tails fade (~3.7 s)
        Assert.True(Peak(box, 20) < 0.001f, "drums or noise keep going after Stop");
    }

    [Fact]
    public void A_drum_pad_still_plays_while_stopped()
    {
        var box = new MasterGrooveboxProvider(Rate);
        box.Drums.TriggerInstrument(DrumInstrument.Kick);
        Assert.True(Peak(box, 4) > 0.01f);
    }

    // ---------------- D59 sound on click ----------------

    [Fact]
    public void A_preview_note_plays_on_the_bass_even_with_high_selected()
    {
        var box = new MasterGrooveboxProvider(Rate) { LiveToHigh = true };
        box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Source = Keys.F24, Frequency = 110f, WaveType = WaveType.Saw, Preview = true });
        Assert.True(Peak(box, 2) > 0.01f, "the preview is silent");
        Assert.True(box.BassVoice.IsActive);
        box.Enqueue(new NoteCommand { Action = NoteAction.NoteOff, Source = Keys.F24, Preview = true });
        Peak(box, 60);
        Assert.False(box.BassVoice.IsActive, "the preview note hangs");
        Assert.False(box.Sequencer.LiveNoteHeld);
    }

    [Fact]
    public void The_preview_note_lasts_long_enough_to_hear()
    {
        Assert.InRange(SimplePanel.PreviewNoteMs, 150, 400);
    }

    [Theory]
    [InlineData(SimpleTrack.Kick, true, true)]
    [InlineData(SimpleTrack.Clap, false, true)]
    [InlineData(SimpleTrack.Bass, false, true)]
    [InlineData(SimpleTrack.Bass, true, false)] // the one bass voice never cuts the running loop
    public void Track_pictures_play_their_sound(SimpleTrack track, bool running, bool plays) =>
        Assert.Equal(plays, SimplePanel.TabPlaysOnClick(track, running));

    // ---------------- D60 track row: Music | Bass | Drums | Kick | Snare | Hat | Clap | Surprise ----------------

    [Fact]
    public void The_track_row_has_the_switches_in_josys_order_and_fits()
    {
        var order = new[]
        {
            SimplePanel.MusicSlot, SimplePanel.TabSlot(SimpleTrack.Bass), SimplePanel.DrumsSlot,
            SimplePanel.TabSlot(SimpleTrack.Kick), SimplePanel.TabSlot(SimpleTrack.Snare),
            SimplePanel.TabSlot(SimpleTrack.Hat), SimplePanel.TabSlot(SimpleTrack.Clap), SimplePanel.SurpriseSlot,
        };
        Assert.Equal(Enumerable.Range(0, 8), order);
        Rectangle? previous = null;
        foreach (var slot in order)
        {
            var r = SimplePanel.TrackRowSlot(slot);
            if (previous is { } p) Assert.True(r.Left > p.Right, $"slot {slot} overlaps");
            previous = r;
        }
        Assert.Equal(SimplePanel.TrackRowSlot(0).Left, SimplePanel.StepLocation(0).X); // lines up with the grid and Play
        Assert.True(previous!.Value.Right <= 1170, "the row runs past the Reset / Clear column");
    }

    [Fact]
    public void Switches_are_green_when_on_and_grey_when_off()
    {
        Assert.NotEqual(SimplePanel.SwitchBack(true), SimplePanel.SwitchBack(false));
        Assert.True(SimplePanel.SwitchBack(true).G > SimplePanel.SwitchBack(true).R);
        Assert.Equal("Music", SimplePanel.SwitchText(true));
        Assert.Equal("Drums", SimplePanel.SwitchText(false));
        Assert.Contains("off", SimplePanel.SwitchTip(true, true));
    }

    // ---------------- D58 a style turns its parts back on ----------------

    [Theory]
    [InlineData("katzen-jazzclub", true)]
    [InlineData("disco-funk", true)]
    [InlineData("nachtzug", true)] // D96
    [InlineData("fahrrad-flitzer", false)] // its chords lane is off: Chords stay off
    public void A_style_turns_chords_on_unless_its_chords_lane_is_off(string id, bool chords)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
        var result = RecipeLoader.LoadFile(Path.Combine(dir!.FullName, "recipes", "style", id + ".json"));
        Assert.Equal(chords, StyleBarPanel.StyleWantsChords(result.Recipe!));
    }
}

/// <summary>ui-cleanup D62 – D64, sound-recipe D65 / D66: kids always hear something (josy 2026-12-20).</summary>
public sealed class KidsAlwaysHearTests
{
    [Theory]
    [InlineData(0f, 30f)]
    [InlineData(12f, 30f)]
    [InlineData(30f, 30f)]
    [InlineData(85f, 85f)]
    public void Simple_lifts_master_to_at_least_30(float master, float expected) =>
        Assert.Equal(expected, SimplePanel.KidsMaster(master));

    [Fact]
    public void Switching_on_means_full_volume() => Assert.Equal(100f, SimplePanel.SwitchOnVolume);

    [Fact]
    public void The_mic_loop_button_sits_below_clear_all_and_above_the_sliders()
    {
        var mic = SimplePanel.MicLoopBounds;
        var clear = new Rectangle(SimplePanel.ClearAllLocation, SimplePanel.ActionSize);
        Assert.Equal(clear.Left, mic.Left);
        Assert.True(mic.Top > clear.Bottom, "overlaps Clear All");
        Assert.True(mic.Bottom < 442, "runs into the Tempo slider");
        Assert.True(mic.Left > SimplePanel.StepLocation(15).X + SimplePanel.StepSize, "overlaps the steps");
    }

    [Fact]
    public void Rain_is_quieter()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
        var recipe = RecipeLoader.LoadFile(Path.Combine(dir!.FullName, "recipes", "style", "regen-auf-blechdach.json")).Recipe!;
        Assert.Equal(0.05, recipe.Lanes!.Noise!.Amount);
    }

    [Fact]
    public void Natural_starts_at_twenty_percent() => Assert.Equal(20f, StyleBarPanel.StyleNatural);
}
