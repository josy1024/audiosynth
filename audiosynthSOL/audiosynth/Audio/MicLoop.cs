using System;
using System.Threading;

namespace audiosynth
{
    /// <summary>
    /// Single-producer / single-consumer float ring buffer without locks:
    /// the capture thread writes, the audio thread reads.
    /// </summary>
    public sealed class FloatRingBuffer
    {
        private readonly float[] data;
        private long writePos;
        private long readPos;

        public FloatRingBuffer(int capacity)
        {
            data = new float[Math.Max(16, capacity)];
        }

        public int Capacity => data.Length;

        public int Count => (int)(Volatile.Read(ref writePos) - Volatile.Read(ref readPos));

        /// <summary>Producer side. Samples that do not fit are dropped (the reader is far behind).</summary>
        public int Write(ReadOnlySpan<float> samples)
        {
            long w = Volatile.Read(ref writePos);
            long r = Volatile.Read(ref readPos);
            int free = data.Length - (int)(w - r);
            int n = Math.Min(free, samples.Length);
            for (int i = 0; i < n; i++) data[(w + i) % data.Length] = samples[i];
            Volatile.Write(ref writePos, w + n);
            return n;
        }

        /// <summary>Consumer side: read up to <c>destination.Length</c> samples, returns how many.</summary>
        public int Read(Span<float> destination)
        {
            long r = Volatile.Read(ref readPos);
            long w = Volatile.Read(ref writePos);
            int n = (int)Math.Min(w - r, destination.Length);
            for (int i = 0; i < n; i++) destination[i] = data[(r + i) % data.Length];
            Volatile.Write(ref readPos, r + n);
            return n;
        }

        /// <summary>Consumer side: throw away samples so at most <paramref name="keep"/> remain (re-sync after a stall).</summary>
        public void DropOldest(int keep)
        {
            long r = Volatile.Read(ref readPos);
            long w = Volatile.Read(ref writePos);
            if (w - r > keep) Volatile.Write(ref readPos, w - keep);
        }

        /// <summary>Consumer side.</summary>
        public void Clear() => Volatile.Write(ref readPos, Volatile.Read(ref writePos));
    }

    /// <summary>
    /// Microphone loop of one pattern (loop-pedal phase 2, v0.3.2): 1, 2 or 4 bars, REC → PLAY → DUB,
    /// hold = clear, one undo. Aligned to the bar where REC started; restarts every loop length (also after a
    /// BPM change: cut or padded with silence). Buffers are allocated up front, never on the audio thread.
    /// </summary>
    public sealed class MicLoop : LoopStateMachine
    {
        public static readonly int[] AllowedBars = { 1, 2, 4 };
        public const int MaxBars = 4;

        private float[] buffer;
        private float[] undo;
        private int length;
        private int undoLength;
        private int undoBars = 1;
        private LoopCommand? armedBy;   // the tap or New that waits for the bar
        private LoopCommand? undoOwner; // what the undo snapshot belongs to
        private int passLatency;        // fixed when a pass starts, see LatencySamples
        private bool hasContent;
        private bool undoHadContent;
        private bool hasUndo;
        private int position;
        private int barInLoop;
        private bool passJustStarted;
        private bool oneRound;
        private int dubBarsSincePass;
        private bool dubPassJustStarted;
        private int bars = 1;
        private int requestedBars = 1;
        private Func<long> stepSamples;

        /// <param name="maxSamples">Biggest loop: 4 bars at the slowest tempo.</param>
        /// <param name="stepSamples">Current nominal 16th length in samples (from the sequencer).</param>
        public MicLoop(int maxSamples, Func<long> stepSamples)
        {
            buffer = new float[Math.Max(1, maxSamples)];
            undo = new float[buffer.Length];
            this.stepSamples = stepSamples;
        }

        /// <summary>Where the current 16th length comes from (re-bound when a rebuilt engine adopts the loop).</summary>
        public void BindTempo(Func<long> stepSamples) => this.stepSamples = stepSamples;

        /// <summary>Loop length in bars, fixed at REC.</summary>
        public int Bars => bars;
        public int LengthSamples => length;
        public bool HasAudio => hasContent;
        /// <summary>Playback position in samples (audio thread).</summary>
        public int Position => position;

        /// <summary>Length for the next REC: 1, 2 or 4 bars.</summary>
        public int RequestedBars
        {
            get => requestedBars;
            set => requestedBars = Array.IndexOf(AllowedBars, value) >= 0 ? value : 1;
        }

        /// <summary>D71: + On top from SIMPLE stops after one round (set from the UI like
        /// <see cref="RequestedBars"/>); ADVANCED leaves it off and DUB runs until stopped.</summary>
        public bool OneRound
        {
            get => oneRound;
            set => oneRound = value;
        }

        /// <summary>D70 New: from Playing, arm a fresh take without clearing. The old loop
        /// keeps playing until the bar, then BeginPass(record: true) snapshots it as undo,
        /// so ↶ brings it back. Not Clear + Toggle: that would snapshot an empty buffer.</summary>
        public void Replace()
        {
            if (State == LoopState.Playing) State = LoopState.ArmedRec;
        }

        private bool IsArmed => State is LoopState.ArmedRec or LoopState.ArmedDub;

        /// <summary>Remember which command armed the pass, so its ↶ step finds it again.</summary>
        public void ArmedBy(LoopCommand command) => armedBy = IsArmed ? command : null;

