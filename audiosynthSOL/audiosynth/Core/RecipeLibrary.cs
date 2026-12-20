using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

namespace audiosynth.Core
{
    /// <summary>Where a recipe came from (spec D11). Higher value wins for the same id.</summary>
    public enum RecipeSource
    {
        Bundled = 0,
        Downloaded = 1,
        Own = 2,
    }

    public static class RecipeSourceNames
    {
        /// <summary>Label shown next to a recipe (English UI, ui-cleanup D26).</summary>
        public static string Label(RecipeSource source) => source switch
        {
            RecipeSource.Bundled => UiText.SourceBundled,
            RecipeSource.Downloaded => UiText.SourceDownloaded,
            RecipeSource.Own => UiText.SourceOwn,
            _ => throw new ArgumentOutOfRangeException(nameof(source)),
        };
    }

    /// <summary>The three recipe folders. <see cref="Default"/> uses <c>recipes</c> next to the exe
    /// and <c>%AppData%\AudioSynth\recipes-cache</c> / <c>%AppData%\AudioSynth\recipes</c>.</summary>
    public sealed record RecipeFolders(string BundledFolder, string DownloadedFolder, string OwnFolder)
    {
        public static RecipeFolders Default()
        {
            var appData = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AudioSynth");
            return new RecipeFolders(
                Path.Combine(AppContext.BaseDirectory, "recipes"),
                Path.Combine(appData, "recipes-cache"),
                Path.Combine(appData, "recipes"));
        }
    }

    /// <summary>One recipe in the library view.</summary>
    public sealed record RecipeLibraryEntry(
        SoundRecipe Recipe,
        RecipeSource Source,
        string FilePath,
        IReadOnlyList<string> Warnings,
        IReadOnlyList<RecipeSource> Overrides)
    {
        public string Id => Recipe.Id;
        public string SourceLabel => RecipeSourceNames.Label(Source);
    }

    /// <summary>
    /// The recipe library (P1.2): bundled, downloaded (cache, read only here) and own recipes in
    /// one view. Same id: own beats downloaded beats bundled, and the entry says which sources
    /// it replaced; a download that an older app build fetched loses to the bundled style (D61). Every file goes through <see cref="RecipeLoader"/>; a broken, invalid,
    /// unreadable or oversized file is skipped with a note and never stops the rest. Missing
    /// folders are normal (no own recipes yet, never downloaded). Reading only: nothing is
    /// written or downloaded here.
    /// <para>Order: style recipes (bundled or downloaded ids) first, grouped kids → beginner → pro,
    /// in the order of the source's <c>INDEX.md</c> table, then by title; own-only recipes after
    /// them, grouped the same way and sorted by title.</para>
    /// </summary>
    public sealed class RecipeLibrary
    {
        /// <summary>A folder with more recipe files than this is cut off with a note.</summary>
        public const int MaxFilesPerSource = 500;

        /// <summary>Recipes are small; a bigger file is not read.</summary>
        public const long MaxFileBytes = 256 * 1024;

        private static readonly string[] AudienceOrder = { "kids", "beginner", "pro" };
        private static readonly Regex IndexFileName = new(@"`([^`/\\]+\.json)`", RegexOptions.CultureInvariant);

        private RecipeLibrary(IReadOnlyList<RecipeLibraryEntry> entries, IReadOnlyList<string> notes)
        {
            Entries = entries;
            Notes = notes;
        }

        public IReadOnlyList<RecipeLibraryEntry> Entries { get; }

        /// <summary>Skipped files, a missing bundled folder, cut-off folders: for a log or status line.</summary>
        public IReadOnlyList<string> Notes { get; }

        public RecipeLibraryEntry? Find(string id) =>
            Entries.FirstOrDefault(e => string.Equals(e.Id, id, StringComparison.Ordinal));

        /// <summary>The app's library: the default folders, checked against the running build (D61).</summary>
        public static RecipeLibrary LoadDefault() => Load(RecipeFolders.Default(), DownloadInfo.CurrentBuild);

