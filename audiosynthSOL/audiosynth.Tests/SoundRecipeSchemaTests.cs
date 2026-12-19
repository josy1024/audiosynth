using System.Text.Json;
using System.Text.RegularExpressions;
using Xunit;

namespace audiosynth.Tests;

/// <summary>
/// P1.0 / issue #6: every bundled style recipe must validate against
/// recipes/sound-recipe.schema.json. This runs in the existing .NET CI,
/// so a broken recipe turns CI red. The validator intentionally supports
/// only the JSON Schema subset the recipe schema uses (type, const, enum,
/// required, properties, additionalProperties, items, min/max,
/// min/maxLength, min/maxItems, uniqueItems, pattern, $ref into $defs);
/// P1.1 replaces it with the real recipe model validation.
/// </summary>
public class SoundRecipeSchemaTests
{
    private static readonly string[] KnownCapabilities =
    {
        "acidCore", "noteLoop", "micLoop", "highVox", "drums", "chords",
        "noise", "fmMetal", "chorus", "delay", "reverb", "midiIn",
    };

    [Fact]
    public void AllStyleRecipesValidateAgainstSchema()
    {
        var root = FindRepoRoot();
        using var schemaDoc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(root, "recipes", "sound-recipe.schema.json")));
        var schema = schemaDoc.RootElement;

        var files = Directory.GetFiles(Path.Combine(root, "recipes", "style"), "*.json");
        Assert.True(files.Length >= 12, $"expected at least 12 style recipes, found {files.Length}");

        var problems = new List<string>();
        foreach (var file in files.OrderBy(f => f))
        {
            using var recipeDoc = JsonDocument.Parse(File.ReadAllText(file));
            var recipe = recipeDoc.RootElement;
            Validate(recipe, schema, schema, Path.GetFileName(file), problems);

            if (recipe.TryGetProperty("requires", out var requires))
            {
                foreach (var capability in requires.EnumerateArray())
                {
                    var name = capability.GetString();
                    if (name == null || !KnownCapabilities.Contains(name))
                        problems.Add($"{Path.GetFileName(file)}: unknown capability in requires: {name}");
                }
            }
        }

        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    [Fact]
    public void OwnRecipesWithFullStateValidateAgainstSchema()
    {
        // #45 / D22: Save, Export and preset Import write a "state" section; it must stay valid.
        using var schemaDoc = JsonDocument.Parse(
            File.ReadAllText(Path.Combine(FindRepoRoot(), "recipes", "sound-recipe.schema.json")));
        var schema = schemaDoc.RootElement;
        var preset = audiosynth.PresetManager.GetFactoryPreset(1);
        var state = new audiosynth.Core.GrooveboxState(audiosynth.Core.DefaultParameters.CreateRegistry());
        var problems = new List<string>();
        foreach (var (name, json) in new[]
        {
            ("save", audiosynth.Core.RecipeImport.BuildOwnJson("Mein Loop", "x", state, fullState: preset)),
            ("preset import", audiosynth.Core.RecipeImport.PresetToRecipeJson(
                JsonSerializer.Serialize(preset, audiosynth.PresetManager.JsonOptions))!),
        })
        {
            using var doc = JsonDocument.Parse(json);
            Validate(doc.RootElement, schema, schema, name, problems);
        }
        Assert.True(problems.Count == 0, string.Join(Environment.NewLine, problems));
    }

    private static string FindRepoRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null)
        {
            if (File.Exists(Path.Combine(dir.FullName, "recipes", "sound-recipe.schema.json")))
                return dir.FullName;
            dir = dir.Parent;
        }
        throw new DirectoryNotFoundException("recipes/sound-recipe.schema.json not found above the test output directory");
    }

    private static void Validate(JsonElement value, JsonElement schema, JsonElement rootSchema,
        string path, List<string> problems)
    {
        if (schema.TryGetProperty("$ref", out var refElement))
        {
            var name = refElement.GetString()!.Replace("#/$defs/", "");
            Validate(value, rootSchema.GetProperty("$defs").GetProperty(name), rootSchema, path, problems);
            return;
        }

        if (schema.TryGetProperty("const", out var constElement) &&
            value.GetRawText() != constElement.GetRawText())
            problems.Add($"{path}: expected const {constElement.GetRawText()}, got {value.GetRawText()}");

        if (schema.TryGetProperty("enum", out var enumElement) &&
            !enumElement.EnumerateArray().Any(e => e.GetRawText() == value.GetRawText()))
            problems.Add($"{path}: {value.GetRawText()} is not one of {enumElement.GetRawText()}");

        if (schema.TryGetProperty("type", out var typeElement) && !MatchesType(value, typeElement))
        {
            problems.Add($"{path}: expected type {typeElement.GetRawText()}, got {value.ValueKind}");
            return;
        }

        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                ValidateObject(value, schema, rootSchema, path, problems);
                break;
            case JsonValueKind.Array:
                ValidateArray(value, schema, rootSchema, path, problems);
                break;
            case JsonValueKind.String:
                ValidateString(value.GetString()!, schema, path, problems);
                break;
            case JsonValueKind.Number:
                var number = value.GetDouble();
                if (schema.TryGetProperty("minimum", out var min) && number < min.GetDouble())
                    problems.Add($"{path}: {number} is below minimum {min.GetDouble()}");
                if (schema.TryGetProperty("maximum", out var max) && number > max.GetDouble())
                    problems.Add($"{path}: {number} is above maximum {max.GetDouble()}");
                break;
        }
    }

    private static bool MatchesType(JsonElement value, JsonElement typeElement)
    {
        var types = typeElement.ValueKind == JsonValueKind.Array
            ? typeElement.EnumerateArray().Select(t => t.GetString()).ToArray()
            : new[] { typeElement.GetString() };
        return types.Any(type => type switch
        {
            "object" => value.ValueKind == JsonValueKind.Object,
            "array" => value.ValueKind == JsonValueKind.Array,
            "string" => value.ValueKind == JsonValueKind.String,
            "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            "null" => value.ValueKind == JsonValueKind.Null,
            "number" => value.ValueKind == JsonValueKind.Number,
            "integer" => value.ValueKind == JsonValueKind.Number && value.TryGetInt64(out _),
            _ => false,
        });
    }

    private static void ValidateObject(JsonElement value, JsonElement schema, JsonElement rootSchema,
        string path, List<string> problems)
    {
        if (schema.TryGetProperty("required", out var required))
        {
            foreach (var name in required.EnumerateArray().Select(e => e.GetString()!))
            {
                if (!value.TryGetProperty(name, out _))
                    problems.Add($"{path}: missing required property '{name}'");
            }
        }

        var properties = schema.TryGetProperty("properties", out var props) ? props : default;
        var additionalAllowed = !schema.TryGetProperty("additionalProperties", out var additional) ||
                                additional.ValueKind != JsonValueKind.False;

        foreach (var property in value.EnumerateObject())
        {
            if (properties.ValueKind == JsonValueKind.Object &&
                properties.TryGetProperty(property.Name, out var propertySchema))
            {
                Validate(property.Value, propertySchema, rootSchema, $"{path}.{property.Name}", problems);
            }
            else if (!additionalAllowed)
            {
                problems.Add($"{path}: additional property '{property.Name}' is not allowed");
            }
        }
    }

    private static void ValidateArray(JsonElement value, JsonElement schema, JsonElement rootSchema,
        string path, List<string> problems)
    {
        var items = value.EnumerateArray().ToArray();
        if (schema.TryGetProperty("minItems", out var minItems) && items.Length < minItems.GetInt32())
            problems.Add($"{path}: {items.Length} items, minimum is {minItems.GetInt32()}");
        if (schema.TryGetProperty("maxItems", out var maxItems) && items.Length > maxItems.GetInt32())
            problems.Add($"{path}: {items.Length} items, maximum is {maxItems.GetInt32()}");
        if (schema.TryGetProperty("uniqueItems", out var unique) && unique.GetBoolean() &&
            items.Select(i => i.GetRawText()).Distinct().Count() != items.Length)
            problems.Add($"{path}: items are not unique");

        if (schema.TryGetProperty("items", out var itemSchema))
        {
            for (var i = 0; i < items.Length; i++)
                Validate(items[i], itemSchema, rootSchema, $"{path}[{i}]", problems);
        }
    }

    private static void ValidateString(string value, JsonElement schema, string path, List<string> problems)
    {
        if (schema.TryGetProperty("minLength", out var minLength) && value.Length < minLength.GetInt32())
            problems.Add($"{path}: shorter than minLength {minLength.GetInt32()}");
        if (schema.TryGetProperty("maxLength", out var maxLength) && value.Length > maxLength.GetInt32())
            problems.Add($"{path}: longer than maxLength {maxLength.GetInt32()}");
        if (schema.TryGetProperty("pattern", out var pattern) &&
            !Regex.IsMatch(value, pattern.GetString()!))
            problems.Add($"{path}: '{value}' does not match pattern {pattern.GetString()}");
    }
}
