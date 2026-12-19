using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core.Recipes
{
    /// <summary>The scales a recipe may name in <c>music.scale</c>, as semitone sets above the root.
    /// Used by the scale lock: notes outside the scale are folded to the nearest scale note.</summary>
    public static class Scales
    {
        private static readonly Dictionary<string, int[]> Intervals = new(StringComparer.Ordinal)
        {
            ["major"] = new[] { 0, 2, 4, 5, 7, 9, 11 },
            ["minor"] = new[] { 0, 2, 3, 5, 7, 8, 10 },
            ["majorPentatonic"] = new[] { 0, 2, 4, 7, 9 },
            ["minorPentatonic"] = new[] { 0, 3, 5, 7, 10 },
            ["dorian"] = new[] { 0, 2, 3, 5, 7, 9, 10 },
            ["phrygian"] = new[] { 0, 1, 3, 5, 7, 8, 10 },
            ["chromatic"] = Enumerable.Range(0, 12).ToArray(),
        };

        public static IReadOnlyCollection<string> Names => Intervals.Keys;

        public static bool IsKnown(string? scale) => scale != null && Intervals.ContainsKey(scale);

        /// <summary>True if the offset (semitones from the root, any octave) is in the scale.</summary>
        public static bool Contains(string scale, int offset) =>
            Array.IndexOf(Intervals[scale], Mod12(offset)) >= 0;

        /// <summary>Nearest offset that is in the scale; on a tie the lower note wins.
        /// Offsets already in the scale come back unchanged.</summary>
        public static int Fold(string scale, int offset)
        {
            if (Contains(scale, offset)) return offset;
            for (var distance = 1; distance < 12; distance++)
            {
                if (Contains(scale, offset - distance)) return offset - distance;
                if (Contains(scale, offset + distance)) return offset + distance;
            }
            return offset;
        }

        private static int Mod12(int value) => ((value % 12) + 12) % 12;
    }
}
