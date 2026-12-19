using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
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
        public static RecipeImportResult ImportJson(string json, string ownFolder)
        {
            var loaded = RecipeLoader.Load(json, "import");
            if (!loaded.Success)
                return new RecipeImportResult(false, null, null, loaded.Warnings, loaded.Errors);
            Directory.CreateDirectory(ownFolder);
            var path = Path.Combine(ownFolder, loaded.Recipe!.Id + ".json");
            File.WriteAllText(path, json, Encoding.UTF8);
            return new RecipeImportResult(true, path, loaded.Recipe, loaded.Warnings, loaded.Errors);
        }

        public static RecipeImportResult ImportFile(string file, string ownFolder) =>
            ImportJson(File.ReadAllText(file), ownFolder);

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
            PatternState? enginePatterns = null)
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
                ["safety"] = new
                {
                    kidsMode = audience == "kids",
                    maxMasterDb = audience == "kids" ? -12 : (double?)null,
                    scaleLock = audience == "kids",
                },
                ["music"] = new
                {
                    bpm = state.Get("transport.bpm"),
                    rootMidi = p.RootMidi ?? 36,
                    scale = p.Scale ?? "minor",
                    swingPercent = state.Get("transport.swing"),
                },
                ["lanes"] = new Dictionary<string, object?>
                {
                    ["bass"] = Lane(p.Bass),
                    ["drums"] = p.Drums == null ? null : new
                    {
                        enabled = p.Drums.Enabled ?? true,
                        kick = p.Drums.Kick, snare = p.Drums.Snare,
                        hat = p.Drums.Hat, clap = p.Drums.Clap,
                    },
                },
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
            var json = JsonSerializer.Serialize(recipe,
                new JsonSerializerOptions { WriteIndented = true });
            return ImportJson(json, ownFolder);
        }
    }
}
