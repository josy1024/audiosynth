using System;
using System.Collections.Generic;

namespace audiosynth.Core
{
    /// <summary>◀ ▶ in SIMPLE (D34): the previous / next style in the order of the style popup, wrapping around.</summary>
    public static class StyleCycle
    {
        /// <summary>Index of the style to apply; -1 when there are none. Unknown current: ▶ starts at the first, ◀ at the last.</summary>
        public static int Next(IReadOnlyList<string> ids, string? currentId, int direction)
        {
            if (ids.Count == 0) return -1;
            int step = direction >= 0 ? 1 : -1;
            int at = -1;
            for (int i = 0; i < ids.Count; i++)
                if (string.Equals(ids[i], currentId, StringComparison.OrdinalIgnoreCase)) { at = i; break; }
            if (at < 0) return step > 0 ? 0 : ids.Count - 1;
            return ((at + step) % ids.Count + ids.Count) % ids.Count;
        }
    }

    /// <summary>
    /// Long left-click on a style card (D33, 0.5 s): the card's timer calls <see cref="TimerElapsed"/>
    /// while the button is still down; the Click that follows the release is then swallowed, so a
    /// hold listens in instead of choosing. Plain state machine, the form owns the timer.
    /// </summary>
    public sealed class HoldClick
    {
        public const int HoldMs = 500;
        private bool down;
        private bool fired;

        /// <summary>Left button pressed: start the timer.</summary>
        public void Pressed() { down = true; fired = false; }

        /// <summary>The timer ran out. True = this is a hold: listen in now.</summary>
        public bool TimerElapsed()
        {
            if (!down || fired) return false;
            fired = true;
            return true;
        }

        /// <summary>Left button released (before the Click event).</summary>
        public void Released() => down = false;

        /// <summary>From the Click handler: true = it was a hold, ignore this click.</summary>
        public bool SwallowClick()
        {
            bool swallow = fired;
            fired = false;
            return swallow;
        }
    }
}
