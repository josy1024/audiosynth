using System;
using System.Collections.Concurrent;
using System.Reflection;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// Links the parameter registry to the save file (#92): every registry entry names its
    /// <see cref="GrooveboxPreset"/> field, so range, default and clamping live in one place.
    /// The save-file format does not change: the same field names, the same types.
    /// </summary>
    public static class PresetParameters
    {
        private static readonly ConcurrentDictionary<string, PropertyInfo> Properties = new(StringComparer.Ordinal);

        /// <summary>The save-file field of <paramref name="definition"/>; throws if it names none or a missing one.</summary>
        public static PropertyInfo Field(ParameterDefinition definition) =>
            Properties.GetOrAdd(definition.Address, _ =>
            {
                if (string.IsNullOrEmpty(definition.PresetField))
                    throw new InvalidOperationException($"{definition.Address} names no save-file field");
                return typeof(GrooveboxPreset).GetProperty(definition.PresetField)
                    ?? throw new InvalidOperationException(
                        $"{definition.Address}: GrooveboxPreset has no field {definition.PresetField}");
            });

        /// <summary>The value as the registry speaks it (a number); NaN when the file holds no usable value.</summary>
        public static double Read(GrooveboxPreset preset, ParameterDefinition definition)
        {
            var field = Field(definition);
            object? raw = field.GetValue(preset);
            return raw switch
            {
                float f => f,
                double d => d,
                int i => i,
                string s when field.Name == nameof(GrooveboxPreset.NoiseType) =>
                    NoiseLane.TryParseType(s, out var type) ? (int)type : double.NaN,
                null => double.NaN,
                _ => throw new NotSupportedException($"{definition.Address}: {field.PropertyType.Name} fields are not supported"),
            };
        }

        /// <summary>Store a registry value in the save-file field (rounded for whole-number fields).</summary>
        public static void Write(GrooveboxPreset preset, ParameterDefinition definition, double value)
        {
            var field = Field(definition);
            object converted = field.PropertyType switch
            {
                var t when t == typeof(float) => (float)value,
                var t when t == typeof(double) => value,
                var t when t == typeof(int) => (int)Math.Round(value),
                var t when t == typeof(string) && field.Name == nameof(GrooveboxPreset.NoiseType) =>
                    NoiseLane.TypeName((NoiseType)(int)Math.Round(value)),
                _ => throw new NotSupportedException($"{definition.Address}: {field.PropertyType.Name} fields are not supported"),
            };
            field.SetValue(preset, converted);
        }

        /// <summary>Clamp every registered field to its registry range; a missing or broken value
        /// (NaN, unknown name) becomes the registry default.</summary>
        public static void Clamp(GrooveboxPreset preset, ParameterRegistry registry)
        {
            foreach (var definition in registry.All)
            {
                double value = Read(preset, definition);
                Write(preset, definition, double.IsFinite(value) ? definition.Clamp(value) : definition.Default);
            }
        }

        /// <summary>The registry the save file is checked against (it never changes at run time).</summary>
        public static ParameterRegistry Registry { get; } = DefaultParameters.CreateRegistry();
    }
}
