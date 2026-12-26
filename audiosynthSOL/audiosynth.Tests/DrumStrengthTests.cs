using System.Text.Json;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#173, D111: how hard a style hits its drums is heard, and survives saving.</summary>
public sealed class DrumStrengthTests
{
    private static readonly DrumInstrument[] Lanes = { DrumInstrument.Kick, DrumInstrument.Snare, DrumInstrument.HiHat, DrumInstrument.Clap };

    private static double[] Hit(int step, double strength) => Enumerable.Range(0, 16).Select(s => s == step ? strength : 0.0).ToArray();

    /// <summary>One lane with a hit of this strength on step 1; another lane holds the style's loudest hit (1.0) on step 9.</summary>
    private static double Loudness(DrumInstrument inst, double strength, double natural)
    {
        var drums = new DrumMachine(44100) { NaturalAmount = natural };
        drums.ClearAll();
        var lanes = Lanes.Select(l => l == inst ? Hit(0, strength) : Hit(8, 1.0)).ToArray();
        StyleBarPanel.ApplyDrumLanes(drums, new RecipeDrums(true, lanes[0], lanes[1], lanes[2], lanes[3]));
        drums.TriggerStep(0);
        double sum = 0;
        for (int i = 0; i < 22050; i++) { float v = drums.GetNextSample(); sum += v * (double)v; }
        return 10 * Math.Log10(sum);
    }

    [Theory]
    [InlineData(DrumInstrument.Kick, 0)]
    [InlineData(DrumInstrument.Kick, 10)]
    [InlineData(DrumInstrument.Snare, 0)]
    [InlineData(DrumInstrument.Snare, 10)]
    [InlineData(DrumInstrument.HiHat, 0)]
    [InlineData(DrumInstrument.HiHat, 10)]
    [InlineData(DrumInstrument.Clap, 0)]
    [InlineData(DrumInstrument.Clap, 10)]
    public void A_half_strength_hit_is_about_6_dB_quieter(DrumInstrument inst, double natural)
    {
        double difference = Loudness(inst, 1.0, natural) - Loudness(inst, 0.5, natural);
        Assert.InRange(difference, 4.0, 8.0); // the noise differs a little per hit
    }

    [Fact]
    public void The_loudest_hit_of_a_style_is_full_and_the_others_keep_their_distance()
    {
        var levels = StyleBarPanel.DrumLevels(new RecipeDrums(true, Hit(0, 0.6), null, Hit(4, 0.3), null));
        Assert.Equal(1.0, levels[0]![0], 6);
        Assert.Equal(0.5, levels[2]![4], 6);
        Assert.Null(levels[1]);
        Assert.All(StyleBarPanel.DrumLevels(new RecipeDrums(true, new double[16], null, null, null))[0]!, v => Assert.Equal(1.0, v));
    }

    [Fact]
    public void A_step_switched_on_by_hand_is_full()
    {
        var drums = new DrumMachine();
        StyleBarPanel.ApplyDrumLanes(drums, new RecipeDrums(true, Hit(0, 1.0), null, Hit(4, 0.3), null));
        Assert.Equal(0.3, drums.GetLevel(DrumInstrument.HiHat, 4), 6);
        drums.ToggleStep(DrumInstrument.HiHat, 4);
        drums.ToggleStep(DrumInstrument.HiHat, 4);
        Assert.Equal(1.0, drums.GetLevel(DrumInstrument.HiHat, 4));

        StyleBarPanel.ApplyDrumLanes(drums, new RecipeDrums(true, Hit(0, 1.0), null, Hit(4, 0.3), null));
        drums.SetOpenHat(4, true);
        drums.SetStep(DrumInstrument.HiHat, 4, true); // was on: only opens the hat, keeps its strength
        Assert.Equal(0.3, drums.GetLevel(DrumInstrument.HiHat, 4), 6);
    }

    [Fact]
    public void Strengths_survive_the_save_file_and_old_sounds_are_full()
    {
        var drums = new DrumMachine();
        StyleBarPanel.ApplyDrumLanes(drums, new RecipeDrums(true, Hit(0, 1.0), Hit(2, 0.4), Hit(4, 0.3), Hit(6, 0.8)));
        var saved = JsonSerializer.Serialize(new GrooveboxPreset { DrumGridFlat = drums.ExportGridFlat(), DrumLevels = drums.ExportLevels() }, PresetManager.JsonOptions);
        var back = PresetManager.Sanitize(JsonSerializer.Deserialize<GrooveboxPreset>(saved, PresetManager.JsonOptions)!);

        var loaded = new DrumMachine();
        loaded.ImportGridFlat(back.DrumGridFlat!);
        loaded.ImportLevels(back.DrumLevels);
        Assert.Equal(drums.ExportLevels(), loaded.ExportLevels());

        loaded.ImportGridFlat(back.DrumGridFlat!); // an old sound: steps, no strengths
        loaded.ImportLevels(null);
        Assert.Null(loaded.ExportLevels());
    }

    [Fact]
    public void Broken_strengths_are_repaired()
    {
        var drums = new DrumMachine();
        drums.ImportGridFlat(Enumerable.Repeat(true, 64).ToArray());
        drums.ImportLevels(Enumerable.Range(0, 64).Select(i => i switch { 0 => double.NaN, 1 => 99, 2 => -5, _ => 1.0 }).ToArray());
        Assert.Equal(new[] { 1.0, 1.0, DrumMachine.MinStepLevel }, drums.ExportLevels()!.Take(3));
        drums.ImportLevels(new double[3]);
        Assert.Null(drums.ExportLevels());
        Assert.Null(PresetManager.Sanitize(new GrooveboxPreset { DrumLevels = new double[3] }).DrumLevels);
    }

    [Fact]
    public void An_own_groove_keeps_its_strengths()
    {
        var levels = Enumerable.Range(0, 64).Select(i => i == 5 ? 0.25 : 1.0).ToArray();
        var grid = Enumerable.Repeat(true, 64).ToArray();
        Assert.Equal(levels, GrooveLibrary.Parse(GrooveLibrary.ToJson("Quiet", grid, new bool[16], levels)).Levels);
        Assert.Null(GrooveLibrary.Parse(GrooveLibrary.ToJson("Old", grid, new bool[16])).Levels);
    }

    [Fact]
    public void A_surprise_hit_is_as_quiet_as_the_quietest_hit_of_the_style()
    {
        var lane = Enumerable.Range(0, 16).Select(s => s is 0 or 4).ToArray();
        var levels = Enumerable.Range(0, 16).Select(s => s == 4 ? 0.4 : 1.0).ToArray();
        var varied = SurpriseGroove.LevelsFor(lane, levels);
        Assert.Equal((1.0, 0.4, 0.4), (varied[0], varied[4], varied[9]));
    }

    [Fact]
    public void Clicking_a_quiet_step_is_one_named_undo_step() =>
        Assert.Equal("Drum steps", UndoHistory.Describe("{\"DrumGridFlat\":[true],\"DrumLevels\":[0.5]}", "{\"DrumGridFlat\":[false],\"DrumLevels\":null}"));
}
