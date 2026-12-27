using System.Windows.Forms;
using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Note loop on the BASS lane (v0.3.1, loop-pedal spec phase 1).</summary>
public class NoteLoopTests
{
    private const int Rate = 44100;
    private const int Step = 5292; // 125 BPM

    private sealed class Rig
    {
        public readonly MasterGrooveboxProvider Box = new(Rate);
        private readonly float[] frame = new float[2];

        public Rig()
        {
            Box.Sequencer.BPM = 125;
        }

        /// <summary>Run whole samples (one frame per Read, so queued commands apply exactly here).</summary>
        public void Run(int samples)
        {
            for (int i = 0; i < samples; i++) Box.Read(frame, 0, 2);
        }

        public void Cmd(LoopCommandKind kind) => Box.Enqueue(new LoopCommand { Kind = kind, Target = LoopTarget.BassLoop });

        public void Down(Keys key, double hz) => Box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Source = key, Frequency = (float)hz });
        public void Up(Keys key, int delayMs = 0) => Box.Enqueue(new NoteCommand { Action = NoteAction.NoteOff, Source = key, ReleaseDelayMs = delayMs });

        public SequencerStep Step(int i) => Box.Sequencer.GetStep(i);

        /// <summary>Start the sequencer, arm REC; recording starts on step 1 at once (D5).</summary>
        public void StartRecording()
        {
            Box.Sequencer.Start();
            Cmd(LoopCommandKind.Toggle);
            Run(1);
            Assert.Equal(LoopState.Recording, Box.BassLoop.State);
        }
    }

    private static double Hz(int semisFromA1) => 55.0 * Math.Pow(2, semisFromA1 / 12.0);

    [Fact]
    public void Rec_while_stopped_starts_on_step_one_and_keeps_the_pattern()
    {
        var r = new Rig();
        var before = r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA);
        Assert.Contains(before, s => s.Active);
        r.StartRecording();
        Assert.Equal(before, r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA));
        Assert.Equal(0, r.Box.Sequencer.CurrentStepIndex);
    }

    [Fact]
    public void Arming_while_running_waits_for_the_next_bar()
    {
        var r = new Rig();
        r.Box.Sequencer.Start();
        r.Run(Step * 5);
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(1);
        Assert.Equal(LoopState.ArmedRec, r.Box.BassLoop.State);
        r.Run(Step * 11);
        Assert.Equal(LoopState.Recording, r.Box.BassLoop.State);
    }

    [Fact]
    public void First_rec_replaces_only_played_steps_and_undo_brings_them_back() // D124
    {
        var r = new Rig();
        var before = r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA);
        r.StartRecording();
        r.Run(Step * 4 - 1);
        r.Down(Keys.C, Hz(10)); r.Run(500); r.Up(Keys.C); r.Run(1);
        r.Cmd(LoopCommandKind.Toggle); r.Run(1);

        Assert.Equal(10, r.Step(4).NoteOffset);
        Assert.All(Enumerable.Range(0, 16).Where(i => i != 4), i => Assert.Equal(before[i], r.Step(i)));

        r.Cmd(LoopCommandKind.Undo); r.Run(1);
        Assert.Equal(before, r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA));
    }

    [Theory]
    [InlineData(0.3, 4)]  // 30 % into step 5 → step 5
    [InlineData(0.7, 5)]  // 70 % → nearest is step 6
    public void Notes_go_to_the_nearest_step(double fraction, int expected)
    {
        var r = new Rig();
        r.StartRecording();
        r.Run(Step * 4 - 1 + (int)(Step * fraction));
        r.Down(Keys.C, Hz(12));
        r.Run(Step / 2);
        r.Up(Keys.C);
        r.Run(1);
        Assert.True(r.Step(expected).Active);
        Assert.Equal(12, r.Step(expected).NoteOffset);
    }

    [Fact]
    public void Rounding_past_step_16_lands_on_step_1()
    {
        var r = new Rig();
        r.StartRecording();
        r.Run(Step * 15 + (int)(Step * 0.8));
        r.Down(Keys.C, Hz(7));
        r.Run(100);
        r.Up(Keys.C);
        r.Run(1);
        Assert.True(r.Step(0).Active);
        Assert.Equal(7, r.Step(0).NoteOffset);
    }

    [Fact]
    public void Gate_comes_from_how_long_the_key_was_held()
    {
        var r = new Rig();
        r.StartRecording();
        r.Run(Step * 2 - 1);
        r.Down(Keys.C, Hz(0));
        r.Run(Step / 2 + (int)(0.05 * Rate)); // held half a step, NoteOff sent 50 ms late
        r.Up(Keys.C, delayMs: 50);
        r.Run(1);
        Assert.Equal(0.5f, r.Step(2).GateLength, 1);

        // Longer than a step: cut to one step
        r.Down(Keys.D, Hz(2));
        r.Run(Step * 3);
        r.Up(Keys.D);
        r.Run(1);
        int s = Enumerable.Range(0, 16).First(i => r.Step(i).Active && r.Step(i).NoteOffset == 2);
        Assert.Equal(SequencerStep.MaxGate, r.Step(s).GateLength, 3);
    }

    [Fact]
    public void Overlapping_keys_set_slide_on_the_previous_step()
    {
        var r = new Rig();
        r.StartRecording();
        r.Run(Step * 4 - 1);
        r.Down(Keys.C, Hz(0));
        r.Run(Step);
        r.Down(Keys.D, Hz(3)); // C still held → legato
        r.Run(Step / 2);
        r.Up(Keys.C);
        r.Up(Keys.D);
        r.Run(1);
        Assert.True(r.Step(4).Slide);
        Assert.False(r.Step(5).Slide);
        Assert.Equal(3, r.Step(5).NoteOffset);
        Assert.Equal(0, r.Step(5).Octave);
    }

    [Fact]
    public void Pitch_is_recorded_relative_to_the_current_transposition()
    {
        var r = new Rig();
        r.Box.Sequencer.TranspositionSemitones = 5;
        r.StartRecording();
        r.Run(Step - 1);
        r.Down(Keys.C, Hz(12)); // you hear A2
        r.Run(200);
        r.Up(Keys.C);
        r.Run(1);
        Assert.Equal(7, r.Step(1).NoteOffset);
        Assert.Equal(Hz(12), r.Box.Sequencer.StepFrequency(r.Step(1)), 3); // plays back what you heard
    }

    [Theory]
    [InlineData(60, 36)]
    [InlineData(-30, -18)]
    public void Pitches_out_of_range_are_folded_by_octaves(int semis, int expected)
    {
        Assert.Equal(expected, NoteLoopRecorder.OffsetFor(Hz(semis), 55.0, 0));
    }

    [Fact]
    public void Switch_cycles_rec_play_dub_play()
    {
        var r = new Rig();
        r.StartRecording();
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(1);
        Assert.Equal(LoopState.Playing, r.Box.BassLoop.State);
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(1);
        Assert.Equal(LoopState.ArmedDub, r.Box.BassLoop.State);
        r.Run(Step * 16);
        Assert.Equal(LoopState.Dubbing, r.Box.BassLoop.State);
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(1);
        Assert.Equal(LoopState.Playing, r.Box.BassLoop.State);
    }

    [Fact]
    public void Overdub_replaces_only_played_steps_and_undo_brings_them_back()
    {
        var r = new Rig();
        r.StartRecording();
        r.Run(Step * 2 - 1);
        r.Down(Keys.C, Hz(0)); r.Run(500); r.Up(Keys.C); r.Run(1);       // step 3
        r.Run(Step * 4 - 502);
        r.Down(Keys.D, Hz(5)); r.Run(500); r.Up(Keys.D); r.Run(1);       // step 7
        r.Cmd(LoopCommandKind.Toggle); r.Run(1);                          // PLAY
        var afterRec = r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA);

        r.Cmd(LoopCommandKind.Toggle); r.Run(1);                          // armed DUB
        int toBar = Step * 16 - r.Box.Sequencer.CurrentStepIndex * Step;
        r.Run(toBar + Step * 6);                                          // dubbing, at step 7
        Assert.Equal(LoopState.Dubbing, r.Box.BassLoop.State);
        r.Down(Keys.E, Hz(10)); r.Run(500); r.Up(Keys.E); r.Run(1);
        r.Cmd(LoopCommandKind.Toggle); r.Run(1);

        Assert.Equal(10, r.Step(6).NoteOffset);                           // played step replaced
        Assert.True(r.Step(2).Active);                                    // others kept
        Assert.Equal(0, r.Step(2).NoteOffset);

        r.Cmd(LoopCommandKind.Undo); r.Run(1);
        Assert.Equal(afterRec, r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA));
    }

    [Fact]
    public void Hold_clear_empties_the_lane_and_next_tap_is_rec()
    {
        var r = new Rig();
        r.Box.Sequencer.Start();
        r.Run(10);
        r.Cmd(LoopCommandKind.Clear);
        r.Run(1);
        Assert.Equal(LoopState.Empty, r.Box.BassLoop.State);
        Assert.All(Enumerable.Range(0, 16), i => Assert.False(r.Step(i).Active));
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(1);
        Assert.Equal(LoopState.ArmedRec, r.Box.BassLoop.State);
    }

    [Fact]
    public void Undo_after_hold_clear_brings_the_pattern_back()
    {
        var r = new Rig();
        var before = r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA);
        r.Cmd(LoopCommandKind.Clear);
        r.Run(1);
        Assert.False(r.Step(0).Active);
        r.Cmd(LoopCommandKind.Undo);
        r.Run(1);
        Assert.Equal(before, r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA));
        Assert.Equal(LoopState.Playing, r.Box.BassLoop.State);
    }

    [Fact]
    public void Recording_goes_into_the_selected_pattern()
    {
        var r = new Rig();
        var a = r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA);
        r.Box.Sequencer.CurrentPatternChoice = SequencerPatternChoice.PatternB;
        r.StartRecording();
        r.Run(Step - 1);
        r.Down(Keys.C, Hz(3)); r.Run(100); r.Up(Keys.C); r.Run(1);
        Assert.Equal(a, r.Box.Sequencer.ExportPattern(SequencerPatternChoice.PatternA));
        Assert.True(r.Box.Sequencer.GetStep(SequencerPatternChoice.PatternB, 1).Active);
    }

    [Fact]
    public void Live_note_has_priority_over_the_sequencer()
    {
        var r = new Rig();
        r.Box.Sequencer.Start();
        r.Down(Keys.C, 220.0);
        r.Run(Step * 3);
        Assert.Equal(220.0, r.Box.BassVoice.Frequency, 3); // the sequencer did not retrigger with its own notes
        r.Up(Keys.C);
        r.Run(Step * 2);
        Assert.NotEqual(220.0, r.Box.BassVoice.Frequency, 3); // and takes over again after release
    }

    [Fact]
    public void Live_legato_glides_and_returns_to_the_held_key()
    {
        var r = new Rig();
        r.Box.BassVoice.SlideTimeMs = 20;
        r.Down(Keys.C, 110.0);
        r.Run(1000);
        r.Down(Keys.D, 220.0);
        r.Run(10);
        Assert.InRange(r.Box.BassVoice.Frequency, 110.5, 219.0); // gliding, not jumped
        Assert.NotEqual(ADSR.EnvelopeState.Attack, r.Box.BassVoice.AmpEnvelopeState);
        r.Run(2000);
        Assert.Equal(220.0, r.Box.BassVoice.Frequency, 2);
        r.Up(Keys.D);
        r.Run(2000);
        Assert.Equal(110.0, r.Box.BassVoice.Frequency, 2);
        Assert.True(r.Box.BassVoice.IsActive);
        r.Up(Keys.C);
        r.Run(Rate);
        Assert.False(r.Box.BassVoice.IsActive);
    }
}
