using System.Collections.Generic;
using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>"Nothing comes out of the speakers" (josy 2026-12-19, #75).</summary>
public class NoSoundTests
{
    private const int Rate = 44100;

    [Fact]
    public void Full_mix_with_room_and_high_vox_stays_finite_and_audible()
    {
        // Every layer that feeds the tanh bus: bass sequencer, drums, chords, chorus, ROOM at max and a HIGH line.
        var box = new MasterGrooveboxProvider(Rate) { MasterVolume = 0.225f };
        box.Drums.IsEnabled = true;
        box.Chords.IsEnabled = true;
        box.Chorus.IsEnabled = true;
        box.ReverbAmount = 100;
        var line = new HighStep[VoxVoice.StepCount];
        for (int i = 0; i < line.Length; i += 2) line[i] = new HighStep(true, 12, 0.8f, 1f);
        box.High.Line = line;
        box.Sequencer.Start();

        var buffer = new float[2 * 1024];
        double energy = 0;
        for (int block = 0; block < 4 * Rate / 1024; block++) // 4 s
        {
            Assert.Equal(buffer.Length, box.Read(buffer, 0, buffer.Length));
            foreach (var s in buffer)
            {
                Assert.True(float.IsFinite(s), $"non-finite sample in block {block}");
                energy += s * s;
            }
        }
        double rms = Math.Sqrt(energy / (4.0 * Rate * 2));
        Assert.True(rms > 0.001, $"mix is silent, rms {rms}");
    }
}

/// <summary>Stability spec Decision 17 (josy 2026-12-20, #75): a broken device gives an honest "no sound", never the Sound Mapper.</summary>
public class OutputChainTests
{
    private const string Realtek = "Lautsprecher (3- Realtek(R) Audio)";
    // WaveOut product names are cut to 31 characters.
    private static readonly string[] WaveOutNames = { "Kopfhörer (2- Jabra EVOLVE LINK", "Lautsprecher (3- Realtek(R) Aud" };
    private static readonly System.Runtime.InteropServices.COMException Invalidated = new("0x88890004", unchecked((int)0x88890004));

    private sealed class FakePlayer : NAudio.Wave.IWavePlayer
    {
        public int Device { get; init; }
        public float Volume { get; set; }
        public NAudio.Wave.PlaybackState PlaybackState => NAudio.Wave.PlaybackState.Stopped;
        public NAudio.Wave.WaveFormat OutputWaveFormat => NAudio.Wave.WaveFormat.CreateIeeeFloatWaveFormat(44100, 2);
#pragma warning disable CS0067
        public event EventHandler<NAudio.Wave.StoppedEventArgs>? PlaybackStopped;
#pragma warning restore CS0067
        public void Init(NAudio.Wave.IWaveProvider waveProvider) { }
        public void Play() { }
        public void Stop() { }
        public void Pause() { }
        public void Dispose() { }
    }

    [Fact]
    public void Wasapi_that_works_is_used()
    {
        var player = new FakePlayer();
        var got = OutputChain.Open(Realtek, () => player, _ => throw new InvalidOperationException("no WaveOut"), WaveOutNames, out var failure);
        Assert.Same(player, got);
        Assert.Null(failure);
    }

    [Fact]
    public void WaveOut_fallback_opens_the_same_device_not_the_sound_mapper()
    {
        var got = OutputChain.Open(Realtek, () => throw Invalidated, n => new FakePlayer { Device = n }, WaveOutNames, out var failure);
        Assert.Equal(1, ((FakePlayer)got).Device);
        Assert.Same(Invalidated, failure);
    }

    [Fact]
    public void Broken_device_says_no_sound_and_names_the_device()
    {
        var opened = new List<int>();
        var ex = Assert.Throws<AudioOutputException>(() => OutputChain.Open(Realtek, () => throw Invalidated,
            n => { opened.Add(n); throw new NAudio.MmException(NAudio.MmResult.NoDriver, "waveOutOpen"); }, WaveOutNames, out _));
        Assert.DoesNotContain(-1, opened);
        Assert.StartsWith("No sound: " + Realtek, ex.Message);
        Assert.Contains("0x88890004", ex.Message);
    }

    [Fact]
    public void Device_without_a_WaveOut_twin_is_not_replaced_by_the_sound_mapper()
    {
        var opened = new List<int>();
        Assert.Throws<AudioOutputException>(() => OutputChain.Open("USB DAC", () => throw Invalidated,
            n => { opened.Add(n); return new FakePlayer { Device = n }; }, WaveOutNames, out _));
        Assert.Empty(opened);
    }

    [Fact]
    public void Unknown_default_device_may_use_the_sound_mapper()
    {
        var got = OutputChain.Open("", () => throw Invalidated, n => new FakePlayer { Device = n }, WaveOutNames, out _);
        Assert.Equal(-1, ((FakePlayer)got).Device);
    }

    [Theory]
    [InlineData("Lautsprecher (3- Realtek(R) Audio)", 1)]
    [InlineData("kopfhörer (2- jabra evolve link ms)", 0)]
    [InlineData("Lautsprecher (2- Realtek(R) Audio)", null)]
    [InlineData("", null)]
    public void WaveOut_device_is_found_by_its_cut_name(string name, int? expected) =>
        Assert.Equal(expected, OutputChain.WaveOutDeviceNumber(name, WaveOutNames));
}
