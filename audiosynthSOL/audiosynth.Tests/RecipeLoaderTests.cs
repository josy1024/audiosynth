using System.Text.Json.Nodes;
using audiosynth.Core;
using audiosynth.Core.Recipes;
using Xunit;

namespace audiosynth.Tests;

/// <summary>P1.1: recipe model, loading and validation, scale lock, plus the mapping table
/// between recipe units and registry addresses.</summary>
public class RecipeLoaderTests
{
    // ---- the 12 bundled style recipes ------------------------------------------------

    public static TheoryData<string> StyleRecipeFiles()
    {
        var data = new TheoryData<string>();
        foreach (var file in Directory.GetFiles(StyleFolder(), "*.json").OrderBy(f => f))
            data.Add(Path.GetFileName(file));
        return data;
    }

    [Theory]
    [MemberData(nameof(StyleRecipeFiles))]
    public void StyleRecipeLoadsWithoutErrorsOrCorrections(string fileName)
    {
        var result = RecipeLoader.LoadFile(Path.Combine(StyleFolder(), fileName));

        Assert.True(result.IsValid, string.Join("\n", result.Errors));
        Assert.True(result.Warnings.Count == 0, string.Join("\n", result.Warnings));
        Assert.Equal(Path.GetFileNameWithoutExtension(fileName), result.Recipe!.Id);
    }

    [Fact]
    public void ThereAreTwelveStyleRecipes() =>
        Assert.Equal(12, Directory.GetFiles(StyleFolder(), "*.json").Length);

    // ---- structure errors reject ------------------------------------------------------

    [Fact]
    public void BrokenJsonIsRejectedWithALine()
    {
        var result = RecipeLoader.Parse("{ \"recipeVersion\": 1,\n  \"id\": }");
        Assert.False(result.IsValid);
        Assert.Contains("not valid JSON (line 2", result.Errors.Single().Text);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("[1, 2, 3]")]
    [InlineData("\"robot\"")]
    public void EmptyOrNonObjectIsRejected(string json) =>
        Assert.False(RecipeLoader.Parse(json).IsValid);

    [Fact]
    public void MissingRequiredFieldIsNamed()
    {
        var result = Load(r => r.AsObject().Remove("id"));
        Assert.False(result.IsValid);
        Assert.Contains("'id'", result.Errors.Single().Text);
    }

    [Fact]
    public void UnknownFieldIsRejected()
    {
        var result = Load(r => r["music"]!["tempo"] = 120);
        Assert.False(result.IsValid);
        var error = result.Errors.Single();
        Assert.Contains("Unknown field 'tempo'", error.Text);
        Assert.Equal("music.tempo", error.Path);
    }

    [Fact]
    public void FieldNamesAreCaseSensitive()
    {
        var result = Load(r =>
        {
            var title = r["title"]!.GetValue<string>();
            r.AsObject().Remove("title");
            r["Title"] = title;
        });
        Assert.False(result.IsValid);
    }

    [Fact]
    public void WrongTypeIsRejected()
    {
        var result = Load(r => r["music"]!["bpm"] = "fast");
        Assert.False(result.IsValid);
        Assert.Contains("wrong type", result.Errors.Single().Text);
    }

    [Fact]
    public void NullForARequiredListIsRejectedNotACrash()
    {
        var result = Load(r => r["explanation"]!["changes"] = null);
        Assert.False(result.IsValid);
    }

    [Fact]
    public void NewerRecipeVersionGetsAClearReason()
    {
        var result = Load(r =>
        {
            r["recipeVersion"] = 2;
            r["somethingNewInV2"] = true;
        });
        Assert.False(result.IsValid);
        Assert.Contains("newer AudioSynth", result.Errors.Single().Text);
    }

    [Fact]
    public void OlderOrZeroRecipeVersionIsRejected() =>
        Assert.False(Load(r => r["recipeVersion"] = 0).IsValid);

    [Fact]
    public void LaneWithoutSixteenStepsIsRejected()
    {
        var result = Load(r => r["lanes"]!["bass"]!["steps"]!.AsArray().RemoveAt(0));
        Assert.False(result.IsValid);
        Assert.Contains("exactly 16 steps", result.Errors.Single().Text);
    }

    [Fact]
    public void DrumLaneWithoutSixteenValuesIsRejected()
    {
        var result = Load(r => r["lanes"]!["drums"]!["kick"]!.AsArray().Add(1.0));
        Assert.False(result.IsValid);
    }

    [Fact]
    public void StepWithoutNoteFieldIsRejectedButNullIsARest()
    {
        Assert.False(Load(r => r["lanes"]!["bass"]!["steps"]![0]!.AsObject().Remove("note")).IsValid);

        var rest = Load(r => r["lanes"]!["bass"]!["steps"]![0]!["note"] = null);
        Assert.True(rest.IsValid, string.Join("\n", rest.Errors));
        Assert.Null(rest.Recipe!.Lanes!.Bass!.Steps[0].Note);
    }

