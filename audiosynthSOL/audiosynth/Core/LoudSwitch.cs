using System;
using System.Threading;

namespace audiosynth.Core
{
    /// <summary>LOUD (D127): off, waits for the bar, on, waits for the bar to end.</summary>
    public enum LoudState { Off, Arming, On, Ending }

    /// <summary>
    /// The LOUD switch. A press waits for the next bar, a second press before that bar takes it back. The window
    /// presses, the audio thread reports the bars: every step is one compare-and-swap, no lock.
    /// </summary>
    public sealed class LoudSwitch
    {
        private int state;

        public LoudState State => (LoudState)Volatile.Read(ref state);

        /// <summary>The loud sound plays now.</summary>
        public bool IsLoud => State is LoudState.On or LoudState.Ending;

        /// <summary><see cref="IsLoud"/> changed. Comes from the audio thread at a bar line.</summary>
        public event Action? Changed;

        /// <param name="playing">While stopped there is no bar to wait for: it switches at once.</param>
        public void Press(bool playing) => Move(s => s switch
        {
            LoudState.Off => playing ? LoudState.Arming : LoudState.On,
            LoudState.Arming => LoudState.Off,
            LoudState.On => playing ? LoudState.Ending : LoudState.Off,
            _ => LoudState.On,
        });

        /// <summary>A bar starts, or the sequencer stopped while the switch was waiting.</summary>
        public void OnBarStarted() => Move(s => s switch
        {
            LoudState.Arming => LoudState.On,
            LoudState.Ending => LoudState.Off,
            _ => s,
        });

        /// <summary>Off at once: another sound comes.</summary>
        public void Cancel() => Move(_ => LoudState.Off);

        private void Move(Func<LoudState, LoudState> next)
        {
            while (true)
            {
                int before = Volatile.Read(ref state), after = (int)next((LoudState)before);
                if (before == after) return;
                if (Interlocked.CompareExchange(ref state, after, before) != before) continue;
                static bool Loud(int s) => (LoudState)s is LoudState.On or LoudState.Ending;
                if (Loud(before) != Loud(after)) Changed?.Invoke();
                return;
            }
        }
    }
}
