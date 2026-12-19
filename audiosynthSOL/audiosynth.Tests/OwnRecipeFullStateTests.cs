using System.Text.Json;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#45 / ui-cleanup D22, D23: an own recipe keeps the complete sound; Import takes old preset files too.</summary>
public sealed class OwnRecipeFullStateTests : IDisposable
{
    private readonly string own = Path.Combine(Path.GetTempPath(), "audiosynth-own-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(own)) Directory.Delete(own, true); }

    private static GrooveboxState State() => new(DefaultParameters.CreateRegistry());

    /// <summary>A sound with everything a plain recipe cannot hold.</summary>
    private static GrooveboxPreset RichSound()
    {
        var p = PresetManager.GetFactoryPreset(2); // Deep Dub Chords
        p.Name = "Mein Dub";
        p.Waveform = (int)WaveType.Square;
        p.Sub1Mix = 61f;
        p.Sub1Pitch = -12f;
        p.AmpAttack = 0.12f;
        p.ChordsEnabled = true;
        p.ChordProgression = 2;
        p.Arrangement = 1;
        p.PatternBNotes = Enumerable.Range(0, 16).Select(i => i % 5).ToArray();
        p.PatternBActive = Enumerable.Range(0, 16).Select(i => i % 3 == 0).ToArray();
        return PresetManager.Sanitize(p);
    }

    private static string Json(GrooveboxPreset p) => JsonSerializer.Serialize(p, PresetManager.JsonOptions);

    [Fact]
    public void Saved_own_recipe_keeps_the_complete_sound()
    {
        var sound = RichSound();
        var saved = RecipeImport.SaveOwn("Mein Dub", "Tief und ruhig.", State(), own, fullState: sound);
        Assert.True(saved.Success, string.Join("; ", saved.Errors));

        var reloaded = RecipeLoader.LoadFile(saved.FilePath!).Recipe!;
        var back = RecipeImport.FullState(reloaded);

        Assert.NotNull(back);
        Assert.Equal(Json(sound), Json(back!));
    }

    [Fact]
    public void Own_recipe_without_state_still_loads_and_has_no_full_state()
    {
        var saved = RecipeImport.SaveOwn("Alt", "x", State(), own);
        Assert.True(saved.Success);
        Assert.Null(RecipeImport.FullState(saved.Recipe!));
    }

    [Fact]
    public void Importing_an_old_preset_file_makes_an_own_recipe_with_the_full_sound()
    {
        var sound = RichSound();
        sound.PresetVersion = GrooveboxPreset.CurrentVersion;

        var result = RecipeImport.ImportJson(Json(sound), own);

        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal("Mein Dub", result.Recipe!.Title);
        Assert.Equal(sound.Bpm, result.Recipe.Music!.Bpm);
        Assert.Equal(Json(sound), Json(RecipeImport.FullState(result.Recipe)!));
        var library = RecipeLibrary.Load(new RecipeFolders(Path.Combine(own, "none"), Path.Combine(own, "cache"), own));
        Assert.Equal(RecipeSource.Own, library.Find(result.Recipe.Id)!.Source);
    }

    [Fact]
    public void Importing_a_preset_twice_never_overwrites()
    {
        var json = Json(RichSound());
        var first = RecipeImport.ImportJson(json, own);
        var second = RecipeImport.ImportJson(json, own);
        Assert.NotEqual(first.FilePath, second.FilePath);
        Assert.Equal("Mein Dub 2", second.Recipe!.Title);
    }

    [Fact]
    public void A_state_that_is_not_an_object_is_ignored_with_a_warning()
    {
        var json = RecipeImport.BuildOwnJson("Kaputt", "x", State());
        var node = System.Text.Json.Nodes.JsonNode.Parse(json)!.AsObject();
        node["state"] = "nope";
        var loaded = RecipeLoader.Load(node.ToJsonString());
        Assert.True(loaded.Success);
        Assert.Contains(loaded.Warnings, w => w.Contains("state"));
        Assert.Null(RecipeImport.FullState(loaded.Recipe!));
    }

    [Fact]
    public void Export_json_is_a_loadable_recipe_with_the_full_sound()
    {
        var json = RecipeImport.BuildOwnJson("Teilen", "Zum Teilen.", State(), fullState: RichSound());
        var loaded = RecipeLoader.Load(json);
        Assert.True(loaded.Success, string.Join("; ", loaded.Errors));
        Assert.NotNull(RecipeImport.FullState(loaded.Recipe!));
    }
}
