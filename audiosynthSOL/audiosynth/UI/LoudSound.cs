using System;
using System.Collections.Generic;
using System.Linq;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// The quiet sound while LOUD is on (D127). Autosave, ↶ and 💾 read their values through
    /// <see cref="WriteQuiet"/>, so the loud ones never reach a file or an undo step. No WinForms types here.
    /// </summary>
    public sealed class LoudSound
    {
        /// <param name="Off">The knob is right-clicked off.</param>
        public sealed record Setting(string Address, double Value, bool Off);

        private readonly ParameterRegistry registry;
        private readonly List<Setting> quiet;
        private Dictionary<string, Setting> loud = new(StringComparer.Ordinal);

        /// <summary>Remember the settings LOUD is about to change.</summary>
        public LoudSound(ParameterRegistry registry, IEnumerable<string> addresses, Func<string, double> read, Func<string, bool> isOff)
        {
            this.registry = registry;
            quiet = addresses.Select(a => new Setting(a, read(a), isOff(a))).ToList();
        }

        /// <summary>What to set again when LOUD ends.</summary>
        public IReadOnlyList<Setting> Quiet => quiet;

        /// <summary>The loud values are set now, as the knobs show them.</summary>
        public void LoudIsSet(Func<string, double> read, Func<string, bool> isOff) =>
            loud = quiet.ToDictionary(q => q.Address, q => new Setting(q.Address, read(q.Address), isOff(q.Address)));

        /// <summary>A knob turned by hand while LOUD is on keeps its new value: it is no longer ours to set back.</summary>
        public void LetGoOfTouched(Func<string, double> read, Func<string, bool> isOff) =>
            quiet.RemoveAll(q => loud.TryGetValue(q.Address, out var l) && l != new Setting(q.Address, read(q.Address), isOff(q.Address)));

        public void WriteQuiet(GrooveboxPreset preset)
        {
            foreach (var q in quiet)
            {
                PresetParameters.Write(preset, registry.Get(q.Address), q.Value);
                if (!ParameterKnobs.KnobFields.TryGetValue(q.Address, out var knob)) continue;
                foreach (var field in ParameterKnobs.OffSwitches.Where(o => o.Value == knob).Select(o => o.Key))
                    typeof(GrooveboxPreset).GetProperty(field)!.SetValue(preset, q.Off);
            }
        }
    }
}
