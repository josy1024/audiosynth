using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Phase 2.2 noise lane (D29 type + amount): rain/wind/air/metal bed,
/// native for the 6 recipes that ask for it, amount 0 = exact silence.</summary>
public class NoiseLaneTests
{
    private const int Rate = 44100;

    private static SoundRecipe Load(string id)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style")))
            dir = dir.Parent;
        var file = Directory.GetFiles(Path.Combine(dir!.FullName, "recipes", "style"), "*.json")
            .First(f => RecipeLoader.LoadFile(f).Recipe?.Id == id);
        return RecipeLoader.LoadFile(file).Recipe!;
    }

    private static readonly string[] NoiseRecipes =
        { "regen-auf-blechdach", "wald-morgen", "cherry-blossom-wind", "feuerwerk", "robot-iron", "nachtzug" };

    private static float[] Render(NoiseLane lane, int samples, bool gate = true)
    {
        var output = new float[samples];
        for (int i = 0; i < samples; i++)
        {
            lane.Process(out var l, out _, gate);
            output[i] = l;
        }
        return output;
    }

    private static double Rms(IEnumerable<float> samples)
    {
        var list = samples.ToList();
        return Math.Sqrt(list.Sum(s => (double)s * s) / list.Count);
    }

    [Fact]
    public void CapabilityIsNativeAndSixRecipesResolveWithoutNoiseFallback()
    {
        Assert.Contains("noise", AppCapabilities.WireNames);
        foreach (var id in NoiseRecipes)
        {
            var resolved = RecipeResolver.Resolve(Load(id));
            Assert.DoesNotContain(resolved.Substitutions, s => s.Capability == "noise");
            Assert.True(resolved.Effective.Lanes!.Noise!.Enabled, id);
        }
    }

    [Fact]
    public void FallbackStillWorksWhenCapabilityIsMissing()
    {
        var caps = new HashSet<string>(AppCapabilities.WireNames);
        caps.Remove("noise");
        var resolved = RecipeResolver.Resolve(Load("regen-auf-blechdach"), caps);
        Assert.Contains(resolved.Substitutions, s => s.Rule == "rain-hat-ghosts");
        Assert.False(resolved.Effective.Lanes!.Noise!.Enabled);
    }

    [Fact]
    public void UnknownTypeIsNamedAndLaneStaysOff()
    {
        var recipe = Load("regen-auf-blechdach");
        var hail = recipe with
        {
            Lanes = recipe.Lanes! with { Noise = recipe.Lanes.Noise! with { Type = "hail" } },
        };
        var resolved = RecipeResolver.Resolve(hail);
        Assert.Contains(resolved.Substitutions, s => s.Rule == "noise-unknown-type");
        Assert.False(resolved.Effective.Lanes!.Noise!.Enabled);

        var registry = DefaultParameters.CreateRegistry();
        var state = new GrooveboxState(registry);
        var applier = new RecipeApplier(state, new CommandHistory(state, (_, _) => { }));
        var plan = applier.Plan(resolved);
        Assert.Equal(0, plan.ParameterChanges[DefaultParameters.NoiseAmount]);
    }

    [Fact]
    public void ApplierMapsRecipeNoiseAndUndoRestoresExactly()
    {
        var registry = DefaultParameters.CreateRegistry();
        var state = new GrooveboxState(registry);
        var history = new CommandHistory(state, (_, _) => { });
        var applier = new RecipeApplier(state, history);
        var before = state.ToJson();

        applier.Apply(RecipeResolver.Resolve(Load("regen-auf-blechdach")));
        Assert.Equal(10, state.Get(DefaultParameters.NoiseAmount), 6);    // amount 0.1 (D65, D94: quieter rain)
        Assert.Equal((double)NoiseType.Rain, state.Get(DefaultParameters.NoiseType));
        Assert.Equal(3800, state.Get(DefaultParameters.NoiseFilterHz));
        Assert.Equal(35, state.Get(DefaultParameters.NoiseMovement), 3);  // movement 0.35
        Assert.Equal(-27, state.Get(DefaultParameters.NoiseVolumeDb));

        Assert.True(history.Undo());
        Assert.Equal(before, state.ToJson());
    }

    [Fact]
    public void AmountZeroAndClosedGateAreExactSilence()
    {
        var lane = new NoiseLane(Rate) { AmountPercent = 0, Type = NoiseType.Rain, FilterHz = 3800 };
        Assert.All(Render(lane, Rate), s => Assert.Equal(0f, s));

        lane.AmountPercent = 100;
        Assert.True(Rms(Render(lane, Rate).Skip(Rate / 2)) > 0.01, "bed audible with gate open");
        Render(lane, Rate, gate: false); // fade out
        Assert.All(Render(lane, Rate / 2, gate: false), s => Assert.Equal(0f, s));
    }

    [Fact]
    public void RenderIsDeterministicAndStereoDecorrelated()
    {
        float[] RenderStereo(NoiseLane lane, bool right)
        {
            var output = new float[Rate];
            for (int i = 0; i < output.Length; i++)
            {
                lane.Process(out var l, out var r, gateOpen: true);
                output[i] = right ? r : l;
            }
            return output;
        }

        NoiseLane Make() => new(Rate) { AmountPercent = 60, Type = NoiseType.Wind, FilterHz = 1100, Movement = 0.75 };
        var a = RenderStereo(Make(), right: false);
        var b = RenderStereo(Make(), right: false);
        Assert.True(a.SequenceEqual(b), "same seed + settings must render identically");

        var lane = Make();
        var left = RenderStereo(lane, right: false);
        var right = RenderStereo(Make(), right: true);
        Assert.NotEqual(left, right); // decorrelated channels
        var mono = left.Zip(right, (l, r) => (l + r) / 2f);
        Assert.True(Rms(mono.Skip(Rate / 2)) > 0.005, "mono sum keeps the bed");
    }

    [Theory]
    [InlineData(0, 3800, 0.35)] // rain
    [InlineData(1, 1100, 0.75)] // wind
    [InlineData(2, 700, 0.5)]   // air
    [InlineData(3, 6500, 0.6)]  // metal
    public void EveryTypeIsAudibleAndBoundedAtMax(int typeIndex, double filterHz, double movement)
    {
        var type = (NoiseType)typeIndex;
        var lane = new NoiseLane(Rate)
        {
            AmountPercent = 100, Type = type, FilterHz = filterHz, Movement = movement, VolumeDb = -24,
        };
        var output = Render(lane, Rate * 2).Skip(Rate).ToList();
        Assert.True(Rms(output) > 0.02, $"{type} too quiet: RMS {Rms(output):0.000}");
        Assert.True(output.Max(Math.Abs) < 0.6f, $"{type} too hot: peak {output.Max(Math.Abs):0.00}");
        Assert.All(output, s => Assert.True(float.IsFinite(s)));
    }

    [Fact]
    public void TypesAreSpectrallyDistinct()
    {
        // Brightness proxy: RMS of the sample-to-sample difference over RMS.
        double Brightness(NoiseType type, double filterHz, double movement)
        {
            var lane = new NoiseLane(Rate)
            {
                AmountPercent = 100, Type = type, FilterHz = filterHz, Movement = movement,
            };
            var output = Render(lane, Rate * 2).Skip(Rate).ToList();
            var diff = output.Zip(output.Skip(1), (a, b) => b - a);
            return Rms(diff) / Rms(output);
        }

        var wind = Brightness(NoiseType.Wind, 1100, 0.75);
        var air = Brightness(NoiseType.Air, 700, 0.5);
        var rain = Brightness(NoiseType.Rain, 3800, 0.35);
        Assert.True(wind < 0.4, $"wind should be dark, got {wind:0.00}");
        Assert.True(air > wind + 0.1, $"air should sit above wind, got {air:0.00} vs {wind:0.00}");
        Assert.True(rain > 0.9, $"rain should be bright patter, got {rain:0.00}");
    }

    [Fact]
    public void MasterMuteCoversNoiseAndTransportGateFadesIt()
    {
        var box = new MasterGrooveboxProvider(Rate);
        box.Noise.AmountPercent = 100;
        box.Noise.Type = NoiseType.Rain;
        box.Noise.FilterHz = 3800;
        var buffer = new float[4096];
        float Peak(int blocks)
        {
            float peak = 0f;
            for (int i = 0; i < blocks; i++)
            {
                box.Read(buffer, 0, buffer.Length);
                peak = Math.Max(peak, buffer.Max(Math.Abs));
            }
            return peak;
        }

        Assert.True(Peak(20) < 0.001f, "transport stopped: no bed blasting");
        box.Sequencer.Start();
        Assert.True(Peak(100) > 0.01f, "noise bed audible while playing");
        box.MasterMuted = true;
        Peak(10); // mute ramp
        Assert.Equal(0f, Peak(50)); // mute everything includes noise
    }

    [Fact]
    public void NoiseSettingsSurvivePresetRoundTrip()
    {
        var preset = new GrooveboxPreset
        {
            NoiseAmount = 42, NoiseBypassed = true, NoiseType = "metal",
            NoiseFilterHz = 6500, NoiseMovement = 60, NoiseVolumeDb = -26,
        };
        var path = Path.Combine(Path.GetTempPath(), $"audiosynth-noise-{Guid.NewGuid():N}.json");
        GrooveboxPreset back;
        try
        {
            PresetManager.SaveToFile(path, preset);
            back = PresetManager.LoadFromFile(path)!;
        }
        finally { File.Delete(path); }
        Assert.Equal(42f, back.NoiseAmount);
        Assert.True(back.NoiseBypassed);
        Assert.Equal("metal", back.NoiseType);
        Assert.Equal(6500f, back.NoiseFilterHz);
        Assert.Equal(60f, back.NoiseMovement);
        Assert.Equal(-26f, back.NoiseVolumeDb);

        var old = PresetManager.Sanitize(new GrooveboxPreset()); // preset from before the lane
        Assert.Equal(0f, old.NoiseAmount);
        Assert.Equal("wind", old.NoiseType);
    }
}
