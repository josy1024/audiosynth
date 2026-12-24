using System;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Kids safety: a kids recipe without safety (kidsMode + scale lock) is blocked.
/// The kids master ceiling is gone (D43, josy 2026-12-20): see RecipeApplierTests.</summary>
public class KidsSafetyTests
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

    private static (GrooveboxState, ParameterWriter, RecipeApplier) Rig()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var history = new ParameterWriter(state, (_, _) => { });
        return (state, history, new RecipeApplier(state, history));
    }

    /// <summary>from #11</summary>
    [Fact]
    public void KidsAudienceWithoutSafetyIsBlocked()
    {
        var (_, _, applier) = Rig();
        var r = Load("regenbogen-huepfen") with { Safety = null };
        var resolved = RecipeResolver.Resolve(r);
        Assert.True(resolved.Blocked);
        Assert.Throws<InvalidOperationException>(() => applier.Apply(resolved));
    }

}
