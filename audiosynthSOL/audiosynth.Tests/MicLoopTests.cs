using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Mic loop (v0.3.2, loop-pedal spec phase 2), driven with fake mic samples through the ring buffer.</summary>
public class MicLoopTests
{
    private const int Rate = 44100;
    private const int Step = 5292;
    private const int Bar = Step * 16;

    private sealed class Rig
    {
        public readonly MasterGrooveboxProvider Box = new(Rate);
        private readonly float[] block = new float[512];

        public Rig()
        {
            Box.Sequencer.BPM = 125;
            Box.MicLoopVolume = 1f;
            Box.MicLoopA.LatencySamples = 0;
            Box.MicLoopB.LatencySamples = 0;
        }

        /// <summary>Feed <paramref name="samples"/> mic samples of <paramref name="value"/> in real time and return the summed output.</summary>
        public double Run(int samples, float value = 0f)
        {
            double sum = 0;
            int left = samples;
            var mic = new float[block.Length / 2];
            while (left > 0)
            {
                int frames = Math.Min(left, block.Length / 2);
                Array.Fill(mic, value, 0, frames);
                Box.MicRing.Write(mic.AsSpan(0, frames));
                Box.Read(block, 0, frames * 2);
                for (int i = 0; i < frames; i++) sum += block[i * 2];
                left -= frames;
            }
            return sum;
        }

        public void Cmd(LoopCommandKind kind, int bars = 1, bool oneRound = false) =>
            Box.Enqueue(new LoopCommand { Kind = kind, Target = LoopTarget.MicLoop, MicBars = bars, MicOneRound = oneRound });
    }

    [Fact]
    public void Ring_buffer_keeps_order_and_drops_when_full()
    {
        var ring = new FloatRingBuffer(16);
        Assert.Equal(10, ring.Write(Enumerable.Range(0, 10).Select(i => (float)i).ToArray()));
        Assert.Equal(6, ring.Write(new float[10]));
        var dst = new float[4];
        Assert.Equal(4, ring.Read(dst));
        Assert.Equal(new float[] { 0, 1, 2, 3 }, dst);
        ring.DropOldest(2);
        Assert.Equal(2, ring.Count);
    }

    [Fact]
    public void Rec_records_the_chosen_bars_then_plays_back_on_its_own()
    {
        var r = new Rig();
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle, bars: 2);
        r.Run(256, 0.25f);
        var loop = r.Box.MicLoopA;
        Assert.Equal(LoopState.Recording, loop.State);
        Assert.Equal(2, loop.Bars);
        Assert.Equal(Bar * 2, loop.LengthSamples);

        r.Run(Bar * 2 - 256, 0.25f);
        r.Run(256);
        Assert.Equal(LoopState.Playing, loop.State);

