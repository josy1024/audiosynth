using System;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>D28 Natural drums: Feel / Filter / 808 / Stereo / Sidechain behind the
/// one Natural amount. The guard rail everywhere: 0 = today's sound.</summary>
public class NaturalDrumsTests
{
    private const int Rate = 44100;

    [Fact]
    public void NaturalZeroIsToday()
    {
        var d = new DrumMachine();
        Assert.Equal(0, d.NaturalAmount);
        Assert.Equal(1.0, d.SidechainGain);
    }

    [Fact]
    public void NaturalAmountClampsAndIgnoresNaN()
    {
        var d = new DrumMachine { NaturalAmount = 250 };
        Assert.Equal(100, d.NaturalAmount);
        d.NaturalAmount = -5;
        Assert.Equal(0, d.NaturalAmount);
        d.NaturalAmount = double.NaN;
        Assert.Equal(0, d.NaturalAmount);
        Assert.Equal(0.0, NaturalDrums.Amount01(double.PositiveInfinity));
    }

    // --- Feel ---------------------------------------------------------------

    [Fact]
    public void FeelIsZeroAtNaturalZeroAndBoundedAbove()
    {
        for (int inst = 0; inst < 4; inst++)
            for (int step = 0; step < 16; step++)
            {
                Assert.Equal(0.0, NaturalDrums.FeelDelayMs(inst, step, 0.0));
                double delay = NaturalDrums.FeelDelayMs(inst, step, 1.0);
                Assert.InRange(delay, 0.0, NaturalDrums.FeelMaxMs(inst, step));
                // Half amount = half delay (linear, no jump when turning the knob).
                Assert.Equal(delay / 2, NaturalDrums.FeelDelayMs(inst, step, 0.5), 10);
            }
    }

    [Fact]
    public void FeelIsDeterministicAndDownbeatKickIsTightest()
    {
        for (int inst = 0; inst < 4; inst++)
            for (int step = 0; step < 16; step++)
                Assert.Equal(NaturalDrums.FeelDelayMs(inst, step, 1.0),
                             NaturalDrums.FeelDelayMs(inst, step, 1.0));
        double downbeatMax = Enumerable.Range(0, 4).Max(i => NaturalDrums.FeelDelayMs(0, i * 4, 1.0));
        double hatMax = Enumerable.Range(0, 16).Max(s => NaturalDrums.FeelDelayMs(2, s, 1.0));
        Assert.True(downbeatMax <= 1.2, $"downbeat kick delay {downbeatMax} ms");
        Assert.True(hatMax > downbeatMax, "hats feel looser than downbeat kicks");
        Assert.True(hatMax <= 5.0, "guide bound: 5 ms");
    }

    [Fact]
    public void FeelDelaysTheKickAndItsSidechain()
    {
        // Kick on step 11 only: Feel delay there is about 1.7 ms at Natural 100.
        var drums = new DrumMachine(Rate) { IsEnabled = true, NaturalAmount = 100 };
        drums.ImportGridFlat(new bool[64]);
        drums.SetStep(DrumInstrument.Kick, 11, true);
        int expectedDelay = (int)Math.Round(NaturalDrums.FeelDelayMs(0, 11, 1.0) * Rate / 1000.0);
        Assert.True(expectedDelay > 40, $"test step should really delay, got {expectedDelay} samples");

        drums.TriggerStep(11);
        int firstDuck = -1;
        for (int i = 0; i < Rate / 10; i++)
        {
            drums.GetNextSampleStereo(out _, out _);
            if (firstDuck < 0 && drums.SidechainGain < 0.999) firstDuck = i;
        }
        Assert.True(firstDuck >= expectedDelay, $"ducked at {firstDuck}, Feel delay is {expectedDelay}");
        Assert.True(firstDuck < expectedDelay + 300, $"ducked late at {firstDuck} (delay {expectedDelay} + attack)");
    }

    [Fact]
    public void FeelOffKickDucksImmediately()
    {
        var drums = new DrumMachine(Rate) { IsEnabled = true, NaturalAmount = 100 };
        drums.TriggerKick(); // manual pad hit: no Feel, sidechain right away
        for (int i = 0; i < 200; i++) drums.GetNextSampleStereo(out _, out _);
        Assert.True(drums.SidechainGain < 0.95, $"gain {drums.SidechainGain}");
    }

    // --- Filter ---------------------------------------------------------------

    private static double SineRms(StateVariableFilter filter, double cutoff, double q,
        double freq, Func<double, double, double, double> pick)
    {
        double sum = 0;
        int count = 0;
        for (int i = 0; i < Rate / 2; i++)
        {
            double x = Math.Sin(2 * Math.PI * freq * i / Rate);
            filter.ProcessMulti(x, cutoff, q, out double low, out double band, out double high);
            if (i > Rate / 4) { double y = pick(low, band, high); sum += y * y; count++; }
        }
        return Math.Sqrt(sum / count);
    }

