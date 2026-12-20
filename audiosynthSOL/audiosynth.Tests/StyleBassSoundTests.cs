using System;
using System.IO;
using System.Linq;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>A style applies the bass sound it describes (waveform, sub, envelopes, filter
/// envelope) and its chord progression; Back restores the player's values (josy 2026-12-20).</summary>
public class StyleBassSoundTests
{
    private static SoundRecipe Load(string id)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style")))
            dir = dir.Parent;
        var file = Directory.GetFiles(Path.Combine(dir!.FullName, "recipes", "style"), "*.json")
            .First(f => RecipeLoader.LoadFile(f).Recipe?.Id == id);
        return RecipeLoader.LoadFile(file).Recipe!;
    }

    private static (GrooveboxState State, CommandHistory History, RecipeApplier Applier) Rig()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var history = new CommandHistory(state, (_, _) => { });
        return (state, history, new RecipeApplier(state, history));
    }

    private static System.Collections.Generic.IReadOnlyDictionary<string, double> Plan(string id) =>
        Rig().Applier.Plan(RecipeResolver.Resolve(Load(id))).ParameterChanges;

    [Fact]
    public void UnterwasserBringsItsSoftSineBass()
    {
        var p = Plan("unterwasser");
        Assert.Equal((double)WaveType.Sine, p[DefaultParameters.BassWaveform]);
        Assert.Equal(35, p[DefaultParameters.BassSubMix], 3);
        Assert.Equal(0.08, p[DefaultParameters.BassAmpAttack], 3);
        Assert.Equal(0.8, p[DefaultParameters.BassAmpDecay], 3);
        Assert.Equal(50, p[DefaultParameters.BassAmpSustain], 3);
        Assert.Equal(0.8, p[DefaultParameters.BassAmpRelease], 3);       // 1000 ms asked, the knob ends at 0.8 s
        Assert.Equal(0.05, p[DefaultParameters.BassFilterAttack], 3);
        Assert.Equal(20, p[DefaultParameters.BassFilterSustain], 3);
        Assert.Equal(0.4 * 6.5, p[DefaultParameters.BassEnvDepth], 3);
    }

    [Fact]
    public void ClassicAcidBringsAPluckySaw()
    {
        var p = Plan("classic-acid");
        Assert.Equal((double)WaveType.Saw, p[DefaultParameters.BassWaveform]);
        Assert.Equal(0.002, p[DefaultParameters.BassAmpAttack], 3);
        Assert.Equal(0.1, p[DefaultParameters.BassAmpRelease], 3);
    }

    [Theory]
    [InlineData("regenbogen-huepfen")] [InlineData("dino-stampfen")] [InlineData("regen-auf-blechdach")]
    [InlineData("wald-morgen")] [InlineData("cherry-blossom-wind")] [InlineData("unterwasser")]
    [InlineData("weltraum-schweben")] [InlineData("feuerwerk")] [InlineData("robot-iron")]
    [InlineData("nachtzug")] [InlineData("disco-funk")] [InlineData("classic-acid")]
    public void EveryStyleSetsWaveformSubAndBothEnvelopes(string id)
    {
        var p = Plan(id);
        foreach (var a in new[] { DefaultParameters.BassWaveform, DefaultParameters.BassSubMix, DefaultParameters.BassAmpAttack,
                     DefaultParameters.BassAmpRelease, DefaultParameters.BassFilterDecay, DefaultParameters.BassEnvDepth })
            Assert.True(p.ContainsKey(a), $"{id} does not set {a}");
    }

    [Theory]
    [InlineData("cherry-blossom-wind", 0)] // minorPad
    [InlineData("wald-morgen", 0)]
    [InlineData("disco-funk", 1)]          // acidFifths
    public void ChordModeSelectsTheProgression(string id, int progression) =>
        Assert.Equal(progression, Plan(id)[DefaultParameters.ChordsProgression]);

    [Fact]
    public void AStyleWithoutChordsLeavesTheProgressionAlone() =>
        Assert.False(Plan("classic-acid").ContainsKey(DefaultParameters.ChordsProgression));

    [Fact]
    public void BackRestoresThePlayersBassSound()
    {
        var (state, history, applier) = Rig();
        history.ApplyWithoutUndo(new System.Collections.Generic.Dictionary<string, double>
        {
            [DefaultParameters.BassWaveform] = (double)WaveType.Square,
            [DefaultParameters.BassAmpRelease] = 0.3,
            [DefaultParameters.ChordsProgression] = 2,
        });
        applier.Preview(RecipeResolver.Resolve(Load("disco-funk")));
        Assert.Equal((double)WaveType.Saw, state.Get(DefaultParameters.BassWaveform));
        Assert.Equal(1, state.Get(DefaultParameters.ChordsProgression));
        applier.RevertPreview();
        Assert.Equal((double)WaveType.Square, state.Get(DefaultParameters.BassWaveform));
        Assert.Equal(0.3, state.Get(DefaultParameters.BassAmpRelease), 3);
        Assert.Equal(2, state.Get(DefaultParameters.ChordsProgression));
    }

    [Theory]
    [InlineData("fm", WaveType.FM)] [InlineData("vox", WaveType.Saw)] [InlineData("SINE", WaveType.Sine)] [InlineData(null, null)]
    public void WaveformNamesMap(string? name, WaveType? expected) =>
        Assert.Equal(expected, RecipeApplier.BassWaveform(name));
}
