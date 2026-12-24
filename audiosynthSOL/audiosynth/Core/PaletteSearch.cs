using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;

namespace audiosynth.Core
{
    /// <summary>One thing the <c>&gt;_</c> palette can find.</summary>
    /// <param name="Id">Stable key, used for the last jumps.</param>
    /// <param name="Label">The name on the screen.</param>
    /// <param name="Names">Other names that find it: technical, German, everyday words.</param>
    public sealed record PaletteEntry(string Id, string Label, IReadOnlyList<string> Names);

    /// <summary>
    /// Matching and order of the <c>&gt;_</c> command palette (docs/specs/command-palette.md D103, D104).
    /// Knows no window.
    /// </summary>
    public static class PaletteSearch
    {
        public const int MaxResults = 8;

        /// <summary>Best first: the label starts with the text, another name does, a word inside does, it is
        /// somewhere inside. Several words must all fit the same entry. An empty text finds nothing.</summary>
        public static IReadOnlyList<PaletteEntry> Find(IEnumerable<PaletteEntry> entries, string text, int max = MaxResults)
        {
            var words = Words(text);
            if (words.Length == 0) return Array.Empty<PaletteEntry>();
            string whole = string.Join(' ', words);
            return entries
                .Select(e => (Entry: e, Rank: Rank(e, whole, words)))
                .Where(r => r.Rank != NoMatch)
                .OrderBy(r => r.Rank) // stable: equal ranks keep the order of the list
                .Take(max).Select(r => r.Entry).ToList();
        }

        private const int NoMatch = int.MaxValue;

        private static int Rank(PaletteEntry entry, string whole, string[] words)
        {
            string label = Fold(entry.Label);
            var names = entry.Names.Select(Fold).ToList();
            if (label == whole) return 0;
            if (label.StartsWith(whole, StringComparison.Ordinal)) return 1;
            if (names.Any(n => n.StartsWith(whole, StringComparison.Ordinal))) return 2;
            var all = Words(entry.Label).Concat(entry.Names.SelectMany(Words)).ToList();
            if (words.All(w => all.Any(a => a.StartsWith(w, StringComparison.Ordinal)))) return 3;
            return words.All(w => all.Any(a => a.Contains(w, StringComparison.Ordinal))) ? 4 : NoMatch;
        }

        private static string[] Words(string text) =>
            Fold(text).Split(new[] { ' ', '/', '-', '(', ')', '.', ',' }, StringSplitOptions.RemoveEmptyEntries);

        /// <summary>Lower case, without accents and umlaut dots: "Größe" and "grosse" are the same.</summary>
        public static string Fold(string text)
        {
            var plain = new StringBuilder(text.Length);
            foreach (char c in text.Trim().ToLowerInvariant().Replace("ß", "ss").Normalize(NormalizationForm.FormD))
                if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) plain.Append(c);
            return plain.ToString().Normalize(NormalizationForm.FormC);
        }
    }

    /// <summary>The last jumps, newest first, for the empty search field. Forgotten when the app closes.</summary>
    public sealed class RecentJumps
    {
        public const int Max = 5;
        private readonly List<string> ids = new();

        public IReadOnlyList<string> Ids => ids;

        public void Add(string id)
        {
            ids.Remove(id);
            ids.Insert(0, id);
            if (ids.Count > Max) ids.RemoveAt(Max);
        }
    }
}
