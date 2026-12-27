using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#135: own voicing and equal loudness per kit (D82), Jazz / 8-Bit / Trap (D83), TUNE and DECAY (D84).</summary>
public class DrumVoicingTests
{
    private const int Rate = 44100;

    private static readonly (string name, Action<DrumMachine> hit)[] Hits =
    {
        ("kick", d => d.TriggerKick()), ("snare", d => d.TriggerSnare()), ("hat", d => d.TriggerHat()),
        ("open hat", d => d.TriggerHat(true)), ("clap", d => d.TriggerClap()),
    };

    public static TheoryData<string> KitIds
    {
        get { var data = new TheoryData<string>(); foreach (var id in DrumKits.Ids) data.Add(id); return data; }
    }

    /// <summary>One hit with a fixed noise seed, so two renders can be compared sample by sample.</summary>
    private static float[] Render(DrumKit kit, Action<DrumMachine> hit, double natural, double seconds = 0.5,
        Action<DrumMachine>? setup = null, int seed = 7)
    {
        var drums = new DrumMachine(Rate) { IsEnabled = false, Kit = kit, NaturalAmount = natural };
        typeof(DrumMachine).GetField("random", BindingFlags.NonPublic | BindingFlags.Instance)!.SetValue(drums, new Random(seed));
        setup?.Invoke(drums);
        hit(drums);
        var audio = new float[(int)(Rate * seconds)];
        drums.Read(audio, 0, audio.Length);
        return audio;
    }

    private static double Energy(float[] x, double from, double to) =>
        x.Skip((int)(from * Rate)).Take((int)((to - from) * Rate)).Sum(v => (double)v * v);

    private static int Crossings(float[] x, double seconds)
    {
        int n = 0;
        for (int i = 1; i < (int)(seconds * Rate); i++) if (x[i - 1] < 0 != x[i] < 0) n++;
        return n;
    }

    // ---------- D82: own voicing, equal loudness ----------

    [Theory]
    [MemberData(nameof(KitIds))]
    public void At_natural_0_the_new_voicing_changes_nothing(string id)
    {
        var kit = DrumKits.Find(id)!;
        var before = kit with
        {
            ClickHz = 1800, SnareNoiseHz = 1500, HatHz = 8000, HatNoise = 0.35, ClapHz = 1200,
            HatPitch = kit.HatPing > 0 ? kit.HatPitch : 1, KickTrim = 1, SnareTrim = 1, HatTrim = 1, ClapTrim = 1,
        };
        foreach (var (name, hit) in Hits)
            Assert.True(Render(before, hit, 0).SequenceEqual(Render(kit, hit, 0)), $"{id} {name} changed at NATURAL 0");
    }

    [Fact]
    public void At_the_start_value_of_natural_every_kit_has_its_own_filters_fully_in()
    {
        // Before, all kits drifted to the same 8 kHz hat; the band centres must stay apart now.
        var crossings = DrumKits.All.Where(k => k.HatPing == 0 && k.CrushHz == 0)
            .ToDictionary(k => k.Id, k => Crossings(Render(k, d => d.TriggerHat(true), StyleBarPanel.StyleNatural), 0.06));
        Assert.True(crossings["acid"] > crossings["standard"], string.Join(" ", crossings));
        Assert.True(crossings["trap"] > crossings["acid"], string.Join(" ", crossings));
        Assert.True(crossings["metall"] < 0.8 * crossings["standard"], string.Join(" ", crossings));
    }

    [Fact]
    public void Kits_are_about_equally_loud_at_the_start_value()
    {
        foreach (var (name, hit) in Hits)
        {
            // Mean of a few noise seeds: one short hit alone varies by a decibel or two.
            var levels = DrumKits.All.ToDictionary(k => k.Id, k => 10 * Math.Log10(
                Enumerable.Range(1, 8).Average(seed => Energy(Render(k, hit, StyleBarPanel.StyleNatural, 0.15, seed: seed), 0, 0.15))));
            double spread = levels.Values.Max() - levels.Values.Min();
            Assert.True(spread < 6.0, $"{name}: {spread:0.0} dB apart, " + string.Join(", ", levels.Select(l => $"{l.Key} {l.Value:0.0}")));
        }
    }

    // ---------- D83: the new kits ----------

    [Fact]
    public void The_jazz_hat_rings_like_a_ride_and_its_snare_swells_like_a_brush()
    {
        var ride = Render(DrumKits.Jazz, d => d.TriggerHat(), 10);
        var hat = Render(DrumKits.Standard, d => d.TriggerHat(), 10);
        Assert.True(Energy(ride, 0.15, 0.4) > 50 * Energy(hat, 0.15, 0.4));

        var brush = Render(DrumKits.Jazz, d => d.TriggerSnare(), 10);
        Assert.True(Energy(brush, 0.02, 0.04) > Energy(brush, 0, 0.02), "the brush cracks instead of swelling");
    }

    [Fact]
    public void The_8_bit_kit_moves_in_steps()
    {
        var beep = Render(DrumKits.EightBit, d => d.TriggerSnare(), 0, 0.05);
        int held = Enumerable.Range(1, beep.Length - 1).Count(i => beep[i] == beep[i - 1]);
        Assert.True(held > 0.6 * beep.Length, $"only {held} of {beep.Length} samples are held");
    }

