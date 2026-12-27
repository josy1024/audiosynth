using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace audiosynth.Core
{
    /// <summary>One field of ⚙ Settings, read from appsettings.editor.json.</summary>
    /// <param name="Key">Address as in the settings file, "Audio:LatencyMs".</param>
    /// <param name="Section">First part of the key: what the settings editor takes as <c>--section</c>.</param>
    /// <param name="Advanced">The editor hides it until its advanced fields are switched on.</param>
    public sealed record SettingEntry(string Key, string Section, string SectionLabel, string Label, bool Advanced, JsonObject Field)
    {
        /// <summary>Id in the palette; no control field name has a colon like this.</summary>
        public string Id => SettingsSearch.IdPrefix + Key;

        /// <summary>What the settings editor finds this field by: its label, or the key without one. Null for a whole section.</summary>
        public string? SearchText => Key == Section ? null : Field.ContainsKey("label") ? Label : Key;
    }

    /// <summary>
    /// The app settings in the <c>&gt;_</c> palette (docs/specs/command-palette.md D107). The fields and their labels come from
    /// the descriptor of the settings editor, so a new setting there is found by itself.
    /// </summary>
    public static class SettingsSearch
    {
        public const string IdPrefix = "setting:";

        /// <summary>The start sound: every value there is a knob on the window, which is what a search for "cutoff" wants.
        /// Only the section itself is listed.</summary>
        public const string StartSound = "DefaultPreset";

        /// <summary>German and everyday words. Content for the search, never shown.</summary>
        private static readonly Dictionary<string, string[]> OtherWords = new(StringComparer.Ordinal)
        {
            ["Startup:RestoreLastSession"] = new[] { "Letzte Sitzung laden", "wiederherstellen" },
            ["Startup:LoadDefaultPreset"] = new[] { "Startklang laden", "Standardklang" },
            ["Startup:AutoStartSequencer"] = new[] { "Sequencer beim Start abspielen", "autoplay" },
            ["Startup:StartOctaveOffset"] = new[] { "Oktave beim Start" },
            ["Audio:OutputDeviceName"] = new[] { "Audio-Ausgang beim Start", "Lautsprecher", "Kopfhörer", "speaker", "headphones" },
            ["Audio:MonitorDeviceName"] = new[] { "Mikrofon mithören", "Headset" },
            ["Audio:SampleRateHz"] = new[] { "Abtastrate", "44100", "48000", "kHz" },
            ["Audio:LatencyMs"] = new[] { "Latenz", "Verzögerung", "Puffer", "buffer", "delay", "Knacksen", "dropouts" },
            ["Audio:MicOffsetMs"] = new[] { "Mikrofon-Versatz", "Mic Timing" },
            ["ComputerKeyboard:Layout"] = new[] { "Tastatur beim Start", "Klaviertasten", "piano row" },
            ["UserInterface:Theme"] = new[] { "Hell", "Dunkel", "Aussehen", "Farben", "theme", "dark mode", "light mode", "colours" },
            ["UserInterface:RestoreWindowPosition"] = new[] { "Fensterposition merken" },
            ["Mouse:InvertKnobs"] = new[] { "Mausrad Richtung", "Regler umkehren", "Drehrichtung", "mouse wheel", "invert" },
            ["Midi:InputDeviceName"] = new[] { "MIDI-Eingang", "Keyboard" },
            ["Midi:Channel"] = new[] { "MIDI-Kanal" },
            ["Midi:PitchBendRangeSemitones"] = new[] { "Tonhöhenrad", "Pitchbend" },
            ["Midi:VelocityCurve"] = new[] { "Anschlagstärke" },
            ["Tools:ConfigEditorPath"] = new[] { "Einstellungs-Editor Pfad", "settings editor" },
            ["Tools:ConfigEditorVersion"] = new[] { "Editor-Version" },
            ["Tools:AllowDownload"] = new[] { "Editor herunterladen erlauben" },
            [StartSound] = new[] { "Startklang", "Standardklang", "default preset" },
        };

        public static IReadOnlyList<string> WordsFor(string key) =>
            OtherWords.TryGetValue(key, out var words) ? words : Array.Empty<string>();

        /// <summary>The visible fields of the descriptor. A broken or missing descriptor gives none: ⚙ then opens the text file.</summary>
        public static IReadOnlyList<SettingEntry> Read(string? descriptorJson)
        {
            var list = new List<SettingEntry>();
            try
            {
                if (descriptorJson == null || JsonNode.Parse(descriptorJson) is not JsonObject root) return list;
                var sections = root["sections"] as JsonObject;
                foreach (var (key, node) in root["fields"] as JsonObject ?? new JsonObject())
                {
                    int colon = key.IndexOf(':');
                    if (colon <= 0 || node is not JsonObject field || Flag(field, "hidden")) continue;
                    string section = key[..colon];
                    if (section == StartSound) continue;
                    list.Add(new(key, section, LabelOf(sections?[section]) ?? section, LabelOf(field) ?? key[(colon + 1)..], Flag(field, "advanced"), field));
                }
                if (sections?[StartSound] is JsonObject sound)
                    list.Add(new(StartSound, StartSound, LabelOf(sound) ?? StartSound, LabelOf(sound) ?? StartSound, false, new JsonObject()));
            }
            catch (Exception ex) when (ex is JsonException or InvalidOperationException or FormatException) { list.Clear(); }
            return list;
        }

        public static IEnumerable<PaletteEntry> Entries(IEnumerable<SettingEntry> settings) =>
            settings.Select(s => new PaletteEntry(s.Id, s.Label, WordsFor(s.Key).Append(s.Key.Replace(':', ' ')).ToList()));

        /// <summary>The value now, as the settings editor names it. Empty for a value that is no single text or number.</summary>
        /// <param name="settings">The settings in use, as JSON.</param>
        public static string ValueText(SettingEntry entry, JsonNode? settings)
        {
            var value = entry.Key.Split(':').Aggregate(settings, (node, part) => (node as JsonObject)?[part]);
            if (value is not JsonValue) return "";
            foreach (var option in entry.Field["options"] as JsonArray ?? new JsonArray())
                if (option is JsonObject o && JsonNode.DeepEquals(o["value"], value) && LabelOf(o) is { } label) return label;
            if (value.GetValueKind() is JsonValueKind.True or JsonValueKind.False) return value.GetValue<bool>() ? UiText.PaletteOn : UiText.PaletteOff;
            string text = Convert.ToString(value, CultureInfo.InvariantCulture) ?? "";
            if (text.Length == 0) return UiText.PaletteAutomatic;
            return entry.Field["unit"] is JsonValue unit ? $"{text} {unit}" : text;
        }

        private static bool Flag(JsonObject field, string name) =>
            field[name] is JsonValue v && v.TryGetValue(out bool on) && on;

        private static string? LabelOf(JsonNode? node) =>
            (node as JsonObject)?["label"] is JsonValue v && v.TryGetValue(out string? text) ? text : null;
    }
}