        /// <param name="appBuild">The running app's build. When given and the cache was fetched by
        /// another build, downloaded copies of bundled styles are passed over (D61). Null: no check.</param>
        public static RecipeLibrary Load(RecipeFolders folders, string? appBuild = null)
        {
            var notes = new List<string>();
            var bundled = ReadSource(folders.BundledFolder, RecipeSource.Bundled, notes, mustExist: true);
            var downloaded = ReadSource(folders.DownloadedFolder, RecipeSource.Downloaded, notes, mustExist: false);
            if (appBuild != null && downloaded.Count > 0
                && DownloadInfo.DownloadIsOlderThanApp(DownloadInfo.Read(folders.DownloadedFolder), appBuild))
            {
                var bundledIds = new HashSet<string>(bundled.Select(c => c.Recipe.Id), StringComparer.Ordinal);
                var older = downloaded.Where(c => bundledIds.Contains(c.Recipe.Id)).ToList();
                if (older.Count > 0)
                {
                    notes.Add($"{older.Count} downloaded styles are older than the app; the bundled ones play. Download again to use the newest.");
                    downloaded = downloaded.Except(older).ToList();
                }
            }
            var own = ReadSource(folders.OwnFolder, RecipeSource.Own, notes, mustExist: false);

            var indexOrder = ReadIndexOrder(folders.BundledFolder)
                .Concat(ReadIndexOrder(folders.DownloadedFolder))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Select((file, position) => (file, position))
                .ToDictionary(x => x.file, x => x.position, StringComparer.OrdinalIgnoreCase);

            var merged = new Dictionary<string, (Candidate Winner, List<RecipeSource> Overrides)>(StringComparer.Ordinal);
            foreach (var candidate in bundled.Concat(downloaded).Concat(own))
            {
                if (merged.TryGetValue(candidate.Recipe.Id, out var existing))
                {
                    existing.Overrides.Add(existing.Winner.Source);
                    merged[candidate.Recipe.Id] = (candidate, existing.Overrides);
                }
                else
                {
                    merged[candidate.Recipe.Id] = (candidate, new List<RecipeSource>());
                }
            }

            var style = bundled.Concat(downloaded)
                .GroupBy(c => c.Recipe.Id, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

            var entries = merged.Values
                .Select(m => new
                {
                    Entry = new RecipeLibraryEntry(m.Winner.Recipe, m.Winner.Source, m.Winner.FilePath,
                        m.Winner.Warnings, m.Overrides),
                    IsStyle = style.ContainsKey(m.Winner.Recipe.Id),
                    // Position of the style recipe this id belongs to, even if an own recipe
                    // replaced it, so the style bar keeps its order.
                    IndexPosition = style.TryGetValue(m.Winner.Recipe.Id, out var s) &&
                                    indexOrder.TryGetValue(Path.GetFileName(s.FilePath), out var position)
                        ? position
                        : int.MaxValue,
                })
                .OrderBy(x => x.IsStyle ? 0 : 1)
                .ThenBy(x => AudienceRank(x.Entry.Recipe.Intent.Audience))
                .ThenBy(x => x.IndexPosition)
                .ThenBy(x => x.Entry.Recipe.Title, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(x => x.Entry.Id, StringComparer.Ordinal)
                .Select(x => x.Entry)
                .ToList();

            return new RecipeLibrary(entries, notes);
        }

        private sealed record Candidate(SoundRecipe Recipe, RecipeSource Source, string FilePath, IReadOnlyList<string> Warnings);

        private static List<Candidate> ReadSource(string folder, RecipeSource source, List<string> notes, bool mustExist)
        {
            var result = new List<Candidate>();
            var label = RecipeSourceNames.Label(source);
            if (!Directory.Exists(folder))
            {
                if (mustExist)
                    notes.Add($"The bundled recipes were not found ({label}): {folder}");
                return result;
            }

            List<string> files;
            try
            {
                files = Directory.EnumerateFiles(folder, "*.json", SearchOption.AllDirectories)
                    .Where(f => !f.EndsWith(".schema.json", StringComparison.OrdinalIgnoreCase))
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                notes.Add($"The recipe folder could not be read ({label}): {ex.Message}");
                return result;
            }

            if (files.Count > MaxFilesPerSource)
            {
                notes.Add($"More than {MaxFilesPerSource} recipe files ({label}); only the first {MaxFilesPerSource} are loaded.");
                files = files.Take(MaxFilesPerSource).ToList();
            }

            var seen = new HashSet<string>(StringComparer.Ordinal);
            foreach (var file in files)
            {
                var name = Path.GetFileName(file);
                var loaded = TryLoad(file, out var problem);
                if (loaded == null)
                {
                    notes.Add($"Skipped {name} ({label}): {problem}");
                    continue;
                }
                if (!seen.Add(loaded.Recipe!.Id))
                {
                    notes.Add($"Skipped {name} ({label}): the id '{loaded.Recipe.Id}' is already used by another file in the same folder.");
                    continue;
                }
                result.Add(new Candidate(loaded.Recipe, source, file, loaded.Warnings));
            }
            return result;
        }

        /// <summary>Loads one file; any failure (size, IO, invalid recipe, unexpected loader
        /// exception) becomes a reason instead of an exception.</summary>
        private static RecipeLoadResult? TryLoad(string file, out string problem)
        {
            try
            {
                var length = new FileInfo(file).Length;
                if (length > MaxFileBytes)
                {
                    problem = $"too big for a recipe ({length / 1024} KB, at most {MaxFileBytes / 1024} KB).";
                    return null;
                }
                var loaded = RecipeLoader.LoadFile(file);
                if (!loaded.Success)
                {
                    problem = loaded.Errors.Count > 0 ? loaded.Errors[0] : "the recipe could not be read.";
                    return null;
                }
                problem = "";
                return loaded;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                problem = $"the file could not be read ({ex.Message}).";
                return null;
            }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException or ArgumentException or KeyNotFoundException)
            {
                // The loader reads JSON by hand; an unexpected shape must not stop the library.
                problem = "the recipe has an unexpected shape and could not be read.";
                return null;
            }
        }

        /// <summary>File names in the order they appear in the folder's <c>INDEX.md</c> (any depth).</summary>
        private static IEnumerable<string> ReadIndexOrder(string folder)
        {
            if (!Directory.Exists(folder)) return Enumerable.Empty<string>();
            try
            {
                return Directory.EnumerateFiles(folder, "INDEX.md", SearchOption.AllDirectories)
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .SelectMany(f => IndexFileName.Matches(File.ReadAllText(f)).Select(m => m.Groups[1].Value))
                    .ToList();
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return Enumerable.Empty<string>();
            }
        }

        private static int AudienceRank(string audience)
        {
            var rank = Array.IndexOf(AudienceOrder, audience);
            return rank < 0 ? AudienceOrder.Length : rank;
        }
    }
}
