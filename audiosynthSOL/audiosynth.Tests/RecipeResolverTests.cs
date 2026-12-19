using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

public class RecipeResolverTests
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

    [Fact]
    public void AllTwelveResolveTodayAndNoneIsBlocked()
    {
        foreach (var id in new[]
                 {
                     "regenbogen-huepfen", "dino-stampfen", "regen-auf-blechdach", "wald-morgen",
                     "cherry-blossom-wind", "unterwasser", "weltraum-schweben", "feuerwerk",
                     "robot-iron", "nachtzug", "disco-funk", "classic-acid",
                 })
        {
            var resolved = RecipeResolver.Resolve(Load(id));
            Assert.False(resolved.Blocked, id);
            Assert.All(resolved.Substitutions, s =>
            {
                Assert.False(string.IsNullOrWhiteSpace(s.MessageKids));
                Assert.False(string.IsNullOrWhiteSpace(s.MessageBeginner));
            });
        }
    }

    [Fact]
    public void OriginalRecipeStaysUnchanged()
    {
        var recipe = Load("robot-iron");
        var resolved = RecipeResolver.Resolve(recipe);
        Assert.Equal("fm", recipe.Voices!.Bass!.Waveform);
        Assert.True(recipe.Fx!.Reverb!.Enabled);
        Assert.Equal("square", resolved.Effective.Voices!.Bass!.Waveform);
        Assert.True(resolved.Effective.Fx!.Reverb!.Enabled); // phase2 native
    }

    [Fact]
    public void ReverbIsNativePhase2()
    {
        var recipe = Load("dino-stampfen");
        var resolved = RecipeResolver.Resolve(recipe);
        Assert.DoesNotContain(resolved.Substitutions, s => s.Rule == "chorus-release");
        Assert.True(resolved.Effective.Fx!.Reverb!.Enabled);
    }

    [Fact]
    public void DelayBecomesPatternEchoInFreeStepsOnly()
    {
        var recipe = Load("classic-acid");
        var resolved = RecipeResolver.Resolve(recipe);
        Assert.Contains(resolved.Substitutions, s => s.Rule == "pattern-echo");
        var before = recipe.Lanes!.Bass!.Steps;
        var after = resolved.Effective.Lanes!.Bass!.Steps;
        for (var i = 0; i < 16; i++)
            if (before[i].Note != null)
                Assert.Equal(before[i].Note, after[i].Note); // never over existing notes
        Assert.False(resolved.Effective.Fx!.Delay!.Enabled);
    }

    [Fact]
    public void NoiseIsNativePhase22()
    {
        var recipe = Load("regen-auf-blechdach");
        var resolved = RecipeResolver.Resolve(recipe);
        Assert.DoesNotContain(resolved.Substitutions, s => s.Capability == "noise");
        Assert.True(resolved.Effective.Lanes!.Noise!.Enabled);
        Assert.Equal("rain", resolved.Effective.Lanes.Noise.Type);
    }

    [Fact]
    public void NoiseRainFallbackStaysDeterministicWithoutCapability()
    {
        var recipe = Load("regen-auf-blechdach");
        var caps = new HashSet<string>(AppCapabilities.WireNames);
        caps.Remove("noise");
        var a = RecipeResolver.Resolve(recipe, caps);
        var b = RecipeResolver.Resolve(recipe, caps);
        Assert.Contains(a.Substitutions, s => s.Rule == "rain-hat-ghosts");
        Assert.Equal(a.Effective.Lanes!.Drums!.Hat, b.Effective.Lanes!.Drums!.Hat);
        Assert.False(a.Effective.Lanes.Noise!.Enabled);
    }

    [Fact]
    public void HighVoxIsNative()
    {
        var resolved = RecipeResolver.Resolve(Load("cherry-blossom-wind"));
        Assert.DoesNotContain(resolved.Substitutions, s => s.Capability == "highVox");
        Assert.NotNull(resolved.Effective.Voices!.High!.Vox);
        Assert.NotEqual(false, resolved.Effective.Lanes!.High!.Enabled);
    }

    [Fact]
    public void FmMetalBecomesSquareWithResonanceAndDrive()
    {
        var recipe = Load("robot-iron");
        var resolved = RecipeResolver.Resolve(recipe);
        var bass = resolved.Effective.Voices!.Bass!;
        Assert.Contains(resolved.Substitutions, s => s.Rule == "square-resonance");
        Assert.Equal("square", bass.Waveform);
        Assert.Null(bass.Fm);
        Assert.True(bass.Resonance <= 0.95);
        Assert.True(bass.Drive > recipe.Voices!.Bass!.Drive);
    }

    [Fact]
    public void FullCapabilitiesMeanNativeAndNoSubstitutions()
    {
        var recipe = Load("cherry-blossom-wind");
        var all = new HashSet<string>(recipe.Requires) { "safetyKidsCap" };
        var resolved = RecipeResolver.Resolve(recipe, all);
        Assert.Equal(ResolveGrade.Native, resolved.Grade);
        Assert.Empty(resolved.Substitutions);
        Assert.Same(recipe, resolved.Effective);
    }

    [Fact]
    public void MissingChordsIsReducedNotBlocked()
    {
        var recipe = Load("disco-funk");
        var caps = new HashSet<string>(AppCapabilities.WireNames);
        caps.Remove("chords");
        var resolved = RecipeResolver.Resolve(recipe, caps);
        Assert.Equal(ResolveGrade.Reduced, resolved.Grade);
        Assert.False(resolved.Effective.Lanes!.Chords!.Enabled);
    }
}
