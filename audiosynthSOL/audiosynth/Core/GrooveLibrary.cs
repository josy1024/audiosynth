using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace audiosynth.Core
{
    /// <summary>An own drum groove: the 4×16 grid (kick, snare, hat, clap) and the open hats.</summary>
    public sealed record OwnGroove(string Name, bool[] Grid, bool[] OpenHat, string Path, double[]? Levels = null);

    /// <summary>
    /// Own drum grooves (docs/specs/ui-cleanup.md D25, #47): one small JSON file per groove in
    /// <c>%APPDATA%\AudioSynth\grooves</c>, listed in Drum Groove. Lanes are written as text,
    /// <c>"x...x..."</c> (o = open hat), so a file is easy to read and to edit by hand.
    /// Like own recipes, saving never overwrites: a used name becomes "Name 2".
    /// </summary>
    public static class GrooveLibrary
    {
        public const int MaxFileBytes = 16 * 1024;
        private static readonly string[] LaneNames = { "kick", "snare", "hat", "clap" };

        public static string DefaultFolder() =>
            System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AudioSynth", "grooves");

        /// <summary>All grooves in <paramref name="folder"/> by name; files that cannot be read are listed in <paramref name="problems"/>.</summary>
        public static List<OwnGroove> List(string folder, List<string>? problems = null)
        {
            var result = new List<OwnGroove>();
            if (!Directory.Exists(folder)) return result;
            foreach (var file in Directory.EnumerateFiles(folder, "*.json"))
            {
                try
                {
                    if (new FileInfo(file).Length > MaxFileBytes) throw new InvalidDataException("file too big");
                    result.Add(Parse(File.ReadAllText(file), file));
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
                {
                    problems?.Add($"{System.IO.Path.GetFileName(file)}: {ex.Message}");
                }
            }
            return result.OrderBy(g => g.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
        }

        public static OwnGroove Parse(string json, string path = "")
        {
            var root = JsonNode.Parse(json) as JsonObject ?? throw new InvalidDataException("not a groove");
            var name = (root["name"]?.GetValue<string>() ?? "").Trim();
            if (name.Length == 0) throw new InvalidDataException("no name");
            var lanes = root["lanes"] as JsonObject ?? throw new InvalidDataException("no lanes");

            var grid = new bool[64];
            var open = new bool[16];
            for (int r = 0; r < 4; r++)
            {
                var text = lanes[LaneNames[r]]?.GetValue<string>() ?? new string('.', 16);
                if (text.Length != 16) throw new InvalidDataException($"{LaneNames[r]}: needs 16 steps");
                for (int s = 0; s < 16; s++)
                {
                    char c = char.ToLowerInvariant(text[s]);
                    grid[r * 16 + s] = c is 'x' or 'o';
                    if (r == (int)DrumInstrument.HiHat) open[s] = c == 'o';
                }
            }
            var levels = root["levels"].Deserialize<double[]>(); // D111; missing = every hit full
            return new OwnGroove(name, grid, open, path, levels is { Length: 64 } ? levels : null);
        }

        public static string ToJson(string name, bool[] grid, bool[] openHat, double[]? levels = null)
        {
            var lanes = new JsonObject();
            for (int r = 0; r < 4; r++)
            {
                var sb = new StringBuilder(16);
                for (int s = 0; s < 16; s++)
                {
                    bool hit = grid[r * 16 + s];
                    sb.Append(!hit ? '.' : r == (int)DrumInstrument.HiHat && openHat[s] ? 'o' : 'x');
                }
                lanes[LaneNames[r]] = sb.ToString();
            }
            var root = new JsonObject { ["grooveVersion"] = 1, ["name"] = name, ["lanes"] = lanes };
            if (levels != null) root["levels"] = JsonSerializer.SerializeToNode(levels);
            return root.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>Save a groove; a name that is already used becomes "Name 2", "Name 3"…</summary>
        public static OwnGroove Save(string folder, string name, bool[] grid, bool[] openHat, double[]? levels = null)
        {
            if (grid is not { Length: 64 } || openHat is not { Length: 16 }) throw new ArgumentException("grid 64, open hats 16");
            name = name.Trim();
            if (name.Length == 0) name = "My groove";
            if (name.Length > 40) name = name[..40].Trim();

            Directory.CreateDirectory(folder);
            var taken = new HashSet<string>(List(folder).Select(g => g.Name), StringComparer.CurrentCultureIgnoreCase);
            var unique = name;
            for (int n = 2; taken.Contains(unique); n++) unique = $"{name} {n}";

            var stem = FileStem(unique);
            var path = System.IO.Path.Combine(folder, stem + ".json");
            for (int n = 2; File.Exists(path); n++) path = System.IO.Path.Combine(folder, $"{stem}-{n}.json");

            PresetManager.WriteAtomic(path, ToJson(unique, grid, openHat, levels));
            return new OwnGroove(unique, (bool[])grid.Clone(), (bool[])openHat.Clone(), path, levels);
        }

        private static string FileStem(string name)
        {
            var sb = new StringBuilder();
            foreach (char c in name.ToLowerInvariant())
                sb.Append(char.IsLetterOrDigit(c) ? c : '-');
            var stem = sb.ToString().Trim('-');
            while (stem.Contains("--")) stem = stem.Replace("--", "-");
            return stem.Length == 0 ? "groove" : stem;
        }
    }
}
