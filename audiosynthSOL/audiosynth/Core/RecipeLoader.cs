using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace audiosynth.Core
{
    /// <summary>
    /// Loads and validates Sound Recipe JSON (P1.1). Rules from the spec:
    /// structural errors reject with a plain-language message, numeric values
    /// outside their range clamp with a warning, notes outside the scale fold
    /// to the nearest scale note with a warning when scale lock is on.
    /// A recipe is data only — this loader never executes anything from it.
    /// </summary>
    public static class RecipeLoader
    {
        public const int SupportedVersion = 1;

        /// <summary>Longest title; a longer one is cut, so an older own sound still loads.</summary>
        public const int MaxTitleLength = 80;

        private static readonly string[] KnownRequires =
        {
            "acidCore", "noteLoop", "micLoop", "highVox", "drums", "chords",
            "noise", "fmMetal", "chorus", "delay", "reverb", "midiIn",
        };

        private static readonly Dictionary<string, int[]> Scales = new()
        {
            ["major"] = new[] { 0, 2, 4, 5, 7, 9, 11 },
            ["minor"] = new[] { 0, 2, 3, 5, 7, 8, 10 },
            ["majorPentatonic"] = new[] { 0, 2, 4, 7, 9 },
            ["minorPentatonic"] = new[] { 0, 3, 5, 7, 10 },
            ["dorian"] = new[] { 0, 2, 3, 5, 7, 9, 10 },
            ["phrygian"] = new[] { 0, 1, 3, 5, 7, 8, 10 },
            ["chromatic"] = new[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 },
        };

        /// <summary>The scale's steps in semitones from the root (minor when unknown); used by 🎲 (D51).</summary>
        public static IReadOnlyList<int> ScaleDegrees(string? scale) =>
            scale != null && Scales.TryGetValue(scale, out var degrees) ? degrees : Scales["minor"];

        public static RecipeLoadResult LoadFile(string path) =>
            Load(File.ReadAllText(path), Path.GetFileName(path));

        public static RecipeLoadResult Load(string json, string sourceName = "recipe")
        {
            try { return LoadInner(json, sourceName); }
            catch (Exception ex) when (ex is InvalidOperationException or FormatException
                                       or KeyNotFoundException or ArgumentException)
            {
                // Unexpected shape (step as string, note as text, ...): clean error, never throw (P1.6 import).
                return Fail(new List<string>(), $"{sourceName}: the recipe has an unexpected shape and could not be read");
            }
        }

        private static RecipeLoadResult LoadInner(string json, string sourceName)
        {
            var warnings = new List<string>();
            var errors = new List<string>();

            // Here and not only in the file dialog: clipboard and download come this way too. The library
            // skips a bigger file, so importing one would lose the sound.
            if (Encoding.UTF8.GetByteCount(json) > RecipeLibrary.MaxFileBytes)
                return Fail(warnings, UiText.FileTooBig);

            JsonDocument document;
            try
            {
                document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
            }
            catch (JsonException ex)
            {
                return Fail(warnings, $"{sourceName}: this is not valid JSON ({ex.Message})");
            }

            using (document)
            {
                var root = document.RootElement;
                if (root.ValueKind != JsonValueKind.Object)
                    return Fail(warnings, $"{sourceName}: a recipe must be a JSON object");

                var version = RequiredInt(root, "recipeVersion", errors);
                if (version != null && version != SupportedVersion)
                    errors.Add($"{sourceName}: recipeVersion {version} is not supported (this app reads version {SupportedVersion})");

                var id = RequiredString(root, "id", errors);
                if (id != null && !Regex.IsMatch(id, @"^[a-z0-9][a-z0-9-]{2,63}\z"))
                    errors.Add($"{sourceName}: id '{id}' must be lowercase letters, digits and dashes");
                var title = CleanTitle(RequiredString(root, "title", errors), errors);

                var intent = ParseIntent(root, errors);
                var explanation = ParseExplanation(root, errors);
                var apply = ParseApply(root, errors);
                var safety = ParseSafety(root, warnings);
                var music = ParseMusic(root, warnings, errors);
                var lanes = ParseLanes(root, warnings, errors);
                var voices = ParseVoices(root, warnings);
                var fx = ParseFx(root, warnings);
                var mixer = ParseMixer(root, warnings);
                var requires = ParseRequires(root, errors);
                StyleEffect.Parse(root, warnings); // D113
                BackdropSpec.Parse(root, warnings); // D53: an unknown value warns, the style still loads
                // D22: own recipes may carry the complete sound; read by RecipeImport.FullState.
                if (root.TryGetProperty("state", out var fullState) && fullState.ValueKind != JsonValueKind.Object)
                    warnings.Add("state: not an object, ignored (only the recipe part is used)");

                if (safety?.ScaleLock == true && music?.Scale != null && lanes != null)
                    lanes = FoldToScale(lanes, music.Scale, warnings);

                if (errors.Count > 0 || version == null || id == null || title == null ||
                    intent == null || explanation == null || apply == null)
                    return new RecipeLoadResult(null, warnings, errors);

                var recipe = new SoundRecipe(version.Value, id, title, intent, explanation, apply,
                    safety, music, lanes, voices, fx, mixer, requires, root.Clone());
                return new RecipeLoadResult(recipe, warnings, errors);
            }
        }

        private static RecipeLoadResult Fail(List<string> warnings, string error) =>
            new(null, warnings, new List<string> { error });

        // ---- sections ----------------------------------------------------

        private static RecipeIntent? ParseIntent(JsonElement root, List<string> errors)
        {
            if (!Section(root, "intent", errors, out var el)) return null;
            var prompt = RequiredString(el, "prompt", errors);
            var audience = RequiredEnum(el, "audience", new[] { "kids", "beginner", "pro" }, errors);
            var source = RequiredEnum(el, "source",
                new[] { "style", "text-ai", "voice", "mcp", "manual", "import" }, errors);
            if (prompt == null || audience == null || source == null) return null;
            return new RecipeIntent(prompt, audience, source, OptionalString(el, "language"));
        }

        private static RecipeExplanation? ParseExplanation(JsonElement root, List<string> errors)
        {
            if (!Section(root, "explanation", errors, out var el)) return null;
            var summary = RequiredString(el, "summary", errors);
            var changes = StringList(el, "changes");
            if (changes.Count == 0) errors.Add("explanation.changes: at least one change must be explained");
            if (summary == null || changes.Count == 0) return null;
            return new RecipeExplanation(summary, changes, StringList(el, "tryNext"));
        }

        private static RecipeApply? ParseApply(JsonElement root, List<string> errors)
        {
            if (!Section(root, "apply", errors, out var el)) return null;
            var mode = RequiredEnum(el, "mode", new[] { "merge", "replaceLane", "replaceAll" }, errors);
            var startAt = RequiredEnum(el, "startAt", new[] { "nextBar", "immediate" }, errors);
            if (mode == null || startAt == null) return null;
            return new RecipeApply(mode, startAt, OptionalString(el, "targetSlot"), StringList(el, "preserve"));
        }

        private static RecipeSafety? ParseSafety(JsonElement root, List<string> warnings)
        {
            if (!root.TryGetProperty("safety", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            return new RecipeSafety(OptionalBool(el, "kidsMode"),
                Clamped(el, "maxMasterDb", -60, 6, warnings), OptionalBool(el, "scaleLock"));
        }

        private static RecipeMusic? ParseMusic(JsonElement root, List<string> warnings, List<string> errors)
        {
            if (!root.TryGetProperty("music", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            string? scale = OptionalString(el, "scale");
            if (scale != null && !Scales.ContainsKey(scale))
            {
                errors.Add($"music.scale: '{scale}' is not a known scale");
                scale = null;
            }
            int? rootMidi = null;
            if (el.TryGetProperty("rootMidi", out var rm) && rm.ValueKind == JsonValueKind.Number)
                rootMidi = (int)Math.Clamp(rm.GetDouble(), 24, 84);
            return new RecipeMusic(Clamped(el, "bpm", 40, 240, warnings), rootMidi, scale,
                Clamped(el, "swingPercent", 50, 75, warnings), Known(el, "swingGrid", RecipeApplier.SwingGrid, warnings));
        }

        private static RecipeLanes? ParseLanes(JsonElement root, List<string> warnings, List<string> errors)
        {
            if (!root.TryGetProperty("lanes", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            return new RecipeLanes(
                ParseStepLane(el, "bass", warnings, errors),
                ParseStepLane(el, "high", warnings, errors),
                ParseDrums(el, warnings, errors),
                ParseChords(el, warnings),
                ParseNoise(el, warnings),
                ParseStepLane(el, "bassB", warnings, errors));
        }

        private static RecipeStepLane? ParseStepLane(JsonElement lanes, string name,
            List<string> warnings, List<string> errors)
        {
            if (!lanes.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Object) return null;
            if (!el.TryGetProperty("steps", out var steps) || steps.ValueKind != JsonValueKind.Array)
            {
                errors.Add($"lanes.{name}.steps: a lane needs its 16 steps");
                return null;
            }
            var list = steps.EnumerateArray().ToList();
            if (list.Count != 16)
            {
                errors.Add($"lanes.{name}.steps: expected 16 steps, found {list.Count}");
                return null;
            }
            var parsed = new List<RecipeStep>();
            for (var i = 0; i < list.Count; i++)
            {
                var step = list[i];
                if (!step.TryGetProperty("note", out var note))
                {
                    errors.Add($"lanes.{name}.steps[{i}]: every step needs a note (null = rest)");
                    return null;
                }
                int? noteValue = note.ValueKind == JsonValueKind.Null
                    ? null
                    : (int)Math.Clamp(note.GetDouble(), -24, 36);
                parsed.Add(new RecipeStep(noteValue,
                    Clamped(step, "gate", 0.05, 0.95, warnings),
                    OptionalBool(step, "accent") ?? false,
                    OptionalBool(step, "slide") ?? false,
                    Clamped(step, "velocity", 0, 1, warnings)));
            }
            return new RecipeStepLane(OptionalBool(el, "enabled"), parsed);
        }

        private static RecipeDrums? ParseDrums(JsonElement lanes, List<string> warnings, List<string> errors)
        {
            if (!lanes.TryGetProperty("drums", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            return new RecipeDrums(OptionalBool(el, "enabled"),
                VelocityLane(el, "kick", warnings, errors), VelocityLane(el, "snare", warnings, errors),
                VelocityLane(el, "hat", warnings, errors), VelocityLane(el, "clap", warnings, errors),
                DrumKitId(el, warnings), Clamped(el, "drive", 0, 1, warnings), VelocityLane(el, "openHat", warnings, errors));
        }

        /// <summary>Suggested kit (D21). An unknown kit is a warning, never an error:
        /// a newer recipe still plays, with the kit the player has.</summary>
        private static string? DrumKitId(JsonElement drums, List<string> warnings)
        {
            var id = OptionalString(drums, "kit");
            if (id == null) return null;
            var kit = DrumKits.Find(id);
            if (kit == null)
            {
                warnings.Add($"lanes.drums.kit: unknown kit \"{id}\", the current kit stays");
                return null;
            }
            return kit.Id;
        }

        private static IReadOnlyList<double>? VelocityLane(JsonElement drums, string name,
            List<string> warnings, List<string> errors)
        {
            if (!drums.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Array) return null;
            var values = el.EnumerateArray().Select(v => v.GetDouble()).ToList();
            if (values.Count != 16)
            {
                errors.Add($"lanes.drums.{name}: expected 16 steps, found {values.Count}");
                return null;
            }
            return values.Select(v =>
            {
                var clamped = Math.Clamp(v, 0, 1);
                if (clamped != v) warnings.Add($"lanes.drums.{name}: velocity {v} clamped to {clamped}");
                return clamped;
            }).ToList();
        }

        private static RecipeChords? ParseChords(JsonElement lanes, List<string> warnings)
        {
            if (!lanes.TryGetProperty("chords", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            return new RecipeChords(OptionalBool(el, "enabled"), OptionalString(el, "mode"),
                Clamped(el, "volumeDb", -60, 6, warnings),
                Known(el, "sound", RecipeApplier.ChordSoundOf, warnings), Known(el, "rhythm", RecipeApplier.ChordRhythmOf, warnings));
        }

        /// <summary>A name this app knows; an unknown one (from a newer app) is a warning and the default plays.</summary>
        private static string? Known(JsonElement el, string name, Func<string?, int?> parse, List<string> warnings)
        {
            var text = OptionalString(el, name);
            if (text == null || parse(text) != null) return text;
            warnings.Add($"{name}: unknown \"{text}\", using the default");
            return null;
        }

        private static RecipeNoise? ParseNoise(JsonElement lanes, List<string> warnings)
        {
            if (!lanes.TryGetProperty("noise", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            return new RecipeNoise(OptionalBool(el, "enabled"), OptionalString(el, "type"),
                Clamped(el, "amount", 0, 1, warnings), Clamped(el, "filterHz", 80, 16000, warnings),
                Clamped(el, "movement", 0, 1, warnings), Clamped(el, "volumeDb", -60, 6, warnings));
        }

        private static RecipeVoices? ParseVoices(JsonElement root, List<string> warnings)
        {
            if (!root.TryGetProperty("voices", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            return new RecipeVoices(ParseVoice(el, "bass", warnings), ParseVoice(el, "high", warnings));
        }

        private static RecipeVoice? ParseVoice(JsonElement voices, string name, List<string> warnings)
        {
            if (!voices.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Object) return null;
            RecipeFm? fm = null;
            if (el.TryGetProperty("fm", out var fmEl) && fmEl.ValueKind == JsonValueKind.Object)
                fm = new RecipeFm(Clamped(fmEl, "amount", 0, 1, warnings),
                    Clamped(fmEl, "ratio", 0.25, 16, warnings));
            RecipeVox? vox = null;
            if (el.TryGetProperty("vox", out var voxEl) && voxEl.ValueKind == JsonValueKind.Object)
                vox = new RecipeVox(Clamped(voxEl, "vowel", 0, 1, warnings),
                    Clamped(voxEl, "vibrato", 0, 1, warnings), OptionalString(voxEl, "harmony"),
                    Clamped(voxEl, "brightness", 0, 1, warnings));
            RecipeWobble? wobble = null;
            if (el.TryGetProperty("wobble", out var wobbleEl) && wobbleEl.ValueKind == JsonValueKind.Object)
                wobble = new RecipeWobble(Clamped(wobbleEl, "amount", 0, 1, warnings), OptionalString(wobbleEl, "rate"));
            return new RecipeVoice(OptionalString(el, "waveform"),
                Clamped(el, "cutoffHz", 40, 18000, warnings), Clamped(el, "resonance", 0, 1, warnings),
                Clamped(el, "drive", 0, 1, warnings), Clamped(el, "subAmount", 0, 1, warnings),
                Clamped(el, "accentAmount", 0, 1, warnings), Clamped(el, "slideMs", 5, 500, warnings),
                Clamped(el, "filterEnvAmount", -1, 1, warnings),
                ParseEnvelope(el, "amp", warnings), ParseEnvelope(el, "filterEnv", warnings), fm, vox, wobble);
        }

        private static RecipeEnvelope? ParseEnvelope(JsonElement voice, string name, List<string> warnings)
        {
            if (!voice.TryGetProperty(name, out var el) || el.ValueKind != JsonValueKind.Object) return null;
            return new RecipeEnvelope(Clamped(el, "attackMs", 0, 4000, warnings),
                Clamped(el, "decayMs", 0, 8000, warnings), Clamped(el, "sustain", 0, 1, warnings),
                Clamped(el, "releaseMs", 0, 8000, warnings));
        }

        private static RecipeFx? ParseFx(JsonElement root, List<string> warnings)
        {
            if (!root.TryGetProperty("fx", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            RecipeFxBlock? chorus = null;
            if (el.TryGetProperty("chorus", out var c) && c.ValueKind == JsonValueKind.Object)
                chorus = new RecipeFxBlock(OptionalBool(c, "enabled"), Clamped(c, "mix", 0, 1, warnings));
            RecipeDelay? delay = null;
            if (el.TryGetProperty("delay", out var d) && d.ValueKind == JsonValueKind.Object)
                delay = new RecipeDelay(OptionalBool(d, "enabled"), Clamped(d, "mix", 0, 1, warnings),
                    OptionalString(d, "time"), Clamped(d, "feedback", 0, 1, warnings));
            RecipeReverb? reverb = null;
            if (el.TryGetProperty("reverb", out var r) && r.ValueKind == JsonValueKind.Object)
                reverb = new RecipeReverb(OptionalBool(r, "enabled"), Clamped(r, "mix", 0, 1, warnings),
                    Clamped(r, "size", 0, 1, warnings));
            return new RecipeFx(chorus, delay, reverb);
        }

        private static RecipeMixer? ParseMixer(JsonElement root, List<string> warnings)
        {
            if (!root.TryGetProperty("mixer", out var el) || el.ValueKind != JsonValueKind.Object) return null;
            return new RecipeMixer(Clamped(el, "bassDb", -60, 6, warnings),
                Clamped(el, "drumsDb", -60, 6, warnings), Clamped(el, "chordsDb", -60, 6, warnings),
                Clamped(el, "keysDb", -60, 6, warnings), Clamped(el, "micDb", -60, 6, warnings),
                Clamped(el, "masterDb", -60, 6, warnings));
        }

        private static IReadOnlyList<string> ParseRequires(JsonElement root, List<string> errors)
        {
            var requires = StringList(root, "requires");
            foreach (var capability in requires)
            {
                if (!KnownRequires.Contains(capability))
                    errors.Add($"requires: '{capability}' is not a known capability");
            }
            return requires;
        }

        // ---- scale lock ----------------------------------------------------

        private static RecipeLanes FoldToScale(RecipeLanes lanes, string scale, List<string> warnings)
        {
            var notes = Scales[scale];
            RecipeStepLane? Fold(RecipeStepLane? lane, string name)
            {
                if (lane == null) return null;
                var steps = lane.Steps.Select((step, i) =>
                {
                    if (step.Note == null) return step;
                    var folded = FoldNote(step.Note.Value, notes);
                    if (folded != step.Note.Value)
                        warnings.Add($"lanes.{name}.steps[{i}]: note {step.Note} folded to {folded} (scale lock, {scale})");
                    return step with { Note = folded };
                }).ToList();
                return lane with { Steps = steps };
            }
            return lanes with { Bass = Fold(lanes.Bass, "bass"), High = Fold(lanes.High, "high"), BassB = Fold(lanes.BassB, "bassB") };
        }

        private static int FoldNote(int note, int[] scaleNotes)
        {
            var octave = (int)Math.Floor(note / 12.0);
            var pitchClass = note - octave * 12;
            var nearest = scaleNotes.OrderBy(n => Math.Abs(n - pitchClass)).ThenBy(n => n).First();
            // A pitch class just below the octave may fold up into the next root.
            if (12 - pitchClass < Math.Abs(nearest - pitchClass))
                return (octave + 1) * 12;
            return octave * 12 + nearest;
        }

        // ---- helpers -------------------------------------------------------

        /// <summary>One visible line: line breaks, control and direction marks out, cut to <see cref="MaxTitleLength"/>.</summary>
        private static string? CleanTitle(string? title, List<string> errors)
        {
            if (title == null) return null;
            var clean = Regex.Replace(title, @"[\p{Cc}\u2028\u2029\u202A-\u202E\u2066-\u2069]+", " ").Trim();
            if (clean.Length > MaxTitleLength)
                clean = clean[..(char.IsHighSurrogate(clean[MaxTitleLength - 1]) ? MaxTitleLength - 1 : MaxTitleLength)].Trim();
            if (clean.Length > 0) return clean;
            errors.Add("title: missing or empty");
            return null;
        }

        private static bool Section(JsonElement root, string name, List<string> errors, out JsonElement element)
        {
            if (root.TryGetProperty(name, out element) && element.ValueKind == JsonValueKind.Object)
                return true;
            errors.Add($"{name}: this section is missing");
            element = default;
            return false;
        }

        private static int? RequiredInt(JsonElement el, string name, List<string> errors)
        {
            if (el.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number)
                return (int)value.GetDouble();
            errors.Add($"{name}: missing or not a number");
            return null;
        }

        private static string? RequiredString(JsonElement el, string name, List<string> errors)
        {
            var value = OptionalString(el, name);
            if (string.IsNullOrWhiteSpace(value))
            {
                errors.Add($"{name}: missing or empty");
                return null;
            }
            return value;
        }

        private static string? RequiredEnum(JsonElement el, string name, string[] allowed, List<string> errors)
        {
            var value = OptionalString(el, name);
            if (value == null || !allowed.Contains(value))
            {
                errors.Add($"{name}: '{value}' is not one of {string.Join(", ", allowed)}");
                return null;
            }
            return value;
        }

        private static string? OptionalString(JsonElement el, string name) =>
            el.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
                ? value.GetString()
                : null;

        private static bool? OptionalBool(JsonElement el, string name) =>
            el.TryGetProperty(name, out var value) &&
            value.ValueKind is JsonValueKind.True or JsonValueKind.False
                ? value.GetBoolean()
                : null;

        private static IReadOnlyList<string> StringList(JsonElement el, string name) =>
            el.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array
                ? value.EnumerateArray()
                    .Where(v => v.ValueKind == JsonValueKind.String)
                    .Select(v => v.GetString()!)
                    .ToList()
                : Array.Empty<string>();

        private static double? Clamped(JsonElement el, string name, double min, double max,
            List<string> warnings)
        {
            if (!el.TryGetProperty(name, out var value) || value.ValueKind != JsonValueKind.Number)
                return null;
            var number = value.GetDouble();
            var clamped = Math.Clamp(number, min, max);
            if (clamped != number)
                warnings.Add($"{name}: {number} clamped to {clamped} (allowed {min} to {max})");
            return clamped;
        }
    }
}
