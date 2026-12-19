using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;

namespace audiosynth.Core.Recipes
{
    /// <summary>One message about a recipe: where (JSON path) and what, in plain words.</summary>
    public sealed record RecipeMessage(string Path, string Text)
    {
        public override string ToString() => string.IsNullOrEmpty(Path) ? Text : $"{Path}: {Text}";
    }

    /// <summary>Outcome of loading a recipe. <see cref="Recipe"/> is set only when there are no
    /// errors; warnings say what was corrected (clamped, shortened, folded into the scale).</summary>
    public sealed class RecipeLoadResult
    {
        internal RecipeLoadResult(SoundRecipe? recipe, IReadOnlyList<RecipeMessage> errors, IReadOnlyList<RecipeMessage> warnings)
        {
            Recipe = errors.Count == 0 ? recipe : null;
            Errors = errors;
            Warnings = warnings;
        }

        public SoundRecipe? Recipe { get; }
        public IReadOnlyList<RecipeMessage> Errors { get; }
        public IReadOnlyList<RecipeMessage> Warnings { get; }
        public bool IsValid => Recipe != null;
    }

    /// <summary>
    /// Loads and validates Sound Recipe v1 JSON (P1.1). Structure errors reject the recipe:
    /// broken JSON, unknown or missing fields, wrong types, unknown words in fixed lists, a lane
    /// without exactly 16 steps, a newer recipe version. Values that are only out of range are
    /// clamped with a warning, over-long texts and lists are shortened with a warning, and with
    /// <c>safety.scaleLock</c> notes outside <c>music.scale</c> are folded to the nearest scale
    /// note with a warning. A recipe is data only; nothing here touches files except reading
    /// the one file given to <see cref="LoadFile"/>.
    /// </summary>
    public static class RecipeLoader
    {
        /// <summary>Recipes are small; anything bigger is not a recipe.</summary>
        public const int MaxFileBytes = 256 * 1024;

        private static readonly Regex IdPattern = new("^[a-z0-9][a-z0-9-]{2,63}$", RegexOptions.CultureInvariant);
        private static readonly Regex LanguagePattern = new("^[a-z]{2}(-[A-Z]{2})?$", RegexOptions.CultureInvariant);

        private static readonly JsonSerializerOptions Options = new()
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            PropertyNameCaseInsensitive = false,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true,
            MaxDepth = 32,
            RespectNullableAnnotations = true,
        };

