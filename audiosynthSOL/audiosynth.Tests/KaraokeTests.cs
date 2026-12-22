using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>KARAOKE (D72 – D74, #127): live mic to the main output, safe by
/// default, feedback guard, MONITOR stays headset-only.</summary>
public class KaraokeTests
{
    private const int Rate = 44100;

    private static float[] Sine(int frames, float amp, float freq = 440f, int start = 0)
    {
        var samples = new float[frames];
        for (int i = 0; i < frames; i++)
            samples[i] = amp * MathF.Sin(2f * MathF.PI * freq * (start + i) / Rate);
        return samples;
    }

    /// <summary>Feed mic samples block by block, collect the left output.</summary>
    private static float[] Render(MasterGrooveboxProvider box, float[] mic, int blockFrames = 512)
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

    private static float Peak(float[] samples, int from = 0) =>
        samples.Skip(from).Select(Math.Abs).DefaultIfEmpty(0f).Max();

    [Fact]
    public void Karaoke_is_off_at_app_start()
    {
        var box = new MasterGrooveboxProvider(Rate);
        Assert.False(box.Karaoke); // D73: always off at start, never saved (no preset/session field)
        Assert.False(box.MicMonitor);
    }

    [Fact]
    public void Karaoke_off_output_is_bit_identical()
    {
        MasterGrooveboxProvider LoudBox()
        {
            // One held bass note, sequencer stopped: deterministic, so the
            // comparison below can be exact, sample for sample.
            var box = new MasterGrooveboxProvider(Rate);
            box.Drums.IsEnabled = false;
            box.Chords.IsEnabled = false;
            box.High.Line = null;
            box.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Frequency = 110f, WaveType = WaveType.Saw });
            return box;
        }
        var never = LoudBox();
        var toggled = LoudBox();
        var mic = Sine(Rate / 2, 0.5f);

        toggled.Karaoke = true;
        Render(never, mic);
        var heard = Render(toggled, mic);
        Assert.True(Peak(heard) > 0.05f, "KARAOKE on must be audible while it is on");

        toggled.Karaoke = false;
        Render(never, Sine(4096, 0.5f, start: mic.Length)); // ~5 ms ramp down settles
        Render(toggled, Sine(4096, 0.5f, start: mic.Length));
        var a = Render(never, Sine(Rate / 2, 0.5f, start: mic.Length + 4096));
        var b = Render(toggled, Sine(Rate / 2, 0.5f, start: mic.Length + 4096));
        Assert.True(Peak(a) > 0.01f, "expected the bass line in both renders");
        Assert.Equal(a, b); // off = exactly nothing added, sample for sample
    }

    [Fact]
    public void Karaoke_on_sequencer_stopped_mic_is_in_the_output()
    {
        var box = new MasterGrooveboxProvider(Rate) { Karaoke = true };
        Assert.False(box.Sequencer.IsRunning);
        var output = Render(box, Sine(Rate / 2, 0.3f));
        Assert.True(Peak(output, Rate / 10) > 0.05f, "singing without music must be heard (D74)");
    }

    [Fact]
    public void Karaoke_level_is_mic_vol_times_0_7()
    {
        var box = new MasterGrooveboxProvider(Rate) { Karaoke = true, MicLoopVolume = 1f };
        // Small signal: 0.1 x 0.7 x MicBusBoost 2 x bus headroom 0.5, tanh is near-linear here.
        float peak = Peak(Render(box, Sine(Rate / 2, 0.1f)), Rate / 10);
        Assert.InRange(peak, 0.055f, 0.08f);

        var silent = new MasterGrooveboxProvider(Rate) { Karaoke = true, MicLoopVolume = 0f };
        Assert.Equal(0f, Peak(Render(silent, Sine(Rate / 2, 0.5f))));
    }

    [Fact]
    public void Master_mute_silences_karaoke_at_once()
    {
        var box = new MasterGrooveboxProvider(Rate) { Karaoke = true };
        Assert.True(Peak(Render(box, Sine(Rate / 2, 0.3f)), Rate / 10) > 0.05f);

        box.MasterMuted = true;
        Render(box, Sine(4096, 0.3f)); // mute ramp settles
        Assert.Equal(0f, Peak(Render(box, Sine(Rate / 2, 0.3f))));
    }

    [Fact]
    public void Monitor_gets_nothing_while_karaoke_is_on()
    {
        var box = new MasterGrooveboxProvider(Rate) { MicMonitor = true };
        var ring = new FloatRingBuffer(Rate);
        box.MonitorRing = ring;

        box.Karaoke = true;
        Assert.False(box.MicMonitor); // D72: KARAOKE on switches MONITOR off
        Render(box, Sine(Rate / 2, 0.5f));
        Assert.Equal(0, ring.Count);

        box.MicMonitor = true; // and the other way round: never both
        Assert.False(box.Karaoke);
        Render(box, Sine(8192, 0.5f));
        Assert.True(ring.Count > 0, "monitor hears the mic again once KARAOKE is off");
    }

    [Fact]
    public void Closed_loop_howl_stays_bounded_and_gets_quieter()
    {
        // Output fed back into the mic, 60 ms delay, gain 2 (above 1): without
        // the guard this howls up to the limiter and stays there.
        var box = new MasterGrooveboxProvider(Rate) { Karaoke = true };
        int delay = Rate * 60 / 1000;
        var history = new float[delay];
        int pos = 0;
        const int block = 256;
        var buffer = new float[block * 2];
        var peaks = new List<float>();
        int total = Rate * 3;
        for (int at = 0; at < total; at += block)
        {
            var mic = new float[block];
            for (int i = 0; i < block; i++)
            {
                float seed = at + i < Rate / 20 ? 0.2f * MathF.Sin(2f * MathF.PI * 880f * (at + i) / Rate) : 0f;
                mic[i] = seed + 2f * history[(pos + i) % delay];
            }
            box.MicRing.Write(mic);
            box.Read(buffer, 0, block * 2);
            float peak = 0f;
            for (int i = 0; i < block; i++)
            {
                history[(pos + i) % delay] = buffer[i * 2];
                peak = Math.Max(peak, Math.Abs(buffer[i * 2]));
            }
            pos = (pos + block) % delay;
            peaks.Add(peak);
        }

        float overall = peaks.Max();
        float lastHalfSecond = peaks.Skip(peaks.Count - Rate / 2 / block).Max();
        Assert.True(overall <= 1f, $"output left full scale: {overall}");
        Assert.True(overall > 0.3f, "the loop should have howled up first, or the test proves nothing");
        Assert.True(box.KaraokeDuckCount >= 1, "the feedback guard must turn it down (D73)");
        Assert.True(lastHalfSecond < 0.05f && lastHalfSecond < overall * 0.1f,
            $"still howling at the end: {lastHalfSecond} vs peak {overall}");
    }

    [Fact]
    public void Karaoke_lowers_the_mic_backlog_cap()
    {
        var karaoke = new MasterGrooveboxProvider(Rate) { Karaoke = true };
        karaoke.MicRing.Write(new float[20000]); // capture ran far ahead
        karaoke.Read(new float[1024], 0, 1024);
        Assert.True(karaoke.MicRing.Count <= Rate * MasterGrooveboxProvider.KaraokeBacklogMs / 1000,
            $"backlog {karaoke.MicRing.Count} samples is more than {MasterGrooveboxProvider.KaraokeBacklogMs} ms");

        var plain = new MasterGrooveboxProvider(Rate);
        plain.MicRing.Write(new float[20000]);
        plain.Read(new float[1024], 0, 1024);
        Assert.True(plain.MicRing.Count > karaoke.MicRing.Count, "without KARAOKE the old 100 ms cap stays");
    }

    [Fact]
    public void Guard_ducks_loud_without_a_break_and_recovers_slowly()
    {
        var guard = new FeedbackGuard(Rate);
        foreach (var s in Sine(Rate, 0.8f, 880f)) guard.Process(s); // 1 s loud, no break
        // 400 ms loud per duck, so 1 s ducks twice: -24 dB, gain about 0.063.
        Assert.Equal(2, guard.DuckCount);
        Assert.True(guard.Gain < 0.3f, $"two 12 dB ducks are about 0.063, got {guard.Gain}");

        for (int i = 0; i < Rate * 4; i++) guard.Process(0f); // quiet: slow recovery
        Assert.True(guard.Gain > 0.9f, $"guard should recover, got {guard.Gain}");
    }

    [Fact]
    public void Guard_leaves_singing_with_breaks_and_rumble_alone()
    {
        var guard = new FeedbackGuard(Rate);
        foreach (var s in Sine(Rate / 10, 0.8f, 880f)) guard.Process(s); // short loud burst
        for (int i = 0; i < Rate / 2; i++) guard.Process(0f);
        Assert.Equal(0, guard.DuckCount);
        Assert.Equal(1f, guard.Gain);

        float last = 0f;
        for (int i = 0; i < Rate / 2; i++) last = guard.Process(0.9f); // DC / rumble: high-pass eats it
        Assert.True(Math.Abs(last) < 0.01f, $"120 Hz high-pass should remove DC, got {last}");
        Assert.Equal(0, guard.DuckCount);
    }

    [Theory]
    [InlineData("Lautsprecher (Realtek(R) Audio)", true)]
    [InlineData("Speakers (Realtek(R) Audio)", true)]
    [InlineData("Headset Earphone (Jabra Evolve2)", false)]
    [InlineData("DELL U2720Q", false)]
    [InlineData(null, false)]
    public void Built_in_speakers_are_found_by_name(string? name, bool speakers) =>
        Assert.Equal(speakers, AudioDevices.LooksLikeBuiltInSpeakers(name));

    [Fact]
    public void Karaoke_button_top_row_right_style_card_narrower()
    {
        var karaoke = SimplePanel.KaraokeBounds;
        var card = SimplePanel.StyleCardBounds;
        Assert.Equal(12, karaoke.Top); // top row, like Play and the style card
        Assert.Equal(1170, karaoke.Right); // same right edge as the mic tile
        Assert.False(karaoke.IntersectsWith(card), "KARAOKE overlaps the style card");
        Assert.True(card.Width < 742, "the style card must get narrower for KARAOKE (D74)");
        Assert.Equal("Howling? Move the microphone away from the speaker.", UiText.KaraokeHowlingHint);
    }

    [Fact]
    public void Karaoke_picture_draws_something()
    {
        using var bmp = SimplePictures.Karaoke(44);
        int painted = 0;
        for (int y = 0; y < bmp.Height; y++)
            for (int x = 0; x < bmp.Width; x++)
                if (bmp.GetPixel(x, y).A > 0) painted++;
        Assert.True(painted > 50, "KARAOKE picture is empty");
    }
}
