using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace audiosynth.Core.Recipes
{
    // C# model of recipes/sound-recipe.schema.json (Sound Recipe v1).
    // A recipe is a partial patch: every section except the required ones may be missing,
    // and a missing section means "leave unchanged" (spec D1). Enum-like fields stay strings
    // so the wire names ("1/16", "text-ai", "majorPentatonic") are kept exactly; RecipeLoader
    // checks them against RecipeVocabulary. Load recipes only through RecipeLoader.

    public sealed class SoundRecipe
    {
        [JsonRequired] public int RecipeVersion { get; set; }
        [JsonRequired] public string Id { get; set; } = "";
        [JsonRequired] public string Title { get; set; } = "";
        [JsonRequired] public RecipeIntent Intent { get; set; } = new();
        [JsonRequired] public RecipeExplanation Explanation { get; set; } = new();
        [JsonRequired] public RecipeApply Apply { get; set; } = new();
        public List<string>? Requires { get; set; }
        public RecipeSafety? Safety { get; set; }
        public RecipeMusic? Music { get; set; }
        public RecipeLanes? Lanes { get; set; }
        public RecipeVoices? Voices { get; set; }
        public RecipeMixer? Mixer { get; set; }
        public RecipeFx? Fx { get; set; }
        public RecipeMeta? Meta { get; set; }
    }

    public sealed class RecipeIntent
    {
        [JsonRequired] public string Prompt { get; set; } = "";
        public string? Language { get; set; }
        [JsonRequired] public string Audience { get; set; } = "";
        [JsonRequired] public string Source { get; set; } = "";
    }

    public sealed class RecipeExplanation
    {
        [JsonRequired] public string Summary { get; set; } = "";
        [JsonRequired] public List<string> Changes { get; set; } = new();
        public List<string>? TryNext { get; set; }
    }

    public sealed class RecipeApply
    {
        [JsonRequired] public string Mode { get; set; } = "";
        [JsonRequired] public string StartAt { get; set; } = "";
        public string? TargetSlot { get; set; }
        public List<string>? Preserve { get; set; }
    }

    public sealed class RecipeSafety
    {
        public bool? KidsMode { get; set; }
        public double? MaxMasterDb { get; set; }
        public bool? ScaleLock { get; set; }
    }

    public sealed class RecipeMusic
    {
        public double? Bpm { get; set; }
        public double? SwingPercent { get; set; }
        public int? RootMidi { get; set; }
        public string? Scale { get; set; }
    }

    public sealed class RecipeLanes
    {
        public RecipeStepLane? Bass { get; set; }
        public RecipeStepLane? High { get; set; }
        public RecipeChordsLane? Chords { get; set; }
        public RecipeDrumsLane? Drums { get; set; }
        public RecipeNoiseLane? Noise { get; set; }
    }

    public sealed class RecipeStepLane
    {
        public bool? Enabled { get; set; }
        [JsonRequired] public List<RecipeStep> Steps { get; set; } = new();
    }

    /// <summary>One step. <see cref="Note"/> is a semitone offset from <c>music.rootMidi</c>,
    /// <c>null</c> is a rest (spec D4). The field itself is required.</summary>
    public sealed class RecipeStep
    {
        [JsonRequired] public int? Note { get; set; }
        public double? Gate { get; set; }
        public bool? Accent { get; set; }
        public bool? Slide { get; set; }
        public double? Velocity { get; set; }
    }

    public sealed class RecipeChordsLane
    {
        public bool? Enabled { get; set; }
        public string? Mode { get; set; }
        public double? VolumeDb { get; set; }
    }

    /// <summary>Drum lanes are 16 velocities each (0 = off).</summary>
    public sealed class RecipeDrumsLane
    {
        public bool? Enabled { get; set; }
        public List<double>? Kick { get; set; }
        public List<double>? Snare { get; set; }
        public List<double>? Hat { get; set; }
        public List<double>? Clap { get; set; }
    }

    public sealed class RecipeNoiseLane
    {
        public bool? Enabled { get; set; }
        public string? Type { get; set; }
        public double? Amount { get; set; }
        public double? FilterHz { get; set; }
        public double? Movement { get; set; }
        public double? VolumeDb { get; set; }
    }

    public sealed class RecipeVoices
    {
        public RecipeVoice? Bass { get; set; }
        public RecipeVoice? High { get; set; }
    }

    public sealed class RecipeVoice
    {
        public string? Waveform { get; set; }
        public double? CutoffHz { get; set; }
        public double? Resonance { get; set; }
        public double? FilterEnvAmount { get; set; }
        public RecipeEnvelope? FilterEnv { get; set; }
        public RecipeEnvelope? Amp { get; set; }
        public double? Drive { get; set; }
        public double? AccentAmount { get; set; }
        public double? SlideMs { get; set; }
        public double? SubAmount { get; set; }
        public RecipeFm? Fm { get; set; }
        public RecipeVox? Vox { get; set; }
    }

    public sealed class RecipeEnvelope
    {
        public double? AttackMs { get; set; }
        public double? DecayMs { get; set; }
        public double? Sustain { get; set; }
        public double? ReleaseMs { get; set; }
    }

    public sealed class RecipeFm
    {
        public double? Ratio { get; set; }
        public double? Amount { get; set; }
    }

    public sealed class RecipeVox
    {
        public double? Vowel { get; set; }
        public double? Brightness { get; set; }
        public double? Vibrato { get; set; }
        public string? Harmony { get; set; }
    }

    public sealed class RecipeMixer
    {
        public double? MasterDb { get; set; }
        public double? BassDb { get; set; }
        public double? DrumsDb { get; set; }
        public double? ChordsDb { get; set; }
        public double? KeysDb { get; set; }
        public double? MicDb { get; set; }
    }

    public sealed class RecipeFx
    {
        public RecipeFxBlock? Chorus { get; set; }
        public RecipeDelay? Delay { get; set; }
        public RecipeReverb? Reverb { get; set; }
    }

    public sealed class RecipeFxBlock
    {
        public bool? Enabled { get; set; }
        public double? Mix { get; set; }
    }

    public sealed class RecipeDelay
    {
        public bool? Enabled { get; set; }
        public double? Mix { get; set; }
        public string? Time { get; set; }
        public double? Feedback { get; set; }
    }

    public sealed class RecipeReverb
    {
        public bool? Enabled { get; set; }
        public double? Mix { get; set; }
        public double? Size { get; set; }
    }

    public sealed class RecipeMeta
    {
        public string? Author { get; set; }
        public string? CreatedAt { get; set; }
        public string? License { get; set; }
    }

    /// <summary>The allowed wire values, taken from the schema enums.</summary>
    public static class RecipeVocabulary
    {
        public const int SupportedRecipeVersion = 1;
        public const int StepsPerLane = 16;

        public static readonly IReadOnlyList<string> Audiences = new[] { "kids", "beginner", "pro" };
        public static readonly IReadOnlyList<string> Sources = new[] { "style", "text-ai", "voice", "mcp", "manual", "import" };
        public static readonly IReadOnlyList<string> ApplyModes = new[] { "merge", "replaceLane", "replaceAll" };
        public static readonly IReadOnlyList<string> StartAts = new[] { "nextBar", "immediate" };
        public static readonly IReadOnlyList<string> TargetSlots = new[] { "current", "A", "B", "C", "D" };
        public static readonly IReadOnlyList<string> PreserveItems = new[] { "micLoop", "masterVolume", "audioDevice", "userPresets" };
        public static readonly IReadOnlyList<string> Capabilities = new[]
        {
            "acidCore", "noteLoop", "micLoop", "highVox", "drums", "chords",
            "noise", "fmMetal", "chorus", "delay", "reverb", "midiIn",
        };
        public static readonly IReadOnlyList<string> Waveforms = new[] { "sine", "triangle", "saw", "square", "fm", "vox" };
        public static readonly IReadOnlyList<string> ChordModes = new[] { "minorPad", "acidFifths", "deepSeventhPad", "octaveUnison" };
        public static readonly IReadOnlyList<string> NoiseTypes = new[] { "wind", "rain", "metal", "air" };
        public static readonly IReadOnlyList<string> DelayTimes = new[] { "1/16", "1/8", "3/16", "1/4", "3/8", "1/2" };
        public static readonly IReadOnlyList<string> VoxHarmonies = new[] { "unison", "third", "fifth", "triad" };
    }
}
