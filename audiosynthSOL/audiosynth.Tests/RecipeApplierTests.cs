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

    private static (GrooveboxState State, CommandHistory History, RecipeApplier Applier) Rig()
    {
        var registry = DefaultParameters.CreateRegistry();
        var state = new GrooveboxState(registry);
        var history = new CommandHistory(state, (_, _) => { });
        return (state, history, new RecipeApplier(state, history));
    }

    [Fact]
    public void ApplyChangesStateAndUndoRestoresExactly()
    {
        var (state, history, applier) = Rig();
        var before = state.ToJson();
        var plan = applier.Apply(RecipeResolver.Resolve(Load("classic-acid")));
        Assert.Equal(132, state.Get("transport.bpm"));
        Assert.True(plan.StartAtNextBar);
        Assert.NotNull(plan.Patterns.Bass);
        Assert.True(history.Undo());
        Assert.Equal(before, state.ToJson());
    }

    [Fact]
    public void MasterVolumeSurvivesEveryRecipe()
    {
        var (state, history, applier) = Rig();
        history.Execute(GrooveboxCommand.Set("mixer.masterVolume", 42));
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
    public void PreviewRevertRestoresAndCommitKeepsOneUndoStep()
    {
        var (state, history, applier) = Rig();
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
        Assert.True(history.Undo()); // one undo step for the committed preview (D7)
        Assert.Equal(before, state.ToJson());
        Assert.False(history.CanUndo);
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

    /// <summary>from #11</summary>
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
        var plan = new RecipeApplier(state, new CommandHistory(state, (_, _) => { }))
            .Plan(RecipeResolver.Resolve(saved.Recipe!));
        Assert.False(plan.ParameterChanges.ContainsKey("mixer.masterVolume"));
    }
}
