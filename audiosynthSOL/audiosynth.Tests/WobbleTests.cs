using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>WOBBLE (D129 – D131, docs/specs/wobble.md): the LFO on CUTOFF.</summary>
public class WobbleTests
{
    private const int Rate = 44100;

    /// <summary>A held bass note while the sequencer runs without notes: the cutoff per sample.</summary>
    private static double[] Cutoffs(double bpm, int rate, double swing = 0.5, bool playing = true, double seconds = 2.5, float amount = 1f)
    {
        var box = new MasterGrooveboxProvider(Rate);
        var bass = box.BassVoice;
        bass.BaseCutoff = 1000;
        bass.FilterEnvAmount = 0;
        bass.AmpSustain = 1f;
        bass.WobbleAmount = amount;
        bass.WobbleRate = rate;
        box.Sequencer.ClearPattern(SequencerPatternChoice.PatternA);
        box.Sequencer.BPM = bpm;
        box.Sequencer.Swing = swing;
        if (playing) box.Sequencer.Start();
        bass.MarkSource(live: true);
        bass.NoteOn(110);
        var result = new double[(int)(seconds * Rate)];
        var frame = new float[2];
        for (int i = 0; i < result.Length; i++)
        {
            box.Read(frame, 0, 2);
            result[i] = bass.CurrentModulatedCutoff;
        }
        return result;
    }

    /// <summary>Samples where the wave goes up through CUTOFF.</summary>
    private static List<int> Rises(double[] c)
    {
        var at = new List<int>();
        for (int i = 1; i < c.Length; i++) if (c[i - 1] < 1000 && c[i] >= 1000) at.Add(i);
        return at;
    }

    [Theory]
    [InlineData(60, 0, 1)]
    [InlineData(60, 1, 2)]
    [InlineData(60, 2, 4)]
    [InlineData(125, 0, 1)]
    [InlineData(125, 1, 2)]
    [InlineData(125, 2, 4)]
    [InlineData(200, 0, 1)]
    [InlineData(200, 1, 2)]
    [InlineData(200, 2, 4)]
    public void OneWaveLastsAQuarterAnEighthOrASixteenth(double bpm, int rate, int wavesPerBeat)
    {
        double expected = Rate * 60.0 / bpm / wavesPerBeat;
        foreach (bool playing in new[] { true, false })
        {
            var rises = Rises(Cutoffs(bpm, rate, playing: playing));
            Assert.True(rises.Count >= 2);
            Assert.InRange((rises[^1] - rises[0]) / (double)(rises.Count - 1), expected * 0.995, expected * 1.005);
        }
    }

    [Fact]
    public void ItSwingsTwoOctavesUpAndDownAroundCutoff()
    {
        var c = Cutoffs(120, 0);
        Assert.InRange(c.Max(), 3800, 4001);
        Assert.InRange(c.Min(), 249, 262);
    }

    [Theory]
    [InlineData(0.5)]
    [InlineData(0.66)]
    public void ItIsOpenOnEveryBeatAlsoAfterTheBarLine(double swing)
    {
        const double bpm = 200; // a bar is 1.2 s
        var c = Cutoffs(bpm, 1, swing);
        double beat = Rate * 60.0 / bpm;
        for (int b = 1; b < 8; b++)
            Assert.True(c[(int)(b * beat) + 100] > 3500, $"beat {b}: {c[(int)(b * beat) + 100]:F0} Hz");
    }

    /// <summary>No jump, also at the bar line: the filter would click.</summary>
    [Fact]
    public void TheCutoffNeverJumps()
    {
        var c = Cutoffs(200, 2, 0.6);
        double most = 0;
        for (int i = 500; i < c.Length; i++) most = Math.Max(most, Math.Abs(Math.Log2(c[i] / c[i - 1])));
        Assert.True(most < 0.02, $"{most:F4} octaves in one sample");
    }

