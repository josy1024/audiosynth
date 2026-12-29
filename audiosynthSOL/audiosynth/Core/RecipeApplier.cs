using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>Pattern data a recipe wants applied, handed to the engine binding in P1.5.
    /// Patterns are not registry parameters; they travel with the plan, unchanged.</summary>
    public sealed record RecipePatternPlan(
        RecipeStepLane? Bass, RecipeStepLane? High, RecipeDrums? Drums,
        RecipeChords? Chords, int? RootMidi, string? Scale, RecipeVoice? HighVoice = null,
        RecipeNoise? Noise = null, RecipeStepLane? BassB = null);

    /// <summary>What applying a resolved recipe will do, before anything changes.</summary>
    public sealed record RecipeApplyPlan(
        string RecipeId,
        IReadOnlyDictionary<string, double> ParameterChanges,
        RecipePatternPlan Patterns,
        bool StartAtNextBar,
        string Mode,
        IReadOnlyList<string> Warnings);

    /// <summary>
    /// P1.4 apply path. Turns a resolved recipe into values on the GrooveboxState through
    /// <see cref="ParameterWriter"/>, never writes engine or UI directly.
    /// Recipe units map to registry units here, in one table, clamped to what the app knobs can do (BPM 60-200, resonance Q up to 14).
    /// Safety is a hard gate, not a UI promise: master volume is always preserved (D17)
    /// and scale lock was already folded by the loader. Preserve list wins over everything.
    /// Preview is A/B: snapshot, apply, revert exactly or commit. Undo is <see cref="UndoHistory"/>.
    /// </summary>
    public sealed class RecipeApplier
    {
        private readonly GrooveboxState state;
        private readonly ParameterWriter writer;
        private GrooveboxState? previewSnapshot;
        private RecipeApplyPlan? previewPlan;

        public RecipeApplier(GrooveboxState state, ParameterWriter writer)
        {
            this.state = state;
            this.writer = writer;
        }

        public bool PreviewActive => previewSnapshot != null;

        /// <summary>Recipe waveform name to the bass oscillator; "vox" and "epiano" are HIGH tones, the bass uses a saw.</summary>
        public static WaveType? BassWaveform(string? name) => name?.ToLowerInvariant() switch
        {
            "saw" => WaveType.Saw,
            "square" => WaveType.Square,
            "sine" => WaveType.Sine,
            "triangle" => WaveType.Triangle,
            "fm" => WaveType.FM,
            "vox" or "epiano" => WaveType.Saw,
            _ => null,
        };

        /// <summary>Recipe chord mode to the "Chords:" list (same order as ChordProgressionType).</summary>
        public static int? ChordProgression(string? mode) => mode switch
        {
            "minorPad" => 0,
            "acidFifths" => 1,
            "deepSeventhPad" => 2,
            "octaveUnison" => 3,
            _ => null,
        };
        /// <summary>Recipe names to registry values (D87 – D89); null = unknown.</summary>
        public static int? ChordSoundOf(string? name) => name switch { "pad" => 0, "epiano" => 1, _ => null };
        public static int? ChordRhythmOf(string? name) => name switch
        {
            "held" => 0, "charleston" => 1, "offbeats" => 2, "quarters" => 3, _ => null,
        };
        public static int? WobbleRateOf(string? name) => name switch { "1/4" => 0, "1/8" => 1, "1/16" => 2, _ => null };
        public static int? SwingGrid(string? name) => name switch { "16th" => 0, "8th" => 1, _ => null };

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
            // D87 – D89: a style that says nothing gets the defaults, so jazz does not stay on in the next style.
            if (r.Music?.SwingPercent != null) changes[DefaultParameters.SwingGrid] = SwingGrid(r.Music.SwingGrid) ?? 0;
            if (r.Lanes != null)
            {
                changes[DefaultParameters.ChordsSound] = ChordSoundOf(r.Lanes.Chords?.Sound) ?? 0;
                changes[DefaultParameters.ChordsRhythm] = ChordRhythmOf(r.Lanes.Chords?.Rhythm) ?? 0;
            }

            var bass = r.Voices?.Bass;
            if (bass?.CutoffHz is { } cutoff) Set("bass.filter.cutoff", cutoff, 40, 5000, "Cutoff Hz");
            if (bass?.Resonance is { } res) Set("bass.filter.resonance", 0.5 + res * 13.5, 0.5, 14, "Resonance Q");
            if (bass?.Drive is { } drive) Set("bass.drive", drive * 100, 0, 100, "Drive %");
            if (bass?.AccentAmount is { } accent) Set("bass.accent", accent * 100, 0, 100, "Accent %");
            // METAL (D36): a bass with FM sets the knob and the ratio; a bass without FM turns METAL off.
            if (bass != null)
            {
                if (bass.Fm is { } fm)
                {
                    changes["bass.fm.amount"] = Math.Max(0, Math.Min(100, (fm.Amount ?? 0.5) * 100));
                    changes["bass.fm.ratio"] = Math.Max(0.5, Math.Min(12, fm.Ratio ?? MonoBassVoice.MetalDefaultRatio));
                }
                else changes["bass.fm.amount"] = 0;
                // WOBBLE (D130): the same, a style without it is still.
                changes[DefaultParameters.BassWobble] = Math.Clamp((bass.Wobble?.Amount ?? 0) * 100, 0, 100);
                changes[DefaultParameters.BassWobbleRate] = WobbleRateOf(bass.Wobble?.Rate) ?? 1;
            }
            // D84: a style brings its kit, so the kit plays as it was made.
            if (r.Lanes?.Drums != null)
            {
                changes[DefaultParameters.DrumTune] = 0;
                changes[DefaultParameters.DrumDecay] = 100;
                changes[DefaultParameters.DrumDrive] = (r.Lanes.Drums.Drive ?? 0) * 100; // D126
            }
            if (bass?.SlideMs is { } slide) Set("bass.slideMs", slide, 10, 200, "Slide ms");

            // The bass sound the style describes (josy 2026-12-20). Clamped silently to the box 1
            // knobs: a 1.2 s release becomes the knob's 0.8 s, the style still sounds long.
            void Fit(string address, double value, double min, double max) => changes[address] = Math.Max(min, Math.Min(max, value));
            if (BassWaveform(bass?.Waveform) is { } wave) changes[DefaultParameters.BassWaveform] = (double)wave;
            if (bass?.SubAmount is { } sub) Fit(DefaultParameters.BassSubMix, sub * 100, 0, 100);
            if (bass?.Amp is { } amp)
            {
                if (amp.AttackMs is { } a) Fit(DefaultParameters.BassAmpAttack, a / 1000, 0.002, 0.8);
                if (amp.DecayMs is { } d) Fit(DefaultParameters.BassAmpDecay, d / 1000, 0.02, 1.5);
                if (amp.Sustain is { } s) Fit(DefaultParameters.BassAmpSustain, s * 100, 0, 100);
                if (amp.ReleaseMs is { } rel) Fit(DefaultParameters.BassAmpRelease, rel / 1000, 0.02, 0.8);
            }
            if (bass?.FilterEnv is { } fe)
            {
                if (fe.AttackMs is { } a) Fit(DefaultParameters.BassFilterAttack, a / 1000, 0.002, 0.5);
                if (fe.DecayMs is { } d) Fit(DefaultParameters.BassFilterDecay, d / 1000, 0.02, 1.2);
                if (fe.Sustain is { } s) Fit(DefaultParameters.BassFilterSustain, s * 100, 0, 100);
            }
            if (bass?.FilterEnvAmount is { } envAmount) Fit(DefaultParameters.BassEnvDepth, envAmount * 6.5, -6.5, 6.5);
            if (r.Lanes?.Chords is { Enabled: true } chords && ChordProgression(chords.Mode) is { } prog)
                changes[DefaultParameters.ChordsProgression] = prog;

            double DbToPercent(double db) => Math.Min(100, Math.Pow(10, db / 20.0) * 100);
            if (r.Mixer?.BassDb is { } bassDb) changes["mixer.bassVolume"] = DbToPercent(bassDb);
            if (r.Mixer?.DrumsDb is { } drumsDb) changes["mixer.drumsVolume"] = DbToPercent(drumsDb);
            if (r.Mixer?.ChordsDb is { } chordsDb) changes["mixer.chordsVolume"] = DbToPercent(chordsDb);
            else if (r.Lanes?.Chords?.VolumeDb is { } laneDb) changes["mixer.chordsVolume"] = DbToPercent(laneDb);
            if (r.Fx?.Reverb?.Enabled == true && r.Fx.Reverb.Mix is { } reverbMix)
                changes["fx.reverb.amount"] = Math.Max(0, Math.Min(100, reverbMix * 100));
            // ROOM SIZE (D37) from the style's reverb size (0-1); a reverb without size = the standard room.
            if (r.Fx?.Reverb?.Enabled == true)
                changes["fx.reverb.size"] = Math.Max(0, Math.Min(100, (r.Fx.Reverb.Size ?? 0.5) * 100));
            // ECHO (D35): the recipe's delay mix maps onto the knob (0.45 wet = 100); a style
            // that turns its delay off turns ECHO off. The time travels in sixteenths.
            if (r.Fx?.Delay is { } delay)
            {
                if (delay.Enabled == true)
                {
                    changes["fx.delay.amount"] = Math.Max(0, Math.Min(100, (delay.Mix ?? 0.2) / Echo.MaxMix * 100));
                    changes["fx.delay.time"] = Echo.ParseTime(delay.Time);
                }
                else if (delay.Enabled == false) changes["fx.delay.amount"] = 0;
            }
            if (r.Fx?.Chorus?.Enabled == true)
            {
                if (r.Fx.Chorus.Mix is { } chorusMix) changes["fx.chorus.mix"] = Math.Max(0, Math.Min(100, chorusMix * 100));
            }
            // Off, or a whole style that says nothing: the chorus of the last style must not play on (#221).
            else if (r.Fx?.Chorus?.Enabled == false || r.Lanes?.Drums != null) changes["fx.chorus.mix"] = 0;

            // Noise lane (Phase 2.2, D29 type + amount): the recipe's bed maps to
            // registry parameters like every knob, clamped, undo/A/B exact.
            if (r.Lanes?.Noise is { } noise)
            {
                if (noise.Enabled == true && NoiseLane.TryParseType(noise.Type, out var noiseType))
                {
                    Set(DefaultParameters.NoiseAmount, (noise.Amount ?? 0.3) * 100, 0, 100, "Noise amount %");
                    changes[DefaultParameters.NoiseType] = (double)noiseType;
                    if (noise.FilterHz is { } filterHz) Set(DefaultParameters.NoiseFilterHz, filterHz, 60, 12000, "Noise filter Hz");
                    if (noise.Movement is { } movement) Set(DefaultParameters.NoiseMovement, movement * 100, 0, 100, "Noise movement %");
                    if (noise.VolumeDb is { } volumeDb) Set(DefaultParameters.NoiseVolumeDb, volumeDb, -60, 0, "Noise volume dB");
                }
                else
                {
                    // Disabled or unknown type (resolver already named it): lane off.
                    changes[DefaultParameters.NoiseAmount] = 0;
                    if (noise.Enabled == true)
                        warnings.Add($"Noise type '{noise.Type}' is unknown; the noise lane stays off.");
                }
            }
            // A whole style without a noise lane is quiet: the wind of the last style must not blow on (#179).
            else if (r.Lanes?.Drums != null) changes[DefaultParameters.NoiseAmount] = 0;

            // D17 + preserve: master volume never comes from a recipe.
            changes.Remove("mixer.masterVolume");
            if (r.Mixer?.MasterDb != null)
                warnings.Add("Master volume stays as you set it (D17); the recipe's masterDb is ignored.");

            // D43 (josy 2026-12-20): no recipe caps MASTER any more, kids or not; safety.maxMasterDb
            // is read but ignored. Only the MASTER knob sets the volume.

            var patterns = new RecipePatternPlan(
                r.Lanes?.Bass, r.Lanes?.High, r.Lanes?.Drums, r.Lanes?.Chords,
                r.Music?.RootMidi, r.Music?.Scale, r.Voices?.High, r.Lanes?.Noise, r.Lanes?.BassB);

            return new RecipeApplyPlan(
                r.Id, changes, patterns,
                StartAtNextBar: !string.Equals(r.Apply.StartAt, "immediate", StringComparison.OrdinalIgnoreCase),
                Mode: r.Apply.Mode,
                warnings);
        }

        /// <summary>Apply for real, without a preview.</summary>
        public RecipeApplyPlan Apply(ResolvedRecipe resolved)
        {
            if (resolved.Blocked)
                throw new InvalidOperationException($"Recipe {resolved.Effective.Id} is blocked for safety and must not apply.");
            if (PreviewActive) RevertPreview();
            var plan = Plan(resolved);
            writer.Apply(plan.ParameterChanges);
            state.Patterns = MergePatterns(state.Patterns, plan);
            return plan;
        }

        private static PatternState MergePatterns(PatternState current, RecipeApplyPlan plan)
        {
            var p = plan.Patterns;
            if (plan.Mode == "replaceAll")
                return new PatternState(p.Bass, p.High, p.Drums, p.Chords, p.RootMidi, p.Scale);
            // merge / replaceLane: present lanes replace, missing lanes stay (partial patch, D1)
            return new PatternState(
                p.Bass ?? current.Bass, p.High ?? current.High, p.Drums ?? current.Drums,
                p.Chords ?? current.Chords, p.RootMidi ?? current.RootMidi, p.Scale ?? current.Scale);
        }

        /// <summary>A/B preview: snapshot the real state, apply the recipe, keep the way back.</summary>
        public RecipeApplyPlan Preview(ResolvedRecipe resolved)
        {
            if (PreviewActive) RevertPreview();
            if (resolved.Blocked)
                throw new InvalidOperationException($"Recipe {resolved.Effective.Id} is blocked for safety and must not preview.");
            previewSnapshot = state.Snapshot();
            previewPlan = Plan(resolved);
            writer.Apply(previewPlan.ParameterChanges);
            state.Patterns = MergePatterns(state.Patterns, previewPlan);
            return previewPlan;
        }

        /// <summary>Back to A: restore the exact pre-preview state.</summary>
        public void RevertPreview()
        {
            if (previewSnapshot == null) return;
            // Only the addresses the preview changed; hand turns during preview survive.
            var restore = previewPlan!.ParameterChanges.Keys.ToDictionary(
                a => a, a => previewSnapshot.Get(a), StringComparer.Ordinal);
            writer.Apply(restore);
            state.Patterns = previewSnapshot.Patterns;
            previewSnapshot = null;
            previewPlan = null;
        }

        /// <summary>Keep B: the style's values once more, then the way back is gone.</summary>
        public void CommitPreview()
        {
            if (previewSnapshot == null || previewPlan == null) return;
            writer.Apply(previewPlan.ParameterChanges);
            state.Patterns = MergePatterns(previewSnapshot.Patterns, previewPlan);
            previewSnapshot = null;
            previewPlan = null;
        }
    }
}