        // Silence at the mic now, but the loop plays 0.25 back (through the soft limiter)
        double played = r.Run(Bar, 0f) / Bar;
        Assert.InRange(played, 0.1, 0.25);
    }

    [Fact]
    public void Latency_compensation_writes_recorded_audio_earlier()
    {
        var r = new Rig();
        r.Box.MicLoopA.LatencySamples = 1000;
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle, bars: 1);
        r.Run(Step * 4);               // silence
        r.Run(Step, 0.5f);             // a 'hit' that arrived 1000 samples late
        r.Run(Bar - Step * 5);
        var samples = r.Box.MicLoopA.ExportSamples();
        Assert.Equal(0f, samples[Step * 4 - 1001]);
        Assert.Equal(0.5f, samples[Step * 4 - 999], 3);
        Assert.Equal(0f, samples[Step * 5 - 999]);
    }

    [Fact]
    public void Dub_adds_a_layer_and_older_layers_fade_with_feedback()
    {
        var r = new Rig();
        var loop = r.Box.MicLoopA;
        loop.Feedback = 0.5f;
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(Bar, 0.2f);
        r.Run(1);                         // next bar line: REC length reached
        Assert.Equal(LoopState.Playing, loop.State);

        r.Cmd(LoopCommandKind.Toggle);    // armed DUB
        r.Run(Bar, 0f);                   // wait for the bar
        Assert.Equal(LoopState.Dubbing, loop.State);
        r.Run(Bar - 256, 0.1f);           // one dub pass
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(256, 0.1f);
        Assert.Equal(LoopState.Playing, loop.State);

        var s = loop.ExportSamples();
        Assert.Equal(0.2f * 0.5f + 0.1f, s[Bar / 2], 3);

        r.Cmd(LoopCommandKind.Undo);
        r.Run(1);
        Assert.Equal(0.2f, r.Box.MicLoopA.ExportSamples()[Bar / 2], 3);
    }

    // ── D70: New replaces, + On top keeps ──────────────────────────────────

    private static Rig PlayingLoop(int bars, float value)
    {
        var r = new Rig();
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle, bars: bars);
        r.Run(Bar * bars, value);
        r.Run(1); // next bar line: REC length reached, it plays
        Assert.Equal(LoopState.Playing, r.Box.MicLoopA.State);
        return r;
    }

    [Fact]
    public void New_keeps_the_old_loop_playing_until_the_bar_then_replaces_it_and_undo_is_exact()
    {
        var r = PlayingLoop(bars: 1, value: 0.2f);
        var loop = r.Box.MicLoopA;
        var old = loop.ExportSamples();

        r.Cmd(LoopCommandKind.Replace, bars: 1);
        r.Run(256, 0.4f); // armed: not recording yet, the old take is still there
        Assert.Equal(LoopState.ArmedRec, loop.State);
        Assert.Equal(old, loop.ExportSamples());

        r.Run(Bar - 256, 0.4f); // to the bar line; the mic is not recorded while waiting
        r.Run(Bar, 0.4f);       // the new take
        r.Run(256);
        Assert.Equal(LoopState.Playing, loop.State);
        Assert.Equal(0.4f, loop.ExportSamples()[Bar / 2], 3);

        r.Cmd(LoopCommandKind.Undo);
        r.Run(1);
        Assert.Equal(old, loop.ExportSamples()); // exact, not Clear + Toggle
    }

    [Fact]
    public void New_cancelled_while_armed_returns_to_playing_unchanged()
    {
        var r = PlayingLoop(bars: 1, value: 0.2f);
        var loop = r.Box.MicLoopA;
        var old = loop.ExportSamples();

        r.Cmd(LoopCommandKind.Replace, bars: 1);
        r.Run(256, 0.4f);
        Assert.Equal(LoopState.ArmedRec, loop.State);

        r.Cmd(LoopCommandKind.Toggle); // cancel while waiting
        r.Run(256, 0.4f);
        Assert.Equal(LoopState.Playing, loop.State);
        Assert.Equal(old, loop.ExportSamples());
    }

    // ── ↶ belongs to one tap (review of #129) ───────────────────────────────

    private static LoopCommand Send(Rig r, LoopCommandKind kind, int bars = 1, LoopCommand? undoOf = null)
    {
        var c = new LoopCommand { Kind = kind, Target = LoopTarget.MicLoop, MicBars = bars, UndoOf = undoOf };
        r.Box.Enqueue(c);
        return c;
    }

    [Theory]
    [InlineData(LoopCommandKind.Replace)] // New
    [InlineData(LoopCommandKind.Toggle)]  // + On top
    public void Undo_while_waiting_for_the_bar_only_cancels(LoopCommandKind kind)
    {
        foreach (bool withStep in new[] { true, false })
        {
            var r = PlayingLoop(bars: 1, value: 0.2f);
            var loop = r.Box.MicLoopA;
            var old = loop.ExportSamples();
            var tap = Send(r, kind);
            r.Run(256, 0.4f);
            Send(r, LoopCommandKind.Undo, undoOf: withStep ? tap : null);
            r.Run(256, 0.4f);
            Assert.Equal(LoopState.Playing, loop.State);
            Assert.Equal(old, loop.ExportSamples());
        }
    }

    [Fact]
    public void Undo_after_a_cancelled_New_keeps_the_old_take()
    {
        var r = PlayingLoop(bars: 1, value: 0.2f);
        var old = r.Box.MicLoopA.ExportSamples();
        var tap = Send(r, LoopCommandKind.Replace);
        r.Run(256, 0.4f);
        Send(r, LoopCommandKind.Toggle); // cancel
        r.Run(256, 0.4f);
        Send(r, LoopCommandKind.Undo, undoOf: tap);
        r.Run(256, 0.4f);
        Assert.Equal(LoopState.Playing, r.Box.MicLoopA.State);
        Assert.Equal(old, r.Box.MicLoopA.ExportSamples());
    }

    [Fact]
    public void Undo_of_a_recorded_New_and_of_a_clear_brings_the_take_back()
    {
        var r = PlayingLoop(bars: 1, value: 0.2f);
        var loop = r.Box.MicLoopA;
        var old = loop.ExportSamples();
        var tap = Send(r, LoopCommandKind.Replace);
        r.Run(Bar * 2, 0.4f);
        Send(r, LoopCommandKind.Undo, undoOf: tap);
        r.Run(1);
        Assert.Equal(old, loop.ExportSamples());

        var clear = Send(r, LoopCommandKind.Clear);
        r.Run(256);
        Assert.Empty(loop.ExportSamples());
        Send(r, LoopCommandKind.Undo, undoOf: clear);
        r.Run(1);
        Assert.Equal(old, loop.ExportSamples());
    }

    /// <summary>D121: a second Clear on the empty loop must not save the empty loop over the take.</summary>
    [Theory]
    [InlineData(false)]
    [InlineData(true)] // tapped record in between, still waiting for the bar
    public void Clearing_an_empty_loop_keeps_the_undo_of_the_first_clear(bool armedBetween)
    {
        var r = PlayingLoop(bars: 1, value: 0.2f);
        var loop = r.Box.MicLoopA;
        var old = loop.ExportSamples();
        var first = Send(r, LoopCommandKind.Clear);
        r.Run(256);
        if (armedBetween) { Send(r, LoopCommandKind.Toggle); r.Run(256); Assert.Equal(LoopState.ArmedRec, loop.State); }
        var second = Send(r, LoopCommandKind.Clear);
        r.Run(256);
        Assert.Equal(LoopState.Empty, loop.State);

        Send(r, LoopCommandKind.Undo, undoOf: second); // it changed nothing, so its ↶ changes nothing
        r.Run(1);
        Assert.Equal(LoopState.Empty, loop.State);
        Send(r, LoopCommandKind.Undo, undoOf: first);
        r.Run(1);
        Assert.Equal(LoopState.Playing, loop.State);
        Assert.Equal(old, loop.ExportSamples());
    }

    [Theory]
    [InlineData(2, 1)]
    [InlineData(1, 2)]
    public void Undo_brings_back_the_length_in_bars_too(int before, int after)
    {
        var r = PlayingLoop(before, 0.2f);
        var loop = r.Box.MicLoopA;
        var tap = Send(r, LoopCommandKind.Replace, after);
        r.Run(Bar * (before + after), 0.4f);
        r.Run(256);
        Assert.Equal(after, loop.Bars);
        Send(r, LoopCommandKind.Undo, undoOf: tap);
        r.Run(1);
        Assert.Equal(before, loop.Bars);

        int furthest = 0;
        for (int i = 0; i < Bar * 4; i += 256)
        {
            r.Run(256);
            furthest = Math.Max(furthest, loop.Position);
        }
        Assert.InRange(furthest, Bar * before - 512, Bar * before); // plays to its end, no silent bars
    }

    [Fact]
    public void Another_latency_in_the_middle_of_a_take_leaves_no_gap()
    {
        var r = new Rig();
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(Bar / 2, 0.3f);
        r.Box.MicLoopA.LatencySamples = 0; // Normal
        r.Run(Bar / 4, 0.3f);
        r.Box.MicLoopA.LatencySamples = 243; // Monster picked while recording: must wait for the next pass
        r.Run(Bar / 4, 0.3f);
        r.Run(1);
        var take = r.Box.MicLoopA.ExportSamples();
        Assert.All(take, s => Assert.Equal(0.3f, s, 3));
    }

    // ── D71: one round in SIMPLE, endless in ADVANCED ──────────────────────

    [Fact]
    public void On_top_in_simple_stops_after_one_round_even_starting_in_bar_2()
    {
        var r = PlayingLoop(bars: 2, value: 0.2f);
        var loop = r.Box.MicLoopA;

        r.Cmd(LoopCommandKind.Toggle, oneRound: true); // armed during bar 1 …
        r.Run(Bar, 0f);                                // … so the pass starts in bar 2
        Assert.Equal(LoopState.Dubbing, loop.State);

        r.Run(Bar * 2 - 256, 0.1f); // almost the whole round: bar 2, then bar 1
        Assert.Equal(LoopState.Dubbing, loop.State);
        r.Run(512, 0.1f);           // the round is full: it plays by itself
        Assert.Equal(LoopState.Playing, loop.State);
    }

    [Fact]
    public void On_top_in_advanced_keeps_running_until_stopped()
    {
        var r = PlayingLoop(bars: 1, value: 0.2f);
        var loop = r.Box.MicLoopA;

        r.Cmd(LoopCommandKind.Toggle, oneRound: false);
        r.Run(Bar, 0f);
        Assert.Equal(LoopState.Dubbing, loop.State);

        r.Run(Bar * 3, 0.1f); // three rounds, still recording on top
        Assert.Equal(LoopState.Dubbing, loop.State);

        r.Cmd(LoopCommandKind.Toggle);
        r.Run(256);
        Assert.Equal(LoopState.Playing, loop.State);
    }

    [Fact]
    public void Each_pattern_has_its_own_mic_loop_and_follow_slot_decides_what_plays()
    {
        var r = new Rig();
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(Bar, 0.3f);
        Assert.True(r.Box.MicLoopA.HasAudio);
        Assert.False(r.Box.MicLoopB.HasAudio);

        r.Box.Sequencer.ClearPattern(SequencerPatternChoice.PatternB); // no bass on B, so only loops could sound
        r.Box.Sequencer.CurrentPatternChoice = SequencerPatternChoice.PatternB;
        r.Run(Step);
        Assert.Equal(0.0, r.Run(Bar), 6);       // FOLLOW SLOT on: loop A is silent while B plays

        r.Box.MicFollowSlot = false;
        Assert.True(r.Run(Bar) > 1000, "FOLLOW SLOT off: loop A keeps playing over B");
    }

    [Fact]
    public void Clear_empties_the_loop()
    {
        var r = new Rig();
        r.Box.Sequencer.Start();
        r.Cmd(LoopCommandKind.Toggle);
        r.Run(Bar, 0.3f);
        r.Cmd(LoopCommandKind.Clear);
        r.Run(1);
        Assert.Equal(LoopState.Empty, r.Box.MicLoopA.State);
        Assert.Empty(r.Box.MicLoopA.ExportSamples());

        r.Cmd(LoopCommandKind.Undo);
        r.Run(1);
        Assert.Equal(LoopState.Playing, r.Box.MicLoopA.State);
        Assert.Equal(0.3f, r.Box.MicLoopA.ExportSamples()[Bar / 2], 3);
    }

    [Fact]
    public void Monitor_sends_the_mic_to_the_headset_ring_never_to_the_main_mix()
    {
        // josy 2026-12-19: the monitor is its own output (headset), so speakers cannot feed back.
        var r = new Rig();
        var ring = new FloatRingBuffer(Rate);
        r.Box.MonitorRing = ring;
        r.Box.MicMonitor = true;
        Assert.Equal(0.0, r.Run(1000, 0.3f), 6);
        Assert.Equal(1000, ring.Count);
        var got = new float[1000];
        ring.Read(got);
        Assert.All(got, v => Assert.Equal(MathF.Tanh(0.3f), v, 4));
    }

    [Fact]
    public void Monitor_off_or_without_headset_output_is_silent_everywhere()
    {
        var r = new Rig();
        var ring = new FloatRingBuffer(Rate);
        r.Box.MonitorRing = ring;
        Assert.Equal(0.0, r.Run(1000, 0.3f), 6);
        Assert.Equal(0, ring.Count); // monitor off: nothing for the headset
        r.Box.MonitorRing = null;
        r.Box.MicMonitor = true;
        Assert.Equal(0.0, r.Run(1000, 0.3f), 6); // on, but no headset output: still nothing on the main mix
    }

    [Fact]
    public void Wav_export_has_the_right_length_and_format()
    {
        string path = Path.Combine(Path.GetTempPath(), $"audiosynth-mic-{Guid.NewGuid():N}.wav");
        try
        {
            var samples = Enumerable.Range(0, Rate).Select(i => MathF.Sin(i * 0.05f) * 0.5f).ToArray();
            WavWriter.WriteMono16(path, samples, Rate);
            using var reader = new NAudio.Wave.WaveFileReader(path);
            Assert.Equal(1, reader.WaveFormat.Channels);
            Assert.Equal(16, reader.WaveFormat.BitsPerSample);
            Assert.Equal(Rate, reader.WaveFormat.SampleRate);
            Assert.Equal(1.0, reader.TotalTime.TotalSeconds, 3);
            Assert.False(File.Exists(path + ".tmp"));
        }
        finally { File.Delete(path); }
    }
}

