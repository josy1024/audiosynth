using System.Reflection;
using System.Text.Json;

namespace audiosynth.Core
{
    /// <summary>
    /// D61 (josy 2026-12-20): a newer app beats an older download. The recipe download notes which
    /// app build fetched it in <c>download-info.json</c>; <see cref="RecipeLibrary"/> passes over
    /// downloaded copies of bundled styles when the running app is a different build.
    /// </summary>
    public static class DownloadInfo
    {
        public const string FileName = "download-info.json";

        /// <summary>The running app's build id: version + commit, e.g. <c>1.0.0+225ea25…</c>.</summary>
        public static string CurrentBuild { get; } =
            typeof(DownloadInfo).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
            ?? typeof(DownloadInfo).Assembly.GetName().Version?.ToString()
            ?? "unknown";

        private sealed record Info(string AppBuild);

        public static void Write(string cacheFolder, string appBuild)
        {
            Directory.CreateDirectory(cacheFolder);
            File.WriteAllText(Path.Combine(cacheFolder, FileName), JsonSerializer.Serialize(new Info(appBuild)));
        }

        /// <summary>The build that fetched the cache, or null (no file, from before D61, or unreadable).</summary>
        public static string? Read(string cacheFolder)
        {
            try
            {
                var path = Path.Combine(cacheFolder, FileName);
                if (!File.Exists(path)) return null;
                return JsonSerializer.Deserialize<Info>(File.ReadAllText(path))?.AppBuild;
            }
            catch (Exception) { return null; }
        }

        /// <summary>True when the downloaded copies of bundled styles are older than the app.</summary>
        public static bool DownloadIsOlderThanApp(string? downloadBuild, string appBuild) =>
            !string.Equals(downloadBuild, appBuild, StringComparison.Ordinal);
    }
}
