using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>
    /// One synthesized drum kit (D21): plain numbers for the four voices, no samples.
    /// Times are milliseconds to −60 dB, so a kit sounds the same at 44.1 and 48 kHz.
    /// "standard" reproduces the original v0.1 drum sound.
    /// </summary>
    public sealed record DrumKit(
        string Id, string Name, string Description,
        // Kick: sine sweeping from start to end pitch, soft-saturated body plus a noise click.
        double KickStartHz, double KickEndHz, double KickSweepMs, double KickDecayMs,
        double KickDrive, double KickClick, double KickLevel,
        // Snare: tone (+ optional inharmonic ring) and high-passed noise.
        double SnareToneHz, double SnareToneMix, double SnareRing, double SnareDecayMs,
        double SnareBrightness, double SnareLevel,
        // Hi-hat: high-passed noise, optionally mixed with metallic square partials.
        double HatClosedMs, double HatOpenMs, double HatBrightness, double HatMetal, double HatLevel,
        // Clap: noise bursts, then a tail.
        int ClapBursts, double ClapBurstMs, double ClapTailMs, double ClapBrightness, double ClapLevel);

    /// <summary>The five kits (josy, 2026-12-19, D21) and the lookup used by recipes and presets.</summary>
    public static class DrumKits
    {
        public const string DefaultId = "standard";

        public static readonly DrumKit Standard = new(
            "standard", "Standard", "Der Klang von Anfang an: knackige Kick, klare Snare.",
            KickStartHz: 220, KickEndHz: 52, KickSweepMs: 18.1, KickDecayMs: 447, KickDrive: 1.8, KickClick: 0.25, KickLevel: 1.0,
            SnareToneHz: 185, SnareToneMix: 0.35, SnareRing: 0, SnareDecayMs: 196, SnareBrightness: 0.4, SnareLevel: 1.0,
            HatClosedMs: 55.9, HatOpenMs: 209, HatBrightness: 0.7, HatMetal: 0, HatLevel: 1.0,
            ClapBursts: 3, ClapBurstMs: 10, ClapTailMs: 174, ClapBrightness: 0.55, ClapLevel: 1.0);

        public static readonly DrumKit Boom = new(
            "boom", "Boom", "Deep, long kick that stomps and floats.",
            KickStartHz: 150, KickEndHz: 42, KickSweepMs: 45, KickDecayMs: 950, KickDrive: 1.3, KickClick: 0.08, KickLevel: 1.0,
            SnareToneHz: 160, SnareToneMix: 0.45, SnareRing: 0, SnareDecayMs: 260, SnareBrightness: 0.3, SnareLevel: 0.9,
            HatClosedMs: 70, HatOpenMs: 260, HatBrightness: 0.6, HatMetal: 0, HatLevel: 0.85,
            ClapBursts: 3, ClapBurstMs: 12, ClapTailMs: 230, ClapBrightness: 0.45, ClapLevel: 0.95);

        public static readonly DrumKit Acid = new(
            "acid", "Acid", "Short, hard kick and bright hi-hats for acid and disco.",
            KickStartHz: 270, KickEndHz: 55, KickSweepMs: 12, KickDecayMs: 300, KickDrive: 2.6, KickClick: 0.35, KickLevel: 1.0,
            SnareToneHz: 205, SnareToneMix: 0.3, SnareRing: 0, SnareDecayMs: 150, SnareBrightness: 0.55, SnareLevel: 1.0,
            HatClosedMs: 40, HatOpenMs: 180, HatBrightness: 0.85, HatMetal: 0.25, HatLevel: 1.0,
            ClapBursts: 3, ClapBurstMs: 8, ClapTailMs: 140, ClapBrightness: 0.65, ClapLevel: 1.0);

        public static readonly DrumKit Sanft = new(
            "sanft", "Soft", "Soft kick, brush snare, quiet hi-hats.",
            KickStartHz: 140, KickEndHz: 60, KickSweepMs: 25, KickDecayMs: 260, KickDrive: 1.0, KickClick: 0.03, KickLevel: 0.85,
            SnareToneHz: 170, SnareToneMix: 0.2, SnareRing: 0, SnareDecayMs: 140, SnareBrightness: 0.15, SnareLevel: 0.7,
            HatClosedMs: 45, HatOpenMs: 150, HatBrightness: 0.4, HatMetal: 0, HatLevel: 0.6,
            ClapBursts: 2, ClapBurstMs: 14, ClapTailMs: 120, ClapBrightness: 0.3, ClapLevel: 0.7);

        public static readonly DrumKit Metall = new(
            "metall", "Metal", "Clanking snare and tinny hi-hats, like a robot.",
            KickStartHz: 240, KickEndHz: 58, KickSweepMs: 10, KickDecayMs: 220, KickDrive: 3.0, KickClick: 0.45, KickLevel: 0.95,
            SnareToneHz: 330, SnareToneMix: 0.4, SnareRing: 0.5, SnareDecayMs: 180, SnareBrightness: 0.6, SnareLevel: 0.95,
            HatClosedMs: 60, HatOpenMs: 320, HatBrightness: 0.8, HatMetal: 0.7, HatLevel: 0.9,
            ClapBursts: 4, ClapBurstMs: 7, ClapTailMs: 200, ClapBrightness: 0.75, ClapLevel: 0.95);

        /// <summary>In the order the ◀ ▶ buttons step through them.</summary>
        public static readonly DrumKit Natural = new(
            "natural", "Natural", "Wie ein echtes Schlagzeug: runde Kick, Holz-Snare, echte Hats.",
            KickStartHz: 120, KickEndHz: 48, KickSweepMs: 30, KickDecayMs: 380, KickDrive: 1.0, KickClick: 0.05, KickLevel: 0.95,
            SnareToneHz: 190, SnareToneMix: 0.5, SnareRing: 0.15, SnareDecayMs: 220, SnareBrightness: 0.25, SnareLevel: 0.9,
            HatClosedMs: 65, HatOpenMs: 300, HatBrightness: 0.5, HatMetal: 0.1, HatLevel: 0.8,
            ClapBursts: 2, ClapBurstMs: 12, ClapTailMs: 160, ClapBrightness: 0.35, ClapLevel: 0.8);
        public static IReadOnlyList<DrumKit> All { get; } = new[] { Standard, Boom, Acid, Sanft, Metall, Natural };

        public static IReadOnlyList<string> Ids { get; } = All.Select(k => k.Id).ToArray();

        /// <summary>Kit by id (case-insensitive), or null for an unknown id.</summary>
        public static DrumKit? Find(string? id) =>
            id == null ? null : All.FirstOrDefault(k => string.Equals(k.Id, id.Trim(), StringComparison.OrdinalIgnoreCase));

        /// <summary>Kit by id, falling back to Standard (old presets, unknown ids).</summary>
        public static DrumKit OrDefault(string? id) => Find(id) ?? Standard;

        /// <summary>The next (+1) or previous (−1) kit, wrapping around.</summary>
        public static DrumKit Step(string? id, int direction)
        {
            var i = Array.IndexOf(Ids.ToArray(), OrDefault(id).Id);
            var n = All.Count;
            return All[((i + direction) % n + n) % n];
        }

        /// <summary>Per-sample multiplier that falls to −60 dB in <paramref name="ms"/>.</summary>
        public static double DecayPerSample(double ms, int sampleRate) =>
            Math.Exp(Math.Log(0.001) / Math.Max(1.0, ms * sampleRate / 1000.0));

        /// <summary>Per-sample pitch multiplier that sweeps start → end in <paramref name="ms"/>.</summary>
        public static double SweepPerSample(double startHz, double endHz, double ms, int sampleRate) =>
            Math.Exp(Math.Log(endHz / startHz) / Math.Max(1.0, ms * sampleRate / 1000.0));
    }
}
