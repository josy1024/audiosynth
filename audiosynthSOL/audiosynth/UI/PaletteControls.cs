using System;
using System.Collections.Generic;
using System.Linq;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// What the <c>&gt;_</c> palette can jump to (docs/specs/command-palette.md). Every registered setting with a knob
    /// comes by itself from <see cref="ParameterKnobs"/>; the rest is listed here by hand. The id of an entry is
    /// the field name on <see cref="KeyPlayerForm"/>, or <c>lane:0</c> … <c>lane:4</c>. No window here, so tests can check it.
    /// </summary>
    public static class PaletteControls
    {
        /// <summary>Registered settings with a list or button instead of a knob. The names come from the registry.</summary>
        public static IReadOnlyDictionary<string, (string Field, string Label)> OtherSettings { get; } =
            new Dictionary<string, (string, string)>(StringComparer.Ordinal)
            {
                [DefaultParameters.BassWaveform] = ("comboBoxWaveType", "WAVEFORM"),
                [DefaultParameters.ChordsProgression] = ("cboChordProg", "CHORD PROGRESSION"),
                [DefaultParameters.ChordsSound] = ("btnChordSound", "CHORD SOUND"),
                [DefaultParameters.ChordsRhythm] = ("btnChordSound", "CHORD RHYTHM (right-click)"),
                [DefaultParameters.SwingGrid] = ("btnSwingGrid", "SWING GRID"),
                [DefaultParameters.BassWobbleRate] = ("btnWobbleRate", "WOBBLE SPEED"),
                [DefaultParameters.NoiseType] = ("btnNoiseType", "NOISE TYPE"),
            };

        /// <summary>Registered settings without any control on the window: a style brings them.</summary>
        public static IReadOnlySet<string> NoControl { get; } = new HashSet<string>(StringComparer.Ordinal)
        {
            DefaultParameters.BassMetalRatio, DefaultParameters.DelayTime, DefaultParameters.NoiseFilterHz,
            DefaultParameters.NoiseMovement, DefaultParameters.NoiseVolumeDb,
        };

        /// <summary>Controls the registry does not know. A null label is read from the knob.</summary>
        private static readonly (string Id, string? Label, string[] Names)[] ByHand =
        {
            ("knobVoxVowel", null, new[] { "Vox vowel", "HIGH", "Vokal", "Stimme" }),
            ("knobVoxVibrato", null, new[] { "Vox vibrato", "tremolo", "HIGH", "Zittern" }),
            ("knobVoxBright", null, new[] { "Vox brightness", "HIGH", "Helligkeit" }),
            ("knobVoxAttack", null, new[] { "HIGH attack", "Vox attack", "Weich anfangen" }),
            ("knobVoxRelease", null, new[] { "HIGH release", "Vox release", "Ausklingen" }),
            ("btnVoxHarmony", "HARMONY", new[] { "HIGH harmony", "Vox harmony", "triad", "Mehrstimmig" }),
            ("btnHighVox", "HIGH SOUND", new[] { "Vox", "E-Piano", "HIGH Klang" }),
            ("knobMicVol", null, new[] { "Mic loop volume", "MIC VOL", "microphone", "Mikrofon laut" }),
            ("knobMicGain", null, new[] { "Mic input gain", "microphone", "Mikrofon Eingang" }),
            ("knobMicFeedback", null, new[] { "Mic loop feedback", "Schleife leiser werden" }),
            ("btnMic", "MIC LOOP BUTTON", new[] { "record", "sing", "microphone", "Mikrofon aufnehmen" }),
            ("cboMicBars", "MIC LOOP LENGTH", new[] { "bars", "Takte" }),
            ("btnVoice", "VOICE", new[] { "voice effect", "robot", "monster", "mouse", "hall", "Stimme" }),
            ("chkKaraoke", "KARAOKE", new[] { "live voice", "Mitsingen" }),
            ("chkMicMonitor", "MIC MONITOR", new[] { "headset", "Kopfhörer" }),
            ("btnLoop", "LOOP", new[] { "note loop", "record", "Schleife", "Aufnehmen" }),
            ("lblDrumKitName", "DRUM KIT", new[] { "kit", "Trommel-Set", "Schlagzeug" }),
            ("cboDrumPattern", "DRUM GROOVE", new[] { "groove", "drum pattern", "beat", "Rhythmus" }),
            ("chkFilter24dB", "FILTER 24 dB", new[] { "filter slope", "Filter steil" }),
            ("cboSub1Wave", "SUB1 WAVE", new[] { "sub 1 waveform", "Unterton Klangform" }),
            ("cboSub2Wave", "SUB2 WAVE", new[] { "sub 2 waveform", "Zweiter Unterton Klangform" }),
            ("chkAntiAliasing", "ANTI-ALIASING", new[] { "clean waveforms", "Sauberer Klang" }),
            ("btnLoud", "LOUD", new[] { "chorus", "verse", "loud", "effect", "laut", "leise", "Refrain" }),
            ("btnSurprise", "SURPRISE", new[] { "dice", "random", "variation", "pattern", "Würfel", "Zufall", "Überraschung" }),
            ("btnCopyAToB", "COPY PATTERN", new[] { "copy A to B", "B to A", "duplicate", "Kopieren", "Muster kopieren" }),
            ("cboArrangement", "CHAIN", new[] { "arrangement", "pattern A B", "12-bar", "Ablauf" }),
            ("btnTransposeRoot", "TRANSPOSE", new[] { "root", "fourth", "fifth", "key", "Tonhöhe", "Grundton" }),
            ("btnOctaveUp", "OCTAVE", new[] { "keyboard octave", "Oktave" }),
            ("btnKeyLayout", "KEY LAYOUT", new[] { "computer keyboard", "piano row", "Tastatur" }),
            ("btnTrackHigh", "TRACK", new[] { "BASS HIGH DRUMS", "HIGH track", "Spur" }),
            ("btnSettings", "SETTINGS", new[] { "options", "preferences", "Einstellungen" }),
            ("cboOutput", "AUDIO OUTPUT", new[] { "output device", "speaker", "headphones", "Lautsprecher", "Kopfhörer", "Ausgabegerät" }),
            ("cboMonitor", "MIC MONITOR OUTPUT", new[] { "monitor device", "headset", "Mithören Gerät" }),
            ("lane:0", "NOTE lane", new[] { "steps note", "Noten" }),
            ("lane:1", "GATE lane", new[] { "steps gate", "note length", "Notenlänge" }),
            ("lane:2", "ACCENT lane", new[] { "steps accent", "Betonen" }),
            ("lane:3", "SLIDE lane", new[] { "steps slide", "Gleiten" }),
            ("lane:4", "OCT lane", new[] { "steps octave", "Oktave" }),
        };

        /// <param name="titleOf">Knob field name → its title on the screen.</param>
        public static IReadOnlyList<PaletteEntry> Build(ParameterRegistry registry, Func<string, string> titleOf)
        {
            var list = new List<PaletteEntry>();
            foreach (var d in registry.All)
            {
                var names = new[] { d.TechnicalName, d.PlainName };
                if (ParameterKnobs.KnobFields.TryGetValue(d.Address, out var knob)) list.Add(new(knob, titleOf(knob), names));
                else if (OtherSettings.TryGetValue(d.Address, out var other)) list.Add(new(other.Field, other.Label, names));
            }
            list.AddRange(ByHand.Select(h => new PaletteEntry(h.Id, h.Label ?? titleOf(h.Id), h.Names)));
            return list;
        }
    }
}
