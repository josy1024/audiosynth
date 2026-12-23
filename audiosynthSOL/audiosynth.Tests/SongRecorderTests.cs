using System;
using System.IO;
using System.Linq;
using audiosynth;
using audiosynth.Core;
using NAudio.Wave;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#56, D85: the live song recording holds exactly what is heard and never disturbs the sound.</summary>
public sealed class SongRecorderTests : IDisposable
{
    private const int Rate = 44100;
    private readonly string dir = Path.Combine(Path.GetTempPath(), "audiosynth-song-" + Guid.NewGuid().ToString("N"));

    public void Dispose() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

    private static (float[] samples, WaveFormat format) ReadWav(string path)
    {
        using var reader = new WaveFileReader(path);
        var bytes = new byte[reader.Length];
        reader.ReadExactly(bytes);
        return (Enumerable.Range(0, bytes.Length / 2).Select(i => BitConverter.ToInt16(bytes, i * 2) / 32767f).ToArray(), reader.WaveFormat);
    }

    private static MasterGrooveboxProvider Playing()
    {
        var p = new MasterGrooveboxProvider(Rate);
        p.Sequencer.Start();
        return p;
    }

    [Fact]
    public void The_file_holds_exactly_the_mix_in_stereo()
    {
        var mix = Playing();
        var recorder = new SongRecorder(dir, Rate);
        mix.SongRecorder = recorder;
        var heard = new float[Rate * 2];
        for (int at = 0; at < heard.Length; at += 882) mix.Read(heard, at, Math.Min(882, heard.Length - at));
        mix.SongRecorder = null;
        mix.Read(new float[2000], 0, 2000); // after the stop: not in the file

        string file = Path.Combine(dir, "out.wav");
        recorder.SaveTo(file);
        var (samples, format) = ReadWav(file);

        Assert.Equal((Rate, 16, 2), (format.SampleRate, format.BitsPerSample, format.Channels));
        Assert.Equal(heard.Length, samples.Length);
        Assert.True(heard.Max(Math.Abs) > 0.05, "nothing played, the test proves nothing");
        for (int i = 0; i < heard.Length; i++) Assert.InRange(samples[i] - heard[i], -0.0001f, 0.0001f);
        Assert.Equal(0, recorder.SamplesLost);
        Assert.Equal(1.0, recorder.Seconds, 3);
        Assert.False(File.Exists(recorder.TempPath));
    }

    [Fact]
    public void Capture_does_not_allocate_on_the_audio_thread()
    {
        using var recorder = new SongRecorder(dir, Rate);
        var block = new float[882];
        recorder.Capture(block); // first call: JIT
        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 100; i++) recorder.Capture(block);
        Assert.Equal(before, GC.GetAllocatedBytesForCurrentThread());
    }

    [Fact]
    public void A_forgotten_recording_ends_at_the_limit()
    {
        var recorder = new SongRecorder(dir, Rate, maxSeconds: 0.5);
        recorder.Capture(new float[Rate * 2]);
        recorder.Stop();
        Assert.True(recorder.IsFull);
        Assert.Equal(0.5, recorder.Seconds, 3);
    }

    [Fact]
    public void A_recording_survives_an_engine_rebuild_but_not_another_sample_rate()
    {
        using var recorder = new SongRecorder(dir, Rate);
        var old = new MasterGrooveboxProvider(Rate) { SongRecorder = recorder };
        var same = new MasterGrooveboxProvider(Rate);
        same.AdoptMicLoops(old);
        Assert.Same(recorder, same.SongRecorder);
        var other = new MasterGrooveboxProvider(48000);
        other.AdoptMicLoops(old);
        Assert.Null(other.SongRecorder);
    }

    [Fact]
    public void A_failed_save_keeps_the_recording()
    {
        using var recorder = new SongRecorder(dir, Rate);
        recorder.Capture(new float[882]);
        Assert.ThrowsAny<IOException>(() => recorder.SaveTo(Path.Combine(dir, "missing", "x.wav")));
        Assert.True(File.Exists(recorder.TempPath));
        recorder.SaveTo(Path.Combine(dir, "x.wav"));
        Assert.True(File.Exists(Path.Combine(dir, "x.wav")));
    }

    [Fact]
    public void An_unsaved_recording_is_cleaned_up()
    {
        var recorder = new SongRecorder(dir, Rate);
        recorder.Dispose();
        Assert.False(File.Exists(recorder.TempPath));
    }

    [Theory]
    [InlineData(0, "0:00")]
    [InlineData(75.9, "1:15")]
    [InlineData(1800, "30:00")]
    public void The_button_shows_minutes_and_seconds(double seconds, string text) => Assert.Equal(text, UiText.Clock(seconds));
}