public class MicLoopAdoptTests
{
    [Fact]
    public void Rebuilt_engine_keeps_the_mic_loops_and_uses_its_own_tempo()
    {
        var old = new MasterGrooveboxProvider(44100);
        var loopA = old.MicLoopA;
        var fresh = new MasterGrooveboxProvider(44100);
        fresh.AdoptMicLoops(old);
        Assert.Same(loopA, fresh.MicLoopA);

        old.Sequencer.BPM = 60; old.Sequencer.RecalculateStepLength();
        fresh.Sequencer.BPM = 120; fresh.Sequencer.RecalculateStepLength();
        fresh.Sequencer.Start();
        fresh.Enqueue(new LoopCommand { Kind = LoopCommandKind.Toggle, Target = LoopTarget.MicLoop, MicBars = 1 });
        fresh.Read(new float[2], 0, 2);
        Assert.Equal(16 * fresh.Sequencer.StepSampleLength, fresh.MicLoopA.LengthSamples);
    }

    [Fact]
    public void Other_sample_rate_does_not_adopt()
    {
        var old = new MasterGrooveboxProvider(44100);
        var fresh = new MasterGrooveboxProvider(48000);
        fresh.AdoptMicLoops(old);
        Assert.NotSame(old.MicLoopA, fresh.MicLoopA);
    }
}

