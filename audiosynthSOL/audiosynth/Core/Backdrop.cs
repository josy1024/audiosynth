using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Text.Json;

namespace audiosynth.Core
{
    /// <summary>
    /// A style's optional background in SIMPLE (D52, D53): the recipe's <c>"backdrop"</c> block.
    /// One small system for all styles; each style only sets these values.
    /// </summary>
    public sealed record BackdropSpec(
        string Kind, IReadOnlyList<Color> Colors, int Count, double Direction, double Speed, double Size, string ReactsTo)
    {
        public static readonly string[] Kinds = { "bubbles", "lines", "circles", "dots", "stars", "wave", "bands" };
        public static readonly string[] Reactions = { "none", "kick", "beat", "bpm", "filter" };
        public const int MaxCount = 40;

        /// <summary>
        /// The recipe's backdrop, or null when it has none or a value is unknown (then a warning,
        /// never an error: the style still loads and simply has no background, D53).
        /// </summary>
        public static BackdropSpec? Parse(JsonElement recipeRoot, List<string>? warnings = null)
        {
            if (recipeRoot.ValueKind != JsonValueKind.Object || !recipeRoot.TryGetProperty("backdrop", out var b)) return null;
            if (b.ValueKind != JsonValueKind.Object) return Warn(warnings, "backdrop: not an object, no background");

            string kind = Text(b, "kind") ?? "";
            if (!Kinds.Contains(kind)) return Warn(warnings, $"backdrop.kind: unknown \"{kind}\", no background");
            string reacts = Text(b, "reactsTo") ?? "none";
            if (!Reactions.Contains(reacts)) return Warn(warnings, $"backdrop.reactsTo: unknown \"{reacts}\", no background");

            var colors = new List<Color>();
            if (b.TryGetProperty("colors", out var c) && c.ValueKind == JsonValueKind.Array)
                foreach (var item in c.EnumerateArray().Take(3))
                {
                    if (item.ValueKind != JsonValueKind.String || ParseColor(item.GetString()) is not { } color)
                        return Warn(warnings, $"backdrop.colors: \"{item}\" is not a #rrggbb colour, no background");
                    colors.Add(color);
                }
            if (colors.Count == 0) colors.Add(Color.FromArgb(150, 180, 210));

            int count = (int)Math.Round(Number(b, "count") ?? 20);
            if (count < 1 || count > MaxCount) warnings?.Add($"backdrop.count: {count} clamped to 1 – {MaxCount}");
            return new BackdropSpec(kind, colors, Math.Clamp(count, 1, MaxCount),
                Number(b, "direction") ?? 270, Math.Clamp(Number(b, "speed") ?? 0.3, 0, 1),
                Math.Clamp(Number(b, "size") ?? 0.4, 0, 1), reacts);
        }

        private static BackdropSpec? Warn(List<string>? warnings, string text)
        {
            warnings?.Add(text);
            return null;
        }

        private static string? Text(JsonElement o, string name) =>
            o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.String ? v.GetString() : null;

        private static double? Number(JsonElement o, string name) =>
            o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : null;

        public static Color? ParseColor(string? text)
        {
            if (text is not { Length: 7 } || text[0] != '#') return null;
            return int.TryParse(text.AsSpan(1), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int rgb)
                ? Color.FromArgb((rgb >> 16) & 0xFF, (rgb >> 8) & 0xFF, rgb & 0xFF)
                : null;
        }
    }

    /// <summary>One thing to draw this frame, in panel pixels. Alpha is already the subtle one.</summary>
    public readonly record struct BackdropItem(string Shape, float X, float Y, float Size, float Length, float Angle, Color Color, int Alpha);

    /// <summary>
    /// The moving background (D52): positions advance with time, the tempo and the kick; window-free,
    /// so tested. The window calls <see cref="Step"/> about 30 times a second and draws <see cref="Items"/>.
    /// Subtle on purpose: low alpha, at most 40 things.
    /// </summary>
    public sealed class BackdropScene
    {
        /// <summary>Most a thing ever shows: about a quarter over the background, so steps stay readable.</summary>
        public const int MaxAlpha = 64;
        private const int BaseAlpha = 38;

        private readonly BackdropSpec spec;
        private readonly Random random;
        private readonly (float x, float y, float phase, float scale)[] things;
        private float width, height;
        private double time;

        /// <summary>0 – 1, jumps to 1 on a kick or beat (by <see cref="BackdropSpec.ReactsTo"/>) and fades.</summary>
        public double Pulse { get; private set; }

        public BackdropScene(BackdropSpec spec, float width, float height, int seed = 1)
        {
            this.spec = spec;
            random = new Random(seed);
            this.width = width;
            this.height = height;
            things = new (float, float, float, float)[spec.Count];
            for (int i = 0; i < things.Length; i++)
                things[i] = ((float)random.NextDouble() * width, (float)random.NextDouble() * height,
                    (float)(random.NextDouble() * Math.PI * 2), 0.6f + (float)random.NextDouble() * 0.8f);
        }

        public BackdropSpec Spec => spec;

        public void Resize(float newWidth, float newHeight)
        {
            if (newWidth <= 0 || newHeight <= 0) return;
            for (int i = 0; i < things.Length; i++)
                things[i] = (things[i].x / width * newWidth, things[i].y / height * newHeight, things[i].phase, things[i].scale);
            width = newWidth;
            height = newHeight;
        }

