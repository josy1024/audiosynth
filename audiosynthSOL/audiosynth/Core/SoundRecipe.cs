using System.Collections.Generic;
using System.Text.Json;

namespace audiosynth.Core
{
    /// <summary>
    /// A Sound Recipe: a partial, explained, editable patch (docs/specs/sound-recipe.md).
    /// Missing sections mean "leave unchanged" — a recipe is never a complete preset.
    /// Notes are semitone offsets from the root (Q1), so transposing is one value.
    /// The raw JSON stays available for the resolver (P1.3) and apply path (P1.4).
    /// </summary>
    public sealed record SoundRecipe(
        int RecipeVersion,
        string Id,
        string Title,
        RecipeIntent Intent,
        RecipeExplanation Explanation,
        RecipeApply Apply,
        RecipeSafety? Safety,
        RecipeMusic? Music,
        RecipeLanes? Lanes,
        RecipeVoices? Voices,
        RecipeFx? Fx,
        RecipeMixer? Mixer,
        IReadOnlyList<string> Requires,
        JsonElement Raw);

    public sealed record RecipeIntent(string Prompt, string Audience, string Source, string? Language);
    public sealed record RecipeExplanation(string Summary, IReadOnlyList<string> Changes, IReadOnlyList<string> TryNext);
    public sealed record RecipeApply(string Mode, string StartAt, string? TargetSlot, IReadOnlyList<string> Preserve);
    public sealed record RecipeSafety(bool? KidsMode, double? MaxMasterDb, bool? ScaleLock);
    public sealed record RecipeMusic(double? Bpm, int? RootMidi, string? Scale, double? SwingPercent, string? SwingGrid = null);

    public sealed record RecipeStep(int? Note, double? Gate, bool Accent, bool Slide, double? Velocity);
    public sealed record RecipeStepLane(bool? Enabled, IReadOnlyList<RecipeStep> Steps);
    /// <param name="Kit">Suggested drum kit id (D21), e.g. "boom"; null keeps the current kit.</param>
    /// <param name="Drive">Drum DRIVE 0 – 1 (D126); null = clean.</param>
    /// <param name="OpenHat">Steps where the hat is open; null = the normal off-beats, all 0 = closed (#204).</param>
    public sealed record RecipeDrums(bool? Enabled, IReadOnlyList<double>? Kick, IReadOnlyList<double>? Snare,
        IReadOnlyList<double>? Hat, IReadOnlyList<double>? Clap, string? Kit = null,
        double? Drive = null, IReadOnlyList<double>? OpenHat = null);
    /// <param name="Sound">"pad" (default) or "epiano" (D87).</param>
    /// <param name="Rhythm">"held" (default), "charleston", "offbeats" or "quarters" (D88).</param>
    public sealed record RecipeChords(bool? Enabled, string? Mode, double? VolumeDb, string? Sound = null, string? Rhythm = null);
    public sealed record RecipeNoise(bool? Enabled, string? Type, double? Amount, double? FilterHz,
        double? Movement, double? VolumeDb);
    public sealed record RecipeLanes(RecipeStepLane? Bass, RecipeStepLane? High, RecipeDrums? Drums,
        RecipeChords? Chords, RecipeNoise? Noise, RecipeStepLane? BassB = null);

    public sealed record RecipeEnvelope(double? AttackMs, double? DecayMs, double? Sustain, double? ReleaseMs);
    public sealed record RecipeFm(double? Amount, double? Ratio);
    /// <param name="Rate">"1/4", "1/8" (default) or "1/16" (D130).</param>
    public sealed record RecipeWobble(double? Amount, string? Rate);
    public sealed record RecipeVox(double? Vowel, double? Vibrato, string? Harmony, double? Brightness);
    public sealed record RecipeVoice(string? Waveform, double? CutoffHz, double? Resonance, double? Drive,
        double? SubAmount, double? AccentAmount, double? SlideMs, double? FilterEnvAmount,
        RecipeEnvelope? Amp, RecipeEnvelope? FilterEnv, RecipeFm? Fm, RecipeVox? Vox, RecipeWobble? Wobble = null);
    public sealed record RecipeVoices(RecipeVoice? Bass, RecipeVoice? High);

    public sealed record RecipeFxBlock(bool? Enabled, double? Mix);
    public sealed record RecipeDelay(bool? Enabled, double? Mix, string? Time, double? Feedback);
    public sealed record RecipeReverb(bool? Enabled, double? Mix, double? Size);
    public sealed record RecipeFx(RecipeFxBlock? Chorus, RecipeDelay? Delay, RecipeReverb? Reverb);

    public sealed record RecipeMixer(double? BassDb, double? DrumsDb, double? ChordsDb,
        double? KeysDb, double? MicDb, double? MasterDb);

    /// <summary>Load outcome: either a recipe plus warnings (clamped/folded values),
    /// or plain-language errors. Structural problems reject, numbers clamp.</summary>
    public sealed record RecipeLoadResult(
        SoundRecipe? Recipe,
        IReadOnlyList<string> Warnings,
        IReadOnlyList<string> Errors)
    {
        public bool Success => Recipe != null && Errors.Count == 0;
    }
}
