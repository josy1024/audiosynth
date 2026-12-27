using System.Text.Json;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Rock pack step 3 (#204): Vollgas and Garagen-Krach, both on the Garage kit with drum DRIVE.</summary>
public sealed class RockPackTests
{
    private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();

    private static string RecipeFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "recipes", "sound-recipe.schema.json"))) dir = dir.Parent; // the repo, not the copy next to the app
        return Path.Combine(dir!.FullName, "recipes");
    }

    private static SoundRecipe Load(string id)
    {
        var result = RecipeLoader.LoadFile(Path.Combine(RecipeFolder(), "style", id + ".json"));
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Empty(result.Warnings); // nothing clamped or folded: the file says what plays
        return result.Recipe!;
    }

    private static IReadOnlyDictionary<string, double> Plan(SoundRecipe recipe)
    {
        var state = new GrooveboxState(Registry);
        return new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(RecipeResolver.Resolve(recipe)).ParameterChanges;
    }

    private static string Lane(IReadOnlyList<double>? lane) => new(lane!.Select(v => v >= 0.05 ? 'x' : '.').ToArray());

    [Theory]
    [InlineData("vollgas", 143, "x.....x.x.x.....", "....x.......x...", 35)]
    [InlineData("garagen-krach", 130, "x.....x...x.....", "....x.......x..x", 15)]
    public void A_rock_style_plays_the_beat_of_the_spec(string id, double bpm, string kick, string snare, double drive)
    {
        var r = Load(id);
        Assert.Equal("beginner", r.Intent.Audience);
        Assert.Equal(bpm, r.Music!.Bpm);
        Assert.Equal("garage", r.Lanes!.Drums!.Kit);
        Assert.Equal(kick, Lane(r.Lanes.Drums.Kick));
        Assert.Equal(snare, Lane(r.Lanes.Drums.Snare));
        Assert.Equal("x.x.x.x.x.x.x.x.", Lane(r.Lanes.Drums.Hat));
        Assert.False(RecipeResolver.Resolve(r).Blocked);
        Assert.Equal(drive, Plan(r)[DefaultParameters.DrumDrive], 6);
    }

    [Theory]
    [InlineData("vollgas", 80)]
    [InlineData("garagen-krach", 70)]
    public void The_right_end_of_the_effect_is_the_loud_chorus(string id, double drumDrive)
    {
        var r = Load(id);
        var plan = Plan(r);
        var effect = StyleEffect.For(r.Raw, a => plan.TryGetValue(a, out double v) ? v : Registry.Get(a).Default);
        var loud = effect.Values(StyleEffect.Max);
        Assert.Equal(drumDrive, loud[DefaultParameters.DrumDrive], 6);
        Assert.True(loud[DefaultParameters.BassDrive] > plan[DefaultParameters.BassDrive]);
        Assert.Equal(0, effect.Values(0)[DefaultParameters.DrumDrive]);
    }

    /// <summary>Closed hats in the verse, so opening them later makes a difference.</summary>
    [Theory]
    [InlineData("vollgas")]
    [InlineData("garagen-krach")]
    public void A_rock_style_keeps_its_hats_closed(string id)
    {
        var drums = new DrumMachine();
        StyleBarPanel.ApplyDrumLanes(drums, Load(id).Lanes!.Drums!);
        Assert.All(drums.ExportOpenHats(), Assert.False);
        StyleBarPanel.ApplyDrumLanes(drums, Load("downhill").Lanes!.Drums!);
        Assert.Equal(DrumMachine.DefaultOpenHats(), drums.ExportOpenHats()); // and the next style has the normal ones
    }

    /// <summary>The drive of a rock style must not stay on in the next style.</summary>
    [Fact]
    public void A_style_without_drum_drive_plays_a_clean_kit() =>
        Assert.Equal(0, Plan(Load("downhill"))[DefaultParameters.DrumDrive]);

    [Fact]
    public void An_own_recipe_keeps_the_drum_drive()
    {
        var state = new GrooveboxState(Registry);
        new ParameterWriter(state, (_, _) => { }).Apply(new Dictionary<string, double> { [DefaultParameters.DrumDrive] = 40 });
        var patterns = new PatternState(null, null, new RecipeDrums(true, new double[16], new double[16], new double[16], new double[16], "garage"),
            null, null, null);
        var own = RecipeLoader.Load(RecipeImport.BuildOwnJson("Mein Krach", "Laut.", state, enginePatterns: patterns));
        Assert.True(own.Success, string.Join("; ", own.Errors));
        Assert.Equal(40, Plan(own.Recipe!)[DefaultParameters.DrumDrive], 6);
    }

    /// <summary>An editor that checks a recipe against the schema must know every kit the app has.</summary>
    [Fact]
    public void The_recipe_schema_knows_every_drum_kit()
    {
        using var schema = JsonDocument.Parse(File.ReadAllText(Path.Combine(RecipeFolder(), "sound-recipe.schema.json")));
        var ids = schema.RootElement.GetProperty("properties").GetProperty("lanes").GetProperty("properties").GetProperty("drums")
            .GetProperty("properties").GetProperty("kit").GetProperty("enum").EnumerateArray().Select(e => e.GetString());
        Assert.Equal(DrumKits.All.Select(k => k.Id).Order(), ids.Order());
    }

    [Fact]
    public void The_recipe_schema_knows_every_value_an_effect_may_change()
    {
        string schema = File.ReadAllText(Path.Combine(RecipeFolder(), "sound-recipe.schema.json"));
        Assert.Empty(StyleEffect.Allowed.Where(address => !schema.Contains($"\"{address}\":")));
    }
}