        /// <summary>Clear, and let the snapshot belong to <paramref name="command"/>.</summary>
        public void Clear(LoopCommand command)
        {
            if (!hasContent) { Clear(); return; }
            Clear();
            undoOwner = command;
        }

        /// <summary>Nothing recorded: only stop waiting. The snapshot may still hold the take of the
        /// clear before, a second one must not overwrite it (D121).</summary>
        public override void Clear()
        {
            if (!hasContent)
            {
                State = LoopState.Empty;
                armedBy = null;
                return;
            }
            base.Clear();
            armedBy = null;
            undoOwner = null;
        }

        /// <summary>↶ while waiting for the bar only cancels: nothing was recorded yet, and the snapshot
        /// is still the one from before the take that plays now.</summary>
        public override void Undo()
        {
            if (IsArmed)
            {
                State = hasContent ? LoopState.Playing : LoopState.Empty;
                armedBy = null;
                return;
            }
            base.Undo();
        }

        /// <summary>Take back exactly what <paramref name="command"/> did. A New that was cancelled before
        /// the bar changed nothing, so its ↶ changes nothing either. False = not this loop's command.</summary>
        public bool UndoCommand(LoopCommand command)
        {
            bool waiting = IsArmed && ReferenceEquals(armedBy, command);
            if (!waiting && !ReferenceEquals(undoOwner, command)) return false;
            if (!waiting && IsArmed) Undo(); // another pass waits: cancel it first
            Undo();
            return true;
        }

        protected override LoopState ArmedRecCancelled =>
            hasContent ? LoopState.Playing : LoopState.Empty;

        /// <summary>Feedback per DUB pass (1 = older layers stay, 0.89 ≈ −1 dB).</summary>
        public float Feedback { get; set; } = 0.891f;

        /// <summary>Recorded samples are written this many samples earlier: output + input latency.
        /// Read once when a pass starts: another voice in the middle of a take must not make the write position jump.</summary>
        public int LatencySamples { get; set; }

        protected override void SaveUndo()
        {
            Array.Copy(buffer, undo, length);
            undoLength = length;
            undoBars = bars;
            undoHadContent = hasContent;
            hasUndo = true;
        }

        protected override void BeginPass(bool record)
        {
            SaveUndo();
            undoOwner = armedBy;
            armedBy = null;
            passLatency = LatencySamples;

            if (record)
            {
                bars = requestedBars;
                length = (int)Math.Clamp(bars * 16L * stepSamples(), 1, buffer.Length);
                Array.Clear(buffer, 0, length);
                position = 0;
                barInLoop = 0;
                passJustStarted = true;
                hasContent = true;
            }
            else
            {
                // D71: count bars since this pass started; it may begin in bar 2.
                dubBarsSincePass = 0;
                dubPassJustStarted = true;
            }
        }

        protected override void ClearContent()
        {
            hasContent = false;
            length = 0;
            position = 0;
        }

        protected override bool RestoreSnapshot()
        {
            if (!hasUndo) return false;
            (buffer, undo) = (undo, buffer);
            length = undoLength;
            bars = undoBars; // the restart counts bars, so the length alone is not enough
            hasContent = undoHadContent;
            hasUndo = false;
            undoOwner = null;
            if (barInLoop >= bars) // back to a shorter loop: stay on the bar line, no silent rest
            {
                barInLoop %= bars;
                if (length > 0) position %= length;
            }
            return true;
        }

        protected override bool HasContent => hasContent;

        protected override void BarStarted()
        {
            if (passJustStarted)
            {
                passJustStarted = false;
                return;
            }
            if (!hasContent) return;
            barInLoop++;
            if (barInLoop >= bars)
            {
                barInLoop = 0;
                position = 0;
                // REC has a fixed length: after one full pass it plays back on its own
                if (State == LoopState.Recording) State = LoopState.Playing;
            }
            // D71: one round of + On top, counted from the pass start (not from position 0,
            // the pass may start in bar 2); the bar it started on does not count.
            if (State == LoopState.Dubbing && oneRound)
            {
                if (dubPassJustStarted) dubPassJustStarted = false;
                else if (++dubBarsSincePass >= bars) State = LoopState.Playing;
            }
        }

        /// <summary>Restart the loop from its beginning (sequencer started again).</summary>
        public void Rewind()
        {
            position = 0;
            barInLoop = 0;
            passJustStarted = State == LoopState.Recording;
            dubBarsSincePass = 0;
            dubPassJustStarted = State == LoopState.Dubbing;
        }

        /// <summary>One sample while the sequencer runs: returns the loop playback, records <paramref name="micIn"/> when recording.</summary>
        public float Process(float micIn)
        {
            if (!hasContent || length <= 0) return 0f;

            float output = position < length ? buffer[position] : 0f;

            var state = State;
            if (state is LoopState.Recording or LoopState.Dubbing)
            {
                int w = position - passLatency;
                w %= length;
                if (w < 0) w += length;
                if (position < length + passLatency)
                {
                    buffer[w] = state == LoopState.Recording ? micIn : buffer[w] * Feedback + micIn;
                }
                if (state == LoopState.Recording) output = 0f; // nothing to hear yet
            }

            position++;
            return output;
        }

        /// <summary>Copy of the loop audio (UI thread). Only while not recording.</summary>
        public float[] ExportSamples()
        {
            if (!hasContent || length <= 0) return Array.Empty<float>();
            var copy = new float[length];
            Array.Copy(buffer, copy, length);
            return copy;
        }
    }
}
