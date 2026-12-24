using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#139: E-Piano (D87), chord rhythms (D88) and jazz swing on the 8ths (D89).</summary>
public sealed class JazzEngineTests
{
    private const int Rate = 44100;
    private const double Root = 110;
    private const int Step = 5512;

    private static float[] Render(PolyChordSynth c, int samples)
    {
        var x = new float[samples];
        for (int i = 0; i < samples; i++) x[i] = c.GetNextSample();
        return x;
    }

    private static double Rms(IEnumerable<float> x) => Math.Sqrt(x.Average(v => (double)v * v));

    private static PolyChordSynth Chords(ChordSound sound, ChordRhythm rhythm = ChordRhythm.Held) =>
        new(Rate) { IsEnabled = true, Sound = sound, Rhythm = rhythm, Progression = ChordProgressionType.Deep7th };

    /// <summary>Plays bars like the engine does; returns the audio.</summary>
    private static float[] PlayBars(PolyChordSynth c, int bars)
    {
        var all = new List<float>();
        for (int bar = 0; bar < bars; bar++)
            for (int s = 0; s < 16; s++)
            {
                if (s == 0) c.TriggerProgressionChord(Root, 0, bar);
                c.TriggerStep(s, Root, 0, Step);
                all.AddRange(Render(c, Step));
            }
        return all.ToArray();
    }

    // ---------- D87: E-Piano ----------

    [Fact]
    public void The_e_piano_dies_away_and_the_pad_holds()
    {
        var piano = PlayBars(Chords(ChordSound.EPiano), 1);
        var pad = PlayBars(Chords(ChordSound.Pad), 1);
        Assert.True(Rms(piano.Take(Step * 2)) > 2.5 * Rms(piano.Skip(Step * 14)));
        Assert.True(Rms(pad.Skip(Step * 14)) > 0.4 * Rms(pad.Skip(Step * 2).Take(Step * 2)));
    }

    [Fact]
    public void The_e_piano_is_about_as_loud_as_the_pad()
    {
        double Db(ChordSound s) => 20 * Math.Log10(Rms(PlayBars(Chords(s), 1).Take(Step * 6)));
        double diff = Db(ChordSound.EPiano) - Db(ChordSound.Pad);
        Assert.True(Math.Abs(diff) < 2.5, $"E-Piano {diff:0.0} dB against the pad");
    }

    [Fact]
    public void Striking_and_damping_the_e_piano_never_clicks()
    {
        var c = Chords(ChordSound.EPiano, ChordRhythm.Quarters);
        var x = PlayBars(c, 2);
        // A click is a jump between neighbouring samples far beyond what the tone itself does.
        double jump = Enumerable.Range(1, x.Length - 1).Max(i => Math.Abs((double)x[i] - x[i - 1]));
        Assert.True(jump < 0.25 * x.Max(Math.Abs), $"jump {jump:0.000} at peak {x.Max(Math.Abs):0.000}");
        Assert.All(x, v => Assert.True(float.IsFinite(v)));
    }

    [Fact]
    public void Very_high_chords_stay_clean_and_bounded()
    {
        var c = Chords(ChordSound.EPiano);
        c.TriggerProgressionChord(4000, 24, 0);
        Assert.InRange(Render(c, Rate).Max(Math.Abs), 0f, 1f);
    }

    [Fact]
    public void Switching_the_sound_lets_the_old_chord_fade()
    {
        var c = Chords(ChordSound.Pad);
        c.TriggerProgressionChord(Root, 0, 0);
        Render(c, Rate / 2);
        c.Sound = ChordSound.EPiano;
        c.TriggerProgressionChord(Root, 0, 1);
        Render(c, Rate * 6);
        c.ReleaseAll();
        Assert.True(Rms(Render(c, Rate).Skip(Rate / 2)) < 0.0005, "something still hangs");
    }

    // ---------- D88: rhythms ----------

    [Theory]
    [InlineData(ChordRhythm.Held, "")]
    [InlineData(ChordRhythm.Charleston, "0 6")]
    [InlineData(ChordRhythm.Offbeats, "2 6 10 14")]
    [InlineData(ChordRhythm.Quarters, "0 4 8 12")]
    public void Rhythms_hit_where_they_should(ChordRhythm rhythm, string steps) =>
        Assert.Equal(steps, string.Join(" ", PolyChordSynth.Hits(rhythm).Select(h => h.Step)));