public class MicLevelTests
{
    [Fact]
    public void Meter_uses_a_dB_scale_so_quiet_mics_still_show()
    {
        Assert.Equal(0f, Core.LoopPanel.MeterFraction(0f));
        Assert.Equal(1f, Core.LoopPanel.MeterFraction(1f), 3);
        Assert.Equal(0.5f, Core.LoopPanel.MeterFraction(0.0316f), 2); // −60 dB … 0: −30 dBFS in the middle
        Assert.True(Core.LoopPanel.MeterFraction(0.05f) > 0.55f);    // −26 dBFS fills more than half
    }

    [Fact]
    public void Mic_monitor_reaches_the_headset_at_full_level()
    {
        var ring = new FloatRingBuffer(4096);
        var box = new MasterGrooveboxProvider(44100) { MicMonitor = true, MicGain = 1f, MonitorRing = ring };
        box.Drums.IsEnabled = false;
        var input = Enumerable.Repeat(0.1f, 256).ToArray();
        box.MicRing.Write(input);
        var buf = new float[512];
        box.Read(buf, 0, buf.Length);
        var mon = new float[256];
        ring.Read(mon);
        Assert.Equal(MathF.Tanh(0.1f), mon[100], 3); // 0.1 in → ~0.1 out, not 0.05
    }
}

