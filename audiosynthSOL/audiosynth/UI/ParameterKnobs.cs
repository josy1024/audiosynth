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
            [DefaultParameters.DrumDrive] = "knobDrumDrive",
            [DefaultParameters.ChordsVolume] = "knobChordVol",
            [DefaultParameters.ChorusMix] = "knobChorusDepth",
            [DefaultParameters.ReverbAmount] = "knobRoom",
            [DefaultParameters.ReverbSize] = "knobRoomSize",
            [DefaultParameters.ReverbDecay] = "knobRoomDecay",
            [DefaultParameters.ReverbPredelay] = "knobRoomPredelay",
            [DefaultParameters.BassMetal] = "knobMetal",
            [DefaultParameters.BassWobble] = "knobWobble",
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
            [DefaultParameters.BassSubPitch] = "knobSub1Pitch",
            [DefaultParameters.BassSub2Mix] = "knobSub2Mix",
            [DefaultParameters.BassSub2Pitch] = "knobSub2Pitch",
            [DefaultParameters.KeysVolume] = "knobKeysVol",
            [DefaultParameters.KickVolume] = "knobKickVol",
            [DefaultParameters.SnareVolume] = "knobSnareVol",
            [DefaultParameters.HatVolume] = "knobHatVol",
            [DefaultParameters.ClapVolume] = "knobClapVol",
            [DefaultParameters.DrumsNatural] = "knobNatural",
            [DefaultParameters.HighVolume] = "knobVoxVol",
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
            DefaultParameters.BassWobbleRate,
            DefaultParameters.DelayTime,
            DefaultParameters.NoiseType,
            DefaultParameters.NoiseFilterHz,
            DefaultParameters.NoiseMovement,
            DefaultParameters.NoiseVolumeDb,
        };

        /// <summary>Right-click = off: save-file field → name of the knob whose off switch it is (#153).</summary>
        public static IReadOnlyDictionary<string, string> OffSwitches { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [nameof(GrooveboxPreset.Sub1Bypassed)] = "knobSub1Mix",
            [nameof(GrooveboxPreset.Sub2Bypassed)] = "knobSub2Mix",
            [nameof(GrooveboxPreset.CutoffBypassed)] = "knobCutoff",
            [nameof(GrooveboxPreset.ResonanceBypassed)] = "knobResonance",
            [nameof(GrooveboxPreset.EnvModBypassed)] = "knobEnvMod",
            [nameof(GrooveboxPreset.SwingBypassed)] = "knobSwing",
            [nameof(GrooveboxPreset.DriveBypassed)] = "knobDrive",
            [nameof(GrooveboxPreset.AccentBypassed)] = "knobAccent",
            [nameof(GrooveboxPreset.SeqVolBypassed)] = "knobSeqVol",
            [nameof(GrooveboxPreset.KeysVolBypassed)] = "knobKeysVol",
            [nameof(GrooveboxPreset.KickBypassed)] = "knobKickVol",
            [nameof(GrooveboxPreset.SnareBypassed)] = "knobSnareVol",
            [nameof(GrooveboxPreset.HatBypassed)] = "knobHatVol",
            [nameof(GrooveboxPreset.ClapBypassed)] = "knobClapVol",
            [nameof(GrooveboxPreset.NaturalBypassed)] = "knobNatural",
            [nameof(GrooveboxPreset.DrumDriveBypassed)] = "knobDrumDrive",
            [nameof(GrooveboxPreset.VoxBypassed)] = "knobVoxVol",
            [nameof(GrooveboxPreset.ChorusWetBypassed)] = "knobChorusDepth",
            [nameof(GrooveboxPreset.ReverbBypassed)] = "knobRoom",
            [nameof(GrooveboxPreset.EchoBypassed)] = "knobEcho",
            [nameof(GrooveboxPreset.MetalBypassed)] = "knobMetal",
            [nameof(GrooveboxPreset.WobbleBypassed)] = "knobWobble",
            [nameof(GrooveboxPreset.NoiseBypassed)] = "knobNoise",
        };

        /// <summary>Save-file fields the window reads and writes itself, in <c>CaptureCurrentPreset</c> and
        /// <c>ApplyPreset</c>: patterns, lists, check boxes, and the drums, chorus and chords switches that
        /// combine two flags. A field in none of the lists here turns ParameterKnobsTests red.</summary>
        public static IReadOnlySet<string> SavedByHand { get; } = new HashSet<string>(StringComparer.Ordinal)
        {
            nameof(GrooveboxPreset.Name), nameof(GrooveboxPreset.PresetVersion), nameof(GrooveboxPreset.SoundShapingEnabled),
            nameof(GrooveboxPreset.Octave), nameof(GrooveboxPreset.UseAntiAliasing), nameof(GrooveboxPreset.Sub1Wave),
            nameof(GrooveboxPreset.Sub2Wave), nameof(GrooveboxPreset.Filter24dB), nameof(GrooveboxPreset.PatternChoice),
            nameof(GrooveboxPreset.TranspositionSemitones), nameof(GrooveboxPreset.Arrangement),
            nameof(GrooveboxPreset.PatternAActive), nameof(GrooveboxPreset.PatternANotes),
            nameof(GrooveboxPreset.PatternAGates), nameof(GrooveboxPreset.PatternAAccents),
            nameof(GrooveboxPreset.PatternASlides), nameof(GrooveboxPreset.PatternAOctaves),
            nameof(GrooveboxPreset.PatternBActive), nameof(GrooveboxPreset.PatternBNotes),
            nameof(GrooveboxPreset.PatternBGates), nameof(GrooveboxPreset.PatternBAccents),
            nameof(GrooveboxPreset.PatternBSlides), nameof(GrooveboxPreset.PatternBOctaves),
            nameof(GrooveboxPreset.DrumsEnabled), nameof(GrooveboxPreset.DrumMasterBypassed),
            nameof(GrooveboxPreset.DrumPattern), nameof(GrooveboxPreset.DrumGridFlat), nameof(GrooveboxPreset.DrumLevels), nameof(GrooveboxPreset.DrumOpenHat),
            nameof(GrooveboxPreset.DrumKit), nameof(GrooveboxPreset.HighVox), nameof(GrooveboxPreset.ChorusEnabled),
            nameof(GrooveboxPreset.ChordsEnabled),
        };

        public static void CaptureOffSwitches(GrooveboxPreset preset, Func<string, bool> isOff)
        {
            foreach (var (field, knob) in OffSwitches)
                typeof(GrooveboxPreset).GetProperty(field)!.SetValue(preset, isOff(knob));
        }

        public static void ApplyOffSwitches(GrooveboxPreset preset, Action<string, bool> setOff)
        {
            foreach (var (field, knob) in OffSwitches)
                setOff(knob, (bool)typeof(GrooveboxPreset).GetProperty(field)!.GetValue(preset)!);
        }

        /// <summary>Back in the style preview (#214): the knobs that were off go off again, with the value they had.
        /// A style switches a knob on when it brings a value, and an off knob counts as 0 in the preview.</summary>
        public static void RestoreOff(GrooveboxPreset before, ParameterRegistry registry, Action<string, bool> setOff, Action<string, double> write)
        {
            var off = new HashSet<string>(StringComparer.Ordinal);
            ApplyOffSwitches(before, (knob, isOff) => { if (isOff) off.Add(knob); });
            foreach (var (address, knob) in KnobFields)
            {
                if (!off.Contains(knob)) continue;
                setOff(knob, true); // first, so the value is not heard
                write(address, PresetParameters.Read(before, registry.Get(address)));
            }
        }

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
