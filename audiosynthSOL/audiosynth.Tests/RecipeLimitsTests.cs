using System.Net;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Recipes come from other people: every way in has the same limits.</summary>
public sealed class RecipeLimitsTests : IDisposable
{
    private readonly string folder = Path.Combine(Path.GetTempPath(), "audiosynth-limits-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(folder)) Directory.Delete(folder, true); }

    private static string Recipe(string id = "shared-one", string title = "Shared", string extra = "") =>
        "{\"recipeVersion\":1,\"id\":\"" + id + "\",\"title\":\"" + title + "\"," +
        "\"intent\":{\"prompt\":\"p\",\"audience\":\"kids\",\"source\":\"manual\"}," +
        "\"explanation\":{\"summary\":\"s\",\"changes\":[\"c\"]}," +
        "\"apply\":{\"mode\":\"merge\",\"startAt\":\"nextBar\"}" + extra + "}";

    private static string Padding(int length) => ",\"x\":\"" + new string('a', length) + "\"";

    private int InLibrary() => RecipeLibrary.Load(new RecipeFolders(folder + "-none", folder + "-none", folder)).Entries.Count;

    [Fact]
    public void Too_big_from_the_clipboard_is_refused_and_leaves_no_file()
    {
        var result = RecipeImport.ImportJson(Recipe(extra: Padding((int)RecipeLibrary.MaxFileBytes)), folder);
        Assert.False(result.Success);
        Assert.Equal(new[] { UiText.FileTooBig }, result.Errors);
        Assert.False(Directory.Exists(folder));
    }

    /// <summary>Umlauts count twice in the file, so characters alone are not the size.</summary>
    [Theory]
    [InlineData('a')]
    [InlineData('ä')]
    public void What_is_imported_is_in_the_library(char fill)
    {
        for (int kb = 100; kb <= 260; kb += 20)
        {
            var json = Recipe("size-" + kb, extra: ",\"x\":\"" + new string(fill, kb * 1024) + "\"");
            int before = InLibrary();
            Assert.Equal(before + (RecipeImport.ImportJson(json, folder).Success ? 1 : 0), InLibrary());
        }
    }

    [Fact]
    public void A_title_is_one_line_of_at_most_80_characters()
    {
        Assert.Equal("a b txt", RecipeLoader.Load(Recipe(title: "a\\n\\u0007b\\u202Etxt")).Recipe!.Title);
        Assert.Equal(RecipeLoader.MaxTitleLength, RecipeLoader.Load(Recipe(title: new string('W', 5000))).Recipe!.Title.Length);
        Assert.False(RecipeLoader.Load(Recipe(title: "\\n\\t")).Success);
    }

    [Fact]
    public void A_second_long_title_keeps_its_number()
    {
        var json = Recipe(title: new string('W', 80));
        RecipeImport.ImportJson(json, folder);
        var second = RecipeImport.ImportJson(json, folder);
        Assert.EndsWith("W 2", second.Recipe!.Title);
        Assert.Equal(2, InLibrary());
    }

    [Theory]
    [InlineData("abc\\n")]
    [InlineData("../../evil")]
    [InlineData("c:evil")]
    public void An_id_is_always_a_plain_file_name(string id)
    {
        Assert.False(RecipeImport.ImportJson(Recipe(id), folder).Success);
        Assert.False(Directory.Exists(folder));
    }

    [Theory]
    [InlineData("{\"presetVersion\":3,\"Name\":\"a\",\"Name\":\"b\"}")]
    [InlineData(null)]
    public void A_key_that_is_there_twice_is_refused(string? json)
    {
        var result = RecipeImport.ImportJson(json ?? Recipe(extra: ",\"id\":\"other-one\""), folder);
        Assert.False(result.Success);
        Assert.Contains("not valid JSON", Assert.Single(result.Errors));
    }

    private sealed class Site(Func<string, string> answer) : HttpMessageHandler
    {
        public int Requests;
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Requests++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            { Content = new StringContent(answer(Path.GetFileName(request.RequestUri!.AbsolutePath))) });
        }
    }

    [Fact]
    public async Task The_download_skips_a_file_that_is_too_big_and_keeps_the_rest()
    {
        var site = new Site(f => f == "INDEX.md" ? "`good.json` `huge.json`"
            : f == "good.json" ? Recipe("good") : new string('a', (int)RecipeLibrary.MaxFileBytes + 1));
        var result = await RecipeDownload.ReloadAsync(folder, RecipeDownload.NewClient(site));
        Assert.Equal((1, "huge.json"), (result.Downloaded, Assert.Single(result.Skipped)));
        Assert.False(File.Exists(Path.Combine(folder, "huge.json")));
    }

    [Fact]
    public async Task The_download_stops_at_the_number_of_files_the_library_reads()
    {
        var index = string.Join(" ", Enumerable.Range(0, RecipeLibrary.MaxFilesPerSource + 50).Select(i => $"r{i}.json"));
        var site = new Site(f => f == "INDEX.md" ? index : "{}");
        await RecipeDownload.ReloadAsync(folder, RecipeDownload.NewClient(site));
        Assert.Equal(1 + RecipeLibrary.MaxFilesPerSource, site.Requests);
    }

    /// <summary>What leaves the computer with an exported sound: no device names, no paths.</summary>
    [Fact]
    public void A_shared_sound_carries_no_personal_text()
    {
        var texts = typeof(GrooveboxPreset).GetProperties().Where(p => p.PropertyType == typeof(string)).Select(p => p.Name);
        Assert.Equal(new[] { "DrumKit", "Name", "NoiseType" }, texts.Order());
    }
}
