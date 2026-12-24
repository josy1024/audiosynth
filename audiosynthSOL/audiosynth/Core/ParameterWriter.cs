using System;
using System.Collections.Generic;

namespace audiosynth.Core
{
    /// <summary>
    /// Writes registered values into the <see cref="GrooveboxState"/> and hands them on, clamped, to the
    /// engine and the knobs. The audio thread only ever gets these plain values.
    /// Undo is not here: <see cref="UndoHistory"/> takes whole-state steps (D24).
    /// </summary>
    public sealed class ParameterWriter
    {
        private readonly GrooveboxState state;
        private readonly Action<string, double> applyValue;
        private int applyDepth;

        /// <param name="applyValue">Pushes one clamped value towards the engine (lock-free values only).</param>
        public ParameterWriter(GrooveboxState state, Action<string, double> applyValue)
        {
            this.state = state;
            this.applyValue = applyValue;
        }

        /// <summary>True while values are pushed to the engine and the knobs.</summary>
        public bool IsApplying => applyDepth > 0;

        /// <summary>A control was turned. Ignored while values are applied: then it is only the echo of a
        /// knob that is being set in code (#28).</summary>
        public void SetFromControl(string address, double value)
        {
            if (IsApplying) return;
            Apply(new Dictionary<string, double> { [address] = value });
        }

        /// <summary>Apply a group of values, e.g. a style or the way back from its preview.</summary>
        public void Apply(IReadOnlyDictionary<string, double> changes)
        {
            applyDepth++;
            try
            {
                foreach (var change in changes)
                    applyValue(change.Key, state.Set(change.Key, change.Value));
            }
            finally { applyDepth--; }
        }
    }
}
