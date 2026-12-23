using audiosynth;
using audiosynth.Core;
using System.Windows.Forms;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Voice effects (D75, #128): one effect at a time, Normal is a true
/// bypass, the effect sits before the loop recorder, and every effect reports
/// the delay that MicLoop.LatencySamples compensates.</summary>
public class VoiceEffectTests
{
    private const int Rate = 44100;
    private const int Step = 5292;      // one sixteenth at 125 BPM
    private const int Bar = Step * 16;

    private static readonly VoiceEffect[] All =
    {
        VoiceEffect.Normal, VoiceEffect.Hall, VoiceEffect.Echo,
        VoiceEffect.Robot, VoiceEffect.Monster, VoiceEffect.Mouse,
    };

    private static float[] Sine(int frames, float amp, float freq = 220f, int start = 0)
    {
        var samples = new float[frames];
        for (int i = 0; i < frames; i++)
            samples[i] = amp * MathF.Sin(2f * MathF.PI * freq * (start + i) / Rate);
        return samples;
    }

    private static float Peak(float[] samples, int from = 0, int to = -1)
    {
        float peak = 0f;
        for (int i = from; i < (to < 0 ? samples.Length : Math.Min(to, samples.Length)); i++)
            peak = Math.Max(peak, Math.Abs(samples[i]));
        return peak;
    }

    private static float[] Through(VoiceEffect effect, float[] input, int preroll = 0, int level = 5)
    {
        var voice = new VoiceEffects(Rate) { Effect = effect, Bpm = 120, Level = level };
        for (int i = 0; i < preroll; i++) voice.Process(0f);
        var output = new float[input.Length];
        for (int i = 0; i < input.Length; i++) output[i] = voice.Process(input[i]);
        return output;
    }

    /// <summary>Feed mic samples block by block, collect the left output.</summary>
    private static float[] Render(MasterGrooveboxProvider box, float[] mic, int blockFrames = 256)
    {
        var output = new List<float>();
        var buffer = new float[blockFrames * 2];
        for (int at = 0; at < mic.Length; at += blockFrames)
        {
            int frames = Math.Min(blockFrames, mic.Length - at);
            box.MicRing.Write(mic.AsSpan(at, frames));
            box.Read(buffer, 0, frames * 2);
            for (int i = 0; i < frames; i++) output.Add(buffer[i * 2]);
        }
        return output.ToArray();
    }

    [Fact]
    public void Picker_cycles_through_all_six_voices_and_starts_on_normal()
    {
        var box = new MasterGrooveboxProvider(Rate);
        Assert.Equal(VoiceEffect.Normal, box.VoiceEffect); // D75: default Normal, never saved

        var seen = new List<string>();
        var effect = VoiceEffect.Normal;
        for (int i = 0; i < All.Length; i++)
        {
            seen.Add(VoiceEffects.Name(effect));
            effect = VoiceEffects.Next(effect);
        }
        Assert.Equal(new[] { "Normal", "Hall", "Echo", "Robot", "Monster", "Mouse" }, seen);
        Assert.Equal(VoiceEffect.Normal, effect); // Mouse wraps back to Normal
    }

    [Fact]
    public void Every_effect_reports_its_delay()
    {
        var voice = new VoiceEffects(Rate);
        // Dry onset (Hall tail / Echo repeats are the effect, not latency) = 0;
        // Monster / Mouse add the middle of their delay range (5.5 ms).
        Assert.Equal(0, voice.DelaySamplesFor(VoiceEffect.Normal));
        Assert.Equal(0, voice.DelaySamplesFor(VoiceEffect.Hall));
        Assert.Equal(0, voice.DelaySamplesFor(VoiceEffect.Echo));
        Assert.Equal(0, voice.DelaySamplesFor(VoiceEffect.Robot));
        Assert.Equal(243, voice.DelaySamplesFor(VoiceEffect.Monster));
        Assert.Equal(243, voice.DelaySamplesFor(VoiceEffect.Mouse));

        var box = new MasterGrooveboxProvider(Rate) { VoiceEffect = VoiceEffect.Mouse };
        Assert.Equal(243, box.VoiceEffectDelaySamples); // the UI adds this to LatencySamples
    }

    [Fact]
    public void Normal_is_a_true_bypass_sample_for_sample()
    {
        var input = Sine(Rate, 0.7f);
        Assert.Equal(input, Through(VoiceEffect.Normal, input));

        // And after a trip through Robot and back (ramp settled), still exact:
        // KARAOKE off + Normal stays bit-identical to before (spec).
        var voice = new VoiceEffects(Rate) { Effect = VoiceEffect.Robot };
        foreach (var s in Sine(8192, 0.7f)) voice.Process(s);
        voice.Effect = VoiceEffect.Normal;
        foreach (var s in Sine(8192, 0.7f)) voice.Process(s); // ~5 ms ramp settles
        var output = new float[input.Length];
        for (int i = 0; i < input.Length; i++) output[i] = voice.Process(input[i]);
        Assert.Equal(input, output);
    }

    [Theory]
    [InlineData(VoiceEffect.Normal)]
    [InlineData(VoiceEffect.Hall)]
    [InlineData(VoiceEffect.Echo)]
    [InlineData(VoiceEffect.Robot)]
    [InlineData(VoiceEffect.Monster)]
    [InlineData(VoiceEffect.Mouse)]
    public void Every_effect_is_finite_bounded_and_audible(VoiceEffect effect)
    {
        // Dense, loud input (peak at most 1.0): sines that excite combs and repeats.
        var input = new float[Rate * 2];
        for (int i = 0; i < input.Length; i++)
            input[i] = 0.6f * MathF.Sin(2f * MathF.PI * 220f * i / Rate)
                     + 0.3f * MathF.Sin(2f * MathF.PI * 997f * i / Rate)
                     + 0.1f * MathF.Sin(2f * MathF.PI * 55f * i / Rate);
        var output = Through(effect, input);
        Assert.All(output, s => Assert.True(float.IsFinite(s), $"{effect} produced {s}"));
        Assert.True(Peak(output) <= 1.16f, $"{effect} peak {Peak(output)} is not bounded");
        Assert.True(Peak(output, Rate) > 0.1f, $"{effect} is not audible");
    }

    [Theory]
    [InlineData(VoiceEffect.Normal)]
    [InlineData(VoiceEffect.Hall)]
    [InlineData(VoiceEffect.Echo)]
    [InlineData(VoiceEffect.Robot)]
    [InlineData(VoiceEffect.Monster)]
    [InlineData(VoiceEffect.Mouse)]
    public void Click_lands_on_its_step_after_delay_compensation(VoiceEffect effect)
    {
        // A 3 ms clap after silence, at several moments (the pitch taps and the
        // robot carrier are at a different phase each time). Onset = first sample
        // over 25 % of the click peak; it must sit within ±5 ms of the reported
        // delay, or the recorded click would drag behind / jump ahead of the step.
        int delay = new VoiceEffects(Rate).DelaySamplesFor(effect);
        foreach (int preroll in new[] { 0, 1000, 5000, 12345, Rate / 2 })
        {
            var input = new float[Rate];
            int at = Rate / 2;
            for (int i = 0; i < Rate * 3 / 1000; i++)
                input[at + i] = 0.8f * MathF.Sin(2f * MathF.PI * 1000f * i / Rate);
            for (int level = 1; level <= 5; level++)
            {
                var output = Through(effect, input, preroll, level);
                float peak = Peak(output, at, at + Rate / 10);
                int onset = at;
                while (onset < at + Rate / 10 && Math.Abs(output[onset]) <= 0.25f * peak) onset++;
                double offMs = (onset - at - delay) * 1000.0 / Rate;
                Assert.True(Math.Abs(offMs) <= 5.0,
                    $"{effect} level {level} preroll {preroll}: click {offMs:0.0} ms off its step");
            }
        }
    }

    [Fact]
    public void Hall_has_a_tail_and_echo_repeats_in_time_with_the_tempo()
    {
        var input = new float[Rate];
        int at = Rate / 2;
        for (int i = 0; i < Rate * 3 / 1000; i++)
            input[at + i] = 0.8f * MathF.Sin(2f * MathF.PI * 1000f * i / Rate);

        var hall = Through(VoiceEffect.Hall, input);
        Assert.True(Peak(hall, at + Rate / 5, at + Rate * 3 / 5) > 0.01f,
            "Hall tail should still ring 200-600 ms after the clap");

        // Echo at 120 BPM, 3/16 = 375 ms: silence until the first repeat.
        var echo = Through(VoiceEffect.Echo, input);
        Assert.True(Peak(echo, at + Rate / 10, at + Rate * 3 / 10) < 0.001f,
            "Echo should be quiet before its first repeat");
        Assert.True(Peak(echo, at + Rate * 34 / 100, at + Rate * 41 / 100) > 0.05f,
            "Echo repeat should land at 375 ms (3/16 at 120 BPM)");
    }

    [Fact]
    public void Robot_monster_and_mouse_change_the_voice_clearly()
    {
        var input = Sine(Rate * 2, 0.9f); // 220 Hz
        double RmsDiff(float[] a, float[] b) =>
            Math.Sqrt(a.Zip(b, (x, y) => (double)(x - y) * (x - y)).Average());
        int ZeroCrossings(float[] a) =>
            Enumerable.Range(Rate, Rate - 1).Count(i => a[i] < 0f && a[i + 1] >= 0f);

        var robot = Through(VoiceEffect.Robot, input);
        Assert.True(RmsDiff(robot, input) > 0.2, "Robot must not sound like the dry voice");

        int dry = ZeroCrossings(input);
        int monster = ZeroCrossings(Through(VoiceEffect.Monster, input));
        int mouse = ZeroCrossings(Through(VoiceEffect.Mouse, input));
        Assert.InRange(dry, 210, 230);
        Assert.True(monster < dry * 0.75 && monster > dry * 0.6, $"Monster should be deep, but not an octave (D76): {monster} vs dry {dry}");
        Assert.True(mouse > dry * 1.5, $"Mouse should be high: {mouse} vs dry {dry}");
    }

    [Theory]
    [InlineData(150f)]
    [InlineData(200f)]
    [InlineData(250f)]
    [InlineData(300f)]
    [InlineData(330f)]
    [InlineData(400f)]
    [InlineData(440f)]
    [InlineData(480f)]
    [InlineData(520f)]
    public void Monster_and_mouse_stay_on_their_note_at_every_level(float hz)
    {
        // Counting zero crossings hid it: two fixed taps turned 300 Hz into 100 + 200 Hz, no 150.
        double Level(float[] y, double f)
        {
            double re = 0, im = 0;
            for (int i = Rate; i < y.Length; i++)
            {
                re += y[i] * Math.Cos(2 * Math.PI * f * i / Rate);
                im += y[i] * Math.Sin(2 * Math.PI * f * i / Rate);
            }
            return 2 * Math.Sqrt(re * re + im * im) / (y.Length - Rate);
        }
        var input = Sine(Rate * 2, 0.5f, hz);
        foreach (var effect in new[] { VoiceEffect.Monster, VoiceEffect.Mouse })
        for (int level = 1; level <= 5; level++)
        {
            double ratio = VoiceEffects.PitchRatio(effect, level);
            var y = Through(effect, input, level: level);
            double rms = Math.Sqrt(y.Skip(Rate).Average(s => (double)s * s));
            double note = Level(y, hz * ratio);
            Assert.True(note > 0.4, $"{effect} level {level} {hz} Hz: only {note:0.000} at {hz * ratio} Hz");
            double rest = Math.Sqrt(Math.Max(0, rms * rms - note * note / 2)) / rms;
            Assert.True(rest < 0.2, $"{effect} level {level} {hz} Hz: {rest:P0} is not the note");
        }
    }

    [Theory]
    [InlineData(VoiceEffect.Hall)]
    [InlineData(VoiceEffect.Echo)]
    [InlineData(VoiceEffect.Robot)]
    public void A_higher_level_is_a_stronger_effect(VoiceEffect effect)
    {
        var input = Sine(Rate * 2, 0.4f);
        double last = 0;
        for (int level = 1; level <= 5; level++)
        {
            var y = Through(effect, input, level: level);
            double diff = Math.Sqrt(y.Zip(input, (a, b) => (double)(a - b) * (a - b)).Skip(Rate).Average());
            Assert.True(diff > last * 1.05 + 0.001, $"{effect} level {level}: {diff:0.000} is not more than {last:0.000}");
            last = diff;
        }
    }

    [Fact]
    public void Pitch_grows_with_the_level_and_the_default_is_full()
    {
        for (int level = 2; level <= 5; level++)
        {
            Assert.True(VoiceEffects.PitchRatio(VoiceEffect.Monster, level) < VoiceEffects.PitchRatio(VoiceEffect.Monster, level - 1));
            Assert.True(VoiceEffects.PitchRatio(VoiceEffect.Mouse, level) > VoiceEffects.PitchRatio(VoiceEffect.Mouse, level - 1));
        }
        Assert.True(VoiceEffects.PitchRatio(VoiceEffect.Monster, 5) > 0.6f); // D76: no octave down
        var box = new MasterGrooveboxProvider(Rate);
        Assert.Equal(5, box.VoiceLevel);
        box.VoiceLevel = 9;
        Assert.Equal(5, box.VoiceLevel);
        box.VoiceLevel = 0;
        Assert.Equal(1, box.VoiceLevel);
    }

    [Theory]
    [InlineData(VoiceEffect.Robot)]
    [InlineData(VoiceEffect.Monster)]
    [InlineData(VoiceEffect.Mouse)]
    public void Moving_the_level_while_singing_does_not_click(VoiceEffect effect)
    {
        var voice = new VoiceEffects(Rate) { Effect = effect };
        var input = Sine(Rate * 2, 0.5f);
        float last = 0f, steady = 0f, moving = 0f;
        for (int i = 0; i < input.Length; i++)
        {
            if (i >= Rate && i % 3000 == 0) voice.Level = voice.Level == 1 ? 5 : 1;
            float y = voice.Process(input[i]);
            float jump = Math.Abs(y - last);
            if (i >= Rate) moving = Math.Max(moving, jump); else if (i > Rate / 4) steady = Math.Max(steady, jump);
            last = y;
        }
        Assert.True(moving < steady * 1.5f + 0.01f, $"{effect}: jump {moving:0.000} while moving, {steady:0.000} before");
    }

    [Fact]
    public void Pick_menu_ticks_the_current_entry_and_a_click_picks()
    {
        string picked = "";
        using var menu = PickMenu.Build(new PickEntry?[] { new("Normal", false, () => picked = "Normal"), new("Robot", true, () => picked = "Robot"), null, new("Effect 3", false, () => picked = "3") }, 28);
        Assert.Equal(4, menu.Items.Count);
        Assert.False(((ToolStripMenuItem)menu.Items[0]).Checked);
        Assert.True(((ToolStripMenuItem)menu.Items[1]).Checked);
        Assert.IsType<ToolStripSeparator>(menu.Items[2]);
        menu.Items[3].PerformClick();
        Assert.Equal("3", picked);
    }

    [Fact]
    public void Switching_the_voice_ramps_without_a_click()
    {
        var voice = new VoiceEffects(Rate);
        float before = 0f;
        for (int i = 0; i < 401; i++) before = voice.Process(0.5f); // carrier near its trough
        voice.Effect = VoiceEffect.Robot;
        float first = voice.Process(0.5f);
        Assert.True(Math.Abs(first - before) < 0.01f,
            $"switch clicked: {before} → {first} in one sample");
        float later = 0f;
        for (int i = 0; i < Rate / 10; i++)
            later = Math.Max(later, Math.Abs(voice.Process(0.5f) - 0.5f));
        Assert.True(later > 0.05f, "Robot should be audible after the ramp");
    }

    // ── In the provider: before the recorder, monitor and KARAOKE ────────────

    private sealed class Rig
    {
        public readonly MasterGrooveboxProvider Box = new(Rate);
        public Rig()
        {
            Box.Sequencer.BPM = 125;
            Box.MicLoopVolume = 1f;
            Box.MicLoopA.LatencySamples = 0;
            Box.MicLoopB.LatencySamples = 0;
        }
        public float[] Run(float[] mic) => Render(Box, mic);
        public void Cmd(LoopCommandKind kind, int bars = 1) =>
            Box.Enqueue(new LoopCommand { Kind = kind, Target = LoopTarget.MicLoop, MicBars = bars });
    }

    [Fact]
    public void Effect_is_recorded_and_each_layer_keeps_its_own_voice()
    {
        var r = new Rig();
        var loop = r.Box.MicLoopA;
        loop.Feedback = 1f; // older layer stays at full level for this check
        r.Box.Sequencer.Start();

        // First take: Robot.
        r.Box.VoiceEffect = VoiceEffect.Robot;
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(Sine(Bar, 0.4f));
        r.Run(new float[1]);
        Assert.Equal(LoopState.Playing, loop.State);
        var robotTake = loop.ExportSamples(); // Export WAV writes exactly these samples
        var dry = Sine(Bar, 0.4f);
        double diff = Math.Sqrt(robotTake.Zip(dry, (x, y) => (double)(x - y) * (x - y)).Average());
        Assert.True(diff > 0.05, "the recorded take must contain the robot, not the dry voice");
        Assert.True(Peak(robotTake) > 0.1f && Peak(robotTake) <= 1.16f);

        // Second layer on top: Mouse. The robot stays below it.
        r.Box.VoiceEffect = VoiceEffect.Mouse;
        r.Cmd(LoopCommandKind.Toggle);       // armed: sing on top
        r.Run(new float[Bar]);               // wait for the bar
        Assert.Equal(LoopState.Dubbing, loop.State);
        r.Run(Sine(Bar - 256, 0.4f));
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(Sine(256, 0.4f, start: Bar - 256));
        Assert.Equal(LoopState.Playing, loop.State);
        var both = loop.ExportSamples();
        double layer = Math.Sqrt(both.Zip(robotTake, (x, y) => (double)(x - y) * (x - y)).Average());
        Assert.True(layer > 0.05, "the mouse layer must be added on top of the robot");
        Assert.True(Peak(both) <= 1.16f, $"two layers peak {Peak(both)} is not bounded");
    }

    [Fact]
    public void Monster_click_in_the_recording_lands_on_its_step()
    {
        var r = new Rig();
        r.Box.VoiceEffect = VoiceEffect.Monster;
        // What ApplyMicSettingsToEngine does: base latency (0 here) + voice delay.
        r.Box.MicLoopA.LatencySamples = r.Box.VoiceEffectDelaySamples;
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle);
        var mic = new float[Bar];
        int at = Step * 4; // the clap belongs on step 5
        for (int i = 0; i < Rate * 3 / 1000; i++)
            mic[at + i] = 0.8f * MathF.Sin(2f * MathF.PI * 1000f * i / Rate);
        r.Run(mic);
        r.Run(new float[256]);
        var samples = r.Box.MicLoopA.ExportSamples();
        float peak = Peak(samples, at - 1000, at + Rate / 10);
        int onset = at - 1000;
        while (onset < at + Rate / 10 && Math.Abs(samples[onset]) <= 0.25f * peak) onset++;
        double offMs = (onset - at) * 1000.0 / Rate;
        Assert.True(Math.Abs(offMs) <= 5.0, $"recorded monster click {offMs:0.0} ms off step 5");
    }

    [Fact]
    public void Effect_is_heard_in_karaoke_and_on_the_monitor()
    {
        var mic = Sine(Rate / 2, 0.3f);
        var plain = new MasterGrooveboxProvider(Rate) { Karaoke = true };
        var robot = new MasterGrooveboxProvider(Rate) { Karaoke = true, VoiceEffect = VoiceEffect.Robot };
        var a = Render(plain, mic);
        var b = Render(robot, mic);
        double diff = Math.Sqrt(a.Zip(b, (x, y) => (double)(x - y) * (x - y)).Average());
        Assert.True(diff > 0.02, "KARAOKE must carry the robot voice, not the dry mic");

        var box = new MasterGrooveboxProvider(Rate) { MicMonitor = true, VoiceEffect = VoiceEffect.Robot };
        var ring = new FloatRingBuffer(Rate);
        box.MonitorRing = ring;
        Render(box, mic);
        var heard = new float[ring.Count];
        ring.Read(heard);
        double monitorDiff = Math.Sqrt(heard.Zip(mic, (x, y) => (double)(x - MathF.Tanh(y)) * (x - MathF.Tanh(y))).Average());
        Assert.True(monitorDiff > 0.02, "Monitor must carry the robot voice, not the dry mic");
    }

    [Fact]
    public void Simple_top_row_has_no_overlaps_and_voice_pictures_draw()
    {
        // The whole row left to right; the voice picker once covered the drum kit button.
        var row = new[]
        {
            new System.Drawing.Rectangle(40, 12, 130, 84), // Play
            SimplePanel.KitBounds, SimplePanel.StyleCardBounds, SimplePanel.VoiceBounds, SimplePanel.KaraokeBounds,
        };
        for (int i = 0; i < row.Length; i++)
        {
            Assert.Equal(12, row[i].Top);
            if (i > 0) Assert.True(row[i].Left >= row[i - 1].Right + 8, $"{row[i]} overlaps or touches {row[i - 1]}");
        }
        Assert.Contains("Monster (deep)", UiText.VoiceTip);
        Assert.Contains("recorded too", UiText.VoiceTip);

        foreach (var effect in All)
        {
            using var bmp = SimplePictures.Voice(effect, 52);
            int painted = 0;
            for (int y = 0; y < bmp.Height; y++)
                for (int x = 0; x < bmp.Width; x++)
                    if (bmp.GetPixel(x, y).A > 0) painted++;
            Assert.True(painted > 50, $"{effect} picture is empty");
        }
    }
}
