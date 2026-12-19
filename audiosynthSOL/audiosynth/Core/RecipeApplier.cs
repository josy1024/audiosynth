using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>Pattern data a recipe wants applied, handed to the engine binding in P1.5.
    /// Patterns are not registry parameters; they travel with the plan, unchanged.</summary>
    public sealed record RecipePatternPlan(
        RecipeStepLane? Bass, RecipeStepLane? High, RecipeDrums? Drums,
        RecipeChords? Chords, int? RootMidi, string? Scale);

    /// <summary>What applying a resolved recipe will do, before anything changes.</summary>
    public sealed record RecipeApplyPlan(
        string RecipeId,
        IReadOnlyDictionary<string, double> ParameterChanges,
        RecipePatternPlan Patterns,
        double? MasterCeilingDb,
        bool StartAtNextBar,
        IReadOnlyList<string> Warnings);

    /// <summary>
    /// P1.4 apply path. Turns a resolved recipe into one command on the GrooveboxState
    /// (snapshot + exact undo via <see cref="CommandHistory"/>), never writes engine or UI
    /// directly. Recipe units map to registry units here, in one table, clamped to what the
    /// app knobs can actually do (BPM 60-200, resonance Q up to 14).
    /// Safety is a hard gate, not a UI promise: master volume is always preserved (D17),
    /// a kids recipe yields a master ceiling the engine binding must enforce, and scale
    /// lock was already folded by the loader. Preserve list wins over everything.
    /// Preview is A/B: snapshot, apply, revert exactly or commit as one undo step.
    /// </summary>
    public sealed class RecipeApplier
    {
        private readonly GrooveboxState state;
        private readonly CommandHistory history;
        private GrooveboxState? previewSnapshot;
        private RecipeApplyPlan? previewPlan;

        public RecipeApplier(GrooveboxState state, CommandHistory history)
        {
            this.state = state;
            this.history = history;
        }

        public bool PreviewActive => previewSnapshot != null;
        public RecipeApplyPlan? PreviewPlan => previewPlan;

        public RecipeApplyPlan Plan(ResolvedRecipe resolved)
        {
            var r = resolved.Effective;
            var changes = new Dictionary<string, double>(StringComparer.Ordinal);
            var warnings = new List<string>();

            void Set(string address, double value, double min, double max, string what)
            {
                var clamped = Math.Max(min, Math.Min(max, value));
                if (Math.Abs(clamped - value) > 0.0001)
                    warnings.Add($"{what} {value:0.##} is outside what the app can do, using {clamped:0.##}.");
                changes[address] = clamped;
            }

            if (r.Music?.Bpm is { } bpm) Set("transport.bpm", bpm, 60, 200, "BPM");
            if (r.Music?.SwingPercent is { } swing) Set("transport.swing", swing, 50, 75, "Swing %");

            var bass = r.Voices?.Bass;
            if (bass?.CutoffHz is { } cutoff) Set("bass.filter.cutoff", cutoff, 40, 5000, "Cutoff Hz");
            if (bass?.Resonance is { } res) Set("bass.filter.resonance", 0.5 + res * 13.5, 0.5, 14, "Resonance Q");
            if (bass?.Drive is { } drive) Set("bass.drive", drive * 100, 0, 100, "Drive %");
            if (bass?.AccentAmount is { } accent) Set("bass.accent", accent * 100, 0, 100, "Accent %");
            if (bass?.SlideMs is { } slide) Set("bass.slideMs", slide, 10, 200, "Slide ms");

            double DbToPercent(double db) => Math.Min(100, Math.Pow(10, db / 20.0) * 100);
            if (r.Mixer?.BassDb is { } bassDb) changes["mixer.bassVolume"] = DbToPercent(bassDb);
            if (r.Mixer?.DrumsDb is { } drumsDb) changes["mixer.drumsVolume"] = DbToPercent(drumsDb);
            if (r.Mixer?.ChordsDb is { } chordsDb) changes["mixer.chordsVolume"] = DbToPercent(chordsDb);
            if (r.Fx?.Chorus?.Enabled == true && r.Fx.Chorus.Mix is { } chorusMix)
                changes["fx.chorus.mix"] = Math.Max(0, Math.Min(100, chorusMix * 100));

            // D17 + preserve: master volume never comes from a recipe.
            changes.Remove("mixer.masterVolume");
            if (r.Mixer?.MasterDb != null)
                warnings.Add("Master volume stays as you set it (D17); the recipe's masterDb is ignored.");

            double? ceiling = null;
            if (r.Safety?.KidsMode == true)
                ceiling = Math.Min(-12, r.Safety.MaxMasterDb ?? -12);
            else if (r.Safety?.MaxMasterDb is { } cap)
                ceiling = cap;

            var patterns = new RecipePatternPlan(
                r.Lanes?.Bass, r.Lanes?.High, r.Lanes?.Drums, r.Lanes?.Chords,
                r.Music?.RootMidi, r.Music?.Scale);

            return new RecipeApplyPlan(
                r.Id, changes, patterns, ceiling,
                StartAtNextBar: !string.Equals(r.Apply.StartAt, "now", StringComparison.OrdinalIgnoreCase),
                warnings);
        }

        /// <summary>Apply for real: one command, one snapshot, exact undo.</summary>
        public RecipeApplyPlan Apply(ResolvedRecipe resolved)
        {
            if (PreviewActive) CommitPreview();
            var plan = Plan(resolved);
            history.Execute(new GrooveboxCommand(
                $"Recipe {plan.RecipeId}", CommandSource.Recipe, plan.ParameterChanges));
            return plan;
        }

        /// <summary>A/B preview: snapshot the real state, apply the recipe, keep the way back.</summary>
        public RecipeApplyPlan Preview(ResolvedRecipe resolved)
        {
            if (PreviewActive) RevertPreview();
            previewSnapshot = state.Snapshot();
            previewPlan = Plan(resolved);
            history.Execute(new GrooveboxCommand(
                $"Preview {previewPlan.RecipeId}", CommandSource.Recipe, previewPlan.ParameterChanges));
            return previewPlan;
        }

        /// <summary>Back to A: restore the exact pre-preview state as one undoable step.</summary>
        public void RevertPreview()
        {
            if (previewSnapshot == null) return;
            var restore = state.Registry.All.ToDictionary(
                d => d.Address, d => previewSnapshot.Get(d.Address), StringComparer.Ordinal);
            history.Execute(new GrooveboxCommand("Preview back", CommandSource.Recipe, restore));
            previewSnapshot = null;
            previewPlan = null;
        }

        /// <summary>Keep B: the preview command already is the single undo step.</summary>
        public void CommitPreview()
        {
            previewSnapshot = null;
            previewPlan = null;
        }
    }
}