    [Theory]
    [InlineData("intent", "audience", "adults")]
    [InlineData("apply", "mode", "overwrite")]
    [InlineData("apply", "startAt", "now")]
    [InlineData("music", "scale", "blues")]
    public void UnknownWordInAFixedListIsRejected(string section, string field, string value)
    {
        var result = Load(r => r[section]![field] = value);
        Assert.False(result.IsValid);
        Assert.Contains("Use one of", result.Errors.Single().Text);
    }

    [Theory]
    [InlineData("Robot")]
    [InlineData("ab")]
    [InlineData("-robot")]
    [InlineData("robot iron")]
    public void InvalidIdIsRejected(string id) =>
        Assert.False(Load(r => r["id"] = id).IsValid);

    [Fact]
    public void EmptyChangesListIsRejected() =>
        Assert.False(Load(r => r["explanation"]!["changes"] = new JsonArray()).IsValid);

    [Fact]
    public void TooBigFileIsRejected()
    {
        var path = Path.Combine(Path.GetTempPath(), $"audiosynth-big-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, new string(' ', RecipeLoader.MaxFileBytes + 1));
            var result = RecipeLoader.LoadFile(path);
            Assert.False(result.IsValid);
            Assert.Contains("too big", result.Errors.Single().Text);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void MissingFileIsAMessageNotAnException() =>
        Assert.False(RecipeLoader.LoadFile(Path.Combine(StyleFolder(), "does-not-exist.json")).IsValid);

    // ---- forgiving corrections: clamp, shorten, warn ---------------------------------

    [Fact]
    public void OutOfRangeValuesAreClampedWithAWarning()
    {
        var result = Load(r =>
        {
            r["music"]!["bpm"] = 300;
            r["lanes"]!["bass"]!["steps"]![0]!["gate"] = 1.5;
            r["voices"]!["bass"]!["resonance"] = -2;
        });

        Assert.True(result.IsValid, string.Join("\n", result.Errors));
        Assert.Equal(240, result.Recipe!.Music!.Bpm);
        Assert.Equal(0.95, result.Recipe.Lanes!.Bass!.Steps[0].Gate);
        Assert.Equal(0, result.Recipe.Voices!.Bass!.Resonance);
        Assert.Contains(result.Warnings, w => w.Path == "music.bpm" && w.Text.Contains("too high"));
        Assert.Contains(result.Warnings, w => w.Path == "voices.bass.resonance" && w.Text.Contains("too low"));
    }

    [Fact]
    public void TooLongTextsAndListsAreShortenedWithAWarning()
    {
        var result = Load(r =>
        {
            r["title"] = new string('x', 120);
            var tips = new JsonArray();
            for (var i = 0; i < 6; i++) tips.Add($"Tipp {i}");
            r["explanation"]!["tryNext"] = tips;
        });

        Assert.True(result.IsValid, string.Join("\n", result.Errors));
        Assert.Equal(80, result.Recipe!.Title.Length);
        Assert.Equal(4, result.Recipe.Explanation.TryNext!.Count);
        Assert.Equal(2, result.Warnings.Count);
    }

    [Fact]
    public void UnknownBuildingBlockIsKeptAndReported()
    {
        var result = Load(r => r["requires"]!.AsArray().Add("laserHarp"));
        Assert.True(result.IsValid, string.Join("\n", result.Errors));
        Assert.Contains("laserHarp", result.Recipe!.Requires!);
        Assert.Contains(result.Warnings, w => w.Text.Contains("laserHarp"));
    }

    [Fact]
    public void CommentsAndTrailingCommasAreAccepted()
    {
        var json = File.ReadAllText(Path.Combine(StyleFolder(), "classic-acid.json"));
        json = "// made by hand\n" + json.TrimEnd().TrimEnd('}') + ",\n}";
        Assert.True(RecipeLoader.Parse(json).IsValid);
    }

    // ---- scale lock ------------------------------------------------------------------

    [Fact]
    public void ScaleLockFoldsWrongNotesIntoTheScale()
    {
        var result = Load(r =>
        {
            r["safety"]!["scaleLock"] = true;
            r["music"]!["scale"] = "minor";
            r["lanes"]!["bass"]!["steps"]![0]!["note"] = 4;  // major third, not in minor
            r["lanes"]!["bass"]!["steps"]![1]!["note"] = 11; // major seventh, not in minor
        });

        Assert.True(result.IsValid, string.Join("\n", result.Errors));
        Assert.Equal(3, result.Recipe!.Lanes!.Bass!.Steps[0].Note);
        Assert.Equal(10, result.Recipe.Lanes.Bass.Steps[1].Note);
        Assert.Contains(result.Warnings, w => w.Path == "lanes.bass" && w.Text.Contains("2 note(s)"));
    }

    [Fact]
    public void WithoutScaleLockNotesStayAsWritten()
    {
        var result = Load(r =>
        {
            r["safety"]!["scaleLock"] = false;
            r["music"]!["scale"] = "minor";
            r["lanes"]!["bass"]!["steps"]![0]!["note"] = 4;
        });

        Assert.Equal(4, result.Recipe!.Lanes!.Bass!.Steps[0].Note);
        Assert.Empty(result.Warnings);
    }

    [Fact]
    public void ScaleLockWithoutScaleIsReportedNotGuessed()
    {
        var result = Load(r =>
        {
            r["safety"]!["scaleLock"] = true;
            r["music"]!.AsObject().Remove("scale");
            r["lanes"]!["bass"]!["steps"]![0]!["note"] = 1;
        });

        Assert.True(result.IsValid);
        Assert.Equal(1, result.Recipe!.Lanes!.Bass!.Steps[0].Note);
        Assert.Contains(result.Warnings, w => w.Path == "safety.scaleLock");
    }

    [Theory]
    [InlineData("minor", 4, 3)]            // major third → minor third
    [InlineData("minor", -8, -9)]          // same pitch class one octave down
    [InlineData("majorPentatonic", 5, 4)]  // 4 is one away, 7 is two away
    [InlineData("majorPentatonic", 11, 12)]
    [InlineData("minorPentatonic", 1, 0)]
    [InlineData("phrygian", 2, 1)]         // 1 and 3 are both one away: the lower note wins
    [InlineData("chromatic", 6, 6)]
    [InlineData("major", 36, 36)]
    public void FoldPicksTheNearestScaleNoteLowerOnATie(string scale, int note, int expected) =>
        Assert.Equal(expected, Scales.Fold(scale, note));

    // ---- mapping table: recipe units → registry ----------------------------------------

    [Fact]
    public void ClassicAcidMapsToRegistryValues()
    {
        var registry = DefaultParameters.CreateRegistry();
        var recipe = LoadStyle("classic-acid");
        var mapped = RecipeParameterMap.Map(recipe, registry);

        Assert.Equal(132, mapped.Values[DefaultParameters.Bpm]);
        Assert.Equal(1800, mapped.Values[DefaultParameters.BassCutoff]);
        Assert.Equal(0.5 + 0.78 * 13.5, mapped.Values[DefaultParameters.BassResonance], 6);
        Assert.Equal(recipe.Voices!.Bass!.Drive!.Value * 100, mapped.Values[DefaultParameters.BassDrive], 6);
        Assert.Equal(RecipeParameterMap.DbToPercent(recipe.Mixer!.BassDb!.Value), mapped.Values[DefaultParameters.BassVolume], 6);
        Assert.Contains("lanes.bass", mapped.Unmapped);
    }

    [Fact]
    public void MasterVolumeIsPreservedAndNeverMapped()
    {
        var registry = DefaultParameters.CreateRegistry();
        foreach (var file in Directory.GetFiles(StyleFolder(), "*.json"))
        {
            var recipe = RecipeLoader.LoadFile(file).Recipe!;
            Assert.Contains("masterVolume", recipe.Apply.Preserve!);
            var mapped = RecipeParameterMap.Map(recipe, registry);
            Assert.False(mapped.Values.ContainsKey(DefaultParameters.MasterVolume), recipe.Id);
            Assert.Contains(mapped.Notes, n => n.Path == "mixer.masterDb" && n.Text.Contains("preserved"));
        }
    }

    [Fact]
    public void MasterDbIsMappedOnlyWhenTheRecipeDoesNotPreserveIt()
    {
        var recipe = Load(r => r["apply"]!["preserve"] = new JsonArray("micLoop")).Recipe!;
        var mapped = RecipeParameterMap.Map(recipe, DefaultParameters.CreateRegistry());
        Assert.Equal(RecipeParameterMap.DbToPercent(recipe.Mixer!.MasterDb!.Value),
            mapped.Values[DefaultParameters.MasterVolume], 6);
    }

    [Fact]
    public void ValuesBeyondTheAppAreClampedWithANote()
    {
        var mapped = RecipeParameterMap.Map(LoadStyle("unterwasser"), DefaultParameters.CreateRegistry());
        Assert.Equal(200, mapped.Values[DefaultParameters.BassSlideMs]); // recipe asks for 320 ms
        Assert.Contains(mapped.Notes, n => n.Path == "voices.bass.slideMs");
    }

    [Fact]
    public void MixerChordsDbWinsOverTheChordsLaneValue()
    {
        var both = Load(r =>
        {
            r["mixer"]!["chordsDb"] = -6;
            r["lanes"]!["chords"] = new JsonObject { ["enabled"] = true, ["volumeDb"] = -20 };
        }).Recipe!;
        var laneOnly = Load(r => r["lanes"]!["chords"] = new JsonObject { ["volumeDb"] = -20 }).Recipe!;
        var registry = DefaultParameters.CreateRegistry();

        Assert.Equal(RecipeParameterMap.DbToPercent(-6), RecipeParameterMap.Map(both, registry).Values[DefaultParameters.ChordsVolume], 6);
        Assert.Equal(RecipeParameterMap.DbToPercent(-20), RecipeParameterMap.Map(laneOnly, registry).Values[DefaultParameters.ChordsVolume], 6);
    }

    [Theory]
    [InlineData(0, 100)]
    [InlineData(-6.0206, 50)]
    [InlineData(-12, 25.1189)]
    [InlineData(-60, 0)]
    [InlineData(-80, 0)]
    [InlineData(6, 199.5262)]
    public void DbToPercentFollowsTheAppGain(double db, double percent) =>
        Assert.Equal(percent, RecipeParameterMap.DbToPercent(db), 3);

    [Fact]
    public void EveryMappedAddressExistsInTheRegistry()
    {
        var registry = DefaultParameters.CreateRegistry();
        foreach (var row in RecipeParameterMap.Table)
            Assert.True(registry.Contains(row.Address), row.Address);
    }

    [Fact]
    public void EveryStyleRecipeMapsWithinTheRegistryRanges()
    {
        var registry = DefaultParameters.CreateRegistry();
        foreach (var file in Directory.GetFiles(StyleFolder(), "*.json"))
        {
            var mapped = RecipeParameterMap.Map(RecipeLoader.LoadFile(file).Recipe!, registry);
            foreach (var (address, value) in mapped.Values)
            {
                var definition = registry.Get(address);
                Assert.InRange(value, definition.Minimum, definition.Maximum);
            }
        }
    }

    // ---- registry matches the app -----------------------------------------------------

    [Fact]
    public void RegistryRangesMatchThePresetClamps()
    {
        var registry = DefaultParameters.CreateRegistry();
        var high = PresetManager.Sanitize(Extreme(1e6f, 100000));
        var low = PresetManager.Sanitize(Extreme(-1e6f, -100000));
        var defaults = new GrooveboxPreset();

        foreach (var (address, read) in PresetFields)
        {
            var definition = registry.Get(address);
            Assert.True(definition.Maximum == read(high), $"{address}: max {definition.Maximum} vs preset {read(high)}");
            Assert.True(definition.Minimum == read(low), $"{address}: min {definition.Minimum} vs preset {read(low)}");
            Assert.True(Math.Abs(definition.Default - read(defaults)) < 1e-4, $"{address}: default {definition.Default} vs preset {read(defaults)}");
        }
    }

    private static readonly (string Address, Func<GrooveboxPreset, double> Read)[] PresetFields =
    {
        (DefaultParameters.Bpm, p => p.Bpm),
        (DefaultParameters.Swing, p => p.Swing),
        (DefaultParameters.BassCutoff, p => p.Cutoff),
        (DefaultParameters.BassResonance, p => p.Resonance),
        (DefaultParameters.BassDrive, p => p.Drive),
        (DefaultParameters.BassAccent, p => p.AccentAmount),
        (DefaultParameters.BassSlideMs, p => p.SlideTimeMs),
        (DefaultParameters.BassVolume, p => p.SeqVol),
        (DefaultParameters.DrumsVolume, p => p.DrumMasterVol),
        (DefaultParameters.ChordsVolume, p => p.ChordVolume),
        (DefaultParameters.ChorusMix, p => p.ChorusWet),
        (DefaultParameters.MasterVolume, p => p.MasterVol),
    };

    private static GrooveboxPreset Extreme(float value, int intValue) => new()
    {
        Bpm = intValue, Swing = value, Cutoff = value, Resonance = value, Drive = value,
        AccentAmount = value, SlideTimeMs = value, SeqVol = value, DrumMasterVol = value,
        ChordVolume = intValue, ChorusWet = value, MasterVol = value,
    };

    // ---- helpers ------------------------------------------------------------------------

    private static RecipeLoadResult Load(Action<JsonNode> change)
    {
        var node = JsonNode.Parse(File.ReadAllText(Path.Combine(StyleFolder(), "classic-acid.json")))!;
        change(node);
        return RecipeLoader.Parse(node.ToJsonString());
    }

    private static SoundRecipe LoadStyle(string id)
    {
        var result = RecipeLoader.LoadFile(Path.Combine(StyleFolder(), id + ".json"));
        Assert.True(result.IsValid, string.Join("\n", result.Errors));
        return result.Recipe!;
    }

    private static string StyleFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var folder = Path.Combine(dir.FullName, "recipes", "style");
            if (Directory.Exists(folder)) return folder;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("recipes/style not found above the test output directory");
    }
}
