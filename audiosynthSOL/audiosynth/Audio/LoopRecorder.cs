using System;
using System.Collections.Generic;
using System.Threading;

namespace audiosynth
{
    /// <summary>Loop pedal states (loop-pedal spec D1, D2, D5).</summary>
    public enum LoopState
    {
        Empty = 0,
        ArmedRec = 1,
        Recording = 2,
        Playing = 3,
        ArmedDub = 4,
        Dubbing = 5
    }

    public enum LoopCommandKind { Toggle, Clear, Undo, Replace }

    public enum LoopTarget { BassLoop, MicLoop, HighLoop }

    /// <summary>UI → audio thread: a loop switch event, applied at the start of the next audio block.</summary>
    public sealed class LoopCommand
    {
        public LoopCommandKind Kind { get; init; }
        public LoopTarget Target { get; init; }
        /// <summary>Mic loop length chosen before REC: 1, 2 or 4 bars.</summary>
        public int MicBars { get; init; } = 1;
        /// <summary>D71: + On top from SIMPLE stops after one round; ADVANCED DUB runs on.</summary>
        public bool MicOneRound { get; init; }
        /// <summary>Undo only: the tap, New or clear this ↶ step belongs to. The mic loop then takes back
        /// exactly that one: still waiting = cancel, never started = nothing. null = the last pass.</summary>
        public LoopCommand? UndoOf { get; init; }
    }

    /// <summary>
    /// One loop switch: REC → PLAY → DUB → PLAY → DUB …, armed states wait for the next bar,
    /// hold = clear, one level of undo. Runs on the audio thread; <see cref="State"/> is readable from the UI.
    /// </summary>
    public abstract class LoopStateMachine
    {
        private int state = (int)LoopState.Empty;

        /// <summary>Published for the UI timer.</summary>
        public LoopState State
        {
            get => (LoopState)Volatile.Read(ref state);
            protected set => Volatile.Write(ref state, (int)value);
        }

        public bool IsRecording => State is LoopState.Recording or LoopState.Dubbing;

        /// <summary>Switch tap. Armed states start at the next bar (<see cref="OnBarStarted"/>).</summary>
        public virtual void Toggle()
        {
            State = State switch
            {
                LoopState.Empty => LoopState.ArmedRec,
                LoopState.ArmedRec => ArmedRecCancelled,
                LoopState.Recording => LoopState.Playing,
                LoopState.Playing => LoopState.ArmedDub,
                LoopState.ArmedDub => LoopState.Playing,
                LoopState.Dubbing => LoopState.Playing,
                _ => LoopState.Empty
            };
        }

        /// <summary>Called on the audio thread at step 1 of every bar.</summary>
        public void OnBarStarted()
        {
            switch (State)
            {
                case LoopState.ArmedRec:
                    BeginPass(record: true);
                    State = LoopState.Recording;
                    break;
                case LoopState.ArmedDub:
                    BeginPass(record: false);
                    State = LoopState.Dubbing;
                    break;
            }
            BarStarted();
        }

        /// <summary>Hold the switch 1 s: lane emptied, next tap = REC. Undo brings the content back.</summary>
        public virtual void Clear()
        {
            SaveUndo();
            ClearContent();
            State = LoopState.Empty;
        }

        /// <summary>Restore the lane to how it was before the last pass started (one level).</summary>
        public virtual void Undo()
        {
            if (!RestoreSnapshot()) return;
            State = HasContent ? LoopState.Playing : LoopState.Empty;
        }

        /// <summary>Snapshot for undo; REC also empties the lane.</summary>
        protected abstract void BeginPass(bool record);
        /// <summary>Snapshot for undo only (before a clear).</summary>
        protected abstract void SaveUndo();
        protected abstract void ClearContent();
        protected abstract bool RestoreSnapshot();
        protected abstract bool HasContent { get; }
        /// <summary>Cancelling an armed REC: the mic loop returns to Playing when a take
        /// exists (D70, a cancelled New); the note loops keep going to Empty.</summary>
        protected virtual LoopState ArmedRecCancelled => LoopState.Empty;
        protected virtual void BarStarted() { }
    }

