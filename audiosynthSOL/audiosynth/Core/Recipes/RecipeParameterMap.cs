using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace audiosynth.Core.Recipes
{
    /// <summary>How a recipe value becomes a registry value (spec D5).</summary>
    public enum RecipeConversion
    {
        /// <summary>Same unit on both sides (BPM, %, Hz, ms).</summary>
        Same,
        /// <summary>Recipe 0–1 → linear over the registry range (knob position).</summary>
        UnitToRange,
        /// <summary>Recipe 0–1 → 0–100 %.</summary>
        UnitToPercent,
        /// <summary>Recipe dB → volume %, the app's gain is %/100: % = 100 · 10^(dB/20).</summary>
        DbToPercent,
    }

    /// <summary>One row of the mapping table: recipe field → registry address.</summary>
    public sealed record RecipeMapping(
        string RecipePath,
        string Address,
        RecipeConversion Conversion,
        Func<SoundRecipe, double?> Read);

    /// <summary>The registry values a recipe asks for, plus what could not be mapped yet.</summary>
    public sealed class MappedRecipe
    {
        public Dictionary<string, double> Values { get; } = new(StringComparer.Ordinal);
        /// <summary>Values that had to be moved into the app's range, or were skipped on purpose.</summary>
        public List<RecipeMessage> Notes { get; } = new();
        /// <summary>Recipe fields that are set but have no registry address yet (lanes, envelopes,
        /// waveform, missing building blocks). P1.4a and the phase-2 enablers add them.</summary>
        public List<string> Unmapped { get; } = new();
    }

    /// <summary>
    /// The mapping table between Sound Recipe units and registry addresses. Pure and
    /// testable without audio or UI; the apply path (P1.4) turns <see cref="MappedRecipe.Values"/>
    /// into one command.
    /// <para>Master volume is preserved (decided 2026-12-19): a recipe never changes
    /// <c>mixer.masterVolume</c>. <c>mixer.masterDb</c> is only mapped when the recipe leaves
    /// <c>masterVolume</c> out of <c>apply.preserve</c>.</para>
    /// <para>Chords volume: <c>mixer.chordsDb</c> wins over <c>lanes.chords.volumeDb</c>; the lane
    /// value is used when the mixer value is missing.</para>
    /// </summary>
    public static class RecipeParameterMap
    {
        public static IReadOnlyList<RecipeMapping> Table { get; } = new RecipeMapping[]
        {
            new("music.bpm", DefaultParameters.Bpm, RecipeConversion.Same, r => r.Music?.Bpm),
            new("music.swingPercent", DefaultParameters.Swing, RecipeConversion.Same, r => r.Music?.SwingPercent),
            new("voices.bass.cutoffHz", DefaultParameters.BassCutoff, RecipeConversion.Same, r => r.Voices?.Bass?.CutoffHz),
            new("voices.bass.resonance", DefaultParameters.BassResonance, RecipeConversion.UnitToRange, r => r.Voices?.Bass?.Resonance),
            new("voices.bass.drive", DefaultParameters.BassDrive, RecipeConversion.UnitToPercent, r => r.Voices?.Bass?.Drive),
            new("voices.bass.accentAmount", DefaultParameters.BassAccent, RecipeConversion.UnitToPercent, r => r.Voices?.Bass?.AccentAmount),
            new("voices.bass.slideMs", DefaultParameters.BassSlideMs, RecipeConversion.Same, r => r.Voices?.Bass?.SlideMs),
            new("mixer.bassDb", DefaultParameters.BassVolume, RecipeConversion.DbToPercent, r => r.Mixer?.BassDb),
            new("mixer.drumsDb", DefaultParameters.DrumsVolume, RecipeConversion.DbToPercent, r => r.Mixer?.DrumsDb),
            new("mixer.chordsDb", DefaultParameters.ChordsVolume, RecipeConversion.DbToPercent, r => r.Mixer?.ChordsDb),
            new("lanes.chords.volumeDb", DefaultParameters.ChordsVolume, RecipeConversion.DbToPercent, r => r.Lanes?.Chords?.VolumeDb),
            new("fx.chorus.mix", DefaultParameters.ChorusMix, RecipeConversion.UnitToPercent, r => r.Fx?.Chorus?.Mix),
            new("mixer.masterDb", DefaultParameters.MasterVolume, RecipeConversion.DbToPercent, r => r.Mixer?.MasterDb),
        };

        /// <summary>Recipe fields that exist in the schema but have no registry address yet.</summary>
        private static readonly (string Path, Func<SoundRecipe, bool> IsSet)[] NotYetMapped =
        {
            ("music.rootMidi", r => r.Music?.RootMidi != null),
            ("music.scale", r => r.Music?.Scale != null),
            ("lanes.bass", r => r.Lanes?.Bass != null),
            ("lanes.high", r => r.Lanes?.High != null),
            ("lanes.drums", r => r.Lanes?.Drums != null),
            ("lanes.noise", r => r.Lanes?.Noise != null),
            ("lanes.chords.mode", r => r.Lanes?.Chords?.Mode != null),
            ("lanes.chords.enabled", r => r.Lanes?.Chords?.Enabled != null),
            ("voices.bass.waveform", r => r.Voices?.Bass?.Waveform != null),
            ("voices.bass.filterEnvAmount", r => r.Voices?.Bass?.FilterEnvAmount != null),
            ("voices.bass.filterEnv", r => r.Voices?.Bass?.FilterEnv != null),
            ("voices.bass.amp", r => r.Voices?.Bass?.Amp != null),
            ("voices.bass.subAmount", r => r.Voices?.Bass?.SubAmount != null),
            ("voices.bass.fm", r => r.Voices?.Bass?.Fm != null),
            ("voices.bass.vox", r => r.Voices?.Bass?.Vox != null),
            ("voices.high", r => r.Voices?.High != null),
            ("mixer.keysDb", r => r.Mixer?.KeysDb != null),
            ("mixer.micDb", r => r.Mixer?.MicDb != null),
            ("fx.chorus.enabled", r => r.Fx?.Chorus?.Enabled != null),
            ("fx.delay", r => r.Fx?.Delay != null),
            ("fx.reverb", r => r.Fx?.Reverb != null),
        };

        public static MappedRecipe Map(SoundRecipe recipe, ParameterRegistry registry)
        {
            var result = new MappedRecipe();
            var masterPreserved = recipe.Apply.Preserve?.Contains("masterVolume") == true;

            foreach (var row in Table)
            {
                if (row.Read(recipe) is not double raw) continue;
                if (!registry.Contains(row.Address)) continue;

                if (row.Address == DefaultParameters.MasterVolume && masterPreserved)
                {
                    result.Notes.Add(new RecipeMessage(row.RecipePath,
                        "Master volume is preserved; the recipe does not change it."));
                    continue;
                }
                if (row.RecipePath == "lanes.chords.volumeDb" && recipe.Mixer?.ChordsDb != null)
                {
                    if (Math.Abs(recipe.Mixer.ChordsDb.Value - raw) > 0.001)
                        result.Notes.Add(new RecipeMessage(row.RecipePath,
                            $"mixer.chordsDb ({Format(recipe.Mixer.ChordsDb.Value)} dB) is used instead of {Format(raw)} dB."));
                    continue;
                }

                var definition = registry.Get(row.Address);
                var value = Convert(row.Conversion, raw, definition);
                var clamped = definition.Clamp(value);
                if (Math.Abs(clamped - value) > 1e-9)
                    result.Notes.Add(new RecipeMessage(row.RecipePath,
                        $"{Format(value)} {definition.Unit} is outside what the app can do ({Format(definition.Minimum)}–{Format(definition.Maximum)} {definition.Unit}); using {Format(clamped)}."));
                result.Values[row.Address] = clamped;
            }

            foreach (var (path, isSet) in NotYetMapped)
            {
                if (isSet(recipe)) result.Unmapped.Add(path);
            }
            return result;
        }

        public static double Convert(RecipeConversion conversion, double raw, ParameterDefinition definition) =>
            conversion switch
            {
                RecipeConversion.Same => raw,
                RecipeConversion.UnitToRange => definition.Minimum + Math.Clamp(raw, 0, 1) * (definition.Maximum - definition.Minimum),
                RecipeConversion.UnitToPercent => Math.Clamp(raw, 0, 1) * 100.0,
                RecipeConversion.DbToPercent => DbToPercent(raw),
                _ => throw new ArgumentOutOfRangeException(nameof(conversion)),
            };

        /// <summary>dB → volume %. 0 dB = 100 %, −6 dB ≈ 50 %, −12 dB ≈ 25 %, −60 dB and below = 0 %.</summary>
        public static double DbToPercent(double db) => db <= -60 ? 0 : 100.0 * Math.Pow(10, db / 20.0);

        /// <summary>Volume % → dB; 0 % is −∞, reported as −60 dB.</summary>
        public static double PercentToDb(double percent) => percent <= 0.1 ? -60 : 20.0 * Math.Log10(percent / 100.0);

        private static string Format(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);
    }
}
