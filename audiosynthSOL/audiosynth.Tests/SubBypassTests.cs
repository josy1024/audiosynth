using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Bypass must switch a sub off and back on with its mix level unchanged.</summary>
public class SubBypassTests
{
    private const int Rate = 44100;

    private static float[] Render(MonoBassVoice voice, int samples)
    {
        var buffer = new float[samples];
        voice.Read(buffer, 0, samples);
        return buffer;
    }

    private static MonoBassVoice NewVoice()
    {
        var voice = new MonoBassVoice(Rate) { CutoffBypassed = true, AmpAttack = 0.0005f, AmpSustain = 1f };
        voice.Sub1Mix = 0.6f;
        voice.Sub2Mix = 0.4f;
        return voice;
    }

    [Fact]
    public void Sub_mix_survives_bypass_and_unbypass()
    {
        var voice = NewVoice();
        voice.NoteOn(110);
        Render(voice, 512);

        voice.Sub1Bypassed = true;
        voice.Sub2Bypassed = true;
        Render(voice, 512);
        voice.Sub1Bypassed = false;
        voice.Sub2Bypassed = false;

        Assert.Equal(0.6f, voice.Sub1Mix, 3);
        Assert.Equal(0.4f, voice.Sub2Mix, 3);
    }

    [Fact]
    public void Sound_after_unbypass_equals_sound_before_bypass()
    {
        var reference = NewVoice();
        reference.NoteOn(110);
        Render(reference, 4096);
        var expected = Render(reference, 4096);

        var voice = NewVoice();
        voice.NoteOn(110);
        voice.Sub1Bypassed = true;
        voice.Sub2Bypassed = true;
        Render(voice, 2048);
        voice.Sub1Bypassed = false;
        voice.Sub2Bypassed = false;
        Render(voice, 2048);
        var actual = Render(voice, 4096);

        // Same energy as never bypassed (phases may differ, so compare RMS, not samples)
        Assert.Equal(Rms(expected), Rms(actual), 2);
    }

    [Fact]
    public void Sub_mix_survives_sound_shaping_off_and_on()
    {
        var voice = NewVoice();
        voice.NoteOn(110);
        voice.SoundShapingEnabled = false;
        Render(voice, 512);
        voice.SoundShapingEnabled = true;

        Assert.Equal(0.6f, voice.Sub1Mix, 3);
        Assert.Equal(0.4f, voice.Sub2Mix, 3);
    }

    private static double Rms(float[] x) => Math.Sqrt(x.Average(v => (double)v * v));
}
