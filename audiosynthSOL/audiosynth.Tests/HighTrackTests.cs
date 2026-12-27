using System.Windows.Forms;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>HIGH track (loop-pedal D19, D26, D38, D39): step editing, live playing, HIGH loop.</summary>
public class HighTrackTests
{
    private const int Rate = 44100;
    private const int Step = 5292; // 125 BPM

    private sealed class Rig
    {
        public readonly MasterGrooveboxProvider Box = new(Rate);
        private readonly float[] frame = new float[2];
        public Rig() { Box.Sequencer.BPM = 125; }
        public float Peak;
        public void Run(int samples)
        {
            for (int i = 0; i < samples; i++) { Box.Read(frame, 0, 2); Peak = Math.Max(Peak, Math.Abs(frame[0])); }
        }
        public void Cmd(LoopCommandKind kind) => Box.Enqueue(new LoopCommand { Kind = kind, Target = LoopTarget.HighLoop });
        public void Down(Keys key, double hz) => Box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Source = key, Frequency = (float)hz });
        public void Up(Keys key) => Box.Enqueue(new NoteCommand { Action = NoteAction.NoteOff, Source = key });
    }

    private static double Hz(int semisFromA1) => 55.0 * Math.Pow(2, semisFromA1 / 12.0);

    // ---------- step editing ----------

    [Fact]
    public void AClickTurnsAHighStepOnWithTheNeighboursNote()
    {
        var line = HighLineEdit.ToggleActive(null, 0);
        Assert.Equal(new HighStep(true, HighLineEdit.DefaultOffset, HighLineEdit.DefaultGate, HighLineEdit.NormalVelocity), line[0]);
        line = HighLineEdit.NudgeNote(line, 0, +1);
        line = HighLineEdit.ToggleActive(line, 4);
        Assert.Equal(HighLineEdit.DefaultOffset + 1, line[4].NoteOffset);
        line = HighLineEdit.ToggleActive(line, 4);
        Assert.False(line[4].Active);
    }

    [Fact]
    public void RightClickWalksThePentatonicAndWraps()
    {
        var line = HighLineEdit.ToggleActive(null, 0);   // 24 = A
        int[] expect = { 27, 29, 31, 34, 24 };
        foreach (var e in expect) { line = HighLineEdit.CycleNote(line, 0); Assert.Equal(e, line[0].NoteOffset); }
    }

    [Fact]
    public void GateAccentAndOctaveEditOnlyActiveSteps()
    {
        var line = HighLineEdit.ToggleActive(null, 2);
        line = HighLineEdit.CycleGate(line, 2, +1);
        Assert.Equal(0.9f, line[2].Gate, 3);
        line = HighLineEdit.SetAccent(line, 2);
        Assert.True(HighLineEdit.IsAccent(line[2]));
        line = HighLineEdit.ShiftOctave(line, 2, -1);
        Assert.Equal(12, line[2].NoteOffset);
        var untouched = HighLineEdit.CycleGate(line, 5, +1);
        Assert.False(untouched[5].Active);
    }

    [Fact]
    public void EditingNeverChangesTheVoicesOwnLine()
    {
        var voice = new VoxVoice(Rate) { Line = HighLineEdit.ToggleActive(null, 0) };
        var copy = HighLineEdit.ToggleActive(voice.Line, 0); // off in the copy
        Assert.True(voice.Line![0].Active);
        Assert.False(copy[0].Active);
    }

    // ---------- live playing ----------

    [Fact]
    public void WithHighSelectedKeysPlayTheVoxNotTheBass()
    {
        var r = new Rig();
        r.Box.LiveToHigh = true;
        r.Down(Keys.A, Hz(24));
        r.Run(4000);
        Assert.False(r.Box.BassVoice.IsActive);
        Assert.True(r.Peak > 0.01f, $"peak {r.Peak}");
        r.Up(Keys.A);
        r.Peak = 0;
        r.Run(Rate * 2);   // release + chorus tail
        r.Peak = 0;
        r.Run(2000);
        Assert.True(r.Peak < 1e-3f, $"still sounding {r.Peak}");
    }

    [Fact]
    public void AKeyStartedOnHighEndsOnHighEvenAfterSwitchingBack()
    {
        var r = new Rig();
        r.Box.LiveToHigh = true;
        r.Down(Keys.A, Hz(24));
        r.Run(2000);
        r.Box.LiveToHigh = false;
        r.Up(Keys.A);
        r.Run(Rate * 2);
        r.Peak = 0;
        r.Run(2000);
        Assert.True(r.Peak < 1e-3f, "the Vox note hangs");
        Assert.False(r.Box.Sequencer.LiveNoteHeld);
    }

    [Fact]
    public void WithBassSelectedKeysStillPlayTheBass()
    {
        var r = new Rig();
        r.Down(Keys.A, Hz(12));
        r.Run(512);
        Assert.True(r.Box.BassVoice.IsActive);
    }

    // ---------- HIGH loop ----------

    [Fact]
    public void TheHighLoopRecordsLiveNotesIntoTheHighLine()
    {
        var r = new Rig();
        r.Box.LiveToHigh = true;
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(1);
        Assert.Equal(LoopState.Recording, r.Box.HighLoop.State);

        r.Run(Step * 4 - 1);              // step 5
        r.Down(Keys.A, Hz(27));           // C4 over A1 root = +27
        r.Run(Step / 2);
        r.Up(Keys.A);
        r.Run(10);

        var line = r.Box.High.Line!;
        Assert.True(line[4].Active);
        Assert.Equal(27, line[4].NoteOffset);
        Assert.InRange(line[4].Gate, 0.4f, 0.6f);
        Assert.Equal(1, line.Count(s => s.Active));
        Assert.False(r.Box.Sequencer.GetStep(4).Active && r.Box.Sequencer.GetStep(4).NoteOffset == 27, "went into the bass");
    }

    [Fact]
    public void TheFirstHighRecKeepsTheLineAndUndoBringsItBack() // D124
    {
        var r = new Rig();
        r.Box.High.Line = HighLineEdit.ToggleActive(null, 3);
        r.Box.LiveToHigh = true;
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(1);
        r.Run(Step * 8 - 1);              // step 9
        r.Down(Keys.A, Hz(27));
        r.Run(Step / 2);
        r.Up(Keys.A);
        r.Run(10);

        Assert.True(r.Box.High.Line![3].Active);
        Assert.Equal(27, r.Box.High.Line![8].NoteOffset);

        r.Cmd(LoopCommandKind.Undo);
        r.Run(1);
        Assert.True(r.Box.High.Line![3].Active);
        Assert.False(r.Box.High.Line![8].Active);
    }

    [Fact]
    public void HighLoopClearAndUndo()
    {
        var r = new Rig();
        r.Box.High.Line = HighLineEdit.ToggleActive(null, 3);
        r.Cmd(LoopCommandKind.Clear);
        r.Run(1);
        Assert.Null(r.Box.High.Line);
        r.Cmd(LoopCommandKind.Undo);
        r.Run(1);
        Assert.True(r.Box.High.Line![3].Active);
    }

    [Fact]
    public void LiveNotesFoldIntoTheHighRange()
    {
        Assert.Equal(48, HighLoopRecorder.OffsetFor(55 * 16, 55, 0));      // A5 = +48
        Assert.Equal(48, HighLoopRecorder.OffsetFor(55 * 32, 55, 0));      // A6 (+60) folds down to +48
        Assert.Equal(-24, HighLoopRecorder.OffsetFor(55 / 8.0, 55, 0));    // A-2 (-36) folds up to -24
        Assert.Equal(22, HighLoopRecorder.OffsetFor(Hz(24), 55, 2));       // the transposition comes off
    }

    // ---------- saved ----------

    [Fact]
    public void VoxVolumeIsSavedAndOldPresetsKeepTheOldLevel()
    {
        var p = new GrooveboxPreset { VoxVolume = 73, VoxBypassed = true };
        var json = System.Text.Json.JsonSerializer.Serialize(p, PresetManager.JsonOptions);
        var back = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>(json, PresetManager.JsonOptions)!;
        Assert.Equal((73f, true), (back.VoxVolume, back.VoxBypassed));
        var old = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>("{}", PresetManager.JsonOptions)!;
        Assert.Equal(50f, old.VoxVolume);
    }
}