    [Fact]
    public void HatBandPassPasses8kAndRejectsLow()
    {
        double atCentre = SineRms(new StateVariableFilter(Rate), 8000, 1.0, 8000, (_, b, _) => b);
        double low = SineRms(new StateVariableFilter(Rate), 8000, 1.0, 500, (_, b, _) => b);
        Assert.True(atCentre > 0.4, $"band at centre RMS {atCentre}");
        Assert.True(low < atCentre / 4, $"band at 500 Hz RMS {low} vs centre {atCentre}");
    }

    [Fact]
    public void SnareHighPassPassesHighAndRejectsLow()
    {
        double high = SineRms(new StateVariableFilter(Rate), 1500, 0.7, 8000, (_, _, h) => h);
        double low = SineRms(new StateVariableFilter(Rate), 1500, 0.7, 200, (_, _, h) => h);
        Assert.True(high > 0.5, $"high-pass at 8 kHz RMS {high}");
        Assert.True(low < high / 8, $"high-pass at 200 Hz RMS {low} vs {high}");
    }

    [Fact]
    public void ClapBandPassCentredAt12k()
    {
        double centre = SineRms(new StateVariableFilter(Rate), 1200, 1.0, 1200, (_, b, _) => b);
        double far = SineRms(new StateVariableFilter(Rate), 1200, 1.0, 8000, (_, b, _) => b);
        Assert.True(centre > 0.35, $"band at 1.2 kHz RMS {centre}");
        Assert.True(far < centre / 3, $"band at 8 kHz RMS {far} vs centre {centre}");
    }

    [Fact]
    public void FiltersStayFiniteAndBounded()
    {
        foreach (var (cutoff, q) in new[] { (8000.0, 1.0), (1500.0, 0.7), (1200.0, 1.0), (100.0, 10.0), (18000.0, 0.5) })
        {
            var filter = new StateVariableFilter(Rate);
            var random = new Random(7);
            for (int i = 0; i < Rate; i++)
            {
                filter.ProcessMulti(random.NextDouble() * 2 - 1, cutoff, q,
                    out double low, out double band, out double high);
                Assert.True(double.IsFinite(low) && double.IsFinite(band) && double.IsFinite(high));
                Assert.InRange(Math.Abs(band), 0, 3);
                Assert.InRange(Math.Abs(high), 0, 3);
            }
        }
    }

    // --- 808 hat --------------------------------------------------------------

    [Fact]
    public void Hat808UsesTheSixGuidePartials()
    {
        Assert.Equal(new double[] { 205, 304, 370, 523, 540, 800 }, NaturalDrums.Hat808Partials);
    }

    private static (double LateEnergy, double Peak) RenderOpenHat(double natural)
    {
        var drums = new DrumMachine(Rate) { IsEnabled = false, NaturalAmount = natural };
        drums.TriggerHat(isOpen: true);
        double late = 0, peak = 0;
        for (int i = 0; i < Rate / 2; i++)
        {
            float s = drums.GetNextSample();
            Assert.True(float.IsFinite(s));
            peak = Math.Max(peak, Math.Abs(s));
            if (i >= Rate / 4) late += (double)s * s;
        }
        return (late, peak);
    }

    [Fact]
    public void Hat808OpenRingsLongerAtMatchedPeak()
    {
        var legacy = RenderOpenHat(0);
        var natural = RenderOpenHat(100);
        Assert.InRange(natural.Peak, 0.3, 1.6); // audible, not just louder
        Assert.True(natural.LateEnergy > 10 * legacy.LateEnergy,
            $"808 open-hat tail {natural.LateEnergy} vs legacy {legacy.LateEnergy}");
    }

    // --- Stereo -----------------------------------------------------------------

    private static (double Left, double Right) RenderStereoEnergy(double natural, Action<DrumMachine> trigger)
    {
        var drums = new DrumMachine(Rate) { IsEnabled = false, NaturalAmount = natural };
        trigger(drums);
        double l = 0, r = 0;
        for (int i = 0; i < Rate / 2; i++)
        {
            drums.GetNextSampleStereo(out float left, out float right);
            l += (double)left * left;
            r += (double)right * right;
        }
        return (l, r);
    }

    [Fact]
    public void StereoHatRightClapLeftKickCentre()
    {
        var hat = RenderStereoEnergy(100, d => d.TriggerHat());
        Assert.True(hat.Right > hat.Left * 1.2, $"hat L {hat.Left} R {hat.Right}");
        var clap = RenderStereoEnergy(100, d => d.TriggerClap());
        Assert.True(clap.Left > clap.Right * 1.2, $"clap L {clap.Left} R {clap.Right}");
        var kick = RenderStereoEnergy(100, d => d.TriggerKick());
        Assert.Equal(kick.Left, kick.Right, 6);
    }