    [Fact]
    public void AnotherSpeedWhileANoteSoundsDoesNotJump()
    {
        var v = new MonoBassVoice(Rate) { WobbleAmount = 1f, WobbleRate = 0, BaseCutoff = 1000, FilterEnvAmount = 0, AmpSustain = 1f, Beat = 0.5 };
        v.NoteOn(110);
        var buffer = new float[1];
        for (int i = 0; i < 2000; i++) v.Read(buffer, 0, 1);
        double before = v.CurrentModulatedCutoff; // closed
        v.WobbleRate = 1;                          // open at this place
        v.Read(buffer, 0, 1);
        Assert.InRange(Math.Log2(v.CurrentModulatedCutoff / before), 0, 0.1);
        for (int i = 0; i < 2000; i++) v.Read(buffer, 0, 1);
        Assert.InRange(v.CurrentModulatedCutoff, 3900, 4001);
    }

    [Fact]
    public void AtZeroTheBassIsUnchanged()
    {
        static float[] Play(int rate, double beat)
        {
            var v = new MonoBassVoice(Rate) { WobbleRate = rate, Beat = beat };
            v.NoteOn(110);
            var b = new float[8192];
            v.Read(b, 0, b.Length);
            return b;
        }
        Assert.Equal(Play(1, 0), Play(2, 0.37));
    }

    /// <summary>Changes the character, not the level (spec: stays close, also with high RESONANCE).</summary>
    [Theory]
    [InlineData(1.0)]
    [InlineData(10.0)]
    public void ItIsAboutAsLoudAsWithout(double resonance)
    {
        double Loudness(float amount)
        {
            var box = new MasterGrooveboxProvider(Rate);
            box.BassVoice.Resonance = resonance;
            box.BassVoice.BaseCutoff = 1200;
            box.BassVoice.AmpSustain = 1f;
            box.BassVoice.WobbleAmount = amount;
            box.BassVoice.MarkSource(live: true);
            box.BassVoice.NoteOn(110);
            var b = new float[Rate * 4];
            box.Read(b, 0, b.Length);
            return Math.Sqrt(b.Average(x => (double)x * x));
        }
        double db = 20 * Math.Log10(Loudness(1f) / Loudness(0f));
        Assert.InRange(db, -3.0, 1.5);
    }

    private static RecipeApplier Applier() => new(new GrooveboxState(DefaultParameters.CreateRegistry()), new ParameterWriter(new GrooveboxState(DefaultParameters.CreateRegistry()), (_, _) => { }));

    [Fact]
    public void AStyleWithoutWobbleTurnsItOffAndOneWithItBringsIt()
    {
        var acid = RecipeLibrary.LoadDefault().Entries.Single(e => e.Id == "classic-acid").Recipe;
        var plan = Applier().Plan(RecipeResolver.Resolve(acid));
        Assert.Equal(0, plan.ParameterChanges[DefaultParameters.BassWobble]);
        Assert.Equal(1, plan.ParameterChanges[DefaultParameters.BassWobbleRate]);

        var loaded = RecipeLoader.Load("""
            {"recipeVersion":1,"id":"wob","title":"Wob","intent":{"prompt":"x","language":"en","audience":"beginner","source":"style"},
             "explanation":{"summary":"x","changes":["x"],"tryNext":["x"]},"apply":{"mode":"merge","startAt":"nextBar","targetSlot":"current","preserve":[]},
             "safety":{"kidsMode":false,"maxMasterDb":-6,"scaleLock":true},
             "voices":{"bass":{"wobble":{"amount":0.6,"rate":"1/16"}}}}
            """, "test");
        Assert.True(loaded.Success, string.Join("; ", loaded.Errors));
        plan = Applier().Plan(RecipeResolver.Resolve(loaded.Recipe!));
        Assert.Equal(60, plan.ParameterChanges[DefaultParameters.BassWobble], 3);
        Assert.Equal(2, plan.ParameterChanges[DefaultParameters.BassWobbleRate]);
    }
}