    /// <summary>
    /// Note loop on the BASS lane (loop-pedal phase 1, v0.3.1): records live notes into the current Pattern A/B.
    /// Nearest step (D10), gate from key length (D11), legato → slide on the previous step (D11b),
    /// pitch relative to root + current transposition (D12), overdub replaces only played steps (D4).
    /// </summary>
    public sealed class NoteLoopRecorder : LoopStateMachine
    {
        public const int MinOffset = -24;
        public const int MaxOffset = 36;

        private readonly StepSequencer sequencer;
        private readonly SequencerStep[] undoA = new SequencerStep[16];
        private readonly SequencerStep[] undoB = new SequencerStep[16];
        private bool hasUndo;

        private sealed class HeldNote
        {
            public SequencerPatternChoice Pattern;
            public int Step;
            public long StartSample;
        }

        private readonly Dictionary<int, HeldNote> held = new();
        private int lastHeldId = int.MinValue;

        public NoteLoopRecorder(StepSequencer sequencer)
        {
            this.sequencer = sequencer;
        }

        protected override void BeginPass(bool record)
        {
            SaveUndo();
            if (record) sequencer.ClearPattern(sequencer.CurrentPatternChoice);
        }

        protected override void SaveUndo()
        {
            Array.Copy(sequencer.ExportPattern(SequencerPatternChoice.PatternA), undoA, 16);
            Array.Copy(sequencer.ExportPattern(SequencerPatternChoice.PatternB), undoB, 16);
            hasUndo = true;
        }

        protected override void ClearContent()
        {
            sequencer.ClearPattern(sequencer.CurrentPatternChoice);
            held.Clear();
        }

        protected override bool RestoreSnapshot()
        {
            if (!hasUndo) return false;
            sequencer.ImportPattern(SequencerPatternChoice.PatternA, undoA);
            sequencer.ImportPattern(SequencerPatternChoice.PatternB, undoB);
            hasUndo = false;
            held.Clear();
            return true;
        }

        protected override bool HasContent => true; // the pattern always plays, whatever is in it

        /// <summary>Semitones from the root, minus the transposition at record time, folded by octaves into −24 … +36.</summary>
        public static int OffsetFor(double frequency, double rootFrequency, int transposition)
        {
            int semis = (int)Math.Round(12.0 * Math.Log2(frequency / rootFrequency)) - transposition;
            while (semis > MaxOffset) semis -= 12;
            while (semis < MinOffset) semis += 12;
            return semis;
        }

        /// <summary>A live note started (audio thread). <paramref name="id"/> identifies the key.</summary>
        public void NoteOn(int id, double frequency, long sampleClock)
        {
            if (!IsRecording || !sequencer.IsRunning || sequencer.CurrentStepIndex < 0) return;

            int step = (int)Math.Round(sequencer.CurrentStepPosition) % 16;
            var pattern = sequencer.CurrentPatternChoice;
            int offset = OffsetFor(frequency, sequencer.BaseRootFrequency, sequencer.TranspositionSemitones);

            // Legato: the previous key is still down → it slides into this one
            if (held.Count > 0 && held.TryGetValue(lastHeldId, out var previous) && previous.Step != step)
            {
                var prev = sequencer.GetStep(previous.Pattern, previous.Step);
                prev.Slide = true;
                sequencer.SetStep(previous.Pattern, previous.Step, prev);
            }

            sequencer.SetStep(pattern, step, new SequencerStep(true, offset, SequencerStep.MaxGate));
            held[id] = new HeldNote { Pattern = pattern, Step = step, StartSample = sampleClock };
            lastHeldId = id;
        }

