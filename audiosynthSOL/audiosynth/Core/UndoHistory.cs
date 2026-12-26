using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace audiosynth.Core
{
    /// <summary>
    /// One undo for every change (docs/specs/ui-cleanup.md D24, #46). The form shows it a snapshot of the
    /// whole sound (preset JSON) a few times a second; a change becomes one step once it has been quiet
    /// for <see cref="SettleTime"/>, so one knob drag is one step. While <c>suspended</c> (style preview,
    /// note loop recording) changes are held back and become one step when it ends. A mic loop pass is an
    /// action step: undo runs it, redo cannot bring the audio back. Session only, at most <see cref="MaxSteps"/>.
    /// </summary>
    public sealed class UndoHistory
    {
        public const int MaxSteps = 100;
        public static readonly TimeSpan SettleTime = TimeSpan.FromMilliseconds(600);

        public sealed record Step(string Label, DateTime Time);
        /// <summary>What to do after undo/redo: apply <see cref="Snapshot"/> (null = an action already ran).</summary>
        public sealed record Result(string? Snapshot, string Label);

        private abstract record Entry(string Label, DateTime Time);
        private sealed record StateEntry(string Before, string After, string Label, DateTime Time) : Entry(Label, Time);
        private sealed record ActionEntry(Action Undo, string Label, DateTime Time) : Entry(Label, Time);

        private readonly List<Entry> undo = new();     // oldest first
        private readonly Stack<StateEntry> redo = new();
        private string? current;                       // the state the last step ends in
        private string? lastSeen;
        private DateTime lastChange;
        private bool wasSuspended;
        private string? nextLabel;

        public bool CanUndo => undo.Count > 0;
        public bool CanRedo => redo.Count > 0;
        public int RedoCount => redo.Count;

        /// <summary>Undo steps, newest first.</summary>
        public IReadOnlyList<Step> Steps => undo.AsEnumerable().Reverse().Select(e => new Step(e.Label, e.Time)).ToList();

        /// <summary>Name the next recorded step (e.g. "Style: Disco") instead of describing the change.</summary>
        public void SetNextLabel(string label) => nextLabel = label;

        /// <summary>Feed the current snapshot. Returns true when a step was recorded.</summary>
        public bool Observe(string snapshot, DateTime now, bool suspended)
        {
            if (current == null)
            {
                current = lastSeen = snapshot;
                return false;
            }
            if (snapshot != lastSeen)
            {
                lastSeen = snapshot;
                lastChange = now;
            }
            if (suspended)
            {
                wasSuspended = true;
                return false;
            }
            if (wasSuspended)
            {
                wasSuspended = false;
                lastChange = now; // let it settle after a preview or a recording ends
                return false;
            }
            if (snapshot == current)
            {
                nextLabel = null; // e.g. a preview that was taken back
                return false;
            }
            if (now - lastChange < SettleTime) return false;
            Record(snapshot, now);
            return true;
        }

        private void Record(string snapshot, DateTime now)
        {
            Push(new StateEntry(current!, snapshot, nextLabel ?? Describe(current!, snapshot), now));
            nextLabel = null;
            current = lastSeen = snapshot;
            redo.Clear();
        }

        private void Push(Entry e)
        {
            undo.Add(e);
            if (undo.Count > MaxSteps) undo.RemoveAt(0);
        }

        /// <summary>A step that is undone by running <paramref name="undoAction"/> (mic loop pass, D24).</summary>
        public void RecordAction(string label, Action undoAction, DateTime now)
        {
            Push(new ActionEntry(undoAction, label, now));
            redo.Clear();
        }

        /// <summary>Undo the newest step. A change that has not settled yet is recorded first, so it is the one undone.</summary>
        public Result? Undo(string snapshotNow, DateTime now)
        {
            if (current != null && snapshotNow != current) Record(snapshotNow, now);
            if (undo.Count == 0) return null;
            var e = undo[^1];
            undo.RemoveAt(undo.Count - 1);
            switch (e)
            {
                case StateEntry s:
                    redo.Push(s);
                    current = lastSeen = s.Before;
                    return new Result(s.Before, s.Label);
                case ActionEntry a:
                    a.Undo();
                    redo.Clear(); // the audio is gone; redo would skip it and confuse
                    return new Result(null, a.Label);
                default:
                    return null;
            }
        }

        /// <summary>Undo <paramref name="count"/> steps (the history list); returns the snapshot to apply.</summary>
        public Result? UndoSteps(int count, string snapshotNow, DateTime now)
        {
            Result? last = null;
            string? snapshot = null;
            for (int i = 0; i < count; i++)
            {
                var r = Undo(i == 0 ? snapshotNow : current ?? snapshotNow, now);
                if (r == null) break;
                last = r;
                if (r.Snapshot != null) snapshot = r.Snapshot;
            }
            return last == null ? null : new Result(snapshot ?? current, last.Label);
        }

        public Result? Redo(string snapshotNow, DateTime now)
        {
            if (current != null && snapshotNow != current)
            {
                Record(snapshotNow, now); // a new change since the undo: it wins, redo is gone
                return null;
            }
            if (redo.Count == 0) return null;
            var s = redo.Pop();
            undo.Add(s);
            current = lastSeen = s.After;
            return new Result(s.After, s.Label);
        }

        /// <summary>After the UI applied a step: what it reads back is the current state, not a new change.</summary>
        public void AdoptCurrent(string snapshot)
        {
            current = lastSeen = snapshot;
            wasSuspended = false;
        }

        // ── Step names ──────────────────────────────────────────────────────────

        /// <summary>"Cutoff", "Pattern A", "Tempo, Swing +1": what differs between two snapshots.</summary>
        public static string Describe(string before, string after)
        {
            try
            {
                var a = JsonNode.Parse(before) as JsonObject;
                var b = JsonNode.Parse(after) as JsonObject;
                if (a == null || b == null) return "Change";
                var names = new List<string>();
                foreach (var (key, value) in b)
                {
                    a.TryGetPropertyValue(key, out var old);
                    if (JsonNode.DeepEquals(old, value)) continue;
                    var name = Friendly(key);
                    if (!names.Contains(name)) names.Add(name);
                }
                if (names.Count == 0) return "Change";
                var label = string.Join(", ", names.Take(2));
                return names.Count > 2 ? $"{label} +{names.Count - 2}" : label;
            }
            catch (System.Text.Json.JsonException) { return "Change"; }
        }

        private static string Friendly(string key)
        {
            if (key.StartsWith("PatternA", StringComparison.Ordinal)) return "Pattern A";
            if (key.StartsWith("PatternB", StringComparison.Ordinal)) return "Pattern B";
            switch (key)
            {
                case "Bpm": return "Tempo";
                case "DrumGridFlat": case "DrumLevels": return "Drum steps";
                case "MasterVol": return "Master";
                case "DrumKit": return "Drum kit";
            }
            var words = Regex.Matches(key, "[A-Z]?[a-z]+|[0-9]+|[A-Z]+(?![a-z])").Select(m => m.Value).ToList();
            if (words.Count == 0) return key;
            return string.Join(" ", words.Select((w, i) => i == 0 ? w : w.ToLowerInvariant()));
        }
    }
}
