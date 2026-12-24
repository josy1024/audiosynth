using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>P1.0b / issue #7: GrooveboxState, parameter registry, writer.</summary>
public class ArchitectureFrameTests
{
    private static (ParameterRegistry Registry, GrooveboxState State, ParameterWriter Writer, List<(string, double)> Applied) Rig()
    {
        var registry = DefaultParameters.CreateRegistry();
        var state = new GrooveboxState(registry);
        var applied = new List<(string, double)>();
        var writer = new ParameterWriter(state, (address, value) => applied.Add((address, value)));
        return (registry, state, writer, applied);
    }

    [Fact]
    public void RegistryEntriesAreCompleteAndUnique()
    {
        var registry = DefaultParameters.CreateRegistry();
        Assert.True(registry.All.Count >= 10);
        foreach (var definition in registry.All)
        {
            Assert.False(string.IsNullOrWhiteSpace(definition.Address));
            Assert.False(string.IsNullOrWhiteSpace(definition.Unit));
            Assert.False(string.IsNullOrWhiteSpace(definition.PlainName));
            Assert.False(string.IsNullOrWhiteSpace(definition.TechnicalName));
            Assert.InRange(definition.Default, definition.Minimum, definition.Maximum);
        }
        Assert.True(registry.Get(DefaultParameters.MasterVolume).SafetyRelevant);

        var duplicate = new ParameterRegistry()
            .Register(new("a.b", 0, 1, 0, "0-1", "Plain", "Technical", Capability.AcidCore));
        Assert.Throws<InvalidOperationException>(() =>
            duplicate.Register(new("a.b", 0, 1, 0, "0-1", "Plain", "Technical", Capability.AcidCore)));
    }

    [Fact]
    public void CapabilitySetMatchesWhatTheAppCanDoToday()
    {
        var wireNames = AppCapabilities.Current.Select(AppCapabilities.WireName).OrderBy(n => n).ToArray();
        Assert.Equal(new[] { "acidCore", "chords", "chorus", "delay", "drums", "fmMetal", "highVox", "micLoop", "noise", "noteLoop", "reverb" }, wireNames);
    }

    [Fact]
    public void AWrittenValueReachesTheStateAndTheEngine()
    {
        var (_, state, writer, applied) = Rig();
        writer.SetFromControl(DefaultParameters.BassCutoff, 2500);
        Assert.Equal(2500, state.Get(DefaultParameters.BassCutoff));
        Assert.Equal((DefaultParameters.BassCutoff, 2500.0), Assert.Single(applied));
    }

    [Fact]
    public void ValuesAreClampedToTheRegistryRange()
    {
        var (_, state, writer, applied) = Rig();
        writer.SetFromControl(DefaultParameters.BassCutoff, 99999);
        Assert.Equal(5000, state.Get(DefaultParameters.BassCutoff));
        writer.Apply(new Dictionary<string, double> { [DefaultParameters.Bpm] = 1 });
        Assert.Equal(60, state.Get(DefaultParameters.Bpm));
        Assert.Equal(new[] { 5000.0, 60.0 }, applied.Select(a => a.Item2));
    }

    [Fact]
    public void StateRoundTripsThroughJsonWithVersion()
    {
        var (registry, state, writer, _) = Rig();
        writer.SetFromControl(DefaultParameters.BassCutoff, 777);
        var json = state.ToJson();
        Assert.Contains("\"Version\": 1", json);

        var loaded = GrooveboxState.FromJson(json, registry);
        Assert.Equal(777, loaded.Get(DefaultParameters.BassCutoff));
        Assert.Equal(state.Get(DefaultParameters.Bpm), loaded.Get(DefaultParameters.Bpm));
    }

    [Fact]
    public void GoldenStateFileLoads()
    {
        var registry = DefaultParameters.CreateRegistry();
        var path = Path.Combine(AppContext.BaseDirectory, "Golden", "groovebox-state-v1.json");
        var state = GrooveboxState.FromJson(File.ReadAllText(path), registry);
        Assert.Equal(1, state.Version);
        Assert.Equal(1200, state.Get(DefaultParameters.BassCutoff));
        Assert.Equal(125, state.Get(DefaultParameters.Bpm));
    }

    [Fact]
    public void NewerStateVersionIsRejectedClearly()
    {
        var registry = DefaultParameters.CreateRegistry();
        Assert.Throws<FormatException>(() =>
            GrooveboxState.FromJson("{\"Version\": 99, \"Values\": {}}", registry));
    }
}
