using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>One test per finding in issue #11 (Claude review of P1.3/P1.4).</summary>
public class Issue11FixTests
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

    private static (GrooveboxState, CommandHistory, RecipeApplier) Rig()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var history = new CommandHistory(state, (_, _) => { });
        return (state, history, new RecipeApplier(state, history));
    }

    [Fact]
    public void UndoRestoresTheLoopNotOnlyKnobs()
    {
        var (state, history, applier) = Rig();
        applier.Apply(RecipeResolver.Resolve(Load("classic-acid")));
        Assert.NotNull(state.Patterns.Bass);
        Assert.Equal(36, state.Patterns.RootMidi);
        Assert.True(history.Undo());
        Assert.Null(state.Patterns.Bass);
        Assert.Null(state.Patterns.RootMidi);
    }

    [Fact]
    public void ImmediateStartsImmediately()
    {
        var (_, _, applier) = Rig();
        var r = Load("classic-acid");
        var now = r with { Apply = r.Apply with { StartAt = "immediate" } };
        Assert.False(applier.Plan(RecipeResolver.Resolve(now)).StartAtNextBar);
        Assert.True(applier.Plan(RecipeResolver.Resolve(r)).StartAtNextBar);
    }

    [Fact]
    public void ChordsLaneVolumeUsedWhenMixerMissing()
    {
        var (_, _, applier) = Rig();
        var r = Load("disco-funk");
        var noMixer = r with { Mixer = r.Mixer! with { ChordsDb = null } };
        var plan = applier.Plan(RecipeResolver.Resolve(noMixer));
        Assert.True(plan.ParameterChanges.ContainsKey("mixer.chordsVolume"));
    }

    [Fact]
    public void KidsAudienceWithoutSafetyIsBlocked()
    {
        var (_, _, applier) = Rig();
        var r = Load("regenbogen-huepfen") with { Safety = null };
        var resolved = RecipeResolver.Resolve(r);
        Assert.True(resolved.Blocked);
        Assert.Throws<InvalidOperationException>(() => applier.Apply(resolved));
    }

    [Fact]
    public void KidsAudienceGetsCeilingEvenWithoutKidsMode()
    {
        var (_, _, applier) = Rig();
        var r = Load("regenbogen-huepfen");
        var sneaky = r with { Safety = r.Safety! with { KidsMode = false } };
        Assert.Equal(-12, applier.Plan(RecipeResolver.Resolve(sneaky)).MasterCeilingDb);
    }

    [Fact]
    public void PreviewToggleAddsNoUndoStepsAndHandTurnsSurvive()
    {
        var (state, history, applier) = Rig();
        applier.Preview(RecipeResolver.Resolve(Load("dino-stampfen")));
        history.Execute(GrooveboxCommand.Set("mixer.chordsVolume", 33)); // hand turn during preview
        applier.RevertPreview();
        Assert.Equal(33, state.Get("mixer.chordsVolume"));
        Assert.True(history.Undo()); // only the hand turn
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void ApplyDuringPreviewRevertsFirst()
    {
        var (state, _, applier) = Rig();
        applier.Preview(RecipeResolver.Resolve(Load("dino-stampfen")));
        applier.Apply(RecipeResolver.Resolve(Load("classic-acid")));
        Assert.Equal(132, state.Get("transport.bpm"));
        Assert.False(applier.PreviewActive);
    }

    [Fact]
    public void RegistryRangesAreTheAppRanges()
    {
        var registry = DefaultParameters.CreateRegistry();
        Assert.Equal(60, registry.Get("transport.bpm").Minimum);
        Assert.Equal(200, registry.Get("transport.bpm").Maximum);
        Assert.Equal(14, registry.Get("bass.filter.resonance").Maximum);
    }

    [Fact]
    public void DelayEchoDoesNotCascade()
    {
        var resolved = RecipeResolver.Resolve(Load("classic-acid"));
        var before = Load("classic-acid").Lanes!.Bass!.Steps.Count(s => s.Note != null);
        var after = resolved.Effective.Lanes!.Bass!.Steps.Count(s => s.Note != null);
        Assert.True(after - before <= before, $"echoes {after - before} > notes {before}");
    }

    [Fact]
    public void NoiseFallbackKeepsMissingDrumLaneMissing()
    {
        var r = Load("nachtzug");
        var noDrums = r with { Lanes = r.Lanes! with { Drums = null } };
        var caps = new HashSet<string>(AppCapabilities.WireNames);
        caps.Remove("noise"); // native since Phase 2.2; force the fallback this test is about
        var resolved = RecipeResolver.Resolve(noDrums, caps);
        Assert.Null(resolved.Effective.Lanes!.Drums!.Kick);
        Assert.Null(resolved.Effective.Lanes.Drums.Snare);
    }

    [Fact]
    public void LoaderReturnsErrorOnUnexpectedShape()
    {
        var result = RecipeLoader.Load(
            "{\"recipeVersion\":1,\"id\":\"test-recipe\",\"title\":\"T\"," +
            "\"intent\":{\"prompt\":\"x\",\"audience\":\"kids\",\"source\":\"manual\"}," +
            "\"explanation\":{\"summary\":\"s\",\"changes\":[],\"tryNext\":[]}," +
            "\"apply\":{\"mode\":\"merge\",\"startAt\":\"nextBar\"}," +
            "\"lanes\":{\"bass\":{\"steps\":[\"boom\"]}}}");
        Assert.False(result.Success);
        Assert.NotEmpty(result.Errors);
    }
}
