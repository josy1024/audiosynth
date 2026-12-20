using System.Windows.Forms;

namespace audiosynth
{
    public enum NoteAction
    {
        NoteOn,
        NoteOff,
        UpdateNote
    }

    /// <summary>
    /// A note event for the bass voice. Created on the UI thread (later also by MIDI input),
    /// queued in <see cref="MasterGrooveboxProvider"/> and applied on the audio thread at the start of the next block.
    /// </summary>
    public sealed class NoteCommand
    {
        public NoteAction Action { get; init; }

        /// <summary>Which input produced the note. For now the computer keyboard key.</summary>
        public Keys Source { get; init; }

        public float Frequency { get; init; }
        public WaveType WaveType { get; init; }

        /// <summary>NoteOff only: how long after the key went up this event was sent (the UI debounces key-up), so the loop recorder measures the real key length.</summary>
        public int ReleaseDelayMs { get; init; }

        /// <summary>D59: a click preview (a step or the whale picture). Always plays on the bass voice,
        /// never on HIGH, and never goes into a loop recording.</summary>
        public bool Preview { get; init; }
    }
}