        public static RecipeLoadResult LoadFile(string path)
        {
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists)
                    return Fail($"The recipe file was not found: {info.Name}");
                if (info.Length > MaxFileBytes)
                    return Fail($"The file {info.Name} is too big for a recipe ({info.Length / 1024} KB, at most {MaxFileBytes / 1024} KB).");
                return Parse(File.ReadAllText(path));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                return Fail($"The recipe file could not be read: {ex.Message}");
            }
        }

        public static RecipeLoadResult Parse(string json)
        {
            if (string.IsNullOrWhiteSpace(json))
                return Fail("The recipe is empty.");
            if (json.Length > MaxFileBytes)
                return Fail($"The text is too big for a recipe (at most {MaxFileBytes / 1024} KB).");

            int? version;
            try
            {
                using var document = JsonDocument.Parse(json, new JsonDocumentOptions
                {
                    CommentHandling = JsonCommentHandling.Skip,
                    AllowTrailingCommas = true,
                    MaxDepth = 32,
                });
                if (document.RootElement.ValueKind != JsonValueKind.Object)
                    return Fail("A recipe must be a JSON object ({ ... }).");
                version = document.RootElement.TryGetProperty("recipeVersion", out var v) &&
                          v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var parsed) ? parsed : null;
            }
            catch (JsonException ex)
            {
                return Fail($"This is not valid JSON{LineHint(ex)}.");
            }

            // Check the version before the strict read, so a recipe from a newer app gets a clear
            // reason instead of "unknown field" for whatever that version added.
            if (version is int newer && newer > RecipeVocabulary.SupportedRecipeVersion)
                return Fail("recipeVersion",
                    $"This recipe was made for a newer AudioSynth (recipe version {newer}); this app reads version {RecipeVocabulary.SupportedRecipeVersion}.");

            SoundRecipe? recipe;
            try
            {
                recipe = JsonSerializer.Deserialize<SoundRecipe>(json, Options);
            }
            catch (JsonException ex)
            {
                return Fail(CleanPath(ex.Path), Describe(ex));
            }
            if (recipe == null)
                return Fail("The recipe is empty.");

            var check = new Checker();
            check.Validate(recipe);
            return new RecipeLoadResult(recipe, check.Errors, check.Warnings);
        }

        private static RecipeLoadResult Fail(string text) => Fail("", text);

        private static RecipeLoadResult Fail(string path, string text) =>
            new(null, new[] { new RecipeMessage(path, text) }, Array.Empty<RecipeMessage>());

        private static string LineHint(JsonException ex) =>
            ex.LineNumber is long line ? $" (line {line + 1}, position {(ex.BytePositionInLine ?? 0) + 1})" : "";

        private static string CleanPath(string? path) =>
            string.IsNullOrEmpty(path) || path == "$" ? "" : path.StartsWith("$.", StringComparison.Ordinal) ? path[2..] : path;

        /// <summary>Turns System.Text.Json's technical messages into plain words.</summary>
        private static string Describe(JsonException ex)
        {
            var message = ex.Message;
            var missing = Regex.Match(message, "missing required properties including: (.+?)\\.?$", RegexOptions.Multiline);
            if (missing.Success)
                return $"A required field is missing: {missing.Groups[1].Value.Trim()}.";
            var unknown = Regex.Match(message, "The JSON property '([^']+)' could not be mapped");
            if (unknown.Success)
                return $"Unknown field '{unknown.Groups[1].Value}'. Check the spelling; field names are case-sensitive.";
            if (message.Contains("null value", StringComparison.OrdinalIgnoreCase) ||
                message.Contains("null values", StringComparison.OrdinalIgnoreCase))
                return "This field must not be null.";
            if (message.Contains("could not be converted", StringComparison.Ordinal))
                return $"This value has the wrong type (for example text where a number belongs){LineHint(ex)}.";
            return $"The recipe could not be read{LineHint(ex)}.";
        }

        /// <summary>Semantic checks after the typed read: fixed word lists, counts, ranges, texts.</summary>
        private sealed class Checker
        {
            public List<RecipeMessage> Errors { get; } = new();
            public List<RecipeMessage> Warnings { get; } = new();

            public void Validate(SoundRecipe r)
            {
                if (r.RecipeVersion != RecipeVocabulary.SupportedRecipeVersion)
                    Error("recipeVersion", $"Unsupported recipe version {r.RecipeVersion}; this app reads version {RecipeVocabulary.SupportedRecipeVersion}.");

                if (!IdPattern.IsMatch(r.Id ?? ""))
                    Error("id", $"'{r.Id}' is not a valid id: 3–64 characters, lowercase letters, digits and '-', starting with a letter or digit.");

                r.Title = Text("title", r.Title, 80, required: true);
                ValidateIntent(r.Intent);
                ValidateExplanation(r.Explanation);
                ValidateApply(r.Apply);
                ValidateRequires(r);
                ValidateSafety(r.Safety);
                ValidateMusic(r.Music);
                ValidateLanes(r.Lanes);
                ValidateVoices(r.Voices);
                ValidateMixer(r.Mixer);
                ValidateFx(r.Fx);
                ValidateMeta(r.Meta);
                FoldIntoScale(r);
            }

            private void ValidateIntent(RecipeIntent i)
            {
                i.Prompt = Text("intent.prompt", i.Prompt, 500, required: true);
                OneOf("intent.audience", i.Audience, RecipeVocabulary.Audiences);
                OneOf("intent.source", i.Source, RecipeVocabulary.Sources);
                if (i.Language != null && !LanguagePattern.IsMatch(i.Language))
                {
                    Warning("intent.language", $"'{i.Language}' is not a language code like 'de' or 'de-AT'; it is ignored.");
                    i.Language = null;
                }
            }

            private void ValidateExplanation(RecipeExplanation e)
            {
                e.Summary = Text("explanation.summary", e.Summary, 240, required: true);
                e.Changes = TextList("explanation.changes", e.Changes, 8, 180);
                if (e.Changes.Count == 0)
                    Error("explanation.changes", "At least one change must be explained.");
                if (e.TryNext != null)
                    e.TryNext = TextList("explanation.tryNext", e.TryNext, 4, 120);
            }

            private void ValidateApply(RecipeApply a)
            {
                OneOf("apply.mode", a.Mode, RecipeVocabulary.ApplyModes);
                OneOf("apply.startAt", a.StartAt, RecipeVocabulary.StartAts);
                if (a.TargetSlot != null) OneOf("apply.targetSlot", a.TargetSlot, RecipeVocabulary.TargetSlots);
                if (a.Preserve != null)
                {
                    foreach (var item in a.Preserve) OneOf("apply.preserve", item, RecipeVocabulary.PreserveItems);
                    a.Preserve = Distinct("apply.preserve", a.Preserve);
                }
            }

            private void ValidateRequires(SoundRecipe r)
            {
                if (r.Requires == null) return;
                r.Requires = Distinct("requires", r.Requires);
                // Unknown building blocks are kept (the recipe stays as written, D9) and reported;
                // the resolver (P1.3) treats them as missing.
                foreach (var name in r.Requires.Where(n => !RecipeVocabulary.Capabilities.Contains(n)))
                    Warning("requires", $"Unknown building block '{name}'; this app does not know it.");
            }

            private void ValidateSafety(RecipeSafety? s)
            {
                if (s == null) return;
                s.MaxMasterDb = Range("safety.maxMasterDb", s.MaxMasterDb, -24, 0);
            }

            private void ValidateMusic(RecipeMusic? m)
            {
                if (m == null) return;
                m.Bpm = Range("music.bpm", m.Bpm, 40, 240);
                m.SwingPercent = Range("music.swingPercent", m.SwingPercent, 50, 75);
                if (m.RootMidi is int root && (root < 24 || root > 84))
                {
                    var clamped = Math.Clamp(root, 24, 84);
                    Warning("music.rootMidi", $"{root} is outside 24–84; using {clamped}.");
                    m.RootMidi = clamped;
                }
                if (m.Scale != null) OneOf("music.scale", m.Scale, Scales.Names.ToList());
            }

            private void ValidateLanes(RecipeLanes? l)
            {
                if (l == null) return;
                StepLane("lanes.bass", l.Bass);
                StepLane("lanes.high", l.High);
                if (l.Chords != null)
                {
                    if (l.Chords.Mode != null) OneOf("lanes.chords.mode", l.Chords.Mode, RecipeVocabulary.ChordModes);
                    l.Chords.VolumeDb = Range("lanes.chords.volumeDb", l.Chords.VolumeDb, -60, 6);
                }
                if (l.Drums != null)
                {
                    VelocityLane("lanes.drums.kick", l.Drums.Kick);
                    VelocityLane("lanes.drums.snare", l.Drums.Snare);
                    VelocityLane("lanes.drums.hat", l.Drums.Hat);
                    VelocityLane("lanes.drums.clap", l.Drums.Clap);
                }
                if (l.Noise != null)
                {
                    var n = l.Noise;
                    if (n.Type != null) OneOf("lanes.noise.type", n.Type, RecipeVocabulary.NoiseTypes);
                    n.Amount = Range("lanes.noise.amount", n.Amount, 0, 1);
                    n.FilterHz = Range("lanes.noise.filterHz", n.FilterHz, 80, 16000);
                    n.Movement = Range("lanes.noise.movement", n.Movement, 0, 1);
                    n.VolumeDb = Range("lanes.noise.volumeDb", n.VolumeDb, -60, 6);
                }
            }

            private void StepLane(string path, RecipeStepLane? lane)
            {
                if (lane == null) return;
                if (lane.Steps.Count != RecipeVocabulary.StepsPerLane)
                {
                    Error($"{path}.steps", $"A lane needs exactly {RecipeVocabulary.StepsPerLane} steps, this one has {lane.Steps.Count}.");
                    return;
                }
                for (var i = 0; i < lane.Steps.Count; i++)
                {
                    var step = lane.Steps[i];
                    if (step == null)
                    {
                        Error($"{path}.steps[{i}]", "A step must be an object like { \"note\": 0 }; use \"note\": null for a rest.");
                        continue;
                    }
                    var stepPath = $"{path}.steps[{i}]";
                    if (step.Note is int note && (note < -24 || note > 36))
                    {
                        var clamped = Math.Clamp(note, -24, 36);
                        Warning($"{stepPath}.note", $"{note} semitones is outside −24…+36; using {clamped}.");
                        step.Note = clamped;
                    }
                    step.Gate = Range($"{stepPath}.gate", step.Gate, 0.05, 0.95);
                    step.Velocity = Range($"{stepPath}.velocity", step.Velocity, 0, 1);
                }
            }

            private void VelocityLane(string path, List<double>? lane)
            {
                if (lane == null) return;
                if (lane.Count != RecipeVocabulary.StepsPerLane)
                {
                    Error(path, $"A drum lane needs exactly {RecipeVocabulary.StepsPerLane} values, this one has {lane.Count}.");
                    return;
                }
                for (var i = 0; i < lane.Count; i++)
                    lane[i] = Range($"{path}[{i}]", lane[i], 0, 1)!.Value;
            }

            private void ValidateVoices(RecipeVoices? v)
            {
                if (v == null) return;
                Voice("voices.bass", v.Bass);
                Voice("voices.high", v.High);
            }

            private void Voice(string path, RecipeVoice? v)
            {
                if (v == null) return;
                if (v.Waveform != null) OneOf($"{path}.waveform", v.Waveform, RecipeVocabulary.Waveforms);
                v.CutoffHz = Range($"{path}.cutoffHz", v.CutoffHz, 40, 18000);
                v.Resonance = Range($"{path}.resonance", v.Resonance, 0, 1);
                v.FilterEnvAmount = Range($"{path}.filterEnvAmount", v.FilterEnvAmount, -1, 1);
                Envelope($"{path}.filterEnv", v.FilterEnv);
                Envelope($"{path}.amp", v.Amp);
                v.Drive = Range($"{path}.drive", v.Drive, 0, 1);
                v.AccentAmount = Range($"{path}.accentAmount", v.AccentAmount, 0, 1);
                v.SlideMs = Range($"{path}.slideMs", v.SlideMs, 5, 500);
                v.SubAmount = Range($"{path}.subAmount", v.SubAmount, 0, 1);
                if (v.Fm != null)
                {
                    v.Fm.Ratio = Range($"{path}.fm.ratio", v.Fm.Ratio, 0.25, 16);
                    v.Fm.Amount = Range($"{path}.fm.amount", v.Fm.Amount, 0, 1);
                }
                if (v.Vox != null)
                {
                    v.Vox.Vowel = Range($"{path}.vox.vowel", v.Vox.Vowel, 0, 1);
                    v.Vox.Brightness = Range($"{path}.vox.brightness", v.Vox.Brightness, 0, 1);
                    v.Vox.Vibrato = Range($"{path}.vox.vibrato", v.Vox.Vibrato, 0, 1);
                    if (v.Vox.Harmony != null) OneOf($"{path}.vox.harmony", v.Vox.Harmony, RecipeVocabulary.VoxHarmonies);
                }
            }

            private void Envelope(string path, RecipeEnvelope? e)
            {
                if (e == null) return;
                e.AttackMs = Range($"{path}.attackMs", e.AttackMs, 0, 4000);
                e.DecayMs = Range($"{path}.decayMs", e.DecayMs, 0, 8000);
                e.Sustain = Range($"{path}.sustain", e.Sustain, 0, 1);
                e.ReleaseMs = Range($"{path}.releaseMs", e.ReleaseMs, 0, 8000);
            }

            private void ValidateMixer(RecipeMixer? m)
            {
                if (m == null) return;
                m.MasterDb = Range("mixer.masterDb", m.MasterDb, -60, 6);
                m.BassDb = Range("mixer.bassDb", m.BassDb, -60, 6);
                m.DrumsDb = Range("mixer.drumsDb", m.DrumsDb, -60, 6);
                m.ChordsDb = Range("mixer.chordsDb", m.ChordsDb, -60, 6);
                m.KeysDb = Range("mixer.keysDb", m.KeysDb, -60, 6);
                m.MicDb = Range("mixer.micDb", m.MicDb, -60, 6);
            }

            private void ValidateFx(RecipeFx? f)
            {
                if (f == null) return;
                if (f.Chorus != null) f.Chorus.Mix = Range("fx.chorus.mix", f.Chorus.Mix, 0, 1);
                if (f.Delay != null)
                {
                    f.Delay.Mix = Range("fx.delay.mix", f.Delay.Mix, 0, 1);
                    f.Delay.Feedback = Range("fx.delay.feedback", f.Delay.Feedback, 0, 1);
                    if (f.Delay.Time != null) OneOf("fx.delay.time", f.Delay.Time, RecipeVocabulary.DelayTimes);
                }
                if (f.Reverb != null)
                {
                    f.Reverb.Mix = Range("fx.reverb.mix", f.Reverb.Mix, 0, 1);
                    f.Reverb.Size = Range("fx.reverb.size", f.Reverb.Size, 0, 1);
                }
            }

            private void ValidateMeta(RecipeMeta? m)
            {
                if (m == null) return;
                m.Author = m.Author == null ? null : Text("meta.author", m.Author, 80, required: false);
                m.License = m.License == null ? null : Text("meta.license", m.License, 40, required: false);
                if (m.CreatedAt != null && !DateTimeOffset.TryParse(m.CreatedAt, CultureInfo.InvariantCulture, DateTimeStyles.None, out _))
                {
                    Warning("meta.createdAt", $"'{m.CreatedAt}' is not a date and time; it is ignored.");
                    m.CreatedAt = null;
                }
            }

            /// <summary>Scale lock (spec D6): with <c>safety.scaleLock</c> and a known scale, every
            /// bass and HIGH note outside the scale moves to the nearest scale note. Without a scale
            /// the lock cannot be checked here; that is reported and left to the resolver.</summary>
            private void FoldIntoScale(SoundRecipe r)
            {
                if (r.Safety?.ScaleLock != true) return;
                var scale = r.Music?.Scale;
                if (scale == null)
                {
                    Warning("safety.scaleLock", "The scale lock is on, but music.scale is missing, so the notes cannot be checked.");
                    return;
                }
                if (!Scales.IsKnown(scale)) return; // already an error from ValidateMusic
                FoldLane("lanes.bass", r.Lanes?.Bass, scale);
                FoldLane("lanes.high", r.Lanes?.High, scale);
            }

            private void FoldLane(string path, RecipeStepLane? lane, string scale)
            {
                if (lane == null || lane.Steps.Count != RecipeVocabulary.StepsPerLane) return;
                var moved = 0;
                foreach (var step in lane.Steps)
                {
                    if (step?.Note is not int note) continue;
                    var folded = Scales.Fold(scale, note);
                    if (folded == note) continue;
                    step.Note = Math.Clamp(folded, -24, 36);
                    moved++;
                }
                if (moved > 0)
                    Warning(path, $"{moved} note(s) moved into the scale '{scale}' (scale lock).");
            }

            // ---- helpers ------------------------------------------------------------

            private void OneOf(string path, string? value, IReadOnlyList<string> allowed)
            {
                if (value == null || !allowed.Contains(value))
                    Error(path, $"'{value}' is not allowed here. Use one of: {string.Join(", ", allowed)}.");
            }

            private double? Range(string path, double? value, double min, double max)
            {
                if (value is not double v) return null;
                if (double.IsNaN(v) || double.IsInfinity(v))
                {
                    Error(path, "Not a usable number.");
                    return null;
                }
                if (v >= min && v <= max) return v;
                var clamped = Math.Clamp(v, min, max);
                Warning(path, $"{Format(v)} is {(v < min ? "too low" : "too high")}; using {Format(clamped)} (allowed {Format(min)}…{Format(max)}).");
                return clamped;
            }

            private string Text(string path, string? value, int maxLength, bool required)
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    if (required) Error(path, "This text must not be empty.");
                    return value ?? "";
                }
                if (value.Length <= maxLength) return value;
                Warning(path, $"Text is longer than {maxLength} characters and was shortened.");
                return value[..maxLength];
            }

            private List<string> TextList(string path, List<string> values, int maxItems, int maxLength)
            {
                var kept = new List<string>();
                for (var i = 0; i < values.Count; i++)
                {
                    if (string.IsNullOrWhiteSpace(values[i]))
                    {
                        Warning($"{path}[{i}]", "Empty text removed.");
                        continue;
                    }
                    kept.Add(Text($"{path}[{i}]", values[i], maxLength, required: true));
                }
                if (kept.Count > maxItems)
                {
                    Warning(path, $"More than {maxItems} entries; only the first {maxItems} are kept.");
                    kept = kept.Take(maxItems).ToList();
                }
                return kept;
            }

            private List<string> Distinct(string path, List<string> values)
            {
                var distinct = values.Distinct(StringComparer.Ordinal).ToList();
                if (distinct.Count != values.Count)
                    Warning(path, "Duplicate entries removed.");
                return distinct;
            }

            private static string Format(double value) => value.ToString("0.###", CultureInfo.InvariantCulture);

            private void Error(string path, string text) => Errors.Add(new RecipeMessage(path, text));
            private void Warning(string path, string text) => Warnings.Add(new RecipeMessage(path, text));
        }
    }
}
