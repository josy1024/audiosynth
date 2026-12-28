using System.Text.Json.Nodes;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>P1.2: three sources (bundled, downloaded cache, own), one library view.</summary>
public sealed class RecipeLibraryTests : IDisposable
{
    private static readonly string[] StyleOrder =
    {
        // INDEX.md order: kids first, then beginner
        "regenbogen-huepfen", "dino-stampfen", "regen-auf-blechdach", "wald-morgen",
        "cherry-blossom-wind", "unterwasser", "weltraum-schweben", "feuerwerk", "fahrrad-flitzer",
        "katzen-jazzclub",
        "robot-iron", "nachtzug", "disco-funk", "classic-acid", "downhill", "nachtcafe",
        "vollgas", "garagen-krach", "rueckenwind",
    };

    private readonly string root = Path.Combine(Path.GetTempPath(), $"audiosynth-lib-{Guid.NewGuid():N}");
    private readonly RecipeFolders folders;

    public RecipeLibraryTests()
    {
        folders = new RecipeFolders(
            BundledFolder(),
            Path.Combine(root, "recipes-cache"),
            Path.Combine(root, "recipes"));
    }

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, recursive: true);
    }

    [Fact]
    public void BundledRecipesShipNextToTheApp()
    {
        var shipped = Path.Combine(AppContext.BaseDirectory, "recipes", "style");
        Assert.Equal(StyleOrder.Length, Directory.GetFiles(shipped, "*.json").Length);
        Assert.True(File.Exists(Path.Combine(shipped, "INDEX.md")));
    }

    [Fact]
    public void OfflineStartShowsTheBundledInStyleBarOrder()
    {
        var library = RecipeLibrary.Load(folders);

        Assert.Equal(StyleOrder, library.Entries.Select(e => e.Id));
        Assert.All(library.Entries, e => Assert.Equal(RecipeSource.Bundled, e.Source));
        Assert.All(library.Entries, e => Assert.Equal(UiText.SourceBundled, e.SourceLabel));
        Assert.Empty(library.Notes);
    }

    [Fact]
    public void OwnRecipeWithTheSameIdWinsAndKeepsItsPlace()
    {
        WriteRecipe(folders.OwnFolder, "my-acid.json", "classic-acid", "Mein Acid", "beginner");

        var library = RecipeLibrary.Load(folders);
        var entry = library.Find("classic-acid")!;

        Assert.Equal(RecipeSource.Own, entry.Source);
        Assert.Equal("Mein Acid", entry.Recipe.Title);
        Assert.Equal(new[] { RecipeSource.Bundled }, entry.Overrides);
        Assert.Equal(StyleOrder, library.Entries.Select(e => e.Id));
    }

    [Fact]
    public void DownloadedBeatsBundledAndOwnBeatsBoth()
    {
        WriteRecipe(folders.DownloadedFolder, "dino.json", "dino-stampfen", "Dino (neu)", "kids");
        WriteRecipe(folders.DownloadedFolder, "nachtzug.json", "nachtzug", "Nachtzug (neu)", "beginner");
        WriteRecipe(folders.OwnFolder, "nachtzug.json", "nachtzug", "Mein Nachtzug", "beginner");

        var library = RecipeLibrary.Load(folders);

        Assert.Equal(RecipeSource.Downloaded, library.Find("dino-stampfen")!.Source);
        Assert.Equal(UiText.SourceDownloaded, library.Find("dino-stampfen")!.SourceLabel);
        var nachtzug = library.Find("nachtzug")!;
        Assert.Equal(RecipeSource.Own, nachtzug.Source);
        Assert.Equal(new[] { RecipeSource.Bundled, RecipeSource.Downloaded }, nachtzug.Overrides);
    }

    [Fact]
    public void OwnOnlyRecipesComeAfterTheStyleRecipesKidsFirst()
    {
        WriteRecipe(folders.OwnFolder, "z.json", "zebra-groove", "Zebra Groove", "beginner");
        WriteRecipe(folders.OwnFolder, "a.json", "apfel-beat", "Apfel Beat", "beginner");
        WriteRecipe(folders.OwnFolder, "k.json", "katzen-tanz", "Katzen Tanz", "kids");

        var ids = RecipeLibrary.Load(folders).Entries.Select(e => e.Id).ToList();

        Assert.Equal(StyleOrder, ids.Take(StyleOrder.Length));
        Assert.Equal(new[] { "katzen-tanz", "apfel-beat", "zebra-groove" }, ids.Skip(StyleOrder.Length));
    }

    [Fact]
    public void NewDownloadedStyleRecipeJoinsItsAudienceGroup()
    {
        WriteRecipe(folders.DownloadedFolder, "neu.json", "sternschnuppe", "Sternschnuppe", "kids");

        var ids = RecipeLibrary.Load(folders).Entries.Select(e => e.Id).ToList();

        // After the 10 bundled kids recipes (not in the bundled INDEX), before the beginner ones.
        Assert.Equal(10, ids.IndexOf("sternschnuppe"));
    }

    [Fact]
    public void BrokenFilesAreSkippedWithANoteAndTheRestStillLoads()
    {
        Directory.CreateDirectory(folders.OwnFolder);
        File.WriteAllText(Path.Combine(folders.OwnFolder, "kaputt.json"), "{ das ist kein json");
        File.WriteAllText(Path.Combine(folders.OwnFolder, "leer.json"), "");
        WriteRecipe(folders.OwnFolder, "falsch.json", "falsch-version", "Falsch", "kids", r => r["recipeVersion"] = 9);
        WriteRecipe(folders.OwnFolder, "gut.json", "gutes-rezept", "Gutes Rezept", "kids");

        var library = RecipeLibrary.Load(folders);

        Assert.Equal(StyleOrder.Length + 1, library.Entries.Count);
        Assert.NotNull(library.Find("gutes-rezept"));
        Assert.Equal(3, library.Notes.Count);
        Assert.Contains(library.Notes, n => n.Contains("kaputt.json") && n.Contains(UiText.SourceOwn));
        Assert.Contains(library.Notes, n => n.Contains("not supported"));
    }

    [Fact]
    public void UnexpectedShapesAndHugeFilesAreSkippedNotACrash()
    {
        WriteRecipe(folders.OwnFolder, "step-text.json", "seltsam-eins", "Seltsam", "kids",
            r => r["lanes"]!["bass"]!["steps"]![0] = "kein Step");
        WriteRecipe(folders.OwnFolder, "note-text.json", "seltsam-zwei", "Seltsam", "kids",
            r => r["lanes"]!["bass"]!["steps"]![0]!["note"] = "C");
        File.WriteAllText(Path.Combine(folders.OwnFolder, "riesig.json"),
            new string(' ', (int)RecipeLibrary.MaxFileBytes + 1));

        var library = RecipeLibrary.Load(folders);

        Assert.Equal(StyleOrder.Length, library.Entries.Count);
        Assert.Equal(3, library.Notes.Count);
        Assert.Contains(library.Notes, n => n.Contains("riesig.json") && n.Contains("too big"));
    }

    [Fact]
    public void BrokenOwnRecipeDoesNotHideTheBundledOne()
    {
        WriteRecipe(folders.OwnFolder, "acid.json", "classic-acid", "Kaputt", "beginner", r => r["lanes"]!["bass"]!["steps"]!.AsArray().RemoveAt(0));

        var entry = RecipeLibrary.Load(folders).Find("classic-acid")!;

        Assert.Equal(RecipeSource.Bundled, entry.Source);
    }

    [Fact]
    public void SameIdTwiceInOneFolderKeepsTheFirstFileWithANote()
    {
        WriteRecipe(folders.OwnFolder, "a.json", "doppelt", "Erste", "kids");
        WriteRecipe(folders.OwnFolder, "b.json", "doppelt", "Zweite", "kids");

        var library = RecipeLibrary.Load(folders);

        Assert.Equal("Erste", library.Find("doppelt")!.Recipe.Title);
        Assert.Contains(library.Notes, n => n.Contains("b.json") && n.Contains("already used"));
    }

    [Fact]
    public void MissingOwnAndCacheFoldersAreNormal()
    {
        Assert.False(Directory.Exists(folders.OwnFolder));
        Assert.Empty(RecipeLibrary.Load(folders).Notes);
    }

    [Fact]
    public void MissingBundledFolderIsReportedAndOwnRecipesStillWork()
    {
        WriteRecipe(folders.OwnFolder, "a.json", "mein-beat", "Mein Beat", "kids");
        var noBundled = folders with { BundledFolder = Path.Combine(root, "nicht-da") };

        var library = RecipeLibrary.Load(noBundled);

        Assert.Single(library.Entries);
        Assert.Contains(library.Notes, n => n.Contains("bundled recipes were not found"));
    }

    [Fact]
    public void SchemaFilesAndNestedFoldersAreHandled()
    {
        Directory.CreateDirectory(Path.Combine(folders.DownloadedFolder, "style"));
        File.Copy(Path.Combine(RepoRecipesFolder(), "sound-recipe.schema.json"),
            Path.Combine(folders.DownloadedFolder, "sound-recipe.schema.json"));
        WriteRecipe(Path.Combine(folders.DownloadedFolder, "style"), "neu.json", "tief-im-wald", "Tief im Wald", "kids");

        var library = RecipeLibrary.Load(folders);

        Assert.NotNull(library.Find("tief-im-wald"));
        Assert.Empty(library.Notes);
    }

    [Fact]
    public void WarningsOfALoadedRecipeTravelWithTheEntry()
    {
        WriteRecipe(folders.OwnFolder, "schnell.json", "zu-schnell", "Zu schnell", "kids", r => r["music"]!["bpm"] = 999);

        var entry = RecipeLibrary.Load(folders).Find("zu-schnell")!;

        Assert.Contains(entry.Warnings, w => w.Contains("bpm"));
    }

    // ---- helpers ------------------------------------------------------------------------

    // ---------------- D61: a newer app beats an older download ----------------

    [Fact]
    public void A_download_from_before_D61_does_not_hide_the_bundled_style()
    {
        // josy's cache from before the update: no download-info.json, an old copy of a bundled style.
        WriteRecipe(folders.DownloadedFolder, "classic-acid.json", "classic-acid", "Old Acid", "beginner");
        WriteRecipe(folders.DownloadedFolder, "brand-new.json", "brand-new", "Brand New", "kids");

        var library = RecipeLibrary.Load(folders, "1.0.0+new");

        Assert.Equal(RecipeSource.Bundled, library.Find("classic-acid")!.Source);
        Assert.NotEqual("Old Acid", library.Find("classic-acid")!.Recipe.Title);
        Assert.Equal(RecipeSource.Downloaded, library.Find("brand-new")!.Source); // only in the download: stays
        Assert.Contains(library.Notes, n => n.Contains("older than the app"));
    }

    [Fact]
    public void A_download_by_another_build_loses_to_the_bundled_style()
    {
        WriteRecipe(folders.DownloadedFolder, "classic-acid.json", "classic-acid", "Old Acid", "beginner");
        DownloadInfo.Write(folders.DownloadedFolder, "1.0.0+old");

        Assert.Equal(RecipeSource.Bundled, RecipeLibrary.Load(folders, "1.0.0+new").Find("classic-acid")!.Source);
    }

    [Fact]
    public void A_download_by_this_build_wins_again()
    {
        WriteRecipe(folders.DownloadedFolder, "classic-acid.json", "classic-acid", "Fresh Acid", "beginner");
        DownloadInfo.Write(folders.DownloadedFolder, "1.0.0+new");

        var entry = RecipeLibrary.Load(folders, "1.0.0+new").Find("classic-acid")!;
        Assert.Equal(RecipeSource.Downloaded, entry.Source);
        Assert.Equal("Fresh Acid", entry.Recipe.Title);
    }

    [Fact]
    public void An_own_recipe_still_beats_everything()
    {
        WriteRecipe(folders.DownloadedFolder, "classic-acid.json", "classic-acid", "Old Acid", "beginner");
        WriteRecipe(folders.OwnFolder, "mine.json", "classic-acid", "Mein Acid", "beginner");

        Assert.Equal(RecipeSource.Own, RecipeLibrary.Load(folders, "1.0.0+new").Find("classic-acid")!.Source);
    }

    [Fact]
    public void Download_info_round_trips_and_a_broken_file_counts_as_older()
    {
        DownloadInfo.Write(folders.DownloadedFolder, "1.0.0+abc");
        Assert.Equal("1.0.0+abc", DownloadInfo.Read(folders.DownloadedFolder));
        File.WriteAllText(Path.Combine(folders.DownloadedFolder, DownloadInfo.FileName), "{ not json");
        Assert.Null(DownloadInfo.Read(folders.DownloadedFolder));
        Assert.True(DownloadInfo.DownloadIsOlderThanApp(null, "1.0.0+abc"));
        Assert.False(string.IsNullOrWhiteSpace(DownloadInfo.CurrentBuild));
    }

    private static void WriteRecipe(string folder, string fileName, string id, string title, string audience,
        Action<JsonNode>? change = null)
    {
        var node = JsonNode.Parse(File.ReadAllText(Path.Combine(RepoRecipesFolder(), "style", "classic-acid.json")))!;
        node["id"] = id;
        node["title"] = title;
        node["intent"]!["audience"] = audience;
        change?.Invoke(node);
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, fileName), node.ToJsonString());
    }

    /// <summary>The bundled recipes as shipped next to the app (copied by the app's csproj).</summary>
    private static string BundledFolder() => Path.Combine(AppContext.BaseDirectory, "recipes");

    private static string RepoRecipesFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            var folder = Path.Combine(dir.FullName, "recipes");
            if (File.Exists(Path.Combine(folder, "sound-recipe.schema.json"))) return folder;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("recipes/sound-recipe.schema.json not found above the test output directory");
    }
}
