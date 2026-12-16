using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Acid core (v0.3.0): swing, slide, accent, octave, drive, preset v3.</summary>
public class AcidCoreTests
{
    private const int Rate = 44100;
    private const long Step125 = 5292; // 16th at 125 BPM

    private static (StepSequencer seq, MonoBassVoice voice) Make(SequencerStep[] steps, double bpm = 125)
    {
        var voice = new MonoBassVoice(Rate) { AmpRelease = 0.001f, AmpAttack = 0.001f };
        var seq = new StepSequencer(voice, Rate) { BPM = bpm };
        seq.ImportPattern(SequencerPatternChoice.PatternA, steps);
        return (seq, voice);
    }

    private static SequencerStep[] Steps(params (int i, SequencerStep s)[] set)
    {
        var steps = new SequencerStep[16];
        foreach (var (i, s) in set) steps[i] = s;
        return steps;
    }

    [Theory]
    [InlineData(0.50, 0.50)]
    [InlineData(0.66, 0.66)]
    [InlineData(0.75, 0.75)]
    public void Swing_delays_the_off_step_and_keeps_the_pair_length(double swing, double expectedFraction)
    {
        var (seq, _) = Make(new SequencerStep[16]);
        seq.Swing = swing;
        var starts = new List<long>();
        long sample = 0;
        seq.StepTriggered += _ => starts.Add(sample);
        seq.Start();
        for (sample = 0; sample < Step125 * 4 + 10; sample++) seq.AdvanceSample();

        long pair = Step125 * 2;
        Assert.Equal(expectedFraction * pair, starts[1] - starts[0], 1.0);
        Assert.Equal(pair, starts[2] - starts[0]);
        Assert.Equal(pair, starts[4] - starts[2]);
    }

    [Fact]
    public void Swing_is_clamped_to_50_75_percent()
    {
        var (seq, _) = Make(new SequencerStep[16]);
        seq.Swing = 0.2;
        Assert.Equal(0.5, seq.Swing);
        seq.Swing = 0.9;
        Assert.Equal(0.75, seq.Swing);
    }

    [Fact]
    public void Octave_field_shifts_the_step_by_twelve_semitones()
    {
        var (seq, voice) = Make(Steps((0, new SequencerStep(true, 3, 0.5f, octave: 1)), (1, new SequencerStep(true, 3, 0.5f, octave: -1))));
        seq.Start();
        seq.AdvanceSample();
        Assert.Equal(55.0 * Math.Pow(2, 15 / 12.0), voice.Frequency, 3);
        for (int i = 0; i < Step125; i++) seq.AdvanceSample();
        Assert.Equal(55.0 * Math.Pow(2, -9 / 12.0), voice.Frequency, 3);
    }

    [Fact]
    public void Slide_glides_into_the_next_step_without_retriggering()
    {
        var (seq, voice) = Make(Steps(
            (0, new SequencerStep(true, 0, 0.3f, slide: true)),
            (1, new SequencerStep(true, 12, 0.95f))));
        voice.SlideTimeMs = 60;
        voice.AmpDecay = 0.02f; // reaches sustain long before step 2
        var buf = new float[1];
        seq.Start();

        // Through step 1: gate is held (tie), the voice never releases
        for (int i = 0; i < Step125; i++)
        {
            seq.AdvanceSample();
            voice.Read(buf, 0, 1);
            Assert.True(voice.AmpEnvelopeState is not (ADSR.EnvelopeState.Release or ADSR.EnvelopeState.Idle), $"sample {i}: {voice.AmpEnvelopeState}");
        }

        // Step 2 started: no new attack, the pitch moves
        seq.AdvanceSample();
        voice.Read(buf, 0, 1);
        Assert.Equal(ADSR.EnvelopeState.Sustain, voice.AmpEnvelopeState);

        int glideSamples = (int)(0.060 * Rate);
        for (int i = 0; i < glideSamples / 2; i++) { seq.AdvanceSample(); voice.Read(buf, 0, 1); }
        Assert.InRange(voice.Frequency, 56.0, 109.0); // halfway, not jumped
        Assert.Equal(55.0 * Math.Sqrt(2), voice.Frequency, 0); // linear in pitch: half the time = half an octave

        for (int i = 0; i < glideSamples / 2 + 10; i++) { seq.AdvanceSample(); voice.Read(buf, 0, 1); }
        Assert.Equal(110.0, voice.Frequency, 3);
        Assert.Equal(ADSR.EnvelopeState.Sustain, voice.AmpEnvelopeState);
    }

