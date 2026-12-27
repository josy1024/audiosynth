using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace audiosynth.Core
{
    public sealed record RecipeImportResult(bool Success, string? FilePath, SoundRecipe? Recipe,
        IReadOnlyList<string> Warnings, IReadOnlyList<string> Errors);

    /// <summary>
    /// P1.6: open JSON import (D14) and save-own. Imported recipes pass the same loader
    /// validation as style recipes and land in the own folder; a broken file is rejected
    /// with a plain error and nothing is written. Saving turns the current state + loop
    /// into an explained recipe JSON in the own folder, so it survives restarts (D11).
    /// </summary>
    public static class RecipeImport
    {
        /// <summary>Validates and stores a recipe in the own folder. Never overwrites:
        /// if the id is already used (own file or <paramref name="takenIds"/>, e.g. a shipped
        /// style), it is saved as "&lt;id&gt;-2", title "&lt;title&gt; 2", and so on (josy, #28).</summary>
        public static RecipeImportResult ImportJson(string json, string ownFolder,
            IEnumerable<string>? takenIds = null)
        {
            // D23: an old preset file (Save JSON before 0.4) becomes an own recipe with the full sound.
            if (PresetToRecipeJson(json) is { } converted) json = converted;
            var loaded = RecipeLoader.Load(json, "import");
            if (!loaded.Success)
                return new RecipeImportResult(false, null, null, loaded.Warnings, loaded.Errors);
            Directory.CreateDirectory(ownFolder);
            var taken = new HashSet<string>(takenIds ?? Array.Empty<string>(), StringComparer.Ordinal);
            bool IsTaken(string id) => taken.Contains(id) || File.Exists(Path.Combine(ownFolder, id + ".json"));

            var recipe = loaded.Recipe!;
            var warnings = loaded.Warnings.ToList();
            if (IsTaken(recipe.Id))
            {
                var (id, n) = FreeId(recipe.Id, IsTaken);
                var node = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
                })!.AsObject();
                var oldTitle = recipe.Title;
                var number = $" {n}"; // the number has to survive the title limit
                var stem = oldTitle.Length + number.Length > RecipeLoader.MaxTitleLength
                    ? oldTitle[..(RecipeLoader.MaxTitleLength - number.Length)].TrimEnd() : oldTitle;
                var title = stem + number;
                node["id"] = id;
                node["title"] = title;
                json = node.ToJsonString(new JsonSerializerOptions { WriteIndented = true });
                loaded = RecipeLoader.Load(json, "import");
                if (!loaded.Success)
                    return new RecipeImportResult(false, null, null, loaded.Warnings, loaded.Errors);
                recipe = loaded.Recipe!;
                warnings.Add(UiText.AlreadyExisted(oldTitle, title));
            }
            var path = Path.Combine(ownFolder, recipe.Id + ".json");
            PresetManager.WriteAtomic(path, json);
            return new RecipeImportResult(true, path, recipe, warnings, loaded.Errors);
        }

        /// <summary>First free "&lt;id&gt;-n" (n ≥ 2), kept within the 64-character id limit.</summary>
        public static (string Id, int N) FreeId(string id, Func<string, bool> isTaken)
        {
            var baseId = id;
            for (var n = 2; ; n++)
            {
                var suffix = "-" + n;
                var stem = baseId.Length + suffix.Length > 64 ? baseId[..(64 - suffix.Length)].TrimEnd('-') : baseId;
                var candidate = stem + suffix;
                if (!isTaken(candidate)) return (candidate, n);
            }
        }

        public static RecipeImportResult ImportFile(string file, string ownFolder,
            IEnumerable<string>? takenIds = null)
        {
            if (new FileInfo(file).Length > RecipeLibrary.MaxFileBytes)
                return new RecipeImportResult(false, null, null, Array.Empty<string>(),
                    new[] { UiText.FileTooBig });
            return ImportJson(File.ReadAllText(file), ownFolder, takenIds);
        }

        public static string Slugify(string title)
        {
            var slug = Regex.Replace(title.ToLowerInvariant()
                .Replace("ä", "ae").Replace("ö", "oe").Replace("ü", "ue").Replace("ß", "ss"),
                "[^a-z0-9]+", "-").Trim('-');
            if (slug.Length < 3) slug = "eigenes-" + slug;
            return slug.Length > 64 ? slug[..64].Trim('-') : slug;
        }

        /// <summary>Current state + loop as an own recipe. Title and explanation come from
        /// the player; everything else is read from the state, never invented.</summary>
        public static RecipeImportResult SaveOwn(string title, string explanation,
            GrooveboxState state, string ownFolder, string audience = "beginner",
            PatternState? enginePatterns = null, IEnumerable<string>? takenIds = null,
            GrooveboxPreset? fullState = null, JsonElement? backdrop = null, JsonNode? effect = null)
        {
            var json = BuildOwnJson(title, explanation, state, audience, enginePatterns, fullState, backdrop, effect);
            return ImportJson(json, ownFolder, takenIds);
        }

        /// <summary>The own recipe JSON for the current sound: the explained recipe part plus,
        /// with <paramref name="fullState"/>, the complete sound (D22). Used by Save and Export.</summary>
        public static string BuildOwnJson(string title, string explanation,
            GrooveboxState state, string audience = "beginner",
            PatternState? enginePatterns = null, GrooveboxPreset? fullState = null, JsonElement? backdrop = null, JsonNode? effect = null)
        {
            var id = Slugify(title);
            var p = enginePatterns ?? state.Patterns; // #28: save what you hear
            object? Lane(RecipeStepLane? lane) => lane == null ? null : new
            {
                enabled = lane.Enabled ?? true,
                steps = lane.Steps.Select(s => new
                {
                    note = s.Note, gate = s.Gate ?? 0.65, accent = s.Accent,
                    slide = s.Slide, velocity = s.Velocity ?? 0.8,
                }).ToArray(),
            };
            var recipe = new Dictionary<string, object?>
            {
                ["recipeVersion"] = 1,
                ["id"] = id,
                ["title"] = title,
                ["intent"] = new { prompt = title, audience, source = "manual", language = "de" },
                ["explanation"] = new
                {
                    summary = explanation,
                    changes = new[] { "Aus dem aktuellen Zustand gespeichert." },
                    tryNext = new[] { "Dreh am Cutoff und hör, wie es schärfer wird." },
                },
                ["apply"] = new
                {
                    mode = "merge", startAt = "nextBar",
                    preserve = new[] { "micLoop", "masterVolume", "audioDevice", "userPresets" },
                },
                // A missing section, never "key": null: the schema rejects null (found by the #45 schema test).
                ["safety"] = audience == "kids"
                    ? new { kidsMode = true, maxMasterDb = -12.0, scaleLock = true }
                    : new { kidsMode = false, scaleLock = false },
                ["music"] = new
                {
                    bpm = state.Get("transport.bpm"),
                    rootMidi = p.RootMidi ?? 36,
                    scale = p.Scale ?? "minor",
                    swingPercent = state.Get("transport.swing"),
                    swingGrid = state.Get(DefaultParameters.SwingGrid) >= 0.5 ? "8th" : "16th",
                },
                ["lanes"] = WithoutNulls(new Dictionary<string, object?>
                {
                    ["bass"] = Lane(p.Bass),
                    ["drums"] = p.Drums == null ? null : new
                    {
                        enabled = p.Drums.Enabled ?? true,
                        kick = p.Drums.Kick, snare = p.Drums.Snare,
                        hat = p.Drums.Hat, clap = p.Drums.Clap,
                        kit = p.Drums.Kit,
                        drive = state.Get(DefaultParameters.DrumDrive) / 100.0,
                    },
                }),
                ["voices"] = new
                {
                    bass = new
                    {
                        waveform = "saw",
                        cutoffHz = state.Get("bass.filter.cutoff"),
                        resonance = (state.Get("bass.filter.resonance") - 0.5) / 13.5,
                        drive = state.Get("bass.drive") / 100.0,
                        accentAmount = state.Get("bass.accent") / 100.0,
                        slideMs = state.Get("bass.slideMs"),
                    },
                },
                ["requires"] = new[] { "acidCore", "drums" },
            };
            if (fullState != null) recipe["state"] = StateNode(fullState);
            if (effect != null) recipe["effect"] = effect; // D113
            // D53: 💾 Save keeps the style's background.
            if (backdrop is { ValueKind: JsonValueKind.Object } b) recipe["backdrop"] = JsonNode.Parse(b.GetRawText());
            return JsonSerializer.Serialize(recipe, new JsonSerializerOptions { WriteIndented = true });
        }

        private static Dictionary<string, object?> WithoutNulls(Dictionary<string, object?> d) =>
            d.Where(kv => kv.Value != null).ToDictionary(kv => kv.Key, kv => kv.Value);

        /// <summary>The complete sound of an own recipe (D22), clamped like a preset; null for
        /// shipped styles, older own recipes and a broken state section.</summary>
        public static GrooveboxPreset? FullState(SoundRecipe recipe)
        {
            if (recipe.Raw.ValueKind != JsonValueKind.Object
                || !recipe.Raw.TryGetProperty("state", out var s) || s.ValueKind != JsonValueKind.Object)
                return null;
            try
            {
                var preset = s.Deserialize<GrooveboxPreset>(PresetManager.JsonOptions);
                return preset == null ? null : PresetManager.Sanitize(preset);
            }
            catch (JsonException) { return null; }
        }

        private static JsonNode StateNode(GrooveboxPreset p)
        {
            p.PresetVersion = GrooveboxPreset.CurrentVersion;
            return JsonSerializer.SerializeToNode(p, PresetManager.JsonOptions)!;
        }

        /// <summary>Recipe JSON for an old preset file, or null when <paramref name="json"/> is not one
        /// (a recipe, broken JSON or something else: the recipe loader reports those).</summary>
        public static string? PresetToRecipeJson(string json)
        {
            JsonObject? root;
            try
            {
                root = JsonNode.Parse(json, documentOptions: new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true,
                }) as JsonObject;
            }
            catch (JsonException) { return null; }
            if (root == null) return null;
            bool Has(string key) => root.Any(kv => string.Equals(kv.Key, key, StringComparison.OrdinalIgnoreCase));
            try { if (Has("recipeVersion") || !Has("presetVersion")) return null; }
            catch (ArgumentException) { return null; } // a key twice: the recipe loader says so

            GrooveboxPreset preset;
            try
            {
                preset = PresetManager.Sanitize(root.Deserialize<GrooveboxPreset>(PresetManager.JsonOptions)
                    ?? new GrooveboxPreset());
            }
            catch (JsonException) { return null; }
            var title = string.IsNullOrWhiteSpace(preset.Name) ? "Imported sound" : preset.Name.Trim();
            if (title.Length > 80) title = title[..80];
            var recipe = new Dictionary<string, object?>
            {
                ["recipeVersion"] = 1,
                ["id"] = Slugify(title),
                ["title"] = title,
                ["intent"] = new { prompt = title, audience = "beginner", source = "manual", language = "en" },
                ["explanation"] = new
                {
                    summary = "Imported from a preset file: the complete sound.",
                    changes = new[] { "All knobs, both patterns, drums, chords and chain from the preset." },
                    tryNext = new[] { "Turn the cutoff and hear how it gets brighter." },
                },
                ["apply"] = new
                {
                    mode = "merge", startAt = "nextBar",
                    preserve = new[] { "micLoop", "masterVolume", "audioDevice", "userPresets" },
                },
                ["music"] = new { bpm = (double)preset.Bpm, swingPercent = (double)preset.Swing },
                ["requires"] = new[] { "acidCore" },
                ["state"] = StateNode(preset),
            };
            return JsonSerializer.Serialize(recipe, new JsonSerializerOptions { WriteIndented = true });
        }
    }
}
