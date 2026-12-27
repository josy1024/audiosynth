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
        int ClapBursts, double ClapBurstMs, double ClapTailMs, double ClapBrightness, double ClapLevel)
    {
        // D82: the kit's own voicing, heard with NATURAL on. The defaults are the values every kit shared before.
        public double ClickHz { get; init; } = 1800;       // kick: pitched attack tick
        public double SnareNoiseHz { get; init; } = 1500;  // snare: noise high-pass
        public double HatHz { get; init; } = 8000;         // hat: band-pass
        public double HatNoise { get; init; } = 0.35;      // hat: air next to the six squares
        public double HatPitch { get; init; } = 1;         // hat: factor on the six squares
        public double ClapHz { get; init; } = 1200;        // clap: band-pass

        // D82: gain that brings the kit's voices to about the same loudness, also with NATURAL on.
        public double KickTrim { get; init; } = 1;
        public double SnareTrim { get; init; } = 1;
        public double HatTrim { get; init; } = 1;
        public double ClapTrim { get; init; } = 1;

        // D83: sounds only some kits have; 0 = off. Always heard, NATURAL or not.
        public double SnareAttackMs { get; init; }         // brush: the noise swells instead of cracking
        public double HatPing { get; init; }               // ride cymbal: bell-like "ding" in the hat
        public double CrushHz { get; init; }               // 8-bit: the whole kit held at this rate, coarse steps

        /// <summary>D84: this kit with the TUNE and DECAY knobs applied. 0 semitones and 100 % = the kit itself.</summary>
        public DrumKit Varied(double tuneSemitones, double decayPercent)
        {
            if (tuneSemitones == 0 && decayPercent == 100) return this;
            double pitch = Math.Pow(2, tuneSemitones / 12), length = decayPercent / 100;
            double filter = Math.Sqrt(pitch); // noise filters move half as far, so hats stay hats
            return this with
            {
                KickStartHz = KickStartHz * pitch, KickEndHz = KickEndHz * pitch, KickDecayMs = KickDecayMs * length,
                SnareToneHz = SnareToneHz * pitch, SnareNoiseHz = SnareNoiseHz * filter, SnareDecayMs = SnareDecayMs * length,
                HatPitch = HatPitch * pitch, HatHz = HatHz * filter,
                HatClosedMs = HatClosedMs * length, HatOpenMs = HatOpenMs * length,
                ClapHz = ClapHz * filter, ClapTailMs = ClapTailMs * length,
            };
        }
    }

    /// <summary>The kits (D21; Jazz, 8-Bit and Trap since D83, Garage D125) and the lookup used by recipes and presets.</summary>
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
            ClapBursts: 3, ClapBurstMs: 12, ClapTailMs: 230, ClapBrightness: 0.45, ClapLevel: 0.95)
        { ClickHz = 900, SnareNoiseHz = 1000, HatHz = 6500, HatPitch = 0.8, ClapHz = 900, KickTrim = 0.85, HatTrim = 1.1, ClapTrim = 1.15 };

        public static readonly DrumKit Acid = new(
            "acid", "Acid", "Short, hard kick and bright hi-hats for acid and disco.",
            KickStartHz: 270, KickEndHz: 55, KickSweepMs: 12, KickDecayMs: 300, KickDrive: 2.6, KickClick: 0.35, KickLevel: 1.0,
            SnareToneHz: 205, SnareToneMix: 0.3, SnareRing: 0, SnareDecayMs: 150, SnareBrightness: 0.55, SnareLevel: 1.0,
            HatClosedMs: 40, HatOpenMs: 180, HatBrightness: 0.85, HatMetal: 0.25, HatLevel: 1.0,
            ClapBursts: 3, ClapBurstMs: 8, ClapTailMs: 140, ClapBrightness: 0.65, ClapLevel: 1.0)
        { ClickHz = 2600, SnareNoiseHz = 2100, HatHz = 9500, HatNoise = 0.25, HatPitch = 1.15, ClapHz = 1500, SnareTrim = 1.05, HatTrim = 1.4 };

        public static readonly DrumKit Sanft = new(
            "sanft", "Soft", "Soft kick, brush snare, quiet hi-hats.",
            KickStartHz: 140, KickEndHz: 60, KickSweepMs: 25, KickDecayMs: 260, KickDrive: 1.0, KickClick: 0.03, KickLevel: 0.85,
            SnareToneHz: 170, SnareToneMix: 0.2, SnareRing: 0, SnareDecayMs: 140, SnareBrightness: 0.15, SnareLevel: 0.7,
            HatClosedMs: 45, HatOpenMs: 150, HatBrightness: 0.4, HatMetal: 0, HatLevel: 0.6,
            ClapBursts: 2, ClapBurstMs: 14, ClapTailMs: 120, ClapBrightness: 0.3, ClapLevel: 0.7)
        { ClickHz = 700, SnareNoiseHz = 800, HatHz = 5500, HatNoise = 1.2, HatPitch = 0.9, ClapHz = 850, KickTrim = 1.6, SnareTrim = 1.35, HatTrim = 0.75, ClapTrim = 1.8 };

        public static readonly DrumKit Metall = new(
            "metall", "Metal", "Clanking snare and tinny hi-hats, like a robot.",
            KickStartHz: 240, KickEndHz: 58, KickSweepMs: 10, KickDecayMs: 220, KickDrive: 3.0, KickClick: 0.45, KickLevel: 0.95,
            SnareToneHz: 330, SnareToneMix: 0.4, SnareRing: 0.5, SnareDecayMs: 180, SnareBrightness: 0.6, SnareLevel: 0.95,
            HatClosedMs: 60, HatOpenMs: 320, HatBrightness: 0.8, HatMetal: 0.7, HatLevel: 0.9,
            ClapBursts: 4, ClapBurstMs: 7, ClapTailMs: 200, ClapBrightness: 0.75, ClapLevel: 0.95)
        { ClickHz = 3200, SnareNoiseHz = 2600, HatHz = 6000, HatNoise = 0.1, HatPitch = 1.7, ClapHz = 2100, KickTrim = 1.2, SnareTrim = 1.15, HatTrim = 1.2, ClapTrim = 0.85 };

        public static readonly DrumKit Jazz = new(
            "jazz", "Jazz", "Ride cymbal that goes ding, a brushed snare, a soft kick.",
            KickStartHz: 130, KickEndHz: 62, KickSweepMs: 22, KickDecayMs: 240, KickDrive: 1.1, KickClick: 0.05, KickLevel: 1.4,
            SnareToneHz: 190, SnareToneMix: 0.1, SnareRing: 0, SnareDecayMs: 300, SnareBrightness: 0.2, SnareLevel: 0.9,
            HatClosedMs: 480, HatOpenMs: 1300, HatBrightness: 0.6, HatMetal: 0, HatLevel: 0.55,
            ClapBursts: 1, ClapBurstMs: 6, ClapTailMs: 90, ClapBrightness: 0.6, ClapLevel: 0.9)
        { ClickHz = 600, SnareNoiseHz = 1200, HatHz = 7000, HatNoise = 1.0, ClapHz = 2200, SnareAttackMs = 28, HatPing = 0.65 };

        public static readonly DrumKit EightBit = new(
            "eightbit", "8-Bit", "Beeps and crunchy noise like an old video game.",
            KickStartHz: 420, KickEndHz: 60, KickSweepMs: 70, KickDecayMs: 260, KickDrive: 6, KickClick: 0, KickLevel: 0.95,
            SnareToneHz: 330, SnareToneMix: 0.3, SnareRing: 0, SnareDecayMs: 170, SnareBrightness: 0.2, SnareLevel: 0.9,
            HatClosedMs: 45, HatOpenMs: 200, HatBrightness: 0.5, HatMetal: 0.3, HatLevel: 0.65,
            ClapBursts: 2, ClapBurstMs: 18, ClapTailMs: 110, ClapBrightness: 0.3, ClapLevel: 0.9)
        { ClickHz = 1000, SnareNoiseHz = 900, HatHz = 4200, HatNoise = 0.8, HatPitch = 2, ClapHz = 1600, CrushHz = 9500 };

        public static readonly DrumKit Trap = new(
            "trap", "Trap", "Very deep, long kick, cracking snare, tiny fast hi-hats.",
            KickStartHz: 170, KickEndHz: 40, KickSweepMs: 30, KickDecayMs: 1500, KickDrive: 1.7, KickClick: 0.3, KickLevel: 0.75,
            SnareToneHz: 225, SnareToneMix: 0.25, SnareRing: 0, SnareDecayMs: 130, SnareBrightness: 0.6, SnareLevel: 1.0,
            HatClosedMs: 32, HatOpenMs: 200, HatBrightness: 0.85, HatMetal: 0.2, HatLevel: 1.0,
            ClapBursts: 4, ClapBurstMs: 9, ClapTailMs: 150, ClapBrightness: 0.65, ClapLevel: 1.0)
        { ClickHz = 2200, SnareNoiseHz = 2400, HatHz = 10500, HatNoise = 0.3, HatPitch = 1.3, ClapHz = 1700, SnareTrim = 1.1, HatTrim = 1.3 };

        public static readonly DrumKit Garage = new(
            "garage", "Garage", "Dry kick, ringing snare and washy hi-hats, like a band in a garage.",
            KickStartHz: 190, KickEndHz: 58, KickSweepMs: 14, KickDecayMs: 220, KickDrive: 2.2, KickClick: 0.35, KickLevel: 1.0,
            SnareToneHz: 210, SnareToneMix: 0.45, SnareRing: 0.25, SnareDecayMs: 300, SnareBrightness: 0.35, SnareLevel: 1.0,
            HatClosedMs: 90, HatOpenMs: 600, HatBrightness: 0.6, HatMetal: 0.15, HatLevel: 0.9,
            ClapBursts: 2, ClapBurstMs: 9, ClapTailMs: 120, ClapBrightness: 0.5, ClapLevel: 1.0)
        { ClickHz = 2000, SnareNoiseHz = 1300, HatHz = 6800, HatNoise = 0.9, HatPitch = 1.1, ClapHz = 1300, HatTrim = 0.5 };

        /// <summary>In the order the ◀ ▶ buttons step through them.</summary>
        public static IReadOnlyList<DrumKit> All { get; } = new[] { Standard, Boom, Acid, Sanft, Metall, Jazz, EightBit, Trap, Garage };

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
