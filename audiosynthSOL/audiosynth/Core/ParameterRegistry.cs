using System;
using System.Collections.Generic;

namespace audiosynth.Core
{
    /// <summary>Building blocks the app can actually do today. The recipe resolver (P1.3)
    /// checks a recipe's <c>requires</c> against this set; missing ones get fallbacks, never silence.</summary>
    public enum Capability
    {
        AcidCore,
        NoteLoop,
        MicLoop,
        Drums,
        Chords,
        Chorus,
        Reverb,
        HighVox,
        Delay,
        FmMetal,
        Noise,
    }

    public static class AppCapabilities
    {
        public static IReadOnlySet<Capability> Current { get; } = new HashSet<Capability>
        {
            Capability.AcidCore, Capability.NoteLoop, Capability.MicLoop,
            Capability.Drums, Capability.Chords, Capability.Chorus, Capability.Reverb, Capability.HighVox, Capability.Noise,
            Capability.Delay, Capability.FmMetal,
        };

        /// <summary>Current capabilities as wire names, for the recipe resolver.</summary>
        public static IReadOnlySet<string> WireNames { get; } =
            new HashSet<string>(System.Linq.Enumerable.Select(Current, WireName));

        /// <summary>Wire names as used in recipe JSON (<c>requires</c>).</summary>
        public static string WireName(Capability capability) => capability switch
        {
            Capability.AcidCore => "acidCore",
            Capability.NoteLoop => "noteLoop",
            Capability.MicLoop => "micLoop",
            Capability.Drums => "drums",
            Capability.Chords => "chords",
            Capability.Chorus => "chorus",
            Capability.Reverb => "reverb",
            Capability.HighVox => "highVox",
            Capability.Delay => "delay",
            Capability.FmMetal => "fmMetal",
            Capability.Noise => "noise",
            _ => throw new ArgumentOutOfRangeException(nameof(capability)),
        };
    }

    /// <summary>One addressable parameter. The address is stable forever: recipes, presets,
    /// undo, mutate and later MIDI/voice/AI/MCP all speak these addresses, never UI controls.
    /// <paramref name="PresetField"/> is its field in the save file (<see cref="GrooveboxPreset"/>):
    /// the save file is clamped from this range and default (#92).</summary>
    public sealed record ParameterDefinition(
        string Address,
        double Minimum,
        double Maximum,
        double Default,
        string Unit,
        string PlainName,
        string TechnicalName,
        Capability Capability,
        bool SafetyRelevant = false,
        string? PresetField = null)
    {
        public double Clamp(double value) => Math.Clamp(value, Minimum, Maximum);
    }

    /// <summary>The parameter registry: every knob that Phase 1 touches, with range, default,
    /// unit, a plain name for kids and a technical name for beginners. Duplicate addresses are a bug.</summary>
    public sealed class ParameterRegistry
    {
        private readonly Dictionary<string, ParameterDefinition> byAddress = new(StringComparer.Ordinal);
        private readonly List<ParameterDefinition> ordered = new();

        public IReadOnlyList<ParameterDefinition> All => ordered;

        public ParameterRegistry Register(ParameterDefinition definition)
        {
            if (byAddress.ContainsKey(definition.Address))
                throw new InvalidOperationException($"Duplicate parameter address: {definition.Address}");
            if (definition.Minimum > definition.Maximum ||
                definition.Default < definition.Minimum || definition.Default > definition.Maximum)
                throw new ArgumentException($"Invalid range/default for {definition.Address}");
            byAddress.Add(definition.Address, definition);
            ordered.Add(definition);
            return this;
        }

        public ParameterDefinition Get(string address) =>
            byAddress.TryGetValue(address, out var definition)
                ? definition
                : throw new KeyNotFoundException($"Unknown parameter address: {address}");

        public bool Contains(string address) => byAddress.ContainsKey(address);
    }

