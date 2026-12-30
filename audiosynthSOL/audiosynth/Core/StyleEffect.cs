using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace audiosynth.Core
{
    /// <summary>
    /// What the Effect slider in SIMPLE changes in a style (D113, #179): the recipe's <c>"effect"</c> block.
    /// <c>less</c> and <c>more</c> name the values at the left and right end, by registry address; in the middle
    /// the style sounds as it was made. The position is read back from the current values, never stored, so
    /// undo, A/B and loading a sound move the slider by themselves.
    /// </summary>
    public sealed class StyleEffect
    {
        /// <summary>Slider positions 0 to 10, 5 = the style as it is.</summary>
        public const int Max = 10, Middle = 5;

        /// <summary>What an effect may change: only values every style sets, so nothing stays behind in the
        /// next style. Tempo, volumes and cutoff have their own sliders and stay out.</summary>
        public static readonly IReadOnlySet<string> Allowed = new HashSet<string>(StringComparer.Ordinal)
        {
            DefaultParameters.Swing, DefaultParameters.BassResonance, DefaultParameters.BassDrive, DefaultParameters.BassAccent,
            DefaultParameters.BassSlideMs, DefaultParameters.BassMetal, DefaultParameters.BassSubMix, DefaultParameters.BassAmpDecay,
            DefaultParameters.BassFilterDecay, DefaultParameters.BassEnvDepth, DefaultParameters.DrumTune, DefaultParameters.DrumDecay,
            DefaultParameters.DrumDrive,
            DefaultParameters.ReverbAmount, DefaultParameters.ReverbSize, DefaultParameters.DelayAmount, DefaultParameters.DelayTime,
            DefaultParameters.NoiseAmount,
        };

        private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();
        private const string DefaultJson = """
            {"effect":{"less":{"fx.reverb.amount":0,"fx.delay.amount":0,"drums.decay":50},
                       "more":{"fx.reverb.amount":60,"fx.delay.amount":45,"fx.delay.time":3,"drums.decay":150}}}
            """;

        private readonly Dictionary<string, double> less, middle, more;

        private StyleEffect(Dictionary<string, double> less, Dictionary<string, double> middle, Dictionary<string, double> more) =>
            (this.less, this.middle, this.more) = (less, middle, more);

        public IEnumerable<string> Addresses => less.Keys.Union(more.Keys);

        /// <summary>The recipe's effect, or the default one (room, echo, drum length) when it has none.</summary>
        /// <param name="styleValue">The style's own value of an address: the middle, unless the block names one.</param>
        public static StyleEffect For(JsonElement? recipeRoot, Func<string, double> styleValue)
        {
            var (less, middle, more) = (recipeRoot is { } root ? Parse(root) : null) ?? Parse(JsonDocument.Parse(DefaultJson).RootElement)!.Value;
            foreach (var address in less.Keys.Union(more.Keys).ToList())
            {
                middle.TryAdd(address, styleValue(address));
                less.TryAdd(address, middle[address]);
                more.TryAdd(address, middle[address]);
            }
            return new(less, middle, more);
        }

        /// <summary>Null when there is no usable block. A wrong value warns, never an error: the style still loads.</summary>
        public static (Dictionary<string, double> Less, Dictionary<string, double> Middle, Dictionary<string, double> More)? Parse(
            JsonElement recipeRoot, List<string>? warnings = null)
        {
            if (recipeRoot.ValueKind != JsonValueKind.Object || !recipeRoot.TryGetProperty("effect", out var block)) return null;
            if (block.ValueKind != JsonValueKind.Object)
            {
                warnings?.Add("effect: not an object, using the default effect");
                return null;
            }
            var (less, middle, more) = (Side(block, "less", warnings), Side(block, "middle", warnings), Side(block, "more", warnings));
            if (less.Count > 0 && more.Count > 0) return (less, middle, more);
            warnings?.Add("effect: needs values in less and more, using the default effect");
            return null;
        }

        private static Dictionary<string, double> Side(JsonElement block, string name, List<string>? warnings)
        {
            var values = new Dictionary<string, double>(StringComparer.Ordinal);
            if (!block.TryGetProperty(name, out var side) || side.ValueKind != JsonValueKind.Object) return values;
            foreach (var item in side.EnumerateObject())
            {
                if (!Allowed.Contains(item.Name) || item.Value.ValueKind != JsonValueKind.Number)
                    warnings?.Add($"effect.{name}: \"{item.Name}\" is not something the effect can change, ignored");
                else
                    values[item.Name] = Registry.Get(item.Name).Clamp(item.Value.GetDouble());
            }
            return values;
        }

        /// <summary>The values for a slider position.</summary>
        public IReadOnlyDictionary<string, double> Values(int position)
        {
            double t = (Math.Clamp(position, 0, Max) - Middle) / (double)Middle; // -1 … 1
            var end = t < 0 ? less : more;
            return Addresses.ToDictionary(a => a, a => a == DefaultParameters.DelayTime
                ? more[a] // a rhythm: fixed, gliding between two echo times would be out of time
                : middle[a] + Math.Abs(t) * (end[a] - middle[a]));
        }

        /// <summary>
        /// LOUD (D139), the chorus lift: the bass opens up, DRIVE rises only a little and room, echo and drum length go
        /// part of the way. Never less than what plays now, so LOUD also lifts with the slider at the right end.
        /// </summary>
        /// <param name="now">The current value of an address, 0 for an amount that is off.</param>
        public IReadOnlyDictionary<string, double> LoudValues(Func<string, double> now)
        {
            const double driveStep = 12, spacePart = 0.4, cutoffFactor = 1.4;
            var values = Addresses.ToDictionary(a => a, a =>
            {
                double way = more[a] - middle[a];
                double lift = a switch
                {
                    DefaultParameters.DrumDrive or DefaultParameters.BassDrive => middle[a] + Math.Min(driveStep, way),
                    DefaultParameters.DrumDecay or DefaultParameters.ReverbAmount or DefaultParameters.DelayAmount => middle[a] + spacePart * way,
                    _ => more[a],
                };
                return Math.Abs(more[a] - now(a)) < Math.Abs(more[a] - lift) ? now(a) : lift;
            });
            values[DefaultParameters.BassCutoff] = Registry.Get(DefaultParameters.BassCutoff).Clamp(now(DefaultParameters.BassCutoff) * cutoffFactor);
            return values;
        }

        /// <summary>The slider position closest to the current values; the middle wins a tie.</summary>
        public int Position(Func<string, double> current)
        {
            var now = Addresses.Where(a => a != DefaultParameters.DelayTime)
                .Select(a => (Address: a, Value: current(a), Range: Registry.Get(a).Maximum - Registry.Get(a).Minimum)).ToList();
            double Distance(int position)
            {
                var values = Values(position);
                return now.Sum(n => Math.Pow((n.Value - values[n.Address]) / n.Range, 2));
            }
            return Enumerable.Range(0, Max + 1).OrderBy(Distance).ThenBy(p => Math.Abs(p - Middle)).First();
        }

        /// <summary>The block for an own sound. It names its middle: a sound saved with the slider at the right
        /// end opens there, with room to turn back.</summary>
        public JsonNode ToJson() => new JsonObject { ["less"] = Node(less), ["middle"] = Node(middle), ["more"] = Node(more) };

        private static JsonObject Node(Dictionary<string, double> values) =>
            new(values.Select(v => KeyValuePair.Create<string, JsonNode?>(v.Key, Math.Round(v.Value, 3))));

        /// <summary>What the slider changes, for its tooltip: "Reverb amount, Echo amount".</summary>
        public string Describe() => string.Join(", ", Addresses.Where(a => a != DefaultParameters.DelayTime).Select(a => Registry.Get(a).TechnicalName));

        /// <summary>The slider also sets the strength 1 to 5 of a picked voice effect (D77).</summary>
        public static int VoiceLevel(int position) => 1 + (int)Math.Round(Math.Clamp(position, 0, Max) * 0.4, MidpointRounding.AwayFromZero);
    }
}
