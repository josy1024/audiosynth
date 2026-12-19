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
        var history = new CommandHistory(state, (_, _) => { });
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
}