    [Fact]
    public void The_trap_kick_is_the_longest_and_deepest()
    {
        var trap = Render(DrumKits.Trap, d => d.TriggerKick(), 10, 1.2);
        var boom = Render(DrumKits.Boom, d => d.TriggerKick(), 10, 1.2);
        Assert.True(Energy(trap, 0.6, 1.2) > 1.5 * Energy(boom, 0.6, 1.2));
        Assert.True(DrumKits.All.All(k => k.KickEndHz >= DrumKits.Trap.KickEndHz));
    }

    [Fact]
    public void The_garage_kit_has_a_dry_kick_a_ringing_snare_and_washy_hats() // D125, #197
    {
        var garage = DrumKits.Find("garage")!;
        double Tail(DrumKit kit, Action<DrumMachine> hit, double from, double to)
        {
            var x = Render(kit, hit, StyleBarPanel.StyleNatural, 1.0);
            return Energy(x, from, to) / Energy(x, 0, 1.0);
        }
        Assert.True(Tail(garage, d => d.TriggerKick(), 0.12, 0.5) < 0.5 * Tail(DrumKits.Standard, d => d.TriggerKick(), 0.12, 0.5), "the kick is not dry");
        Assert.True(Tail(garage, d => d.TriggerSnare(), 0.1, 0.4) > 1.5 * Tail(DrumKits.Standard, d => d.TriggerSnare(), 0.1, 0.4), "the snare does not ring");
        Assert.True(Tail(garage, d => d.TriggerHat(true), 0.15, 0.6) > 3 * Tail(DrumKits.Standard, d => d.TriggerHat(true), 0.15, 0.6), "the open hat does not wash");
    }

    // ---------- D84: TUNE and DECAY ----------

    [Theory]
    [MemberData(nameof(KitIds))]
    public void Tune_0_and_decay_100_are_the_kit_itself(string id)
    {
        var kit = DrumKits.Find(id)!;
        Assert.Same(kit, kit.Varied(0, 100));
        foreach (var (name, hit) in Hits)
        {
            var moved = Render(kit, hit, 10, setup: d => { d.Tune = 5; d.Decay = 60; d.Tune = 0; d.Decay = 100; });
            Assert.True(Render(kit, hit, 10).SequenceEqual(moved), $"{id} {name}");
        }
    }

    [Theory]
    [MemberData(nameof(KitIds))]
    public void Decay_makes_every_voice_shorter_or_longer(string id)
    {
        var kit = DrumKits.Find(id)!;
        foreach (var (name, hit) in Hits)
        {
            double At(double decay)
            {
                var x = Render(kit, hit, 10, 1.5, d => d.Decay = decay);
                return Energy(x, 0, 1.5);
            }
            Assert.True(At(40) < At(100), $"{id} {name}: 40 % is not shorter");
            Assert.True(At(100) < At(170), $"{id} {name}: 170 % is not longer");
        }
    }

    [Fact]
    public void Tune_moves_the_kick_an_octave()
    {
        // Late in a long kick the pitch sits at its end value: count the waves there.
        int Waves(double tune)
        {
            var x = Render(DrumKits.Boom, d => d.TriggerKick(), 0, 1.0, d => d.Tune = tune).Skip(Rate * 3 / 10).ToArray();
            return Crossings(x, 0.5);
        }
        int low = Waves(-12), mid = Waves(0), high = Waves(12);
        Assert.InRange(mid / (double)low, 1.8, 2.2);
        Assert.InRange(high / (double)mid, 1.8, 2.2);
    }

    [Theory]
    [MemberData(nameof(KitIds))]
    public void The_extremes_stay_finite_and_bounded(string id)
    {
        foreach (double tune in new[] { -12.0, 12.0 })
            foreach (double decay in new[] { 25.0, 175.0 })
                foreach (var (name, hit) in Hits)
                {
                    var x = Render(DrumKits.Find(id)!, hit, 100, setup: d => { d.Tune = tune; d.Decay = decay; });
                    Assert.All(x, v => Assert.True(float.IsFinite(v)));
                    Assert.InRange(x.Max(Math.Abs), 0.02f, 2.5f);
                }
    }

    [Fact]
    public void A_style_with_drums_brings_its_kit_untouched()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
        var resolved = RecipeResolver.Resolve(RecipeLoader.LoadFile(System.IO.Path.Combine(dir!.FullName, "recipes", "style", "nachtcafe.json")).Recipe!);
        var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(resolved);
        Assert.Equal(0, plan.ParameterChanges[DefaultParameters.DrumTune]);
        Assert.Equal(100, plan.ParameterChanges[DefaultParameters.DrumDecay]);
    }

    [Fact]
    public void Bad_values_are_clamped()
    {
        var drums = new DrumMachine(Rate) { Tune = 99, Decay = -5 };
        Assert.Equal(12, drums.Tune);
        Assert.Equal(25, drums.Decay);
        drums.Tune = double.NaN; drums.Decay = double.PositiveInfinity;
        Assert.Equal(0, drums.Tune);
        Assert.Equal(100, drums.Decay);
    }

    [Fact]
    public void A_kit_change_keeps_tune_and_decay()
    {
        var drums = new DrumMachine(Rate) { Tune = 3, Decay = 70, Kit = DrumKits.Trap };
        Assert.Same(DrumKits.Trap, drums.Kit);
        Assert.Equal(3, drums.Tune);
        Assert.Equal(70, drums.Decay);
    }
}
