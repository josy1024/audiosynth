using System;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>The HIGH line and Vox sound as stored in a preset / session (D25). Null in older presets = no HIGH.</summary>
    public sealed class HighVoxPreset
    {
        /// <summary>16 note offsets from the root; null = rest.</summary>
        public int?[]? Notes { get; set; }
        public float[]? Gates { get; set; }
        public float[]? Velocities { get; set; }
        /// <summary>"vox", "sine", "triangle" or "epiano" (D91).</summary>
        public string Tone { get; set; } = "vox";
        public float Vowel { get; set; } = 0.2f;
        public float Vibrato { get; set; } = 0.25f;
        public float Brightness { get; set; } = 0.4f;
        /// <summary>"unison", "third", "fifth" or "triad".</summary>
        public string Harmony { get; set; } = "unison";
        public bool MajorThird { get; set; }
        public float AttackMs { get; set; } = 120f;
        public float DecayMs { get; set; } = 600f;
        public float Sustain { get; set; } = 0.6f;
        public float ReleaseMs { get; set; } = 300f;
    }

    /// <summary>Recipe and preset ↔ <see cref="VoxVoice"/> line and settings (HIGH Vox, D25).</summary>
    public static class HighVoxMapping
    {
        public static VoxHarmony ParseHarmony(string? s) => s?.ToLowerInvariant() switch
        {
            "third" => VoxHarmony.Third,
            "fifth" => VoxHarmony.Fifth,
            "triad" => VoxHarmony.Triad,
            _ => VoxHarmony.Unison,
        };

        /// <summary>vox / fm / saw / square → the choir; sine and triangle stay plain ("pling"), "epiano" is the E-Piano.</summary>
        public static VoxTone ParseTone(string? waveform) => waveform?.ToLowerInvariant() switch
        {
            "sine" => VoxTone.Sine,
            "triangle" => VoxTone.Triangle,
            "epiano" => VoxTone.EPiano,
            _ => VoxTone.Vox,
        };

        private static string Name(VoxHarmony h) => h.ToString().ToLowerInvariant();
        private static string Name(VoxTone t) => t.ToString().ToLowerInvariant();

        /// <summary>Major scales get a major third in the harmony, everything else minor (spec Q3: minor by default).</summary>
        public static bool IsMajor(string? scale) =>
            scale != null && scale.Contains("major", StringComparison.OrdinalIgnoreCase);

        /// <summary>A recipe's HIGH lane; null when it has none, is disabled or has no notes.</summary>
        public static HighStep[]? LineFromRecipe(RecipeStepLane? lane)
        {
            if (lane == null || lane.Enabled == false || lane.Steps == null) return null;
            var steps = new HighStep[VoxVoice.StepCount];
            for (int i = 0; i < steps.Length && i < lane.Steps.Count; i++)
            {
                var s = lane.Steps[i];
                if (s?.Note is { } note)
                    steps[i] = new HighStep(true, note, (float)Math.Clamp(s.Gate ?? 0.5, 0.05, 1.0),
                        (float)Math.Clamp(s.Velocity ?? 0.8, 0.0, 1.0));
            }
            return steps.Any(s => s.Active) ? steps : null;
        }

        public static VoxSettings SettingsFromRecipe(RecipeVoice? voice, string? scale)
        {
            var d = VoxSettings.Default;
            if (voice == null) return d with { MajorThird = IsMajor(scale) };
            return new VoxSettings(
                Tone: ParseTone(voice.Waveform),
                Vowel: (float)Math.Clamp(voice.Vox?.Vowel ?? d.Vowel, 0, 1),
                Vibrato: (float)Math.Clamp(voice.Vox?.Vibrato ?? d.Vibrato, 0, 1),
                Brightness: (float)Math.Clamp(voice.Vox?.Brightness ?? d.Brightness, 0, 1),
                Harmony: ParseHarmony(voice.Vox?.Harmony),
                MajorThird: IsMajor(scale),
                AttackMs: (float)Math.Clamp(voice.Amp?.AttackMs ?? d.AttackMs, 1, 5000),
                DecayMs: (float)Math.Clamp(voice.Amp?.DecayMs ?? d.DecayMs, 1, 5000),
                Sustain: (float)Math.Clamp(voice.Amp?.Sustain ?? d.Sustain, 0, 1),
                ReleaseMs: (float)Math.Clamp(voice.Amp?.ReleaseMs ?? d.ReleaseMs, 5, 5000));
        }

        /// <summary>For saving; null when there is no HIGH line. The E-Piano is kept without one too: you play it live (D91).</summary>
        public static HighVoxPreset? ToPreset(HighStep[]? line, VoxSettings settings)
        {
            if (line == null || !line.Any(s => s.Active))
            {
                if (settings.Tone != VoxTone.EPiano) return null;
                line = new HighStep[VoxVoice.StepCount];
            }
            return new HighVoxPreset
            {
                Notes = line.Select(s => s.Active ? s.NoteOffset : (int?)null).ToArray(),
                Gates = line.Select(s => s.Gate).ToArray(),
                Velocities = line.Select(s => s.Velocity).ToArray(),
                Tone = Name(settings.Tone),
                Vowel = settings.Vowel,
                Vibrato = settings.Vibrato,
                Brightness = settings.Brightness,
                Harmony = Name(settings.Harmony),
                MajorThird = settings.MajorThird,
                AttackMs = settings.AttackMs,
                DecayMs = settings.DecayMs,
                Sustain = settings.Sustain,
                ReleaseMs = settings.ReleaseMs,
            };
        }

        /// <summary>From a loaded preset, clamped; (null, default) when the preset has no HIGH.</summary>
        public static (HighStep[]? Line, VoxSettings Settings) FromPreset(HighVoxPreset? p)
        {
            if (p?.Notes == null) return (null, VoxSettings.Default);
            var steps = new HighStep[VoxVoice.StepCount];
            for (int i = 0; i < steps.Length && i < p.Notes.Length; i++)
            {
                if (p.Notes[i] is not { } note) continue;
                float gate = p.Gates != null && i < p.Gates.Length ? p.Gates[i] : 0.5f;
                float vel = p.Velocities != null && i < p.Velocities.Length ? p.Velocities[i] : 0.8f;
                steps[i] = new HighStep(true, Math.Clamp(note, -24, 48),
                    float.IsFinite(gate) ? Math.Clamp(gate, 0.05f, 1f) : 0.5f,
                    float.IsFinite(vel) ? Math.Clamp(vel, 0f, 1f) : 0.8f);
            }
            static float C(float v, float min, float max, float fallback) =>
                float.IsFinite(v) ? Math.Clamp(v, min, max) : fallback;
            var d = VoxSettings.Default;
            var settings = new VoxSettings(
                ParseTone(p.Tone), C(p.Vowel, 0, 1, d.Vowel), C(p.Vibrato, 0, 1, d.Vibrato),
                C(p.Brightness, 0, 1, d.Brightness), ParseHarmony(p.Harmony), p.MajorThird,
                C(p.AttackMs, 1, 5000, d.AttackMs), C(p.DecayMs, 1, 5000, d.DecayMs),
                C(p.Sustain, 0, 1, d.Sustain), C(p.ReleaseMs, 5, 5000, d.ReleaseMs));
            return (steps.Any(s => s.Active) ? steps : null, settings);
        }
    }
}