        /// <summary>The key went up: gate = how long it was held, in steps (0.1 … 0.95).</summary>
        public void NoteOff(int id, long sampleClock, long releaseDelaySamples = 0)
        {
            if (!held.Remove(id, out var note)) return;
            long length = Math.Max(0, sampleClock - note.StartSample - releaseDelaySamples);
            float gate = Math.Clamp(length / (float)Math.Max(1, sequencer.StepSampleLength), SequencerStep.MinGate, SequencerStep.MaxGate);
            var s = sequencer.GetStep(note.Pattern, note.Step);
            if (!s.Active) return;
            s.GateLength = gate;
            sequencer.SetStep(note.Pattern, note.Step, s);
        }
    }
}

namespace audiosynth
{
    /// <summary>
    /// HIGH loop (D39, josy 2026-12-20): like the bass note loop, but live notes played on the HIGH
    /// track go into the HIGH line of the Vox voice. One HIGH loop (no slots yet), nearest step,
    /// gate from how long the key was held, pitch relative to the root and the transposition.
    /// REC empties the line, DUB replaces only the steps you play. Runs on the audio thread.
    /// </summary>
    public sealed class HighLoopRecorder : LoopStateMachine
    {
        public const int MinOffset = -24;
        public const int MaxOffset = 48;
        public const float DefaultGate = 0.8f;

        private readonly StepSequencer sequencer;
        private readonly VoxVoice voice;
        private HighStep[]? undo;
        private bool hasUndo;
        private readonly Dictionary<int, (int Step, long Start)> held = new();

        public HighLoopRecorder(StepSequencer sequencer, VoxVoice voice)
        {
            this.sequencer = sequencer;
            this.voice = voice;
        }

        private HighStep[] Working() => voice.Line ?? new HighStep[VoxVoice.StepCount];

        protected override void BeginPass(bool record)
        {
            SaveUndo();
            if (record) voice.Line = null;
        }

        protected override void SaveUndo()
        {
            undo = voice.Line;
            hasUndo = true;
        }

        protected override void ClearContent()
        {
            voice.Line = null;
            held.Clear();
        }

        protected override bool RestoreSnapshot()
        {
            if (!hasUndo) return false;
            voice.Line = undo;
            hasUndo = false;
            held.Clear();
            return true;
        }

        protected override bool HasContent => voice.Line != null;

        /// <summary>Semitones from the root, minus the transposition, folded by octaves into −24 … +48.</summary>
        public static int OffsetFor(double frequency, double rootFrequency, int transposition)
        {
            int semis = (int)Math.Round(12.0 * Math.Log2(frequency / rootFrequency)) - transposition;
            while (semis > MaxOffset) semis -= 12;
            while (semis < MinOffset) semis += 12;
            return semis;
        }

        public void NoteOn(int id, double frequency, long sampleClock, float velocity = 0.9f)
        {
            if (!IsRecording || !sequencer.IsRunning || sequencer.CurrentStepIndex < 0) return;
            int step = (int)Math.Round(sequencer.CurrentStepPosition) % VoxVoice.StepCount;
            int offset = OffsetFor(frequency, sequencer.BaseRootFrequency, sequencer.TranspositionSemitones);
            var line = Working();
            line[step] = new HighStep(true, offset, DefaultGate, velocity);
            voice.Line = line;
            held[id] = (step, sampleClock);
        }

        public void NoteOff(int id, long sampleClock, long releaseDelaySamples = 0)
        {
            if (!held.Remove(id, out var note)) return;
            long length = Math.Max(0, sampleClock - note.Start - releaseDelaySamples);
            float gate = Math.Clamp(length / (float)Math.Max(1, sequencer.StepSampleLength), 0.1f, 0.95f);
            var line = voice.Line;
            if (line == null || !line[note.Step].Active) return;
            line[note.Step] = line[note.Step] with { Gate = gate };
            voice.Line = line;
        }
    }
}