    [Theory]
    [InlineData(ChordSound.Pad)]
    [InlineData(ChordSound.EPiano)]
    public void Offbeats_leave_the_beat_empty_and_let_go_again(ChordSound sound)
    {
        var x = PlayBars(Chords(sound, ChordRhythm.Offbeats), 1);
        Assert.Equal(0.0, Rms(x.Take(Step * 2)));
        double hit = Rms(x.Skip(Step * 2).Take(Step));
        double after = Rms(x.Skip((int)(Step * 5.5)).Take(Step / 2));
        Assert.True(after < 0.65 * hit, $"{after:0.0000} after the hit, {hit:0.0000} during it");
    }

    [Fact]
    public void A_rhythm_follows_the_chords_of_the_bars()
    {
        var c = Chords(ChordSound.EPiano, ChordRhythm.Charleston);
        var x = PlayBars(c, 2);
        Assert.NotEqual(x.Take(2000).ToArray(), x.Skip(Step * 16).Take(2000).ToArray());
    }

    // ---------- D89: jazz swing ----------

    [Theory]
    [InlineData(0.50)]
    [InlineData(0.66)]
    [InlineData(0.75)]
    public void Swung_eighths_keep_every_beat_exact(double swing)
    {
        foreach (long nominal in new long[] { 5512, 7189, 3308 })
        {
            var len = Enumerable.Range(0, 4).Select(i => StepSequencer.SwungEighthStepLength(i, nominal, swing)).ToArray();
            Assert.Equal(nominal * 4, len.Sum());
            Assert.InRange((len[0] + len[1]) / (double)(nominal * 4), swing - 0.001, swing + 0.001);
            if (swing == 0.50) Assert.All(len, l => Assert.Equal(nominal, l));
        }
    }

    private static List<long> StepTimes(StepSequencer seq, long samples, Action<long>? each = null)
    {
        var times = new List<long>();
        long t = 0;
        seq.StepTriggered += _ => times.Add(t);
        seq.Start();
        for (; t < samples; t++) { each?.Invoke(t); seq.AdvanceSample(); }
        return times;
    }

    private static StepSequencer Sequencer(bool eighths) =>
        new(new MonoBassVoice(Rate), Rate) { BPM = 120, Swing = 2.0 / 3.0, SwingEighths = eighths };

    [Fact]
    public void The_ga_of_ding_ga_ding_sits_on_the_triplet()
    {
        var t = StepTimes(Sequencer(true), Rate * 2);
        double beat = t[8] - t[4];
        Assert.InRange((t[6] - t[4]) / beat, 0.66, 0.673);
        Assert.InRange((t[7] - t[4]) / beat, 0.82, 0.84);
    }

    [Fact]
    public void Switching_while_it_plays_never_moves_a_beat()
    {
        var plain = StepTimes(Sequencer(false), Rate * 4);
        var seq = Sequencer(false);
        var switched = StepTimes(seq, Rate * 4, t => { if (t % 7001 == 0) seq.SwingEighths = !seq.SwingEighths; });
        for (int i = 0; i < Math.Min(plain.Count, switched.Count); i += 4) Assert.Equal(plain[i], switched[i]);
    }

    // ---------- recipes ----------

    private static RecipeApplyPlan Plan(string id)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
        var recipe = RecipeLoader.LoadFile(Path.Combine(dir!.FullName, "recipes", "style", id + ".json")).Recipe!;
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        return new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(RecipeResolver.Resolve(recipe));
    }

    [Theory]
    [InlineData("nachtcafe", 1, 1, 1)]
    [InlineData("katzen-jazzclub", 1, 1, 1)]
    [InlineData("disco-funk", 1, 2, 0)] // D96: E-Piano, straight 16ths
    [InlineData("nachtzug", 1, 2, 0)]
    [InlineData("wald-morgen", 1, 0, 0)]
    [InlineData("weltraum-schweben", 1, 0, 0)]
    [InlineData("cherry-blossom-wind", 0, 0, 0)]
    [InlineData("classic-acid", 0, 0, 0)] // jazz settings must not stay on in the next style
    public void Styles_set_or_reset_the_jazz_settings(string id, double sound, double rhythm, double grid)
    {
        var p = Plan(id).ParameterChanges;
        Assert.Equal((sound, rhythm, grid), (p[DefaultParameters.ChordsSound], p[DefaultParameters.ChordsRhythm], p[DefaultParameters.SwingGrid]));
    }
}
