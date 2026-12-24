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
        // Without METAL the resolver swaps the waveform; the original recipe must not change.
        var recipe = Load("robot-iron");
        var withoutFm = new System.Collections.Generic.HashSet<string>(AppCapabilities.WireNames);
        withoutFm.Remove("fmMetal");
        var resolved = RecipeResolver.Resolve(recipe, withoutFm);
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
        // The fallback still works for an app without ECHO (D35 made delay native).
        var recipe = Load("classic-acid");
        var withoutDelay = new System.Collections.Generic.HashSet<string>(AppCapabilities.WireNames);
        withoutDelay.Remove("delay");
        var resolved = RecipeResolver.Resolve(recipe, withoutDelay);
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
    public void DelayIsNativeAndSetsTheEchoKnob()
    {
        var resolved = RecipeResolver.Resolve(Load("classic-acid"));   // delay mix 0.14, time 3/16
        Assert.DoesNotContain(resolved.Substitutions, s => s.Capability == "delay");
        Assert.True(resolved.Effective.Fx!.Delay!.Enabled);
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(resolved);
        Assert.Equal(0.14 / Echo.MaxMix * 100, plan.ParameterChanges["fx.delay.amount"], 3);
        Assert.Equal(3.0, plan.ParameterChanges["fx.delay.time"]);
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
        // The fallback still works for an app without METAL (D36 made fmMetal native).
        var recipe = Load("robot-iron");
        var withoutFm = new System.Collections.Generic.HashSet<string>(AppCapabilities.WireNames);
        withoutFm.Remove("fmMetal");
        var resolved = RecipeResolver.Resolve(recipe, withoutFm);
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

    /// <summary>from #11</summary>
    [Fact]
    public void DelayEchoDoesNotCascade()
    {
        var resolved = RecipeResolver.Resolve(Load("classic-acid"));
        var before = Load("classic-acid").Lanes!.Bass!.Steps.Count(s => s.Note != null);
        var after = resolved.Effective.Lanes!.Bass!.Steps.Count(s => s.Note != null);
        Assert.True(after - before <= before, $"echoes {after - before} > notes {before}");
    }

    /// <summary>from #11</summary>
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
}
