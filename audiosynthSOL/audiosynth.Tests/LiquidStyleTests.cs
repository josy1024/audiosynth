using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Rückenwind (D136, docs/specs/liquid-style.md): bright drum and bass with chords.</summary>
public sealed class LiquidStyleTests
{
    private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();

    private static SoundRecipe Load(string id)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "recipes", "sound-recipe.schema.json"))) dir = dir.Parent; // the repo, not the copy next to the app
        var result = RecipeLoader.LoadFile(Path.Combine(dir!.FullName, "recipes", "style", id + ".json"));
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Empty(result.Warnings); // nothing clamped or folded: the file says what plays
        return result.Recipe!;
    }

    private static IReadOnlyDictionary<string, double> Plan(SoundRecipe recipe)
    {
        var state = new GrooveboxState(Registry);
        return new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(RecipeResolver.Resolve(recipe)).ParameterChanges;
    }

    private static string Lane(IReadOnlyList<double>? lane) => new(lane!.Select(v => v >= 0.5 ? 'x' : v >= 0.05 ? 'g' : '.').ToArray());

    [Fact]
    public void It_plays_the_beat_of_the_spec_as_fast_as_Downhill()
    {
        var r = Load("rueckenwind");
        Assert.Equal("beginner", r.Intent.Audience);
        Assert.Equal(Load("downhill").Music!.Bpm, r.Music!.Bpm);
        Assert.Equal("x.........x.....", Lane(r.Lanes!.Drums!.Kick));
        Assert.Equal("....x..g.g..x...", Lane(r.Lanes.Drums.Snare));
        Assert.Equal("xgxgxgxgxgxgxgxg", Lane(r.Lanes.Drums.Hat));
        Assert.True(StyleBarPanel.StyleWantsChords(r));
        Assert.False(StyleBarPanel.StyleWantsChords(Load("downhill")));
        Assert.False(RecipeResolver.Resolve(r).Blocked);
    }

    /// <summary>The bass does not follow the chords, so each of its notes has to fit all four: it belongs to the chord
    /// or is at least a whole tone away from every chord note.</summary>
    [Fact]
    public void Every_bass_note_fits_every_chord()
    {
        var lanes = Load("rueckenwind").Lanes!;
        Assert.Equal("minorPad", lanes.Chords!.Mode);
        int[][] chords = { new[] { 0, 3, 7 }, new[] { 8, 0, 3, 7 }, new[] { 3, 7, 10 }, new[] { 10, 2, 5 } }; // i VI III VII, PolyChordSynth.GetIntervals
        foreach (var note in lanes.Bass!.Steps.Concat(lanes.BassB!.Steps).Where(s => s.Note != null).Select(s => s.Note!.Value).Distinct())
            foreach (var chord in chords)
                Assert.True(chord.Contains(note % 12) || chord.All(c => Math.Abs(c - note) % 12 is not (1 or 11)), $"{note} against {string.Join(",", chord)}");
    }

    [Fact]
    public void It_wobbles_a_little_and_the_next_style_does_not()
    {
        var plan = Plan(Load("rueckenwind"));
        Assert.Equal(15, plan[DefaultParameters.BassWobble], 6);
        Assert.Equal(0, plan[DefaultParameters.BassWobbleRate]); // 1/4
        Assert.Equal(0, Plan(Load("downhill"))[DefaultParameters.BassWobble]);
    }

    /// <summary>Left is a small room, right is wide. Closed hats, so LOUD has something to open.</summary>
    [Fact]
    public void The_effect_goes_from_close_to_far()
    {
        var r = Load("rueckenwind");
        var plan = Plan(r);
        var effect = StyleEffect.For(r.Raw, a => plan.TryGetValue(a, out double v) ? v : Registry.Get(a).Default);
        foreach (var address in new[] { DefaultParameters.ReverbAmount, DefaultParameters.DelayAmount })
        {
            Assert.True(effect.Values(0)[address] < plan[address]);
            Assert.True(effect.Values(StyleEffect.Max)[address] > plan[address]);
        }
        var drums = new DrumMachine();
        StyleBarPanel.ApplyDrumLanes(drums, r.Lanes!.Drums!);
        Assert.All(drums.ExportOpenHats(), Assert.False);
    }
}