    [Fact]
    public void Slide_into_a_rest_holds_the_note_for_the_full_step()
    {
        var (seq, voice) = Make(Steps((0, new SequencerStep(true, 0, 0.1f, slide: true))));
        var buf = new float[1];
        seq.Start();
        for (int i = 0; i < Step125 - 50; i++) { seq.AdvanceSample(); voice.Read(buf, 0, 1); }
        Assert.NotEqual(ADSR.EnvelopeState.Release, voice.AmpEnvelopeState);
        for (int i = 0; i < 200; i++) { seq.AdvanceSample(); voice.Read(buf, 0, 1); }
        Assert.Equal(ADSR.EnvelopeState.Idle, voice.AmpEnvelopeState);
    }

    [Fact]
    public void Live_glide_reaches_the_target_in_the_slide_time_for_any_interval()
    {
        foreach (double target in new[] { 58.27, 220.0, 27.5 })
        {
            var voice = new MonoBassVoice(Rate) { SlideTimeMs = 100 };
            var buf = new float[1];
            voice.NoteOn(55.0);
            for (int i = 0; i < 100; i++) voice.Read(buf, 0, 1);
            voice.GlideTo(target);
            for (int i = 0; i < (int)(0.1 * Rate) + 2; i++) voice.Read(buf, 0, 1);
            Assert.Equal(target, voice.Frequency, 2);
        }
    }

    private static (float peak, double maxCutoff) Measure(MonoBassVoice voice, int samples)
    {
        var buf = new float[1];
        float peak = 0;
        double cutoff = 0;
        for (int i = 0; i < samples; i++)
        {
            voice.Read(buf, 0, 1);
            peak = Math.Max(peak, Math.Abs(buf[0]));
            cutoff = Math.Max(cutoff, voice.CurrentModulatedCutoff);
        }
        return (peak, cutoff);
    }

    private static MonoBassVoice AcidVoice() => new(Rate)
    {
        BaseCutoff = 400, FilterEnvAmount = 2.0, Resonance = 2.0, AccentAmount = 1.0f
    };

    [Fact]
    public void Accent_is_louder_and_brighter()
    {
        var plain = AcidVoice();
        plain.NoteOn(55.0);
        var (plainPeak, plainCutoff) = Measure(plain, 3000);

        var accented = AcidVoice();
        accented.NoteOn(55.0, 1.0f, accent: true);
        var (accPeak, accCutoff) = Measure(accented, 3000);

        Assert.True(accPeak > plainPeak * 1.6f, $"accent peak {accPeak} vs {plainPeak}");
        Assert.True(accCutoff > plainCutoff * 2.0, $"accent cutoff {accCutoff} vs {plainCutoff}");
        Assert.True(accented.IsAccented);
    }

    [Fact]
    public void Accent_bypass_plays_accented_steps_like_normal_ones()
    {
        var voice = AcidVoice();
        voice.AccentBypassed = true;
        voice.NoteOn(55.0, 1.0f, accent: true);
        Assert.False(voice.IsAccented);
        Assert.Equal(0.0, voice.AccentSweep);
    }

    [Fact]
    public void Accent_sweep_grows_on_runs_and_falls_back()
    {
        var voice = AcidVoice();
        var buf = new float[1];
        var sweeps = new List<double>();
        for (int n = 0; n < 4; n++)
        {
            voice.NoteOn(55.0, 1.0f, accent: true);
            sweeps.Add(voice.AccentSweep);
            for (int i = 0; i < Step125; i++) voice.Read(buf, 0, 1);
        }
        Assert.True(sweeps[1] > sweeps[0] && sweeps[2] > sweeps[1] && sweeps[3] > sweeps[2], string.Join(", ", sweeps));

        for (int i = 0; i < Rate * 2; i++) voice.Read(buf, 0, 1);
        Assert.True(voice.AccentSweep < 0.01, $"sweep {voice.AccentSweep}");
    }

    [Fact]
    public void Accent_uses_a_shorter_filter_decay_and_restores_it()
    {
        var voice = AcidVoice();
        voice.FilterDecay = 0.5f;
        voice.NoteOn(55.0, 1.0f, accent: true);
        Assert.Equal(0.5f, voice.FilterDecay); // the knob value is untouched
        voice.NoteOn(55.0);
        Assert.Equal(0.5f, voice.FilterDecay);
    }

    private static double Rms(MonoBassVoice voice, int samples)
    {
        var buf = new float[1];
        double sum = 0;
        for (int i = 0; i < samples; i++) { voice.Read(buf, 0, 1); sum += buf[0] * buf[0]; }
        return Math.Sqrt(sum / samples);
    }

