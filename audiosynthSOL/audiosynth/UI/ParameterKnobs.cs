using System;
using System.Collections.Generic;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// Which control of the main window holds each registered setting (#94). The window saves and
    /// loads the registered settings by walking the registry with this map, instead of one
    /// hand-written line per knob. No WinForms types here, so tests check it without a window:
    /// every registry address is either a plain knob (field name on <see cref="KeyPlayerForm"/>)
    /// or one of the <see cref="Special"/> addresses the window handles itself.
    /// </summary>
    public static class ParameterKnobs
    {
        /// <summary>Registry address → name of the <c>KnobControl</c> field whose Value is the setting.</summary>
        public static IReadOnlyDictionary<string, string> KnobFields { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [DefaultParameters.Bpm] = "knobBpm",
            [DefaultParameters.Swing] = "knobSwing",
            [DefaultParameters.BassCutoff] = "knobCutoff",
            [DefaultParameters.BassResonance] = "knobResonance",
            [DefaultParameters.BassDrive] = "knobDrive",
            [DefaultParameters.BassAccent] = "knobAccent",
            [DefaultParameters.BassSlideMs] = "knobSlide",
            [DefaultParameters.BassVolume] = "knobSeqVol",
            [DefaultParameters.DrumsVolume] = "knobDrumMasterVol",
            [DefaultParameters.DrumTune] = "knobDrumTune",
            [DefaultParameters.DrumDecay] = "knobDrumDecay",
            [DefaultParameters.ChordsVolume] = "knobChordVol",
            [DefaultParameters.ChorusMix] = "knobChorusDepth",
            [DefaultParameters.ReverbAmount] = "knobRoom",
            [DefaultParameters.ReverbSize] = "knobRoomSize",
            [DefaultParameters.ReverbDecay] = "knobRoomDecay",
            [DefaultParameters.ReverbPredelay] = "knobRoomPredelay",
            [DefaultParameters.BassMetal] = "knobMetal",
            [DefaultParameters.DelayAmount] = "knobEcho",
            [DefaultParameters.NoiseAmount] = "knobNoise",
            [DefaultParameters.MasterVolume] = "knobMasterVol",
            [DefaultParameters.BassSubMix] = "knobSub1Mix",
            [DefaultParameters.BassAmpAttack] = "knobAmpAttack",
            [DefaultParameters.BassAmpDecay] = "knobAmpDecay",
            [DefaultParameters.BassAmpSustain] = "knobAmpSustain",
            [DefaultParameters.BassAmpRelease] = "knobAmpRelease",
            [DefaultParameters.BassFilterAttack] = "knobFilterAttack",
            [DefaultParameters.BassFilterDecay] = "knobFilterDecay",
            [DefaultParameters.BassFilterSustain] = "knobFilterSustain",
            [DefaultParameters.BassEnvDepth] = "knobEnvMod",
        };

        /// <summary>Settings without a knob of their own (a dropdown, a type button, a value from the
        /// style): <c>KeyPlayerForm.ReadSpecialParameter</c> / <c>WriteSpecialParameter</c> handle these.</summary>
        public static IReadOnlySet<string> Special { get; } = new HashSet<string>(StringComparer.Ordinal)
        {
            DefaultParameters.BassWaveform,
            DefaultParameters.ChordsProgression,
            DefaultParameters.ChordsSound,
            DefaultParameters.ChordsRhythm,
            DefaultParameters.SwingGrid,
            DefaultParameters.BassMetalRatio,
            DefaultParameters.DelayTime,
            DefaultParameters.NoiseType,
            DefaultParameters.NoiseFilterHz,
            DefaultParameters.NoiseMovement,
            DefaultParameters.NoiseVolumeDb,
        };

        /// <summary>Copy every registered setting into the save file, reading each with <paramref name="read"/>.</summary>
        public static void Capture(GrooveboxPreset preset, ParameterRegistry registry, Func<string, double> read)
        {
            foreach (var definition in registry.All)
                PresetParameters.Write(preset, definition, read(definition.Address));
        }

        /// <summary>Hand every registered setting of the save file to <paramref name="write"/>, in registry order.</summary>
        public static void Apply(GrooveboxPreset preset, ParameterRegistry registry, Action<string, double> write)
        {
            foreach (var definition in registry.All)
            {
                double value = PresetParameters.Read(preset, definition);
                write(definition.Address, double.IsFinite(value) ? definition.Clamp(value) : definition.Default);
            }
        }
    }
}
