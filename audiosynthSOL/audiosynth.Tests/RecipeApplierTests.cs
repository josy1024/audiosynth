using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

public class RecipeApplierTests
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

    [Fact]
    public void KidsRecipeYieldsCeilingEvenWhenManipulated()
    {
        var (_, _, applier) = Rig();
        var kids = Load("regenbogen-huepfen");
        var manipulated = kids with
        {
            Safety = kids.Safety! with { MaxMasterDb = 0 },
            Mixer = (kids.Mixer ?? new RecipeMixer(null, null, null, null, null, null)) with { MasterDb = 6 },
        };
        var plan = applier.Plan(RecipeResolver.Resolve(manipulated));
        Assert.Equal(-12, plan.MasterCeilingDb);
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
}
