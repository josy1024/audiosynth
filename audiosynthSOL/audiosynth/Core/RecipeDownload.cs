using System.Net.Http;

namespace audiosynth.Core
{
    /// <summary>P1.7: explicit recipe reload from the public repo into the cache
    /// folder (D11). Never automatic, never mid-session silent: the player clicks,
    /// files are validated like imports, broken ones are skipped.</summary>
    public static class RecipeDownload
    {
        public const string IndexUrl =
            "https://raw.githubusercontent.com/josy1024/audiosynth/main/recipes/style/INDEX.md";
        public const string BaseUrl =
            "https://raw.githubusercontent.com/josy1024/audiosynth/main/recipes/style/";

        public sealed record Result(int Downloaded, IReadOnlyList<string> Skipped, string? Error);

        public static async Task<Result> ReloadAsync(string cacheFolder,
            HttpClient? http = null, CancellationToken ct = default)
        {
            http ??= new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
            var skipped = new List<string>();
            try
            {
                var index = await http.GetStringAsync(IndexUrl, ct);
                var files = System.Text.RegularExpressions.Regex
                    .Matches(index, @"([a-z0-9][a-z0-9\-]*\.json)")
                    .Select(m => m.Groups[1].Value).Distinct().ToList();
                Directory.CreateDirectory(cacheFolder);
                var ok = 0;
                foreach (var file in files)
                {
                    try
                    {
                        var json = await http.GetStringAsync(BaseUrl + file, ct);
                        if (json.Length > 256 * 1024) { skipped.Add(file); continue; }
                        var check = RecipeLoader.Load(json);
                        if (!check.Success) { skipped.Add(file); continue; }
                        await File.WriteAllTextAsync(Path.Combine(cacheFolder, file), json, ct);
                        ok++;
                    }
                    catch { skipped.Add(file); }
                }
                return new Result(ok, skipped, null);
            }
            catch (Exception ex)
            {
                return new Result(0, skipped, ex.Message);
            }
        }
    }
}
