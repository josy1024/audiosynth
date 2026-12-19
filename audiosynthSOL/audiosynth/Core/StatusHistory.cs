using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>
    /// The last status bar messages (docs/specs/ui-cleanup.md D27): click the status bar or press F3.
    /// Blank texts and a repeat of the newest message are not added; at most <see cref="MaxEntries"/>.
    /// </summary>
    public sealed class StatusHistory
    {
        public const int MaxEntries = 30;

        public sealed record Entry(DateTime Time, string Text);

        private readonly LinkedList<Entry> entries = new(); // newest first

        public void Add(string? text, DateTime now)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            text = text.Trim();
            if (entries.First?.Value.Text == text) return;
            entries.AddFirst(new Entry(now, text));
            while (entries.Count > MaxEntries) entries.RemoveLast();
        }

        /// <summary>Newest first.</summary>
        public IReadOnlyList<Entry> Entries => entries.ToList();
    }
}