    /// <summary>The parameters Phase 1 needs. Ranges/defaults mirror the existing knobs and
    /// preset defaults, so binding a knob here changes no audible behaviour.</summary>
    public static class DefaultParameters
    {
        public const string Bpm = "transport.bpm";
        public const string Swing = "transport.swing";
        /// <summary>0 = SWING moves the 16ths, 1 = the 8ths (jazz, D89).</summary>
        public const string SwingGrid = "transport.swingGrid";
        public const string BassCutoff = "bass.filter.cutoff";
        public const string BassResonance = "bass.filter.resonance";
        public const string BassDrive = "bass.drive";
        public const string BassAccent = "bass.accent";
        public const string BassSlideMs = "bass.slideMs";
        public const string BassVolume = "mixer.bassVolume";
        public const string DrumsVolume = "mixer.drumsVolume";
        public const string ChordsVolume = "mixer.chordsVolume";
        /// <summary>TUNE and DECAY for the whole drum kit (D84).</summary>
        public const string DrumTune = "drums.tune";
        public const string DrumDecay = "drums.decay";
        public const string DrumDrive = "drums.drive";
        public const string ChorusMix = "fx.chorus.mix";
        public const string ReverbAmount = "fx.reverb.amount";
        /// <summary>ROOM details (D37).</summary>
        public const string ReverbSize = "fx.reverb.size";
        public const string ReverbDecay = "fx.reverb.decay";
        public const string ReverbPredelay = "fx.reverb.predelay";
        public const string DelayAmount = "fx.delay.amount";
        /// <summary>METAL knob 0-100 (D36) and the FM ratio from the style.</summary>
        public const string BassMetal = "bass.fm.amount";
        public const string BassMetalRatio = "bass.fm.ratio";
        /// <summary>WOBBLE (D130): LFO on CUTOFF, strength and speed (0 = 1/4, 1 = 1/8, 2 = 1/16).</summary>
        public const string BassWobble = "bass.wobble.amount";
        public const string BassWobbleRate = "bass.wobble.rate";
        /// <summary>Echo time in sixteenths (3 = 3/16, D35).</summary>
        public const string DelayTime = "fx.delay.time";
        public const string NoiseAmount = "fx.noise.amount";
        public const string NoiseType = "fx.noise.type";
        public const string NoiseFilterHz = "fx.noise.filterHz";
        public const string NoiseMovement = "fx.noise.movement";
        public const string NoiseVolumeDb = "fx.noise.volumeDb";
        public const string MasterVolume = "mixer.masterVolume";

        // Bass sound a style describes (josy 2026-12-20): ranges are the box 1 knobs, times in seconds.
        public const string BassWaveform = "bass.waveform";          // (int)WaveType
        public const string BassSubMix = "bass.sub.mix";
        public const string BassAmpAttack = "bass.amp.attack";
        public const string BassAmpDecay = "bass.amp.decay";
        public const string BassAmpSustain = "bass.amp.sustain";
        public const string BassAmpRelease = "bass.amp.release";
        public const string BassFilterAttack = "bass.filterEnv.attack";
        public const string BassFilterDecay = "bass.filterEnv.decay";
        public const string BassFilterSustain = "bass.filterEnv.sustain";
        public const string BassEnvDepth = "bass.filterEnv.amount";
        public const string ChordsProgression = "chords.progression";  // (int)ChordProgressionType
        public const string ChordsSound = "chords.sound";    // (int)ChordSound, D87
        public const string ChordsRhythm = "chords.rhythm";  // (int)ChordRhythm, D88

        // Knobs that were saved by hand until #153; styles do not set them.
        public const string BassSubPitch = "bass.sub.pitch";
        public const string BassSub2Mix = "bass.sub2.mix";
        public const string BassSub2Pitch = "bass.sub2.pitch";
        public const string KeysVolume = "mixer.keysVolume";
        public const string KickVolume = "drums.kick.volume";
        public const string SnareVolume = "drums.snare.volume";
        public const string HatVolume = "drums.hat.volume";
        public const string ClapVolume = "drums.clap.volume";
        public const string DrumsNatural = "drums.natural";
        public const string HighVolume = "mixer.highVolume";

