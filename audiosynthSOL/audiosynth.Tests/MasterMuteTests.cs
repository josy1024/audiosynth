using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>MASTER right-click mute (josy 2026-12-19): everything silent, volume untouched,
/// unmute restores exactly, sequencer keeps running, mic monitor muted too.</summary>
public class MasterMuteTests
{
    private const int Rate = 44100;

    private static MasterGrooveboxProvider LoudBox()
    {
        var box = new MasterGrooveboxProvider(Rate);
        box.Drums.IsEnabled = true;
        box.Chords.IsEnabled = true;
        box.Chords.Volume = 1.0f;
        box.Sequencer.Start();
        box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Frequency = 110f, WaveType = WaveType.Saw });
        return box;
    }

    private static float Peak(MasterGrooveboxProvider box, int blocks)
    {
        var buffer = new float[4096];
        float peak = 0f;
        for (int i = 0; i < blocks; i++)
        {
            box.Read(buffer, 0, buffer.Length);
            peak = Math.Max(peak, buffer.Max(Math.Abs));
        }
        return peak;
    }

    [Fact]
    public void Effective_volume_is_zero_muted_and_exact_unmuted()
    {
        Assert.Equal(0f, MasterGrooveboxProvider.EffectiveMasterVolume(0.8f, muted: true));
        Assert.Equal(0.8f, MasterGrooveboxProvider.EffectiveMasterVolume(0.8f, muted: false));
        Assert.False(new MasterGrooveboxProvider(Rate).MasterMuted); // app starts unmuted
    }

    [Fact]
    public void Muted_render_is_silence_and_sequencer_keeps_running()
    {
        var box = LoudBox();
        Assert.True(Peak(box, 50) > 0.05f, "expected audible output before mute");

        box.MasterMuted = true;
        Peak(box, 5); // ~5 ms ramp down
        long clockBefore = box.SampleClock;
        Assert.Equal(0f, Peak(box, 100));
        Assert.True(box.Sequencer.IsRunning);
        Assert.True(box.SampleClock > clockBefore, "mute is not stop: the clock keeps running");
    }

    [Fact]
    public void Unmute_restores_the_exact_volume()
    {
        var box = LoudBox();
        box.MasterVolume = 0.37f;
        Peak(box, 50);

        box.MasterMuted = true;
        Peak(box, 10);
        Assert.Equal(0.37f, box.MasterVolume); // muting never touches the value

        box.MasterMuted = false;
        Assert.True(Peak(box, 100) > 0.01f, "sound is back after unmute");
        Assert.Equal(0.37f, box.MasterVolume);
    }

    [Fact]
    public void Volume_change_while_muted_stays_silent_until_unmute()
    {
        var box = LoudBox();
        box.MasterMuted = true;
        Peak(box, 10);

        box.MasterVolume = 1.0f; // drag while muted: value updates, still silent
        Assert.Equal(0f, Peak(box, 50));

        box.MasterMuted = false;
        Assert.True(Peak(box, 100) > 0.05f, "unmute uses the new, louder value");
    }

    [Fact]
    public void Mic_monitor_is_muted_with_master()
    {
        var box = new MasterGrooveboxProvider(Rate) { MicMonitor = true };
        var ring = new FloatRingBuffer(Rate);
        box.MonitorRing = ring;
        var buffer = new float[4096];
        var heard = new float[Rate];

        float MonitorPeak(bool muted)
        {
            box.MasterMuted = muted;
            box.MicRing.Write(Enumerable.Repeat(0.5f, Rate).ToArray());
            for (int i = 0; i < 20; i++) box.Read(buffer, 0, buffer.Length); // ramp settles
            ring.Read(heard); // drain whatever accumulated
            box.MicRing.Write(Enumerable.Repeat(0.5f, Rate).ToArray());
            box.Read(buffer, 0, buffer.Length);
            int got = ring.Read(heard);
            return got == 0 ? 0f : heard.Take(got).Max(Math.Abs);
        }

        Assert.True(MonitorPeak(muted: false) > 0.1f, "monitor audible when unmuted");
        Assert.Equal(0f, MonitorPeak(muted: true));
    }
}
