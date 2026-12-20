using System.Reflection;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#94: the main window saves and loads every registered setting by walking the registry.
/// A new registry entry without a control in <see cref="ParameterKnobs"/> goes red here, and so does
/// a knob name that no longer exists on the form (checked by reflection, no window opened).</summary>
public sealed class ParameterKnobsTests
{
    private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();

    public static TheoryData<string> Addresses()
    {
        var data = new TheoryData<string>();
        foreach (var definition in Registry.All) data.Add(definition.Address);
        return data;
    }

    [Theory]
    [MemberData(nameof(Addresses))]
    public void Every_registered_setting_has_exactly_one_control_in_the_window(string address)
    {
        bool knob = ParameterKnobs.KnobFields.ContainsKey(address);
        bool special = ParameterKnobs.Special.Contains(address);
        Assert.True(knob ^ special, $"{address}: knob={knob}, special={special}");
    }

    [Fact]
    public void The_map_names_no_address_outside_the_registry()
    {
        foreach (var address in ParameterKnobs.KnobFields.Keys.Concat(ParameterKnobs.Special))
            Assert.True(Registry.Contains(address), address);
    }

    [Fact]
    public void Every_knob_name_is_a_knob_field_of_the_main_window()
    {
        foreach (var (address, name) in ParameterKnobs.KnobFields)
        {
            var field = typeof(KeyPlayerForm).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            Assert.True(field != null, $"{address}: KeyPlayerForm has no field {name}");
            Assert.Equal(typeof(KnobControl), field!.FieldType);
        }
    }

    [Fact]
    public void Every_setting_the_window_reads_comes_back_after_save_and_load()
    {
        // A distinct value per setting, as the window would read it from its controls.
        var window = new Dictionary<string, double>();
        foreach (var definition in Registry.All)
        {
            double value = definition.Minimum + (definition.Maximum - definition.Minimum) * 0.61;
            if (PresetParameters.Field(definition).PropertyType != typeof(float)
                && PresetParameters.Field(definition).PropertyType != typeof(double))
                value = Math.Round(value);
            window[definition.Address] = value;
        }

        var preset = new GrooveboxPreset();
        ParameterKnobs.Capture(preset, Registry, address => window[address]);

        string dir = Path.Combine(Path.GetTempPath(), "audiosynth-knobs-" + Guid.NewGuid().ToString("N"));
        try
        {
            string file = Path.Combine(dir, "sound.json");
            PresetManager.SaveToFile(file, preset);
            var loaded = PresetManager.LoadFromFile(file)!;

            var applied = new Dictionary<string, double>();
            ParameterKnobs.Apply(loaded, Registry, (address, value) => applied.Add(address, value));

            Assert.Equal(Registry.All.Count, applied.Count);
            foreach (var (address, value) in window)
                Assert.Equal(value, applied[address], 3);
        }
        finally
        {
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
        }
    }
}
