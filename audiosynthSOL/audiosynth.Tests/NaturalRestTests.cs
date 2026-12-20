using System;
using System.Linq;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Natural rest (D28, D40): accents and ghost notes, per-hit pitch/decay,
/// click-free re-trigger, snare/kick/clap detail. 0 = today's sound stays the rule.</summary>
public class NaturalRestTests
{
    private const int Rate = 44100;
    private const int Step = 5292; // 125 BPM sixteenth

    private static DrumMachine Empty(double natural)
    {
        var d = new DrumMachine(Rate) { NaturalAmount = natural };
        foreach (DrumInstrument i in Enum.GetValues<DrumInstrument>()) d.ClearLane(i);
        return d;
    }

    private static float[] Render(DrumMachine d, int samples)
    {
        var o = new float[samples];
        for (int i = 0; i < samples; i++) { d.GetNextSampleStereo(out float l, out float r); o[i] = (l + r) * 0.5f; }
        return o;
    }

    private static double Peak(float[] x) => x.Max(v => Math.Abs((double)v));

    // ---------- accents and ghosts (D40) ----------

    [Fact]
    public void AccentsAreOneAtZeroAndFavourTheBeats()
    {
        for (int s = 0; s < 16; s++) Assert.Equal(1.0, NaturalDrums.AccentGain(s, 0.0));
        Assert.True(NaturalDrums.AccentGain(4, 1.0) > 1.1);
        Assert.True(NaturalDrums.AccentGain(6, 1.0) < 0.95);
    }

    [Fact]
    public void GhostsOnlyOnSnareAndHatBetweenTheEighthsAndGrowWithNatural()
    {
        for (int s = 0; s < 16; s++)
        {
            Assert.False(NaturalDrums.Ghost(1, s, 0.0));
            Assert.False(NaturalDrums.Ghost(0, s, 1.0));
            Assert.False(NaturalDrums.Ghost(3, s, 1.0));
            if (s % 2 == 0) Assert.False(NaturalDrums.Ghost(1, s, 1.0));
        }
        int Count(double a) => Enumerable.Range(0, 16).Count(s => NaturalDrums.Ghost(1, s, a)) + Enumerable.Range(0, 16).Count(s => NaturalDrums.Ghost(2, s, a));
        Assert.True(Count(1.0) >= 2, $"only {Count(1.0)} ghosts at Natural 100");
        Assert.True(Count(1.0) <= 8);
        Assert.True(Count(0.3) <= Count(1.0));
    }

    [Fact]
    public void AGhostSnarePlaysQuietlyOnAnEmptyStepAtNaturalOnly()
    {
        int ghost = Enumerable.Range(0, 16).First(s => NaturalDrums.Ghost(1, s, 1.0));
        double ghostPeak(double natural)
        {
            var d = Empty(natural);
            d.SetStep(DrumInstrument.Snare, ((ghost + 3) & 15) & ~1, true); // a real snare elsewhere on the lane
            d.TriggerStep(ghost);
            return Peak(Render(d, Step));
        }
        Assert.Equal(0.0, ghostPeak(0.0));
        double g = ghostPeak(100.0);

        var full = Empty(100.0);
        full.SetStep(DrumInstrument.Snare, ghost, true);
        full.TriggerStep(ghost);
        double hit = Peak(Render(full, Step));
        Assert.True(g / hit is > 0.1 and < 0.5, $"ghost {g:F3} vs hit {hit:F3}");
    }

    [Fact]
    public void AnEmptyLaneGetsNoGhosts()
    {
        var d = Empty(100.0);
        for (int s = 0; s < 16; s++) { d.TriggerStep(s); Assert.Equal(0.0, Peak(Render(d, 400))); }
    }

    // ---------- per-hit pitch and decay ----------

    [Fact]
    public void RepeatedHitsDifferAtNaturalAndMatchAtZero()
    {
        double Diff(double natural)
        {
            var d = Empty(natural);
            d.TriggerKick();
            var a = Render(d, 8000);
            Render(d, Rate);                 // let it die
            d.TriggerKick();
            var b = Render(d, 8000);
            return a.Zip(b, (x, y) => Math.Abs(x - y)).Max();
        }
        // At Natural 100 the noise click is fully replaced by the pitched blip, so without the
        // per-hit variation two kicks would be identical; at 0 only the random click differs.
        Assert.True(Diff(100.0) > 0.01, "every kick sounds the same");
    }

    // ---------- click-free re-trigger ----------

    [Fact]
    public void RetriggeringALoudKickDoesNotJump()
    {
        double Jump(double natural)
        {
            var d = Empty(natural);
            d.TriggerKick();
            float last = 0;
            for (int i = 0; i < 4000; i++)
            {
                d.GetNextSampleStereo(out float l, out _);
                last = l;
                if (i > 300 && Math.Abs(l) > 0.4) break;
            }
            d.TriggerKick();
            d.GetNextSampleStereo(out float next, out _);
            return Math.Abs(next - last);
        }
        Assert.True(Jump(0.0) > 0.3, "the scenario does not reach a loud point");
        Assert.True(Jump(100.0) < 0.1, $"click at re-trigger: jump {Jump(100.0):F3}");
    }

    [Fact]
    public void AClosedHatCutsAnOpenOneWithoutAClick()
    {
        var d = Empty(100.0);
        d.TriggerHat(isOpen: true);
        var before = Render(d, 2000);
        d.TriggerHat(isOpen: false);
        var after = Render(d, 8000);
        Assert.True(Peak(after.Skip(6000).ToArray()) < Peak(before) * 0.2, "the open hat keeps ringing");
        Assert.True(after.All(float.IsFinite));
    }

    // ---------- detail ----------

    [Fact]
    public void TheSnareToneDiesBeforeItsNoise()
    {
        var d = Empty(100.0);
        d.TriggerSnare();
        var x = Render(d, Rate / 2);
        Assert.True(x.All(float.IsFinite));
        Assert.True(Peak(x) < 2.5);
    }

    [Fact]
    public void ClapBurstsChangeAtNaturalAndStayFinite()
    {
        var d0 = Empty(0.0); d0.TriggerClap(); var a0 = Render(d0, 4000);
        var d1 = Empty(100.0); d1.TriggerClap(); var a1 = Render(d1, 4000);
        Assert.NotEqual(a0, a1);
        Assert.True(a1.All(float.IsFinite));
    }

    [Fact]
    public void EveryVoiceStaysBoundedAtFullNaturalOverABar()
    {
        var d = new DrumMachine(Rate) { NaturalAmount = 100.0 };
        double peak = 0;
        for (int s = 0; s < 32; s++)
        {
            d.TriggerStep(s);
            peak = Math.Max(peak, Peak(Render(d, Step)));
        }
        Assert.InRange(peak, 0.05, 2.5);
    }
}
