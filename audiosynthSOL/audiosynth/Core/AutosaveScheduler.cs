using System;

namespace audiosynth.Core
{
    /// <summary>
    /// When to autosave the session (josy, 2026-12-19, app-settings D17): 3 s after the last change,
    /// and at the latest 60 s after the first unsaved change while things keep changing.
    /// The form shows it a snapshot (the session JSON) about once a second; comparing snapshots
    /// catches every change without hooking every knob.
    /// </summary>
    public sealed class AutosaveScheduler
    {
        public static readonly TimeSpan QuietTime = TimeSpan.FromSeconds(3);
        public static readonly TimeSpan MaxUnsaved = TimeSpan.FromSeconds(60);

        private string? saved;     // what is on disk (or what the app started with)
        private string? lastSeen;
        private DateTime lastChange;
        private DateTime? dirtySince;

        /// <summary>Feed the current snapshot. Returns true when it should be saved now;
        /// call <see cref="Saved"/> after a successful save.</summary>
        public bool Observe(string snapshot, DateTime now)
        {
            if (saved == null)
            {
                // The state the app started with is already on disk (or is the default).
                saved = lastSeen = snapshot;
                return false;
            }

            if (snapshot != lastSeen)
            {
                lastSeen = snapshot;
                lastChange = now;
            }

            if (snapshot == saved)
            {
                dirtySince = null;
                return false;
            }

            dirtySince ??= now;
            return now - lastChange >= QuietTime || now - dirtySince.Value >= MaxUnsaved;
        }

        /// <summary>The snapshot that was written.</summary>
        public void Saved(string snapshot)
        {
            saved = snapshot;
            dirtySince = null;
        }
    }
}
