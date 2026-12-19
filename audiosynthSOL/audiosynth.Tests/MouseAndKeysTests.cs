using System.Windows.Forms;
using audiosynth;
using Xunit;

namespace audiosynth.Tests;

[Collection("KnobDirection")] // KnobControl.InvertDirection is static
public class MouseAndKeysTests
{
    private sealed class TestKnob : KnobControl
    {
        public void Down(MouseButtons b, int y) => OnMouseDown(new MouseEventArgs(b, 1, 10, y, 0));
        public void Drag(MouseButtons b, int y) => OnMouseMove(new MouseEventArgs(b, 0, 10, y, 0));
        public void Up(MouseButtons b, int y) => OnMouseUp(new MouseEventArgs(b, 1, 10, y, 0));
    }

    private static TestKnob Knob() => new() { CanBypass = true, Minimum = 0, Maximum = 120, Value = 60 };

    [Fact]
    public void Right_click_without_moving_bypasses()
    {
        using var k = Knob();
        k.Down(MouseButtons.Right, 50);
        Assert.False(k.IsBypassed); // only on release
        k.Up(MouseButtons.Right, 50);
        Assert.True(k.IsBypassed);
        Assert.Equal(60f, k.Value);
    }

    [Fact]
    public void Right_drag_up_changes_the_value_and_does_not_bypass()
    {
        using var k = Knob();
        k.Down(MouseButtons.Right, 50);
        k.Drag(MouseButtons.Right, 40);
        k.Drag(MouseButtons.Right, 30);
        k.Up(MouseButtons.Right, 30);
        Assert.False(k.IsBypassed);
        Assert.Equal(80f, k.Value, 1); // 20 px up, range 120 / 120 px
    }

    [Fact]
    public void Left_drag_still_works()
    {
        using var k = Knob();
        k.Down(MouseButtons.Left, 50);
        k.Drag(MouseButtons.Left, 60);
        k.Up(MouseButtons.Left, 60);
        Assert.Equal(50f, k.Value, 1);
    }

    [Fact]
    public void Wheel_nudge_moves_up_and_down()
    {
        using var k = Knob();
        k.Nudge(120);
        Assert.Equal(63f, k.Value, 2); // 1/40 of the range
        k.Nudge(-120);
        k.Nudge(-120);
        Assert.Equal(57f, k.Value, 2);
    }

    [Fact]
    public void Step_nudges_clamp_and_set()
    {
        var seq = new StepSequencer(new MonoBassVoice(44100), 44100);
        seq.ImportPattern(SequencerPatternChoice.PatternA, Enumerable.Range(0, 16).Select(_ => new SequencerStep(true, 35, 0.9f)).ToArray());
        seq.NudgeStepNote(0, +1);
        seq.NudgeStepNote(0, +1);
        Assert.Equal(36, seq.GetStep(0).NoteOffset);
        seq.NudgeStepGate(0, +1);
        Assert.Equal(0.95f, seq.GetStep(0).GateLength, 3);
        seq.NudgeStepGate(0, -1);
        Assert.Equal(0.85f, seq.GetStep(0).GateLength, 3);
        seq.SetStepAccent(0, true);
        seq.SetStepSlide(0, true);
        Assert.True(seq.GetStep(0).Accent && seq.GetStep(0).Slide);
        seq.SetStepAccent(0, false);
        Assert.False(seq.GetStep(0).Accent);
    }

    [Fact]
    public void Loop_and_drum_keys_are_reserved_and_R_L_are_free()
    {
        var s = new AppSettings();
        s.ComputerKeyboard.NoteBindings = new() { ["D1"] = 48, ["D2"] = 49, ["D5"] = 50, ["D3"] = 53, ["R"] = 51, ["L"] = 52 };
        var warnings = new List<string>();
        var map = s.BuildKeyMap(warnings);
        Assert.Equal(new[] { Keys.R, Keys.L }.OrderBy(k => k), map.Keys.OrderBy(k => k));
        Assert.Equal(4, warnings.Count);
    }

    [Fact]
    public void Drum_lane_clear_and_restore_touch_only_that_drum()
    {
        var drums = new DrumMachine(44100);
        drums.LoadPatternPreset(DrumPatternType.House);
        var kick = drums.ExportLane(DrumInstrument.Kick);
        var hat = drums.ExportLane(DrumInstrument.HiHat);
        Assert.Contains(true, kick);

        drums.ClearLane(DrumInstrument.Kick);
        Assert.DoesNotContain(true, drums.ExportLane(DrumInstrument.Kick));
        Assert.Equal(hat, drums.ExportLane(DrumInstrument.HiHat));

        drums.ImportLane(DrumInstrument.Kick, kick);
        Assert.Equal(kick, drums.ExportLane(DrumInstrument.Kick));
    }

    [Fact]
    public void Seq_vol_scales_the_bass_and_old_presets_keep_full_level()
    {
        static float Peak(float vol)
        {
            var v = new MonoBassVoice(44100) { Volume = vol, BaseCutoff = 3000 };
            v.NoteOn(110);
            var buf = new float[4000];
            v.Read(buf, 0, buf.Length);
            return buf.Skip(2000).Max(Math.Abs); // after the level smoothing
        }
        Assert.Equal(Peak(1f) * 0.5f, Peak(0.5f), 3);
        Assert.True(Peak(0f) < 0.001f);
        Assert.Equal(100f, PresetManager.Sanitize(new GrooveboxPreset()).SeqVol);
    }

    [Fact]
    public void Keys_volume_scales_live_notes_but_not_sequencer_notes()
    {
        static float Peak(bool live)
        {
            var v = new MonoBassVoice(44100) { KeysVolume = 0.25f, BaseCutoff = 3000 };
            v.MarkSource(live);
            v.NoteOn(110);
            var buf = new float[8000];
            v.Read(buf, 0, buf.Length);
            return buf.Skip(4000).Max(Math.Abs); // after the 5 ms level smoothing
        }
        Assert.Equal(Peak(false) * 0.25f, Peak(true), 2);

        // BASS muted: live keys still sound, sequencer notes are silent
        static float PeakMuted(bool live)
        {
            var v = new MonoBassVoice(44100) { Volume = 0f, KeysVolume = 1f, BaseCutoff = 3000 };
            v.MarkSource(live);
            v.NoteOn(110);
            var buf = new float[8000];
            v.Read(buf, 0, buf.Length);
            return buf.Skip(4000).Max(Math.Abs);
        }
        Assert.True(PeakMuted(true) > 0.05f);
        Assert.True(PeakMuted(false) < 0.001f);
        Assert.Equal(100f, PresetManager.Sanitize(new GrooveboxPreset()).KeysVol);
    }

    [Fact]
    public void Muted_bass_does_not_blip_on_the_first_note()
    {
        var v = new MonoBassVoice(44100) { Volume = 0f, BaseCutoff = 3000 };
        v.MarkSource(live: false);
        v.NoteOn(110);
        var buf = new float[441]; // first 10 ms
        v.Read(buf, 0, buf.Length);
        Assert.True(buf.Max(Math.Abs) < 0.001f);
    }
}
