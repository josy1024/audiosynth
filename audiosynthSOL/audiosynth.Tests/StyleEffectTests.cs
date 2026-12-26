using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>The Effect slider in SIMPLE changes the sound or the drums in every style (D113, #179).</summary>
public sealed class StyleEffectTests
{
    private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();

    private static string StyleFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "recipes", "style");
    }

    private static IEnumerable<string> StyleIds() => Directory.GetFiles(StyleFolder(), "*.json").Select(f => Path.GetFileNameWithoutExtension(f));

    public static TheoryData<string> Styles() => new(StyleIds());

    private static (SoundRecipe Recipe, IReadOnlyDictionary<string, double> Plan, StyleEffect Effect) Load(string id)
    {
        var recipe = RecipeLoader.LoadFile(Path.Combine(StyleFolder(), id + ".json")).Recipe!;
        var state = new GrooveboxState(Registry);
        var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(RecipeResolver.Resolve(recipe)).ParameterChanges;
        return (recipe, plan, StyleEffect.For(recipe.Raw, a => plan.TryGetValue(a, out double v) ? v : Registry.Get(a).Default));
    }

    private static double Step(StyleEffect effect, int from, int to) => effect.Addresses.Where(a => a != DefaultParameters.DelayTime)
        .Max(a => Math.Abs(effect.Values(to)[a] - effect.Values(from)[a]) / (Registry.Get(a).Maximum - Registry.Get(a).Minimum));

    [Theory, MemberData(nameof(Styles))]
    public void Every_style_has_its_own_effect_and_both_sides_change_something(string id)
    {
        var (recipe, _, effect) = Load(id);
        var warnings = new List<string>();
        Assert.NotNull(StyleEffect.Parse(recipe.Raw, warnings));
        Assert.Empty(warnings);
        Assert.True(Step(effect, StyleEffect.Middle, 0) >= 0.2, "left side changes too little");
        Assert.True(Step(effect, StyleEffect.Middle, StyleEffect.Max) >= 0.2, "right side changes too little");
    }

    [Theory, MemberData(nameof(Styles))]
    public void The_middle_is_the_style_and_the_slider_finds_its_position(string id)
    {
        var (_, plan, effect) = Load(id);
        foreach (var (address, value) in effect.Values(StyleEffect.Middle).Where(v => v.Key != DefaultParameters.DelayTime))
            Assert.Equal(plan[address], value, 6);
        for (int position = 0; position <= StyleEffect.Max; position++)
        {
            var values = effect.Values(position);
            Assert.Equal(position, effect.Position(a => (float)values[a])); // knobs hold floats
        }
    }

    /// <summary>What an effect leaves changed must be set by the next style, whichever it is.</summary>
    [Theory, MemberData(nameof(Styles))]
    public void No_effect_leaks_into_the_next_style(string id)
    {
        var plan = Load(id).Plan;
        var used = StyleIds().SelectMany(other => Load(other).Effect.Addresses).Append(DefaultParameters.DelayAmount).Distinct()
            .Where(a => a != DefaultParameters.DelayTime); // silent while the echo is off
        Assert.Empty(used.Where(a => !plan.ContainsKey(a)));
    }

    [Theory]
    [InlineData("""{"id":"x"}""", 0)]
    [InlineData("""{"effect":"loud"}""", 1)]
    [InlineData("""{"effect":{"less":{"drums.decay":50}}}""", 1)]
    [InlineData("""{"effect":{"less":{"mixer.masterVolume":0},"more":{"mixer.masterVolume":100}}}""", 3)]
    public void Without_a_usable_block_the_default_effect_still_changes_the_sound(string json, int expectedWarnings)
    {
        var root = JsonDocument.Parse(json).RootElement;
        var warnings = new List<string>();
        Assert.Null(StyleEffect.Parse(root, warnings));
        Assert.Equal(expectedWarnings, warnings.Count);
        var effect = StyleEffect.For(root, a => Registry.Get(a).Default);
        Assert.True(Step(effect, StyleEffect.Middle, 0) >= 0.2 && Step(effect, StyleEffect.Middle, StyleEffect.Max) >= 0.2);
    }

    [Fact]
    public void An_own_sound_saved_at_the_right_end_opens_there_and_can_go_back()
    {
        var effect = Load("dino-stampfen").Effect;
        var state = new GrooveboxState(Registry);
        new ParameterWriter(state, (_, _) => { }).Apply(effect.Values(StyleEffect.Max));
        string json = RecipeImport.BuildOwnJson("Mein Dino", "Laut.", state, effect: effect.ToJson());
        var root = JsonDocument.Parse(json).RootElement;

        var own = StyleEffect.For(root, state.Get);

        Assert.Equal(StyleEffect.Max, own.Position(state.Get));
        Assert.Equal(effect.Values(StyleEffect.Middle)[DefaultParameters.DrumTune], own.Values(StyleEffect.Middle)[DefaultParameters.DrumTune]);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(5, 3)]
    [InlineData(10, 5)]
    public void The_slider_still_sets_the_strength_of_a_picked_voice(int position, int level) =>
        Assert.Equal(level, StyleEffect.VoiceLevel(position));
}