    [Fact]
    public void StereoAtNaturalZeroIsExactlyMono()
    {
        var drums = new DrumMachine(Rate) { IsEnabled = false };
        drums.TriggerKick(); drums.TriggerSnare(); drums.TriggerHat(true); drums.TriggerClap();
        for (int i = 0; i < 5000; i++)
        {
            drums.GetNextSampleStereo(out float left, out float right);
            Assert.Equal(left, right);
        }
        // (Mono GetNextSample averages the pair, so at Natural 0 it returns
        // exactly this sample; the voices' noise is unseeded, so no cross-
        // machine sample comparison here. D21 kit goldens guard the levels.)
    }

    [Fact]
    public void PanGainsCentreIsExactAndMonoSumSane()
    {
        NaturalDrums.PanGains(0, out double l, out double r);
        Assert.Equal(1.0, l); Assert.Equal(1.0, r);
        NaturalDrums.PanGains(0.35, out l, out r);
        Assert.True(r > l);
        Assert.InRange((l + r) / 2, 0.9, 1.05); // mono does not vanish or jump
    }

    // --- Sidechain + bus --------------------------------------------------------

    [Fact]
    public void SidechainDepthScalesAndReleases()
    {
        double MinGain(double amount)
        {
            var ducker = new SidechainDucker(Rate);
            ducker.Trigger(amount);
            double min = 1;
            for (int i = 0; i < Rate / 5; i++) min = Math.Min(min, ducker.Process());
            return min;
        }
        Assert.Equal(1.0, MinGain(0.0));                 // Natural 0: no ducking, ever
        Assert.InRange(MinGain(0.5), 0.78, 0.83);        // half amount, half depth
        Assert.InRange(MinGain(1.0), 0.58, 0.64);        // full: gain 0.60

        var d = new SidechainDucker(Rate);
        d.Trigger(1.0);
        double gain = 1;
        for (int i = 0; i < Rate * 2; i++) gain = d.Process();
        Assert.Equal(1.0, gain); // fully recovered, exactly
    }

    [Fact]
    public void DrumBusIsIdentityAtZeroAndTamesPeaks()
    {
        Assert.Equal(1.7, NaturalDrums.DrumBus(1.7, 0.0));
        Assert.Equal(-0.4, NaturalDrums.DrumBus(-0.4, 0.0));
        double peak = NaturalDrums.DrumBus(2.5, 1.0);
        Assert.InRange(peak, 1.5, 2.1);
        Assert.True(NaturalDrums.DrumBus(0.5, 1.0) > NaturalDrums.DrumBus(0.4, 1.0)); // monotonic
        Assert.InRange(NaturalDrums.DrumBus(0.5, 1.0), 0.4, 0.6); // small signals near-unchanged
    }

    [Fact]
    public void RoomSendIsSilentAtZeroAndTailsAbove()
    {
        var room = new Reverb(Rate, channel: 0);
        for (int i = 0; i < 1000; i++) Assert.Equal(0f, room.ProcessWetOnly(0.8f));

        room.Amount = 45; // provider scale at Natural 100
        double energy = 0;
        for (int i = 0; i < Rate / 2; i++)
        {
            float wet = room.ProcessWetOnly(i < 100 ? 0.8f : 0f); // short burst, then listen
            Assert.True(float.IsFinite(wet));
            if (i > 2000) energy += (double)wet * wet;
        }
        Assert.True(energy > 0, "room send should tail after the burst");
    }

    [Fact]
    public void NaturalFullEveryVoiceAudibleAndBounded()
    {
        foreach (var trigger in new Action<DrumMachine>[]
                 { d => d.TriggerKick(), d => d.TriggerSnare(), d => d.TriggerHat(), d => d.TriggerHat(true), d => d.TriggerClap() })
        {
            var (l, r) = RenderStereoEnergy(100, trigger);
            Assert.True(l > 0 && r > 0);
        }
        var drums = new DrumMachine(Rate) { IsEnabled = true, NaturalAmount = 100 };
        drums.TriggerStep(0); drums.TriggerStep(4); drums.TriggerStep(12);
        for (int i = 0; i < Rate; i++)
        {
            drums.GetNextSampleStereo(out float left, out float right);
            Assert.True(float.IsFinite(left) && float.IsFinite(right));
            Assert.InRange(Math.Abs(left), 0, 3);
            Assert.InRange(Math.Abs(right), 0, 3);
        }
    }

    [Fact]
    public void PresetKeepsNaturalAndOldPresetsGetZero()
    {
        var back = PresetManager.Sanitize(new GrooveboxPreset { NaturalAmount = 65f });
        Assert.Equal(65f, back.NaturalAmount);
        Assert.Equal(0f, PresetManager.Sanitize(new GrooveboxPreset()).NaturalAmount);
        Assert.Equal(0f, PresetManager.Sanitize(new GrooveboxPreset { NaturalAmount = float.NaN }).NaturalAmount);
    }
}
