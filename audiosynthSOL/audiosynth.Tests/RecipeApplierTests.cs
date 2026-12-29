using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

public class RecipeApplierTests : IDisposable
{
    private readonly string own = Path.Combine(Path.GetTempPath(), "audiosynth-applier-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(own)) Directory.Delete(own, true); }

    private static SoundRecipe Load(string id)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style")))
            dir = dir.Parent;
        var file = Directory.GetFiles(Path.Combine(dir!.FullName, "recipes", "style"), "*.json")
            .First(f => RecipeLoader.LoadFile(f).Recipe?.Id == id);
        return RecipeLoader.LoadFile(file).Recipe!;
    }

    private static (GrooveboxState State, ParameterWriter Writer, RecipeApplier Applier) Rig()
    {
        var registry = DefaultParameters.CreateRegistry();
        var state = new GrooveboxState(registry);
        var writer = new ParameterWriter(state, (_, _) => { });
        return (state, writer, new RecipeApplier(state, writer));
    }

    [Fact]
    public void ApplyChangesStateAndBringsThePatterns()
    {
        var (state, _, applier) = Rig();
        var plan = applier.Apply(RecipeResolver.Resolve(Load("classic-acid")));
        Assert.Equal(132, state.Get("transport.bpm"));
        Assert.True(plan.StartAtNextBar);
        Assert.NotNull(plan.Patterns.Bass);
        Assert.Equal(36, state.Patterns.RootMidi);
    }

    [Fact]
    public void MasterVolumeSurvivesEveryRecipe()
    {
        var (state, writer, applier) = Rig();
        writer.SetFromControl("mixer.masterVolume", 42);
        foreach (var id in new[] { "regenbogen-huepfen", "robot-iron", "classic-acid" })
        {
            var plan = applier.Apply(RecipeResolver.Resolve(Load(id)));
            Assert.False(plan.ParameterChanges.ContainsKey("mixer.masterVolume"));
            Assert.Equal(42, state.Get("mixer.masterVolume"));
        }
    }

    /// <summary>D43 (josy 2026-12-20, speakers too quiet): no recipe caps MASTER, kids or not.
    /// The plan carries no ceiling at all, and a recipe's masterDb still never reaches the knob (D17).</summary>
    [Theory]
    [InlineData("regenbogen-huepfen")]   // kids, maxMasterDb -12
    [InlineData("classic-acid")]         // beginner, maxMasterDb -6
    public void NoRecipeCapsTheMasterVolume(string id)
    {
        var (_, _, applier) = Rig();
        var recipe = Load(id);
        var loud = recipe with
        {
            Mixer = (recipe.Mixer ?? new RecipeMixer(null, null, null, null, null, null)) with { MasterDb = 6 },
        };
        var plan = applier.Plan(RecipeResolver.Resolve(loud));
        Assert.Null(typeof(RecipeApplyPlan).GetProperty("MasterCeilingDb"));
        Assert.False(plan.ParameterChanges.ContainsKey("mixer.masterVolume"));
    }

    [Fact]
    public void PreviewRevertRestoresAndCommitKeepsTheStyle()
    {
        var (state, _, applier) = Rig();
        var before = state.ToJson();
        applier.Preview(RecipeResolver.Resolve(Load("dino-stampfen")));
        Assert.True(applier.PreviewActive);
        Assert.Equal(82, state.Get("transport.bpm"));
        applier.RevertPreview();
        Assert.False(applier.PreviewActive);
        Assert.Equal(before, state.ToJson());

        applier.Preview(RecipeResolver.Resolve(Load("dino-stampfen")));
        applier.CommitPreview();
        Assert.Equal(82, state.Get("transport.bpm"));
        Assert.NotNull(state.Patterns.Bass);
        Assert.False(applier.PreviewActive);
    }

    [Fact]
    public void RecipeUnitsMapToRegistryUnitsAndClampToTheApp()
    {
        var (_, _, applier) = Rig();
        var recipe = Load("robot-iron");
        var plan = applier.Plan(RecipeResolver.Resolve(recipe));
        // resonance 0.82 (METAL is native since D36, no fallback boost) -> Q 0.5+0.82*13.5
        Assert.Equal(0.5 + 0.82 * 13.5, plan.ParameterChanges["bass.filter.resonance"], 3);
        Assert.Equal(72, plan.ParameterChanges["bass.fm.amount"], 3);
        Assert.True(plan.ParameterChanges["bass.drive"] <= 100);

        var fast = recipe with { Music = recipe.Music! with { Bpm = 240 } };
        var fastPlan = applier.Plan(RecipeResolver.Resolve(fast));
        Assert.Equal(200, fastPlan.ParameterChanges["transport.bpm"]);
        Assert.Contains(fastPlan.Warnings, w => w.Contains("BPM"));
    }

