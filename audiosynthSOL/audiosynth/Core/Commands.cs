using System;
using System.Collections.Generic;

namespace audiosynth.Core
{
    /// <summary>Who asked for a change. Recorded on every command, so history, explanations
    /// and later taste learning can tell hand, recipe, import and mutate apart.</summary>
    public enum CommandSource
    {
        Hand,
        Recipe,
        Import,
        Mutate,
        Preset,
    }

    /// <summary>One named change: address → new value, applied as a unit with one snapshot.</summary>
    public sealed record GrooveboxCommand(
        string Name,
        CommandSource Source,
        IReadOnlyDictionary<string, double> Changes)
    {
        public static GrooveboxCommand Set(string address, double value, CommandSource source = CommandSource.Hand) =>
            new($"Set {address}", source, new Dictionary<string, double> { [address] = value });
    }

    /// <summary>
    /// Commands are the only change path. Execute snapshots before applying, so undo restores
    /// exactly; redo reapplies. The audio thread never sees commands — the apply callback hands
    /// it plain parameter values only. Rapid repeats of the same single-address hand change
    /// (a knob drag) coalesce into one undo step.
    /// </summary>
    public sealed class CommandHistory
    {
        private readonly GrooveboxState state;
        private readonly Action<string, double> applyValue;
        private readonly Stack<Entry> undoStack = new();
        private readonly Stack<Entry> redoStack = new();
        private DateTimeOffset lastExecuteAt = DateTimeOffset.MinValue;

        /// <param name="applyValue">Pushes one clamped value towards the engine (lock-free values only).</param>
        public CommandHistory(GrooveboxState state, Action<string, double> applyValue)
        {
            this.state = state;
            this.applyValue = applyValue;
        }

        private int applyDepth;

        /// <summary>True while values are pushed to the engine/UI. A UI control that echoes
        /// such a value back (knob ValueChanged → Execute) is ignored, so undo, redo and
        /// previews never create new entries or clear redo (#28).</summary>
        public bool IsApplying => applyDepth > 0;

        public bool CanUndo => undoStack.Count > 0;
        public bool CanRedo => redoStack.Count > 0;
        public string? LastCommandName => undoStack.Count > 0 ? undoStack.Peek().Command.Name : null;

        public void Execute(GrooveboxCommand command)
        {
            if (IsApplying) return; // echo from a control we are just setting
            var now = DateTimeOffset.UtcNow;
            var coalesce = undoStack.Count > 0
                && redoStack.Count == 0
                && now - lastExecuteAt < TimeSpan.FromMilliseconds(800)
                && SameSingleAddress(undoStack.Peek().Command, command);
            lastExecuteAt = now;

            if (!coalesce)
                undoStack.Push(new Entry(command, state.Snapshot()));
            redoStack.Clear();

            ApplyAll(command.Changes);
        }

        /// <summary>Preview changes: applied to state/engine, kept out of undo (spec D7).</summary>
        public void ApplyWithoutUndo(IReadOnlyDictionary<string, double> changes)
        {
            ApplyAll(changes);
        }

        /// <summary>Execute plus a pattern change, one snapshot, one undo step.</summary>
        public void Execute(GrooveboxCommand command, Action applyExtra)
        {
            if (IsApplying) return;
            undoStack.Push(new Entry(command, state.Snapshot()));
            redoStack.Clear();
            applyDepth++;
            try
            {
                foreach (var change in command.Changes)
                    applyValue(change.Key, state.Set(change.Key, change.Value));
                applyExtra();
            }
            finally { applyDepth--; }
        }

        private void ApplyAll(IReadOnlyDictionary<string, double> changes)
        {
            applyDepth++;
            try
            {
                foreach (var change in changes)
                    applyValue(change.Key, state.Set(change.Key, change.Value));
            }
            finally { applyDepth--; }
        }

        public bool Undo()
        {
            if (undoStack.Count == 0) return false;
            var entry = undoStack.Pop();
            redoStack.Push(new Entry(entry.Command, state.Snapshot()));
            Restore(entry.Before);
            return true;
        }

        public bool Redo()
        {
            if (redoStack.Count == 0) return false;
            var entry = redoStack.Pop();
            undoStack.Push(new Entry(entry.Command, state.Snapshot()));
            Restore(entry.Before);
            return true;
        }

        private void Restore(GrooveboxState snapshot)
        {
            var changed = new List<(string Address, double Value)>();
            foreach (var definition in state.Registry.All)
            {
                if (state.Get(definition.Address) != snapshot.Get(definition.Address))
                    changed.Add((definition.Address, snapshot.Get(definition.Address)));
            }
            state.RestoreFrom(snapshot);
            applyDepth++;
            try
            {
                foreach (var (address, value) in changed)
                    applyValue(address, value);
            }
            finally { applyDepth--; }
        }

        private static bool SameSingleAddress(GrooveboxCommand a, GrooveboxCommand b)
        {
            if (a.Source != CommandSource.Hand || b.Source != CommandSource.Hand) return false;
            if (a.Changes.Count != 1 || b.Changes.Count != 1) return false;
            foreach (var address in a.Changes.Keys)
                return b.Changes.ContainsKey(address);
            return false;
        }

        private sealed record Entry(GrooveboxCommand Command, GrooveboxState Before);
    }
}
