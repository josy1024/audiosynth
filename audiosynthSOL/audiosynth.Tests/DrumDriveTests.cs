using System;
using System.Linq;
using System.Reflection;
using System.Text.Json;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#198, D126: one DRUM DRIVE for the whole kit. 0 = the sound as before; more = crunch, not loudness.</summary>
public class DrumDriveTests
{
    private const int Rate = 44100;

    /// <summary>Two seconds of a groove with a fixed noise seed, so renders can be compared sample by sample.</summary>
    private static float[] Groove(DrumKit kit, double drive, double natural, Action<DrumMachine>? setup = null)
    {
        var drums = new DrumMachine(Rate) { Kit = kit, NaturalAmount = natural, Pattern = DrumPatternType.Rock };
        typeof(DrumMachine).GetField("random", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(drums, new Random(7));
        setup?.Invoke(drums);
        drums.Drive = drive;
        const int step = Rate * 60 / 120 / 4;
        var audio = new float[step * 16];
        for (int s = 0; s < 16; s++)
        {
            drums.TriggerStep(s);
            drums.Read(audio, s * step, step);
        }
        return audio;
    }

    private static double Db(float[] x) => 10 * Math.Log10(x.Average(v => (double)v * v));
    private static double Crest(float[] x) => 20 * Math.Log10(x.Max(Math.Abs)) - Db(x);

    public static TheoryData<string> KitIds
    {
        get { var data = new TheoryData<string>(); foreach (var id in DrumKits.Ids) data.Add(id); return data; }
    }

    [Theory]
    [MemberData(nameof(KitIds))]
    public void Drive_0_is_the_sound_as_before_also_after_turning_it(string id)
    {
        var kit = DrumKits.Find(id)!;
        foreach (double natural in new[] { 0.0, StyleBarPanel.StyleNatural })
            Assert.Equal(Groove(kit, 0, natural), Groove(kit, 0, natural, d => d.Drive = 80));
    }

    [Theory]
    [MemberData(nameof(KitIds))]
    public void Drive_changes_the_character_and_hardly_the_loudness(string id)
    {
        var kit = DrumKits.Find(id)!;
        var clean = Groove(kit, 0, StyleBarPanel.StyleNatural);
        foreach (double drive in new[] { 5.0, 10, 20, 35, 50, 70, 85, 100 })
        {
            double change = Db(Groove(kit, drive, StyleBarPanel.StyleNatural)) - Db(clean);
            Assert.True(Math.Abs(change) <= 1.5, $"{id} at {drive} %: {change:0.0} dB");
        }
        double squashed = Crest(clean) - Crest(Groove(kit, 100, StyleBarPanel.StyleNatural));
        Assert.True(squashed > 3, $"{id}: peaks only {squashed:0.0} dB lower, that is no crunch");
    }

    [Fact]
    public void A_driven_snare_is_still_heard_on_top_of_a_kick()
    {
        // The fast part of the sound (sample to sample) is snare, not kick.
        double Bright(bool snare)
        {
            var drums = new DrumMachine(Rate) { IsEnabled = false, Kit = DrumKits.Garage, NaturalAmount = StyleBarPanel.StyleNatural, Drive = 100 };
            drums.TriggerKick();
            if (snare) drums.TriggerSnare();
            var x = new float[Rate / 5];
            drums.Read(x, 0, x.Length);
            return x.Skip(Rate / 50).Zip(x.Skip(Rate / 50 + 1), (a, b) => Math.Pow(b - a, 2)).Sum();
        }
        Assert.True(Bright(true) > 10 * Bright(false), $"snare swallowed: {Bright(true):0.00} next to {Bright(false):0.00}");
    }

    [Fact]
    public void Bad_values_are_clamped()
    {
        var drums = new DrumMachine(Rate) { Drive = 400 };
        Assert.Equal(100, drums.Drive);
        drums.Drive = -3;
        Assert.Equal(0, drums.Drive);
        drums.Drive = double.NaN;
        Assert.Equal(0, drums.Drive);
    }

    [Fact]
    public void A_style_sets_its_own_drum_drive_or_none()
    {
        var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
        foreach (var file in System.IO.Directory.GetFiles(System.IO.Path.Combine(dir!.FullName, "recipes", "style"), "*.json"))
        {
            var state = new GrooveboxState(DefaultParameters.CreateRegistry());
            var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(RecipeResolver.Resolve(RecipeLoader.LoadFile(file).Recipe!));
            string id = System.IO.Path.GetFileNameWithoutExtension(file);
            Assert.Equal(id == "vollgas" ? 35 : id == "garagen-krach" ? 15 : 0, plan.ParameterChanges[DefaultParameters.DrumDrive]);
        }
        Assert.Contains(DefaultParameters.DrumDrive, StyleEffect.Allowed);
    }

    [Fact]
    public void Drum_drive_is_saved_and_old_sounds_load_without_it()
    {
        var p = new GrooveboxPreset { DrumDrive = 45, DrumDriveBypassed = true };
        var back = JsonSerializer.Deserialize<GrooveboxPreset>(JsonSerializer.Serialize(p, PresetManager.JsonOptions), PresetManager.JsonOptions)!;
        Assert.Equal((45f, true), (back.DrumDrive, back.DrumDriveBypassed));
        var old = JsonSerializer.Deserialize<GrooveboxPreset>("{}", PresetManager.JsonOptions)!;
        Assert.Equal((0f, false), (old.DrumDrive, old.DrumDriveBypassed));
    }
}
