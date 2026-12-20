using System.IO;
using System.Linq;
using System.Text.Json;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#47 / ui-cleanup D25: more grooves, open hi-hat per step, own grooves.</summary>
public sealed class DrumGrooveTests : System.IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "audiosynth-grooves-" + System.Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
    }

    private static string Lane(DrumMachine d, DrumInstrument inst) =>
        new string(Enumerable.Range(0, 16).Select(s =>
            !d.GetStep(inst, s) ? '.' : inst == DrumInstrument.HiHat && d.IsOpenHat(s) ? 'o' : 'x').ToArray());

    [Theory]
    [InlineData(DrumPatternType.Disco)]
    [InlineData(DrumPatternType.HipHop)]
    [InlineData(DrumPatternType.Reggaeton)]
    [InlineData(DrumPatternType.Techno)]
    [InlineData(DrumPatternType.Rock)]
    [InlineData(DrumPatternType.Shuffle)]
    [InlineData(DrumPatternType.DnbTwoStep)]
    [InlineData(DrumPatternType.DnbRolling)]
    public void Every_new_groove_has_a_kick_and_differs_from_house(DrumPatternType type)
    {
        var house = new DrumMachine { Pattern = DrumPatternType.House }.ExportGridFlat();
        var d = new DrumMachine { Pattern = type };
        Assert.Contains(true, d.ExportGridFlat().Take(16));
        Assert.NotEqual(house, d.ExportGridFlat());
    }

    [Fact]
    public void Disco_opens_the_hat_on_the_off_beats()
    {
        var d = new DrumMachine { Pattern = DrumPatternType.Disco };
        Assert.Equal("x.o.x.o.x.o.x.o.", Lane(d, DrumInstrument.HiHat));
        Assert.Equal("...x..x....x..x.", Lane(new DrumMachine { Pattern = DrumPatternType.Reggaeton }, DrumInstrument.Snare));
    }

    // ── D49: DnB pack ───────────────────────────────────────────────────────

    [Fact]
    public void Dnb_two_step_kicks_on_1_and_the_and_of_3_snares_on_2_and_4()
    {
        var d = new DrumMachine { Pattern = DrumPatternType.DnbTwoStep };
        Assert.Equal("x.........x.....", Lane(d, DrumInstrument.Kick));
        Assert.Equal("....x.......x...", Lane(d, DrumInstrument.Snare));
        Assert.Equal("x.x.x.x.x.x.x.o.", Lane(d, DrumInstrument.HiHat));
    }

    [Fact]
    public void Dnb_rolling_adds_16th_hats_and_a_second_kick()
    {
        var two = new DrumMachine { Pattern = DrumPatternType.DnbTwoStep };
        var roll = new DrumMachine { Pattern = DrumPatternType.DnbRolling };
        Assert.Equal(15, Lane(roll, DrumInstrument.HiHat).Count(c => c != '.'));
        Assert.True(Lane(roll, DrumInstrument.Kick).Count(c => c == 'x') > Lane(two, DrumInstrument.Kick).Count(c => c == 'x'));
        Assert.Equal(Lane(two, DrumInstrument.Snare), Lane(roll, DrumInstrument.Snare));
    }

    [Theory]
    [InlineData(DrumPatternType.DnbTwoStep)]
    [InlineData(DrumPatternType.DnbRolling)]
    public void A_saved_dnb_groove_stays_dnb_after_loading(DrumPatternType type)
    {
        // Loading clamped the groove number to Shuffle, so a saved DnB sound came back as Shuffle.
        var p = new GrooveboxPreset { DrumPattern = (int)type };
        PresetManager.Sanitize(p);
        Assert.Equal((int)type, p.DrumPattern);
    }

    [Fact]
    public void The_last_groove_is_the_highest_number()
    {
        Assert.Equal(System.Enum.GetValues<DrumPatternType>().Max(), DrumPatterns.Last);
    }

    [Theory]
    [InlineData(DrumPatternType.House)]
    [InlineData(DrumPatternType.AcidElectro)]
    [InlineData(DrumPatternType.Breakbeat)]
    [InlineData(DrumPatternType.HalfTime)]
    [InlineData(DrumPatternType.Minimal)]
    public void The_old_grooves_keep_their_open_hats_on_3_7_11_15(DrumPatternType type)
    {
        var d = new DrumMachine { Pattern = type };
        Assert.Equal(DrumMachine.DefaultOpenHats(), d.ExportOpenHats());
    }

    [Fact]
    public void A_preset_without_open_hats_sounds_as_before()
    {
        var d = new DrumMachine { Pattern = DrumPatternType.Disco };
        d.ImportOpenHats(null);
        Assert.Equal(DrumMachine.DefaultOpenHats(), d.ExportOpenHats());
    }

    private static float TailEnergy(bool open)
    {
        var d = new DrumMachine(44100);
        d.ImportGridFlat(new bool[64]);
        d.SetStep(DrumInstrument.HiHat, 0, true);
        var lane = new bool[16];
        lane[0] = open;
        d.ImportOpenHats(lane);
        d.TriggerStep(0);
        var buffer = new float[44100 / 2];
        d.Read(buffer, 0, buffer.Length);
        return buffer.Skip(44100 / 10).Sum(x => x * x); // after 100 ms
    }

    [Fact]
    public void An_open_hat_on_step_1_rings_longer_than_a_closed_one()
    {
        Assert.True(TailEnergy(open: true) > 10 * TailEnergy(open: false));
    }

    [Fact]
    public void Open_hats_survive_a_preset_round_trip()
    {
        var lane = new bool[16];
        lane[5] = true;
        var p = new GrooveboxPreset { DrumOpenHat = lane, DrumPattern = (int)DrumPatternType.Shuffle };
        var back = JsonSerializer.Deserialize<GrooveboxPreset>(JsonSerializer.Serialize(p, PresetManager.JsonOptions), PresetManager.JsonOptions)!;
        PresetManager.Sanitize(back);
        Assert.Equal(lane, back.DrumOpenHat);
        Assert.Equal((int)DrumPatternType.Shuffle, back.DrumPattern);

        back.DrumOpenHat = new bool[3];
        PresetManager.Sanitize(back);
        Assert.Null(back.DrumOpenHat);
    }

    [Fact]
    public void An_own_groove_is_saved_readable_and_listed()
    {
        var d = new DrumMachine { Pattern = DrumPatternType.Disco };
        var saved = GrooveLibrary.Save(folder, "My Disco", d.ExportGridFlat(), d.ExportOpenHats());

        var text = File.ReadAllText(saved.Path);
        Assert.Contains("\"hat\": \"x.o.x.o.x.o.x.o.\"", text);

        var listed = Assert.Single(GrooveLibrary.List(folder));
        Assert.Equal("My Disco", listed.Name);
        Assert.Equal(d.ExportGridFlat(), listed.Grid);
        Assert.Equal(d.ExportOpenHats(), listed.OpenHat);
    }

    [Fact]
    public void Saving_a_used_name_never_overwrites()
    {
        var grid = new bool[64];
        GrooveLibrary.Save(folder, "Groove", grid, new bool[16]);
        grid[0] = true;
        var second = GrooveLibrary.Save(folder, "groove", grid, new bool[16]);

        Assert.Equal("groove 2", second.Name);
        var all = GrooveLibrary.List(folder);
        Assert.Equal(2, all.Count);
        Assert.False(all.Single(g => g.Name == "Groove").Grid[0]);
    }

    [Fact]
    public void A_broken_file_is_reported_and_the_rest_still_load()
    {
        GrooveLibrary.Save(folder, "Good", new bool[64], new bool[16]);
        File.WriteAllText(Path.Combine(folder, "bad.json"), "{\"name\":\"Bad\",\"lanes\":{\"kick\":\"x\"}}");
        var problems = new System.Collections.Generic.List<string>();

        var all = GrooveLibrary.List(folder, problems);

        Assert.Equal("Good", Assert.Single(all).Name);
        Assert.Contains(problems, p => p.StartsWith("bad.json"));
    }
}
