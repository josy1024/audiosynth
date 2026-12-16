using System.Windows.Forms;
using audiosynth;
using Xunit;

namespace audiosynth.Tests;

public class GrooveboxProviderTests
{
    private const int Rate = 44100;

    [Fact]
    public void Queued_note_on_takes_effect_in_the_next_block()
    {
        var box = new MasterGrooveboxProvider(Rate);
        box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Source = Keys.C, Frequency = 110f, WaveType = WaveType.Square });
        Assert.False(box.BassVoice.IsActive);

        var buffer = new float[512];
        box.Read(buffer, 0, buffer.Length);

        Assert.True(box.BassVoice.IsActive);
        Assert.Equal(110.0, box.BassVoice.Frequency, 3);
        Assert.Equal(WaveType.Square, box.BassVoice.Waveform);
        Assert.Contains(buffer, s => Math.Abs(s) > 0.001f);
    }

    [Fact]
    public void Queued_note_off_releases_the_voice()
    {
        var box = new MasterGrooveboxProvider(Rate);
        box.BassVoice.AmpRelease = 0.001f;
        var buffer = new float[2048];
        box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Frequency = 110f, WaveType = WaveType.Saw });
        box.Read(buffer, 0, buffer.Length);
        box.Enqueue(new NoteCommand { Action = NoteAction.NoteOff });
        for (int i = 0; i < 20; i++) box.Read(buffer, 0, buffer.Length);

        Assert.False(box.BassVoice.IsActive);
    }

    [Theory]
    [InlineData(3.0f)]
    [InlineData(-3.0f)]
    [InlineData(50.0f)]
    public void Mix_bus_never_leaves_full_scale(float sum)
    {
        float output = MasterGrooveboxProvider.MixBus(sum, 1.0f);
        Assert.InRange(output, -1.0f, 1.0f);
        Assert.True(Math.Abs(output) < 1.0f || Math.Abs(sum) > 20f, "the limiter, not the clamp, should catch normal peaks");
    }

    [Fact]
    public void Mix_bus_keeps_a_single_layer_clean()
    {
        // One full-scale layer: headroom gives 0.5, tanh(0.5) = 0.46, only gently rounded
        float output = MasterGrooveboxProvider.MixBus(1.0f, 1.0f);
        Assert.InRange(output, 0.45f, 0.5f);
    }

    [Fact]
    public void Everything_at_once_stays_inside_full_scale()
    {
        var box = new MasterGrooveboxProvider(Rate);
        box.Drums.IsEnabled = true;
        box.Chords.IsEnabled = true;
        box.Chords.Volume = 1.0f;
        box.BassVoice.Sub1Mix = 1.0f;
        box.BassVoice.Sub2Mix = 1.0f;
        box.Sequencer.Start();

        var buffer = new float[4096];
        float peak = 0f;
        for (int block = 0; block < 200; block++)
        {
            box.Read(buffer, 0, buffer.Length);
            peak = Math.Max(peak, buffer.Max(Math.Abs));
        }

        Assert.True(peak < 1.0f, $"peak {peak} reached the hard clamp");
        Assert.True(peak > 0.05f, "expected audible output");
    }

    [Fact]
    public void Defaults_are_anti_aliased_and_full_master_volume()
    {
        Assert.True(new MonoBassVoice(Rate).UseAntiAliasing);
        Assert.True(new GrooveboxPreset().UseAntiAliasing);
        Assert.Equal(100f, new GrooveboxPreset().MasterVol);
        Assert.Equal(1.0f, new MasterGrooveboxProvider(Rate).MasterVolume);
    }

    [Fact]
    public void Arrangement_switch_is_visible_to_the_ui_as_a_version_change()
    {
        var box = new MasterGrooveboxProvider(Rate) { };
        box.Sequencer.Arrangement = ArrangementMode.ChainAB;
        box.Sequencer.BPM = 300;
        box.Sequencer.Start();
        int before = box.Sequencer.ArrangementVersion;

        var buffer = new float[4096];
        for (int i = 0; i < 100; i++) box.Read(buffer, 0, buffer.Length); // > one bar at 300 BPM

        Assert.True(box.Sequencer.ArrangementVersion > before);
        Assert.InRange(box.ActiveStepIndex, 0, 15);
    }
}
