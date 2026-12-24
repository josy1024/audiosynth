namespace audiosynth.Core
{
    /// <summary>
    /// Holds the player's own sound while another one is only on trial: a style preview, later the learning
    /// path (docs/specs/learn-path.md D101). As long as it is held, every save (autosave, closing, crash)
    /// writes the own sound (#149). Window, devices and other choices are saved as they are now.
    /// </summary>
    public sealed class SoundHold
    {
        private SessionState? own;

        public bool Active => own != null;

        /// <summary>Call before the other sound is applied. A second call keeps the first own sound.</summary>
        public void Hold(SessionState session) => own ??= session;

        /// <summary>The sound now playing is the player's own again: taken over, or the old one is back.</summary>
        public void Release() => own = null;

        /// <summary>The session to save: <paramref name="current"/>, with the own sound while one is held.</summary>
        public SessionState Keep(SessionState current)
        {
            if (own == null) return current;
            current.State = own.State;
            current.SoundName = own.SoundName;
            current.SoundChanged = own.SoundChanged;
            current.StyleId = own.StyleId;
            return current;
        }
    }
}
