using System;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

public class RecipeImportTests : IDisposable
{
    private readonly string own = Path.Combine(Path.GetTempPath(), "audiosynth-import-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(own)) Directory.Delete(own, true); }

    [Fact]
    public void ExternalRobotRecipeImportsAndResolves()
    {
        var json = File.ReadAllText(Directory.GetFiles(
            Path.Combine(RepoRoot(), "recipes", "style"), "*.json")
            .First(f => RecipeLoader.LoadFile(f).Recipe?.Id == "robot-iron"));
        var result = RecipeImport.ImportJson(json, own);
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.True(File.Exists(result.FilePath));
        Assert.False(RecipeResolver.Resolve(result.Recipe!).Blocked);
    }

    [Fact]
    public void BrokenImportWritesNothing()
    {
        var result = RecipeImport.ImportJson("{\"recipeVersion\":1,\"id\":\"x\"}", own);
        Assert.False(result.Success);
        Assert.False(Directory.Exists(own) && Directory.GetFiles(own).Length > 0);
    }

    [Fact]
    public void SaveOwnSurvivesReloadThroughLibrary()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var history = new ParameterWriter(state, (_, _) => { });
        var applier = new RecipeApplier(state, history);
        var acid = RecipeLoader.LoadFile(Directory.GetFiles(
            Path.Combine(RepoRoot(), "recipes", "style"), "*.json")
            .First(f => RecipeLoader.LoadFile(f).Recipe?.Id == "classic-acid")).Recipe!;
        applier.Apply(RecipeResolver.Resolve(acid));

        var saved = RecipeImport.SaveOwn("Mein Roboter Loop", "Stampft schön.", state, own);
        Assert.True(saved.Success, string.Join("; ", saved.Errors));
        Assert.Equal("mein-roboter-loop", saved.Recipe!.Id);

        var library = RecipeLibrary.Load(new RecipeFolders(
            Path.Combine(RepoRoot(), "recipes"), Path.Combine(own, "cache"), own));
        var entry = library.Find("mein-roboter-loop");
        Assert.NotNull(entry);
        Assert.Equal(RecipeSource.Own, entry!.Source);
        Assert.Equal(132, entry.Recipe.Music!.Bpm);
    }

    private static string RepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style")))
            dir = dir.Parent;
        return dir!.FullName;
    }

    /// <summary>from #28</summary>
    [Fact]
    public void SavingTheSameTitleTwiceKeepsBothRecipes()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var first = RecipeImport.SaveOwn("Mein Loop", "eins", state, own);
        var second = RecipeImport.SaveOwn("Mein Loop", "zwei", state, own);
        var third = RecipeImport.SaveOwn("Mein Loop", "drei", state, own);

        Assert.True(second.Success, string.Join("; ", second.Errors));
        Assert.Equal("mein-loop", first.Recipe!.Id);
        Assert.Equal("mein-loop-2", second.Recipe!.Id);
        Assert.Equal("Mein Loop 2", second.Recipe.Title);
        Assert.Equal("mein-loop-3", third.Recipe!.Id);
        Assert.Contains(second.Warnings, w => w.Contains(UiText.AlreadyExistedMarker));
        Assert.Equal(3, Directory.GetFiles(own, "*.json").Length);
        Assert.Contains("eins", File.ReadAllText(first.FilePath!));
    }

    /// <summary>from #28</summary>
    [Fact]
    public void ImportWithTheIdOfAShippedStyleGetsANumber()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var result = RecipeImport.SaveOwn("Classic Acid", "meins", state, own,
            takenIds: new[] { "classic-acid" });
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal("classic-acid-2", result.Recipe!.Id);
        Assert.False(File.Exists(Path.Combine(own, "classic-acid.json")));
    }

    /// <summary>from #28</summary>
    [Fact]
    public void FreeIdStaysWithinTheIdLimit()
    {
        var longId = new string('a', 64);
        var (id, n) = RecipeImport.FreeId(longId, candidate => candidate == longId);
        Assert.Equal(2, n);
        Assert.True(id.Length <= 64);
        Assert.EndsWith("-2", id);
    }
}
