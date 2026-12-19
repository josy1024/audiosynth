using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Audio outputs and knob direction (josy 2026-12-19).</summary>
[Collection("KnobDirection")]
public class AudioOutputTests
{
    [Theory]
    [InlineData("Kopfhörer (Logitech G435)", true)]
    [InlineData("Headset Earphone (Jabra Evolve2)", true)]
    [InlineData("Headphones (Sony WH-1000XM5)", true)]
    [InlineData("AirPods Pro", true)]
    [InlineData("Lautsprecher (Realtek(R) Audio)", false)]
    [InlineData("DELL U2720Q (NVIDIA High Definition Audio)", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    public void Headsets_are_found_by_name(string? name, bool headset) =>
        Assert.Equal(headset, AudioDevices.LooksLikeHeadset(name));

    private static readonly string[] Devices =
    {
        "Lautsprecher (Realtek(R) Audio)", "Kopfhörer (Logitech G435)", "Headset (Jabra Evolve2)",
    };

    [Fact]
    public void Monitor_takes_the_first_headset_never_the_speakers() =>
        Assert.Equal("Kopfhörer (Logitech G435)", AudioDevices.PickMonitorDevice(Devices, ""));

    [Fact]
    public void Monitor_takes_the_picked_device_by_exact_or_partial_name()
    {
        Assert.Equal("Headset (Jabra Evolve2)", AudioDevices.PickMonitorDevice(Devices, "Headset (Jabra Evolve2)"));
        Assert.Equal("Headset (Jabra Evolve2)", AudioDevices.PickMonitorDevice(Devices, "jabra"));
    }

    [Fact]
    public void Monitor_falls_back_to_a_headset_when_the_picked_one_is_gone() =>
        Assert.Equal("Kopfhörer (Logitech G435)", AudioDevices.PickMonitorDevice(Devices, "AirPods"));

    [Fact]
    public void No_headset_means_no_monitor_device() =>
        Assert.Null(AudioDevices.PickMonitorDevice(new[] { "Lautsprecher (Realtek(R) Audio)", "DELL U2720Q" }, ""));

    [Fact]
    public void Monitor_provider_plays_mono_as_stereo_and_silence_when_empty()
    {
        var ring = new FloatRingBuffer(44100);
        var provider = new MonitorProvider(ring, 44100);
        ring.Write(new[] { 0.25f, -0.5f });
        var buf = new float[8];
        Assert.Equal(8, provider.Read(buf, 0, 8));
        Assert.Equal(new[] { 0.25f, 0.25f, -0.5f, -0.5f, 0f, 0f, 0f, 0f }, buf);
    }

    [Fact]
    public void Monitor_provider_catches_up_when_the_headset_falls_behind()
    {
        var ring = new FloatRingBuffer(44100);
        var provider = new MonitorProvider(ring, 44100);
        ring.Write(new float[44100 / 5]); // 200 ms backlog
        provider.Read(new float[2 * 441], 0, 2 * 441);
        Assert.True(ring.Count <= 44100 * 20 / 1000, $"backlog {ring.Count} samples");
    }

    [Fact]
    public void Settings_default_reverses_the_knobs()
    {
        Assert.True(new MouseSettings().InvertKnobs);
        var s = new AppSettings { Mouse = null! };
        s.Sanitize(new List<string>());
        Assert.NotNull(s.Mouse);
        Assert.Equal("", s.Audio.MonitorDeviceName);
    }

    [Fact]
    public void Reversed_knob_turns_up_on_wheel_down()
    {
        bool before = KnobControl.InvertDirection;
        try
        {
            using var knob = new KnobControl { Minimum = 0, Maximum = 100 };
            knob.Value = 50;
            KnobControl.InvertDirection = true;
            knob.Nudge(-120);
            Assert.True(knob.Value > 50, $"wheel down → {knob.Value}");
            KnobControl.InvertDirection = false;
            knob.Value = 50;
            knob.Nudge(-120);
            Assert.True(knob.Value < 50, $"not reversed: wheel down → {knob.Value}");
        }
        finally
        {
            KnobControl.InvertDirection = before;
        }
    }

    [Fact]
    public void Session_keeps_the_picked_outputs()
    {
        string path = Path.Combine(Path.GetTempPath(), $"audiosynth-session-{Guid.NewGuid():N}.json");
        try
        {
            SessionState.Save(path, new SessionState { OutputDevice = "", MonitorDevice = "Jabra" });
            var back = SessionState.Load(path)!;
            Assert.Equal("", back.OutputDevice);
            Assert.Equal("Jabra", back.MonitorDevice);
        }
        finally
        {
            File.Delete(path);
        }
    }
}
