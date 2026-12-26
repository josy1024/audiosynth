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
        private static readonly HttpClient Shared = NewClient(new HttpClientHandler());

        /// <summary>Stops reading at the size limit instead of checking a file that is already in memory.</summary>
        internal static HttpClient NewClient(HttpMessageHandler handler) => new(handler)
        {
            Timeout = TimeSpan.FromSeconds(30), MaxResponseContentBufferSize = RecipeLibrary.MaxFileBytes,
        };
        public static IReadOnlyList<string> RecipeFiles(string index) =>
            System.Text.RegularExpressions.Regex.Matches(index, @"([a-z0-9][a-z0-9\-]*\.json)")
                .Select(m => m.Groups[1].Value).Distinct().ToList();

        public static async Task<Result> ReloadAsync(string cacheFolder,
            HttpClient? http = null, CancellationToken ct = default, IProgress<(int Done, int Total)>? progress = null,
            string? appBuild = null)
        {
            http ??= Shared;
            var skipped = new List<string>();
            try
            {
                var index = await http.GetStringAsync(IndexUrl, ct);
                var files = RecipeFiles(index).Take(RecipeLibrary.MaxFilesPerSource).ToList();
                Directory.CreateDirectory(cacheFolder);
                var ok = 0;
                var done = 0;
                foreach (var file in files)
                {
                    progress?.Report((done, files.Count));
                    try
                    {
                        var json = await http.GetStringAsync(BaseUrl + file, ct);
                        var check = RecipeLoader.Load(json);
                        if (!check.Success) { skipped.Add(file); continue; }
                        PresetManager.WriteAtomic(Path.Combine(cacheFolder, file), json);
                        ok++;
                    }
                    catch (OperationCanceledException) { throw; }
                    catch { skipped.Add(file); }
                    done++; progress?.Report((done, files.Count));
                }
                if (ok > 0) DownloadInfo.Write(cacheFolder, appBuild ?? DownloadInfo.CurrentBuild); // D61
                return new Result(ok, skipped, null);
            }
            catch (Exception ex)
            {
                return new Result(0, skipped, ex.Message);
            }
        }
    }
}