    /// <summary>from #11</summary>
    [Fact]
    public void RevertRestoresTheLoopNotOnlyKnobs()
    {
        var (state, _, applier) = Rig();
        applier.Preview(RecipeResolver.Resolve(Load("classic-acid")));
        Assert.NotNull(state.Patterns.Bass);
        Assert.Equal(36, state.Patterns.RootMidi);
        applier.RevertPreview();
        Assert.Null(state.Patterns.Bass);
        Assert.Null(state.Patterns.RootMidi);
    }

    /// <summary>from #11</summary>
    [Fact]
    public void HandTurnsDuringAPreviewSurviveBack()
    {
        var (state, writer, applier) = Rig();
        applier.Preview(RecipeResolver.Resolve(Load("dino-stampfen")));
        writer.SetFromControl("mixer.chordsVolume", 33); // hand turn during preview
        applier.RevertPreview();
        Assert.Equal(33, state.Get("mixer.chordsVolume"));
    }

    /// <summary>from #11</summary>
    [Fact]
    public void ApplyDuringPreviewRevertsFirst()
    {
        var (state, _, applier) = Rig();
        applier.Preview(RecipeResolver.Resolve(Load("dino-stampfen")));
        applier.Apply(RecipeResolver.Resolve(Load("classic-acid")));
        Assert.Equal(132, state.Get("transport.bpm"));
        Assert.False(applier.PreviewActive);
    }

    /// <summary>from #11</summary>
    [Fact]
    public void ImmediateStartsImmediately()
    {
        var (_, _, applier) = Rig();
        var r = Load("classic-acid");
        var now = r with { Apply = r.Apply with { StartAt = "immediate" } };
        Assert.False(applier.Plan(RecipeResolver.Resolve(now)).StartAtNextBar);
        Assert.True(applier.Plan(RecipeResolver.Resolve(r)).StartAtNextBar);
    }

    /// <summary>from #11</summary>
    [Fact]
    public void ChordsLaneVolumeUsedWhenMixerMissing()
    {
        var (_, _, applier) = Rig();
        var r = Load("disco-funk");
        var noMixer = r with { Mixer = r.Mixer! with { ChordsDb = null } };
        var plan = applier.Plan(RecipeResolver.Resolve(noMixer));
        Assert.True(plan.ParameterChanges.ContainsKey("mixer.chordsVolume"));
    }

    /// <summary>from #28</summary>
    [Fact]
    public void OwnBeginnerRecipeDoesNotCapMaster()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var saved = RecipeImport.SaveOwn("Laut", "x", state, own);
        Assert.True(saved.Success, string.Join("; ", saved.Errors));
        var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { }))
            .Plan(RecipeResolver.Resolve(saved.Recipe!));
        Assert.False(plan.ParameterChanges.ContainsKey("mixer.masterVolume"));
    }

    /// <summary>#221: a style without chorus ends the chorus of the last one.</summary>
    [Fact]
    public void AStyleWithoutChorusEndsIt()
    {
        var (state, _, applier) = Rig();
        applier.Apply(RecipeResolver.Resolve(Load("disco-funk")));
        Assert.Equal(30, state.Get(DefaultParameters.ChorusMix), 3);
        applier.Apply(RecipeResolver.Resolve(Load("nachtzug")));
        Assert.Equal(0, state.Get(DefaultParameters.ChorusMix));
    }

    [Fact]
    public void AWholeStyleThatSaysNothingAboutChorusEndsItButAPatchLeavesIt()
    {
        var (_, _, applier) = Rig();
        var r = Load("disco-funk");
        var silent = r with { Fx = r.Fx! with { Chorus = null } };
        Assert.Equal(0, applier.Plan(RecipeResolver.Resolve(silent)).ParameterChanges[DefaultParameters.ChorusMix]);
        var patch = silent with { Lanes = null };
        Assert.False(applier.Plan(RecipeResolver.Resolve(patch)).ParameterChanges.ContainsKey(DefaultParameters.ChorusMix));
    }
}
