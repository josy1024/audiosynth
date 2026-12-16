using audiosynth;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Current engine behavior, pinned before the v0.1.1 changes.</summary>
public class EngineBaselineTests
{
    private const int Rate = 44100;

    [Fact]
    public void Adsr_attack_reaches_peak_after_attack_time()
    {
        var env = new ADSR(Rate, attackTime: 0.01f, decayTime: 0.1f, sustainLevel: 0.5f, releaseTime: 0.1f, startActive: false);
        env.Trigger();
        int attackSamples = (int)(0.01f * Rate);
        for (int i = 0; i < attackSamples - 5; i++) env.GetNextSample();
        Assert.Equal(ADSR.EnvelopeState.Attack, env.State);
        for (int i = 0; i < 10; i++) env.GetNextSample();
        Assert.Equal(ADSR.EnvelopeState.Decay, env.State);
    }

    [Fact]
    public void Adsr_settles_on_sustain_then_releases_to_idle()
    {
        var env = new ADSR(Rate, attackTime: 0.001f, decayTime: 0.01f, sustainLevel: 0.4f, releaseTime: 0.01f, startActive: false);
        env.Trigger();
        for (int i = 0; i < Rate / 10; i++) env.GetNextSample();
        Assert.Equal(ADSR.EnvelopeState.Sustain, env.State);
        Assert.Equal(0.4f, env.CurrentValue, 3);

        env.Release();
        for (int i = 0; i < Rate / 10; i++) env.GetNextSample();
        Assert.Equal(ADSR.EnvelopeState.Idle, env.State);
        Assert.Equal(0f, env.CurrentValue);
    }

    [Fact]
    public void Sequencer_steps_are_a_sixteenth_note_long()
    {
        var voice = new MonoBassVoice(Rate);
        var seq = new StepSequencer(voice, Rate) { BPM = 125 };
        var steps = new List<(int step, long sample)>();
        long sample = 0;
        seq.StepTriggered += s => steps.Add((s, sample));
        seq.Start();
        for (sample = 0; sample < 5292L * 3 + 10; sample++) seq.AdvanceSample();

        // 125 BPM: 60 / (125 * 4) s = 0.12 s = 5292 samples per 16th
        Assert.Equal(new[] { 0, 1, 2, 3 }, steps.Select(s => s.step).ToArray());
        Assert.Equal(5292, steps[1].sample - steps[0].sample);
        Assert.Equal(5292, steps[2].sample - steps[1].sample);
    }

    [Fact]
    public void Sequencer_gate_closes_after_gate_length()
    {
        var voice = new MonoBassVoice(Rate) { AmpRelease = 0.001f };
        var seq = new StepSequencer(voice, Rate) { BPM = 125 };
        var steps = new SequencerStep[16];
        steps[0] = new SequencerStep(true, 0, 0.5f);
        seq.ImportPattern(SequencerPatternChoice.PatternA, steps);
        seq.Start();
        var buf = new float[1];

        seq.AdvanceSample();
        voice.Read(buf, 0, 1);
        Assert.True(voice.IsActive);

        for (int i = 0; i < 5292 / 2 + 500; i++) { seq.AdvanceSample(); voice.Read(buf, 0, 1); }
        Assert.False(voice.IsActive);
    }

    [Fact]
    public void Preset_survives_save_and_load()
    {
        var path = Path.Combine(Path.GetTempPath(), $"audiosynth-test-{Guid.NewGuid():N}.json");
        try
        {
            var p = PresetManager.GetFactoryPreset(1);
            p.PatternAActive = Enumerable.Range(0, 16).Select(i => i % 3 == 0).ToArray();
            p.PatternANotes = Enumerable.Range(0, 16).ToArray();
            p.CutoffBypassed = true;
            PresetManager.SaveToFile(path, p);

            var back = PresetManager.LoadFromFile(path)!;
            Assert.Equal(p.Name, back.Name);
            Assert.Equal(p.Cutoff, back.Cutoff);
            Assert.Equal(p.Resonance, back.Resonance);
            Assert.Equal(p.Bpm, back.Bpm);
            Assert.True(back.CutoffBypassed);
            Assert.Equal(p.PatternAActive, back.PatternAActive);
            Assert.Equal(p.PatternANotes, back.PatternANotes);
        }
        finally { File.Delete(path); }
    }

    [Fact]
    public void Preset_without_fields_uses_defaults()
    {
        var path = Path.Combine(Path.GetTempPath(), $"audiosynth-test-{Guid.NewGuid():N}.json");
        try
        {
            File.WriteAllText(path, """{ "Name": "Old", "Cutoff": 500 }""");
            var p = PresetManager.LoadFromFile(path)!;
            Assert.Equal(500f, p.Cutoff);
            Assert.False(p.CutoffBypassed);
            Assert.Null(p.PatternAActive);
        }
        finally { File.Delete(path); }
    }
}
