using System.Text.Json;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>D133: every style brings a Pattern B that answers Pattern A.</summary>
public sealed class PatternBTests
{
    private const SequencerPatternChoice A = SequencerPatternChoice.PatternA, B = SequencerPatternChoice.PatternB;

    private static string StyleFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "recipes", "sound-recipe.schema.json"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "recipes", "style");
    }

    public static IEnumerable<object[]> Styles() =>
        Directory.GetFiles(StyleFolder(), "*.json").Select(f => new object[] { Path.GetFileNameWithoutExtension(f) });

    private static string Json(string id) => File.ReadAllText(Path.Combine(StyleFolder(), id + ".json"));

    [Theory]
    [MemberData(nameof(Styles))]
    public void Every_style_has_an_answer_in_its_own_scale(string id)
    {
        using var doc = JsonDocument.Parse(Json(id));
        // The raw file: the loader would fold a wrong note into the scale and hide it.
        Assert.True(doc.RootElement.GetProperty("lanes").TryGetProperty("bassB", out var lane), "no Pattern B");
        int?[] Notes(JsonElement l) => l.GetProperty("steps").EnumerateArray()
            .Select(s => s.GetProperty("note") is { ValueKind: JsonValueKind.Number } n ? n.GetInt32() : (int?)null).ToArray();
        var b = Notes(lane);
        var a = Notes(doc.RootElement.GetProperty("lanes").GetProperty("bass"));
        var scale = RecipeLoader.ScaleDegrees(doc.RootElement.GetProperty("music").GetProperty("scale").GetString());

        Assert.Equal(16, b.Length);
        Assert.NotNull(b[0]);
        Assert.All(b.Where(n => n != null), n => Assert.Contains((n!.Value % 12 + 12) % 12, scale));
        Assert.InRange(Enumerable.Range(0, 16).Count(i => a[i] != b[i]), 3, 16);
        Assert.InRange(b.Max()!.Value, a.Min()!.Value, a.Max()!.Value + 5); // same register, so the same loudness
    }

    [Theory]
    [InlineData(A)]
    [InlineData(B)]
    public void A_style_fills_both_patterns_and_leaves_the_selection(SequencerPatternChoice selected)
    {
        var recipe = RecipeLoader.Load(WithAnswer(Json("dino-stampfen"), 7)).Recipe!;
        var seq = new MasterGrooveboxProvider(44100).Sequencer;
        seq.CurrentPatternChoice = selected;
        var before = StyleBass.Capture(seq);

        StyleBass.From(recipe.Lanes!.Bass, recipe.Lanes.BassB)!.ApplyTo(seq);

        Assert.Equal(StyleBarPanel.BassSteps(recipe.Lanes.Bass!), seq.ExportPattern(A));
        Assert.All(seq.ExportPattern(B), s => Assert.Equal(7, s.NoteOffset));
        Assert.Equal(selected, seq.CurrentPatternChoice);

        // Back, after a chain moved on to the other pattern
        seq.CurrentPatternChoice = selected == A ? B : A;
        before.ApplyTo(seq);
        Assert.Equal(before.A, seq.ExportPattern(A));
        Assert.Equal(before.B, seq.ExportPattern(B));
    }

    [Fact]
    public void A_recipe_without_an_answer_leaves_nothing_of_the_last_style()
    {
        var recipe = RecipeLoader.Load(Json("dino-stampfen")).Recipe!;
        var both = StyleBass.From(recipe.Lanes!.Bass, null)!;
        Assert.Equal(both.A, both.B);
        Assert.Null(StyleBass.From(null, null)); // a recipe without a bass lane changes neither
    }

    [Fact]
    public void The_scale_lock_and_the_plan_cover_the_answer()
    {
        var recipe = RecipeLoader.Load(WithAnswer(Json("regenbogen-huepfen"), 6)).Recipe!; // 6 is not in the scale
        var scale = RecipeLoader.ScaleDegrees(recipe.Music!.Scale);
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(RecipeResolver.Resolve(recipe));
        Assert.All(plan.Patterns.BassB!.Steps, s => Assert.Contains(s.Note!.Value % 12, scale));
    }

    private static string WithAnswer(string json, int note)
    {
        var root = System.Text.Json.Nodes.JsonNode.Parse(json)!;
        root["lanes"]!["bassB"] = new System.Text.Json.Nodes.JsonObject
        {
            ["steps"] = new System.Text.Json.Nodes.JsonArray(Enumerable.Range(0, 16)
                .Select(_ => (System.Text.Json.Nodes.JsonNode)new System.Text.Json.Nodes.JsonObject { ["note"] = note }).ToArray()),
        };
        return root.ToJsonString();
    }
}
