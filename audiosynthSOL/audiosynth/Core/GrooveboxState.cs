using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

namespace audiosynth.Core
{
    /// <summary>
    /// The single source of truth for addressable parameter values, separate from the form.
    /// Style bar, Play level, missions and the full groovebox are views on this state, never copies.
    /// Serializable and versioned; testable without a window. Values only change through
    /// <see cref="CommandHistory"/> commands (or snapshot restore for undo/preset load).
    /// </summary>
    /// <summary>The loop itself: lanes, drums, root, scale. Part of the state so undo and
    /// A/B restore the exact previous loop, not only the knobs (P1.4 done criterion).</summary>
    public sealed record PatternState(
        RecipeStepLane? Bass, RecipeStepLane? High, RecipeDrums? Drums,
        RecipeChords? Chords, int? RootMidi, string? Scale)
    {
        public static readonly PatternState Empty = new(null, null, null, null, null, null);
    }

    public sealed class GrooveboxState
    {
        public const int CurrentVersion = 1;

        private readonly ParameterRegistry registry;
        private readonly Dictionary<string, double> values = new(StringComparer.Ordinal);

        public GrooveboxState(ParameterRegistry registry)
        {
            this.registry = registry;
            foreach (var definition in registry.All)
                values[definition.Address] = definition.Default;
        }

        public int Version { get; private set; } = CurrentVersion;

        public PatternState Patterns { get; internal set; } = PatternState.Empty;

        internal ParameterRegistry Registry => registry;

        public double Get(string address) => values[registry.Get(address).Address];

        /// <summary>Set one value, clamped to the registry range. Returns the value actually stored.</summary>
        internal double Set(string address, double value)
        {
            var definition = registry.Get(address);
            var clamped = definition.Clamp(value);
            values[definition.Address] = clamped;
            return clamped;
        }

        /// <summary>Deep copy for undo snapshots and A/B preview.</summary>
        public GrooveboxState Snapshot()
        {
            var copy = new GrooveboxState(registry) { Version = Version, Patterns = Patterns };
            foreach (var pair in values) copy.values[pair.Key] = pair.Value;
            return copy;
        }

        internal void RestoreFrom(GrooveboxState snapshot)
        {
            Version = snapshot.Version;
            Patterns = snapshot.Patterns;
            foreach (var pair in snapshot.values) values[pair.Key] = pair.Value;
        }

        public string ToJson()
        {
            var ordered = new SortedDictionary<string, double>(values, StringComparer.Ordinal);
            return JsonSerializer.Serialize(
                new StateFile { Version = Version, Values = ordered },
                new JsonSerializerOptions { WriteIndented = true });
        }

        /// <summary>Load a state file. Unknown addresses are ignored (a newer app may have written
        /// them), missing ones keep their default, values are clamped. A newer format version is
        /// rejected clearly instead of guessed at.</summary>
        public static GrooveboxState FromJson(string json, ParameterRegistry registry)
        {
            var file = JsonSerializer.Deserialize<StateFile>(json)
                ?? throw new FormatException("GrooveboxState file is empty");
            if (file.Version > CurrentVersion)
                throw new FormatException(
                    $"GrooveboxState version {file.Version} is newer than this app understands ({CurrentVersion})");
            var state = new GrooveboxState(registry) { Version = file.Version };
            if (file.Values != null)
            {
                foreach (var pair in file.Values)
                {
                    if (registry.Contains(pair.Key))
                        state.Set(pair.Key, pair.Value);
                }
            }
            return state;
        }

        private sealed class StateFile
        {
            public int Version { get; set; } = CurrentVersion;
            public SortedDictionary<string, double>? Values { get; set; }
        }
    }
}
