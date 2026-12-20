using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#92: the parameter registry is the one list for range and default. Every entry names
/// its save-file field, the field's default is the registry default, and every value in range
/// survives save → load. A new parameter that misses one of these goes red here (as #83 did:
/// the save file defaulted the noise type to null while loading turned it into wind).</summary>
public sealed class ParameterListTests : IDisposable
{
    private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();
    private readonly string dir = Path.Combine(Path.GetTempPath(), "audiosynth-params-" + Guid.NewGuid().ToString("N"));

    public ParameterListTests() => Directory.CreateDirectory(dir);

    public void Dispose()
    {
        try { Directory.Delete(dir, true); } catch (IOException) { }
    }

    public static TheoryData<string> Addresses()
    {
        var data = new TheoryData<string>();
        foreach (var definition in Registry.All) data.Add(definition.Address);
        return data;
    }

    private GrooveboxPreset SaveAndLoad(GrooveboxPreset preset)
    {
        string file = Path.Combine(dir, "preset.json");
        PresetManager.SaveToFile(file, preset);
        return PresetManager.LoadFromFile(file)!;
    }

    [Theory]
    [MemberData(nameof(Addresses))]
    public void Every_parameter_names_an_existing_save_field(string address)
    {
        var field = PresetParameters.Field(Registry.Get(address));
        Assert.NotNull(field);
    }

    [Fact]
    public void No_two_parameters_share_a_save_field()
    {
        var fields = Registry.All.Select(d => d.PresetField).ToList();
        Assert.Equal(fields.Count, fields.Distinct().Count());
    }

    [Theory]
    [MemberData(nameof(Addresses))]
    public void A_fresh_save_file_holds_the_registry_default(string address)
    {
        var definition = Registry.Get(address);
        Assert.Equal(definition.Default, PresetParameters.Read(new GrooveboxPreset(), definition), 4);
    }

    [Theory]
    [MemberData(nameof(Addresses))]
    public void Minimum_maximum_and_a_middle_value_survive_save_and_load(string address)
    {
        var definition = Registry.Get(address);
        double middle = definition.Minimum + (definition.Maximum - definition.Minimum) * 0.37;
        bool wholeNumber = PresetParameters.Field(definition).PropertyType != typeof(float)
            && PresetParameters.Field(definition).PropertyType != typeof(double);
        if (wholeNumber) middle = Math.Round(middle);

        foreach (double value in new[] { definition.Minimum, definition.Maximum, middle })
        {
            var preset = new GrooveboxPreset();
            PresetParameters.Write(preset, definition, value);
            Assert.Equal(value, PresetParameters.Read(SaveAndLoad(preset), definition), 3);
        }
    }

    [Theory]
    [MemberData(nameof(Addresses))]
    public void Out_of_range_values_load_clamped_to_the_registry_range(string address)
    {
        var definition = Registry.Get(address);
        // A wave or noise type is a name, not a number: an unknown one loads as the default (see below).
        if (address is DefaultParameters.BassWaveform or DefaultParameters.NoiseType) return;

        var high = new GrooveboxPreset();
        PresetParameters.Write(high, definition, definition.Maximum + 1000);
        var low = new GrooveboxPreset();
        PresetParameters.Write(low, definition, definition.Minimum - 1000);

        Assert.Equal(definition.Maximum, PresetParameters.Read(PresetManager.Sanitize(high), definition), 3);
        Assert.Equal(definition.Minimum, PresetParameters.Read(PresetManager.Sanitize(low), definition), 3);
    }

    [Fact]
    public void Broken_values_load_as_the_registry_default()
    {
        var preset = new GrooveboxPreset
        {
            Cutoff = float.NaN, Swing = float.PositiveInfinity, MetalRatio = double.NaN,
            NoiseType = "thunder", Waveform = 99,
        };
        PresetManager.Sanitize(preset);

        Assert.Equal(Registry.Get(DefaultParameters.BassCutoff).Default, preset.Cutoff);
        Assert.Equal(Registry.Get(DefaultParameters.Swing).Default, preset.Swing);
        Assert.Equal(Registry.Get(DefaultParameters.BassMetalRatio).Default, preset.MetalRatio);
        Assert.Equal("wind", preset.NoiseType);
        Assert.Equal((int)WaveType.Saw, preset.Waveform);
    }

    /// <summary>from #11</summary>
    [Fact]
    public void RegistryRangesAreTheAppRanges()
    {
        var registry = DefaultParameters.CreateRegistry();
        Assert.Equal(60, registry.Get("transport.bpm").Minimum);
        Assert.Equal(200, registry.Get("transport.bpm").Maximum);
        Assert.Equal(14, registry.Get("bass.filter.resonance").Maximum);
    }
}
