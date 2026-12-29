using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>P1.1: recipe model, loading, validation. All 12 style recipes load,
/// broken variants are rejected in plain language, numbers clamp with warnings.</summary>
public class RecipeLoaderTests
{
    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (Directory.Exists(Path.Combine(dir.FullName, "recipes", "style")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("recipes/style not found above the test output directory");
    }

    [Fact]
    public void AllStyleRecipesLoad()
    {
        var files = Directory.GetFiles(Path.Combine(RepoRoot(), "recipes", "style"), "*.json");
        Assert.Equal(19, files.Length); // 12 + the D49 DnB pack + the D56 jazz styles + the rock pack (#204) + liquid (#219)
        foreach (var file in files)
        {
            var result = RecipeLoader.LoadFile(file);
            Assert.True(result.Success,
                $"{Path.GetFileName(file)}: {string.Join("; ", result.Errors)}");
            Assert.Equal(16, result.Recipe!.Lanes!.Bass!.Steps.Count);
            Assert.False(string.IsNullOrWhiteSpace(result.Recipe.Explanation.Summary));
        }
    }

    [Fact]
    public void KidsRecipesComeWithSafetyCapAndScaleLock()
    {
        var result = RecipeLoader.LoadFile(
            Path.Combine(RepoRoot(), "recipes", "style", "regenbogen-huepfen.json"));
        Assert.True(result.Success);
        Assert.Equal("kids", result.Recipe!.Intent.Audience);
        Assert.True(result.Recipe.Safety!.KidsMode);
        Assert.Equal(-12, result.Recipe.Safety.MaxMasterDb);
        Assert.True(result.Recipe.Safety.ScaleLock);
    }

    [Fact]
    public void BrokenJsonIsRejectedInPlainLanguage()
    {
        var result = RecipeLoader.Load("{ not json", "kaputt.json");
        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("not valid JSON"));
    }

    [Fact]
    public void MissingExplanationIsRejected()
    {
        var result = RecipeLoader.Load(
            """{"recipeVersion":1,"id":"test-recipe","title":"Test","intent":{"prompt":"x","audience":"kids","source":"manual"},"apply":{"mode":"merge","startAt":"nextBar"}}""");
        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("explanation"));
    }

    [Fact]
    public void UnknownCapabilityIsRejected()
    {
        var json = MinimalRecipe(requires: """["bogusCapability"]""");
        var result = RecipeLoader.Load(json);
        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("bogusCapability"));
    }

    [Fact]
    public void OutOfRangeNumbersClampWithWarning()
    {
        var json = MinimalRecipe(music: """{"bpm":999,"rootMidi":36,"scale":"minor","swingPercent":51}""");
        var result = RecipeLoader.Load(json);
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(240, result.Recipe!.Music!.Bpm);
        Assert.Contains(result.Warnings, w => w.Contains("bpm"));
    }

    [Fact]
    public void ScaleLockFoldsNotesWithWarning()
    {
        // Note 1 (C#) is not in minor pentatonic (0,3,5,7,10): folds to 0.
        var steps = string.Join(",", Enumerable.Range(0, 16)
            .Select(i => i == 0 ? """{"note":1}""" : """{"note":null}"""));
        var json = MinimalRecipe(
            music: """{"bpm":100,"rootMidi":36,"scale":"minorPentatonic","swingPercent":50}""",
            safety: """{"kidsMode":true,"maxMasterDb":-12,"scaleLock":true}""",
            lanes: "{\"bass\":{\"enabled\":true,\"steps\":[" + steps + "]}}");
        var result = RecipeLoader.Load(json);
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal(0, result.Recipe!.Lanes!.Bass!.Steps[0].Note);
        Assert.Contains(result.Warnings, w => w.Contains("folded"));
    }

    [Fact]
    public void WrongStepCountIsRejected()
    {
        var json = MinimalRecipe(lanes: """{"bass":{"enabled":true,"steps":[{"note":0}]}}""");
        var result = RecipeLoader.Load(json);
        Assert.False(result.Success);
        Assert.Contains(result.Errors, e => e.Contains("16 steps"));
    }

    private static string MinimalRecipe(
        string music = """{"bpm":100,"rootMidi":36,"scale":"minor","swingPercent":50}""",
        string safety = """{"kidsMode":false,"maxMasterDb":-6,"scaleLock":false}""",
        string lanes = """{"bass":{"enabled":true,"steps":[{"note":0},{"note":null},{"note":null},{"note":null},{"note":0},{"note":null},{"note":null},{"note":null},{"note":0},{"note":null},{"note":null},{"note":null},{"note":0},{"note":null},{"note":null},{"note":null}]}}""",
        string requires = """["acidCore"]""") =>
        $$"""
        {
          "recipeVersion": 1, "id": "test-recipe", "title": "Test",
          "intent": {"prompt": "test", "audience": "beginner", "source": "manual", "language": "de-AT"},
          "explanation": {"summary": "Test", "changes": ["Tempo"], "tryNext": ["Drehen"]},
          "apply": {"mode": "merge", "startAt": "nextBar", "targetSlot": "current", "preserve": ["micLoop"]},
          "safety": {{safety}}, "music": {{music}}, "lanes": {{lanes}}, "requires": {{requires}}
        }
        """;

    /// <summary>from #11</summary>
    [Fact]
    public void LoaderReturnsErrorOnUnexpectedShape()
    {
        var result = RecipeLoader.Load(
            "{\"recipeVersion\":1,\"id\":\"test-recipe\",\"title\":\"T\"," +
            "\"intent\":{\"prompt\":\"x\",\"audience\":\"kids\",\"source\":\"manual\"}," +
            "\"explanation\":{\"summary\":\"s\",\"changes\":[],\"tryNext\":[]}," +
            "\"apply\":{\"mode\":\"merge\",\"startAt\":\"nextBar\"}," +
            "\"lanes\":{\"bass\":{\"steps\":[\"boom\"]}}}");
        Assert.False(result.Success);
        Assert.NotEmpty(result.Errors);
    }
}