        /// <summary>Pixels per second for the current tempo: speed 1 = 240 px/s; with "bpm" it scales from 120 BPM.</summary>
        public double PixelsPerSecond(double bpm) =>
            spec.Speed * 240 * (spec.ReactsTo == "bpm" ? Math.Clamp(bpm, 40, 240) / 120.0 : 1.0);

        /// <param name="seconds">Time since the last frame.</param>
        /// <param name="bpm">The tempo (for "bpm").</param>
        /// <param name="kick">True when the kick just played (for "kick").</param>
        /// <param name="beat">True when a beat 1 – 4 just started (for "beat").</param>
        /// <param name="filter">The bass filter opening 0 – 1 (for "filter").</param>
        public void Step(double seconds, double bpm, bool kick = false, bool beat = false, double filter = 0.5)
        {
            seconds = Math.Clamp(seconds, 0, 0.2); // after a pause: no big jump
            time += seconds;
            if ((spec.ReactsTo == "kick" && kick) || (spec.ReactsTo == "beat" && beat)) Pulse = 1;
            else Pulse = Math.Max(0, Pulse - seconds / 0.35);
            Filter = Math.Clamp(filter, 0, 1);

            if (spec.Kind is "stars" or "wave" or "bands") return; // these move by time, not by position
            double angle = spec.Direction * Math.PI / 180;
            float dx = (float)(Math.Cos(angle) * PixelsPerSecond(bpm) * seconds);
            float dy = (float)(Math.Sin(angle) * PixelsPerSecond(bpm) * seconds);
            float margin = 60;
            for (int i = 0; i < things.Length; i++)
            {
                var (x, y, phase, scale) = things[i];
                x += dx * scale;
                y += dy * scale;
                if (x < -margin) x += width + 2 * margin;
                if (x > width + margin) x -= width + 2 * margin;
                if (y < -margin) y += height + 2 * margin;
                if (y > height + margin) y -= height + 2 * margin;
                things[i] = (x, y, phase, scale);
            }
        }

        public double Filter { get; private set; } = 0.5;

        /// <summary>What to draw now. Shapes: circle, ring, line, dot, band, wave.</summary>
        public IEnumerable<BackdropItem> Items()
        {
            float baseSize = (float)(4 + spec.Size * 60);
            int Alpha(float factor) => Math.Clamp((int)(BaseAlpha * factor * (1 + Pulse * 0.6)), 0, MaxAlpha);
            Color ColorOf(int i) => spec.Colors[i % spec.Colors.Count];

            switch (spec.Kind)
            {
                case "bubbles":
                    for (int i = 0; i < things.Length; i++)
                    {
                        var t = things[i];
                        float wobble = (float)Math.Sin(time * 1.5 + t.phase) * 6;
                        yield return new("ring", t.x + wobble, t.y, baseSize * 0.4f * t.scale, 0, 0, ColorOf(i), Alpha(1.2f));
                    }
                    break;
                case "lines":
                    float length = baseSize * 2.2f;
                    for (int i = 0; i < things.Length; i++)
                    {
                        var t = things[i];
                        yield return new("line", t.x, t.y, 3f, length * t.scale, (float)spec.Direction, ColorOf(i), Alpha(1.5f));
                    }
                    break;
                case "circles":
                    for (int i = 0; i < things.Length; i++)
                    {
                        var t = things[i];
                        yield return new("circle", t.x, t.y, baseSize * 1.6f * t.scale * (1 + (float)Pulse * 0.08f), 0, 0, ColorOf(i), Alpha(0.7f));
                    }
                    // the ground: a soft band at the bottom that rises a little on each pulse (Dino stomps)
                    yield return new("band", width / 2, height - 10 - (float)Pulse * 18, width, 28 + (float)Pulse * 18, 0, ColorOf(1), Alpha(1.0f));
                    break;
                case "dots":
                    for (int i = 0; i < things.Length; i++)
                    {
                        var t = things[i];
                        yield return new("dot", t.x, t.y, baseSize * 0.25f * t.scale, 0, 0, ColorOf(i), Alpha(1.1f));
                    }
                    break;
                case "stars":
                    for (int i = 0; i < things.Length; i++)
                    {
                        var t = things[i];
                        float twinkle = 0.6f + 0.4f * (float)Math.Sin(time * 2 * spec.Speed * 3 + t.phase);
                        yield return new("dot", t.x, t.y, 1.5f + (float)spec.Size * 3, 0, 0, ColorOf(i), Alpha(twinkle * 1.4f));
                    }
                    break;
                case "wave":
                    float amplitude = (float)(8 + spec.Size * 40 * (spec.ReactsTo == "filter" ? 0.3 + Filter : 1));
                    yield return new("wave", 0, height * 0.55f, amplitude, width, (float)(time * spec.Speed * 4), ColorOf(0), Alpha(1.2f));
                    break;
                case "bands":
                    for (int i = 0; i < Math.Min(things.Length, 6); i++)
                    {
                        float y = (float)((things[i].y + time * spec.Speed * 20) % (height + 80)) - 40;
                        yield return new("band", width / 2, y, width, 24 + (float)spec.Size * 40, 0, ColorOf(i), Alpha(0.6f));
                    }
                    break;
            }
        }
    }
}
