using System;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>D21: the synthesized drum kits, suggested by recipes.</summary>
public class DrumKitTests : IDisposable
{
    private const int Rate = 44100;
    private readonly string own = Path.Combine(Path.GetTempPath(), "audiosynth-kits-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(own)) Directory.Delete(own, true); }

    [Fact]
    public void KitsHaveUniqueIds()
    {
        Assert.Equal(new[] { "standard", "boom", "acid", "sanft", "metall", "jazz", "eightbit", "trap", "garage" }, DrumKits.Ids);
    }

    [Theory]
    // Standard keeps the original per-sample constants at 44.1 kHz (no sound change).
    [InlineData("kickDecay", 0.99965)]
    [InlineData("kickSweep", 0.9982)]
    [InlineData("snare", 0.9992)]
    [InlineData("hatClosed", 0.9972)]
    [InlineData("hatOpen", 0.99925)]
    [InlineData("clapTail", 0.9991)]
    [InlineData("clapBurst", 0.9998)]
    [InlineData("kickClick", 0.985)]
    public void StandardKitMatchesTheOriginalSound(string what, double original)
    {
        var k = DrumKits.Standard;
        var value = what switch
        {
            "kickDecay" => DrumKits.DecayPerSample(k.KickDecayMs, Rate),
            "kickSweep" => DrumKits.SweepPerSample(k.KickStartHz, k.KickEndHz, k.KickSweepMs, Rate),
            "snare" => DrumKits.DecayPerSample(k.SnareDecayMs, Rate),
            "hatClosed" => DrumKits.DecayPerSample(k.HatClosedMs, Rate),
            "hatOpen" => DrumKits.DecayPerSample(k.HatOpenMs, Rate),
            "clapTail" => DrumKits.DecayPerSample(k.ClapTailMs, Rate),
            "clapBurst" => DrumKits.DecayPerSample(783, Rate),
            _ => DrumKits.DecayPerSample(10.36, Rate),
        };
        Assert.InRange(value, original - 3e-5, original + 3e-5);
    }

    [Fact]
    public void StepWrapsAndFindIgnoresCase()
    {
        Assert.Equal("boom", DrumKits.Step("standard", +1).Id);
        Assert.Equal("garage", DrumKits.Step("standard", -1).Id);
        Assert.Equal("standard", DrumKits.Step("garage", +1).Id);
        Assert.Equal("acid", DrumKits.Find(" ACID ")!.Id);
        Assert.Null(DrumKits.Find("909"));
        Assert.Equal("standard", DrumKits.OrDefault(null).Id);
    }

    private static float[] Render(DrumKit kit, Action<DrumMachine> trigger, double seconds)
    {
        var drums = new DrumMachine(Rate) { IsEnabled = false, Kit = kit };
        trigger(drums);
        var buffer = new float[(int)(Rate * seconds)];
        drums.Read(buffer, 0, buffer.Length);
        return buffer;
    }

    public static TheoryData<string> KitIds => new() { "standard", "boom", "acid", "sanft", "metall", "jazz", "eightbit", "trap", "garage" };

    [Theory]
    [MemberData(nameof(KitIds))]
    public void EveryVoiceOfEveryKitIsAudibleAndBounded(string id)
    {
        var kit = DrumKits.Find(id)!;
        foreach (var trigger in new Action<DrumMachine>[]
                 { d => d.TriggerKick(), d => d.TriggerSnare(), d => d.TriggerHat(), d => d.TriggerHat(true), d => d.TriggerClap() })
        {
            var audio = Render(kit, trigger, 0.6);
            Assert.All(audio, s => Assert.True(float.IsFinite(s)));
            var peak = audio.Max(Math.Abs);
            Assert.InRange(peak, 0.05f, 2.5f);
        }
    }

    private static double Energy(float[] audio, double fromS, double toS) =>
        audio.Skip((int)(fromS * Rate)).Take((int)((toS - fromS) * Rate)).Sum(s => (double)s * s);

    [Fact]
    public void BoomKickRingsLongerThanAcidKick()
    {
        var boom = Render(DrumKits.Boom, d => d.TriggerKick(), 1.0);
        var acid = Render(DrumKits.Acid, d => d.TriggerKick(), 1.0);
        Assert.True(Energy(boom, 0.3, 0.8) > 10 * Energy(acid, 0.3, 0.8));
    }

    [Fact]
    public void SanftIsQuieterThanStandard()
    {
        var sanft = Render(DrumKits.Sanft, d => d.TriggerHat(), 0.3);
        var standard = Render(DrumKits.Standard, d => d.TriggerHat(), 0.3);
        Assert.True(Energy(sanft, 0, 0.3) < Energy(standard, 0, 0.3));
    }

    [Fact]
    public void KitSwitchMidSoundKeepsPlaying()
    {
        var drums = new DrumMachine(Rate) { IsEnabled = false };
        drums.TriggerKick();
        var buffer = new float[2000];
        drums.Read(buffer, 0, 1000);
        drums.Kit = DrumKits.Metall;
        drums.Read(buffer, 1000, 1000);
        Assert.All(buffer, s => Assert.True(float.IsFinite(s)));
        Assert.Equal("metall", drums.Kit.Id);
    }

    [Fact]
    public void EveryStyleRecipeSuggestsAKit()
    {
        var files = Directory.GetFiles(Path.Combine(RepoRoot(), "recipes", "style"), "*.json");
        Assert.Equal(19, files.Length); // 12 + the D49 DnB pack + the D56 jazz styles + the rock pack (#204) + liquid (#219)
        foreach (var f in files)
        {
            var loaded = RecipeLoader.LoadFile(f);
            Assert.True(loaded.Success, f);
            Assert.NotNull(DrumKits.Find(loaded.Recipe!.Lanes!.Drums!.Kit));
        }
        Assert.Equal("boom", KitOf(files, "dino-stampfen"));
        Assert.Equal("metall", KitOf(files, "robot-iron"));
        Assert.Equal("sanft", KitOf(files, "cherry-blossom-wind"));
        Assert.Equal("acid", KitOf(files, "classic-acid"));
        Assert.Equal("jazz", KitOf(files, "katzen-jazzclub"));
        Assert.Equal("jazz", KitOf(files, "nachtcafe"));
        Assert.Equal("jazz", KitOf(files, "nachtzug")); // D96
    }

    private static string? KitOf(string[] files, string id) =>
        files.Select(f => RecipeLoader.LoadFile(f).Recipe!).First(r => r.Id == id).Lanes!.Drums!.Kit;

    [Fact]
    public void UnknownKitIsAWarningNotAnError()
    {
        var json = File.ReadAllText(Directory.GetFiles(Path.Combine(RepoRoot(), "recipes", "style"), "*.json")
            .First(f => RecipeLoader.LoadFile(f).Recipe?.Id == "classic-acid"))
            .Replace("\"kit\": \"acid\"", "\"kit\": \"laser\"");
        var loaded = RecipeLoader.Load(json, "test");
        Assert.True(loaded.Success, string.Join("; ", loaded.Errors));
        Assert.Null(loaded.Recipe!.Lanes!.Drums!.Kit);
        Assert.Contains(loaded.Warnings, w => w.Contains("laser"));
    }

    [Fact]
    public void PresetKeepsTheKitAndOldPresetsGetStandard()
    {
        Assert.Equal("standard", DrumKits.OrDefault(PresetManager.Sanitize(new GrooveboxPreset { DrumKit = null }).DrumKit).Id);
        Assert.Null(PresetManager.Sanitize(new GrooveboxPreset { DrumKit = "laser" }).DrumKit);
        var json = System.Text.Json.JsonSerializer.Serialize(new GrooveboxPreset { DrumKit = "boom" });
        var back = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>(json)!;
        Assert.Equal("boom", PresetManager.Sanitize(back).DrumKit);
    }

    [Fact]
    public void SavedOwnRecipeKeepsTheKit()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var lanes = new PatternState(null, null,
            new RecipeDrums(true, new double[16], new double[16], new double[16], new double[16], "metall"),
            null, 36, null);
        var saved = RecipeImport.SaveOwn("Blech", "x", state, own, enginePatterns: lanes);
        Assert.True(saved.Success, string.Join("; ", saved.Errors));
        Assert.Equal("metall", RecipeLoader.LoadFile(saved.FilePath!).Recipe!.Lanes!.Drums!.Kit);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style")))
            dir = dir.Parent;
        return dir!.FullName;
    }
}