    [Fact]
    public void Drive_changes_colour_more_than_level()
    {
        MonoBassVoice Make(float drive) => new(Rate) { BaseCutoff = 2000, AmpSustain = 1f, Drive = drive, Waveform = WaveType.Sine };
        var clean = Make(0f);
        var driven = Make(1f);
        clean.NoteOn(110);
        driven.NoteOn(110);
        double ratioDb = 20 * Math.Log10(Rms(driven, Rate / 2) / Rms(clean, Rate / 2));
        Assert.InRange(ratioDb, -3.0, 3.0);

        var bypassed = Make(1f);
        bypassed.DriveBypassed = true;
        bypassed.NoteOn(110);
        var reference = Make(0f);
        reference.NoteOn(110);
        Assert.Equal(Rms(reference, 2000), Rms(bypassed, 2000), 6);
    }

    [Fact]
    public void Gate_lane_cycles_in_tenths_and_wraps()
    {
        var (seq, _) = Make(Steps((0, new SequencerStep(true, 0, 0.65f))));
        seq.CycleStepGate(0, +1);
        Assert.Equal(0.75f, seq.GetStep(0).GateLength, 3);
        seq.CycleStepGate(0, +1);
        Assert.Equal(0.85f, seq.GetStep(0).GateLength, 3);
        seq.CycleStepGate(0, +1);
        Assert.Equal(0.95f, seq.GetStep(0).GateLength, 3);
        seq.CycleStepGate(0, +1);
        Assert.Equal(0.1f, seq.GetStep(0).GateLength, 3);
        seq.CycleStepGate(0, -1);
        Assert.Equal(0.95f, seq.GetStep(0).GateLength, 3);
    }

    [Fact]
    public void Octave_lane_stops_at_plus_minus_one()
    {
        var (seq, _) = Make(new SequencerStep[16]);
        seq.CycleStepOctave(2, +1);
        seq.CycleStepOctave(2, +1);
        Assert.Equal(1, seq.GetStep(2).Octave);
        seq.CycleStepOctave(2, -1);
        seq.CycleStepOctave(2, -1);
        seq.CycleStepOctave(2, -1);
        Assert.Equal(-1, seq.GetStep(2).Octave);
    }

    [Fact]
    public void Preset_v3_round_trips_accent_slide_octave_swing_drive()
    {
        var path = Path.Combine(Path.GetTempPath(), $"audiosynth-v3-{Guid.NewGuid():N}.json");
        try
        {
            var p = PresetManager.GetFactoryPreset(1);
            p.Swing = 66f;
            p.Drive = 40f;
            p.DriveBypassed = true;
            p.AccentAmount = 80f;
            p.SlideTimeMs = 120f;
            p.Bpm = 196;
            PresetManager.SaveToFile(path, p);

            var back = PresetManager.LoadFromFile(path)!;
            Assert.Equal(3, back.PresetVersion);
            Assert.Equal(66f, back.Swing);
            Assert.Equal(40f, back.Drive);
            Assert.True(back.DriveBypassed);
            Assert.Equal(80f, back.AccentAmount);
            Assert.Equal(120f, back.SlideTimeMs);
            Assert.Equal(196, back.Bpm);

            var steps = PresetManager.StepsA(back)!;
            Assert.True(steps[0].Accent && steps[4].Accent && steps[10].Accent);
            Assert.True(steps[2].Slide && steps[10].Slide);
            Assert.True(steps[3].Active && steps[11].Active); // slides land on active steps 4 and 12
            Assert.Equal(1, steps[6].Octave);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void V2_preset_loads_without_accents_and_straight()
    {
        var path = Path.Combine(Path.GetTempPath(), $"audiosynth-v2-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """
            { "PresetVersion": 2, "Name": "Old", "Bpm": 120,
              "PatternAActive": [true,true,true,true,true,true,true,true,true,true,true,true,true,true,true,true],
              "PatternANotes": [0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15],
              "PatternAGates": [0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5,0.5] }
            """);
            var p = PresetManager.LoadFromFile(path)!;
            Assert.Equal(50f, p.Swing);
            Assert.Equal(0f, p.Drive);
            Assert.Equal(60f, p.SlideTimeMs);
            var steps = PresetManager.StepsA(p)!;
            Assert.All(steps, s => Assert.False(s.Accent || s.Slide || s.Octave != 0));
            Assert.Equal(7, steps[7].NoteOffset);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Sanitize_clamps_the_acid_fields()
    {
        var p = new GrooveboxPreset
        {
            Swing = 99f, Drive = -5f, AccentAmount = float.NaN, SlideTimeMs = 1f, Bpm = 500,
            PatternAOctaves = Enumerable.Repeat(5, 16).ToArray(), PatternBAccents = new bool[3]
        };
        PresetManager.Sanitize(p);
        Assert.Equal(75f, p.Swing);
        Assert.Equal(0f, p.Drive);
        Assert.Equal(50f, p.AccentAmount);
        Assert.Equal(10f, p.SlideTimeMs);
        Assert.Equal(200, p.Bpm);
        Assert.All(p.PatternAOctaves!, o => Assert.Equal(1, o));
        Assert.Null(p.PatternBAccents);
    }
}