        public static ParameterRegistry CreateRegistry() => new ParameterRegistry()
            .Register(new(Bpm, 60, 200, 125, "BPM", "Tempo", "Tempo (BPM)", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Bpm)))
            .Register(new(Swing, 50, 75, 50, "%", "Wippen", "Swing", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Swing)))
            .Register(new(SwingGrid, 0, 1, 0, "type", "Wippen in Achteln", "Swing grid (16ths / 8ths)", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.SwingGrid)))
            .Register(new(BassCutoff, 40, 5000, 1200, "Hz", "Hell oder dunkel", "Filter cutoff", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Cutoff)))
            .Register(new(BassResonance, 0.5, 14, 1.0, "Q", "Pfeifen", "Filter resonance", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Resonance)))
            .Register(new(BassDrive, 0, 100, 0, "%", "Kratzen", "Drive", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Drive)))
            .Register(new(BassAccent, 0, 100, 50, "%", "Betonen", "Accent amount", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.AccentAmount)))
            .Register(new(BassSlideMs, 10, 200, 60, "ms", "Gleiten", "Slide time", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.SlideTimeMs)))
            .Register(new(BassVolume, 0, 100, 100, "%", "Bass laut", "Bass volume", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.SeqVol)))
            .Register(new(DrumsVolume, 0, 100, 80, "%", "Trommeln laut", "Drums volume", Capability.Drums, PresetField: nameof(GrooveboxPreset.DrumMasterVol)))
            .Register(new(DrumTune, -12, 12, 0, "st", "Trommeln hoch oder tief", "Drum kit tune", Capability.Drums, PresetField: nameof(GrooveboxPreset.DrumTune)))
            .Register(new(DrumDecay, 25, 175, 100, "%", "Trommeln kurz oder lang", "Drum kit decay", Capability.Drums, PresetField: nameof(GrooveboxPreset.DrumDecay)))
            .Register(new(DrumDrive, 0, 100, 0, "%", "Trommeln kratzig", "Drum kit drive", Capability.Drums, PresetField: nameof(GrooveboxPreset.DrumDrive)))
            .Register(new(ChordsVolume, 0, 100, 45, "%", "Akkorde laut", "Chords volume", Capability.Chords, PresetField: nameof(GrooveboxPreset.ChordVolume)))
            .Register(new(ChorusMix, 0, 100, 50, "%", "Breiter Klang", "Chorus mix", Capability.Chorus, PresetField: nameof(GrooveboxPreset.ChorusWet)))
            .Register(new(ReverbAmount, 0, 100, 0, "%", "Raum", "Reverb amount", Capability.Reverb, PresetField: nameof(GrooveboxPreset.ReverbAmount)))
            .Register(new(ReverbSize, 0, 100, 50, "%", "Raumgröße", "Room size", Capability.Reverb, PresetField: nameof(GrooveboxPreset.ReverbSize)))
            .Register(new(ReverbDecay, 0, 100, 50, "%", "Nachhall", "Room decay", Capability.Reverb, PresetField: nameof(GrooveboxPreset.ReverbDecay)))
            .Register(new(ReverbPredelay, 0, 100, 0, "ms", "Vorverzögerung", "Room pre-delay", Capability.Reverb, PresetField: nameof(GrooveboxPreset.ReverbPredelayMs)))
            .Register(new(BassMetal, 0, 100, 0, "%", "Metall", "FM metal amount", Capability.FmMetal, PresetField: nameof(GrooveboxPreset.MetalAmount)))
            .Register(new(BassMetalRatio, 0.5, 12, 3.5, "x", "Metall-Farbe", "FM ratio", Capability.FmMetal, PresetField: nameof(GrooveboxPreset.MetalRatio)))
            .Register(new(BassWobble, 0, 100, 0, "%", "Wackeln", "LFO on cutoff (wobble)", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.WobbleAmount)))
            .Register(new(BassWobbleRate, 0, 2, 1, "note", "Wackel-Tempo", "LFO speed (1/4, 1/8, 1/16)", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.WobbleRate)))
            .Register(new(DelayAmount, 0, 100, 0, "%", "Echo", "Echo amount", Capability.Delay, PresetField: nameof(GrooveboxPreset.EchoAmount)))
            .Register(new(DelayTime, 0.5, 8, 3, "/16", "Echo-Zeit", "Echo time (sixteenths)", Capability.Delay, PresetField: nameof(GrooveboxPreset.EchoSixteenths)))
            .Register(new(NoiseAmount, 0, 100, 0, "%", "Regen und Wind", "Noise amount", Capability.Noise, PresetField: nameof(GrooveboxPreset.NoiseAmount)))
            .Register(new(NoiseType, 0, 3, 1, "type", "Wetter", "Noise type (rain/wind/air/metal)", Capability.Noise, PresetField: nameof(GrooveboxPreset.NoiseType)))
            .Register(new(NoiseFilterHz, 60, 12000, 1100, "Hz", "Hell oder dunkel", "Noise filter", Capability.Noise, PresetField: nameof(GrooveboxPreset.NoiseFilterHz)))
            .Register(new(NoiseMovement, 0, 100, 50, "%", "Bewegung", "Noise movement", Capability.Noise, PresetField: nameof(GrooveboxPreset.NoiseMovement)))
            .Register(new(NoiseVolumeDb, -60, 0, -26, "dB", "Wetter laut", "Noise volume", Capability.Noise, PresetField: nameof(GrooveboxPreset.NoiseVolumeDb)))
            .Register(new(MasterVolume, 0, 100, 100, "%", "Gesamt laut", "Master volume", Capability.AcidCore, SafetyRelevant: true, PresetField: nameof(GrooveboxPreset.MasterVol)))
            .Register(new(BassWaveform, 0, 6, 1, "wave", "Klangform", "Bass waveform", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Waveform)))
            .Register(new(BassSubMix, 0, 100, 0, "%", "Tiefer Unterton", "Sub 1 mix", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Sub1Mix)))
            .Register(new(BassAmpAttack, 0.002, 0.8, 0.002, "s", "Weich anfangen", "Amp attack", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.AmpAttack)))
            .Register(new(BassAmpDecay, 0.02, 1.5, 0.35, "s", "Abklingen", "Amp decay", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.AmpDecay)))
            .Register(new(BassAmpSustain, 0, 100, 45, "%", "Halten", "Amp sustain", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.AmpSustain)))
            .Register(new(BassAmpRelease, 0.02, 0.8, 0.12, "s", "Ausklingen", "Amp release", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.AmpRelease)))
            .Register(new(BassFilterAttack, 0.002, 0.5, 0.002, "s", "Wah anfangen", "Filter attack", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.FilterAttack)))
            .Register(new(BassFilterDecay, 0.02, 1.2, 0.22, "s", "Wah abklingen", "Filter decay", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.FilterDecay)))
            .Register(new(BassFilterSustain, 0, 100, 15, "%", "Wah halten", "Filter sustain", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.FilterSustain)))
            .Register(new(BassEnvDepth, -6.5, 6.5, 0, "oct", "Wah stark", "Filter envelope depth", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.EnvDepth)))
            .Register(new(ChordsProgression, 0, 3, 0, "type", "Akkordfolge", "Chord progression", Capability.Chords, PresetField: nameof(GrooveboxPreset.ChordProgression)))
            .Register(new(ChordsSound, 0, 1, 0, "type", "Akkord-Klang", "Chord sound (pad / E-Piano)", Capability.Chords, PresetField: nameof(GrooveboxPreset.ChordSound)))
            .Register(new(ChordsRhythm, 0, 3, 0, "type", "Akkord-Rhythmus", "Chord rhythm", Capability.Chords, PresetField: nameof(GrooveboxPreset.ChordRhythm)))
            .Register(new(BassSubPitch, -24, 24, -12, "st", "Unterton hoch oder tief", "Sub 1 pitch", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Sub1Pitch)))
            .Register(new(BassSub2Mix, 0, 100, 0, "%", "Zweiter Unterton", "Sub 2 mix", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Sub2Mix)))
            .Register(new(BassSub2Pitch, -24, 24, -24, "st", "Zweiter Unterton hoch oder tief", "Sub 2 pitch", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.Sub2Pitch)))
            .Register(new(KeysVolume, 0, 100, 100, "%", "Tasten laut", "Keys / MIDI volume", Capability.AcidCore, PresetField: nameof(GrooveboxPreset.KeysVol)))
            .Register(new(KickVolume, 0, 100, 100, "%", "Kick laut", "Kick volume", Capability.Drums, PresetField: nameof(GrooveboxPreset.KickVol)))
            .Register(new(SnareVolume, 0, 100, 80, "%", "Snare laut", "Snare volume", Capability.Drums, PresetField: nameof(GrooveboxPreset.SnareVol)))
            .Register(new(HatVolume, 0, 100, 65, "%", "Hat laut", "Hi-hat volume", Capability.Drums, PresetField: nameof(GrooveboxPreset.HatVol)))
            .Register(new(ClapVolume, 0, 100, 85, "%", "Klatschen laut", "Clap volume", Capability.Drums, PresetField: nameof(GrooveboxPreset.ClapVol)))
            .Register(new(DrumsNatural, 0, 100, 0, "%", "Echte Trommeln", "Natural drums amount", Capability.Drums, PresetField: nameof(GrooveboxPreset.NaturalAmount)))
            .Register(new(HighVolume, 0, 100, 50, "%", "HIGH laut", "HIGH volume", Capability.HighVox, PresetField: nameof(GrooveboxPreset.VoxVolume)));
    }
}
