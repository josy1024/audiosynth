using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>How faithfully the app can play a recipe (docs/sound-recipe-fallbacks.md).</summary>
    public enum ResolveGrade { Native, Approx, Reduced, Blocked }

    /// <summary>One substitution, in plain kids words and technical beginner words (D13).</summary>
    public sealed record Substitution(
        string Capability, ResolveGrade Level, string Rule, string MessageKids, string MessageBeginner);

    /// <summary>The effective recipe plus the report. The report belongs to preview/session,
    /// never to the recipe; the original recipe is never changed.</summary>
    public sealed record ResolvedRecipe(
        SoundRecipe Effective, ResolveGrade Grade, IReadOnlyList<Substitution> Substitutions)
    {
        public bool Blocked => Grade == ResolveGrade.Blocked;
    }

    /// <summary>
    /// P1.3: resolves a recipe against the app capabilities. Deterministic, no randomness
    /// without a seed (rain pattern is seeded from the recipe id). A missing building block
    /// never rejects the recipe and never mutilates it silently: every change is a named
    /// substitution. Blocked only for safety: if the recipe demands a kids volume cap or
    /// scale lock the app cannot guarantee, it must not apply. Master volume is preserved
    /// (D17): the reverb fallback lowers the mixer only when the recipe sets masterDb itself.
    /// </summary>
    public static class RecipeResolver
    {
        public static ResolvedRecipe Resolve(SoundRecipe recipe, IReadOnlySet<string>? capabilities = null)
        {
            var caps = capabilities ?? AppCapabilities.WireNames;
            var subs = new List<Substitution>();
            var eff = recipe;

            // Noise is native since Phase 2.2, but only for the types the lane knows.
            // An unknown type is named and the lane stays off, never silently mapped.
            if (eff.Lanes?.Noise?.Enabled == true && !NoiseLane.TryParseType(eff.Lanes.Noise.Type, out _))
            {
                subs.Add(new Substitution("noise", ResolveGrade.Reduced, "noise-unknown-type",
                    "Dieses Wetter kennen wir noch nicht, der Rest spielt.",
                    $"Noise type '{eff.Lanes.Noise.Type}' is unknown (rain/wind/air/metal); noise lane off, the rest applies."));
                eff = eff with { Lanes = eff.Lanes with { Noise = eff.Lanes.Noise with { Enabled = false } } };
            }

            // Safety: kids cap and scale lock are hard gates in the apply path (P1.4, D17);
            // the resolver never weakens them and never blocks for a missing sound block.

            // Blocked gate (D8): a kids recipe without guaranteed cap/scale lock must not apply.
            if (recipe.Intent.Audience == "kids" &&
                (recipe.Safety?.KidsMode != true || recipe.Safety?.ScaleLock != true))
                subs.Add(new Substitution("safety", ResolveGrade.Blocked, "kids-safety-missing",
                    "Dieses Rezept ist für Kinder nicht sicher genug.",
                    "Kids recipe without kidsMode + scaleLock safety block: blocked, not applied."));

            foreach (var req in recipe.Requires)
            {
                if (caps.Contains(req)) continue;
                var before = subs.Count;
                switch (req)
                {
                    case "reverb": eff = ReverbFallback(eff, subs); break;
                    case "delay": eff = DelayFallback(eff, subs); break;
                    case "noise": eff = NoiseFallback(eff, subs); break;
                    case "highVox": eff = HighVoxFallback(eff, subs); break;
                    case "fmMetal": eff = FmFallback(eff, subs); break;
                    case "chorus": eff = ChorusFallback(eff, subs); break;
                    case "chords": eff = ChordsFallback(eff, subs); break;
                    case "acidCore": eff = AcidFallback(eff, subs); break;
                    case "drums":
                        subs.Add(new Substitution(req, ResolveGrade.Reduced, "drums-off",
                            "Die Trommeln üben noch.", "Drums unavailable: drum lane muted."));
                        if (eff.Lanes?.Drums != null)
                            eff = eff with { Lanes = eff.Lanes with { Drums = eff.Lanes.Drums with { Enabled = false } } };
                        break;
                    case "midiIn":
                    case "micLoop":
                    case "noteLoop":
                        subs.Add(new Substitution(req, ResolveGrade.Reduced, "input-fallback",
                            "Spielen geht auch mit der Tastatur.",
                            $"{req} unavailable: computer keyboard / pattern instead; preserve still protects an existing loop."));
                        break;
                    default:
                        subs.Add(new Substitution(req, ResolveGrade.Reduced, "unknown-capability",
                            "Ein Teil fehlt noch, der Rest spielt.",
                            $"Unknown capability '{req}' ignored; the rest of the recipe applies."));
                        break;
                }
                if (subs.Count == before)
                    subs.Add(new Substitution(req, ResolveGrade.Reduced, "capability-not-used",
                        "Ein Teil fehlt noch, der Rest spielt.",
                        $"{req} is missing and the recipe does not use it actively; reported, nothing changed."));
            }

            var grade = subs.Count == 0 ? ResolveGrade.Native
                : subs.Any(s => s.Level == ResolveGrade.Blocked) ? ResolveGrade.Blocked
                : subs.Any(s => s.Level == ResolveGrade.Reduced) ? ResolveGrade.Reduced
                : ResolveGrade.Approx;
            return new ResolvedRecipe(eff, grade, subs);
        }

        private static double Clamp01(double v) => Math.Max(0, Math.Min(1, v));

        private static RecipeVoice LongerRelease(RecipeVoice v, double factor) =>
            v.Amp?.ReleaseMs is { } r
                ? v with { Amp = v.Amp with { ReleaseMs = Math.Min(4000, r * factor) } }
                : v;

        private static SoundRecipe MapVoices(SoundRecipe r, Func<RecipeVoice, RecipeVoice> f)
        {
            if (r.Voices == null) return r;
            return r with
            {
                Voices = new RecipeVoices(
                    r.Voices.Bass == null ? null : f(r.Voices.Bass),
                    r.Voices.High == null ? null : f(r.Voices.High)),
            };
        }

        private static SoundRecipe ReverbFallback(SoundRecipe r, List<Substitution> subs)
        {
            if (r.Fx?.Reverb?.Enabled != true) return r;
            var chorus = r.Fx.Chorus ?? new RecipeFxBlock(false, 0);
            var mix = Math.Min(0.5, (chorus.Mix ?? 0) + 0.15);
            var eff = r with { Fx = r.Fx with { Chorus = new RecipeFxBlock(true, mix), Reverb = r.Fx.Reverb with { Enabled = false } } };
            eff = MapVoices(eff, v => LongerRelease(v, 1.5));
            if (eff.Mixer?.MasterDb is { } m) // D17: only touch master if the recipe set it
                eff = eff with { Mixer = eff.Mixer with { MasterDb = m - 1 } };
            subs.Add(new Substitution("reverb", ResolveGrade.Approx, "chorus-release",
                "Der Raum ist noch klein, der Sound bleibt näher bei dir.",
                "Reverb missing, replaced by chorus and longer release."));
            return eff;
        }

        private static int DelaySteps(string? time) => time switch
        {
            "1/16" => 1, "1/8" => 2, "3/16" => 3, "1/4" => 4, "3/8" => 6, "1/2" => 8, _ => 3,
        };

        private static SoundRecipe DelayFallback(SoundRecipe r, List<Substitution> subs)
        {
            if (r.Fx?.Delay?.Enabled != true) return r;
            var delay = r.Fx.Delay;
            var offset = DelaySteps(delay.Time);
            var mix = delay.Mix ?? 0.2;
            var echoes = (delay.Feedback ?? 0) > 0.4 ? 2 : 1;
            var placed = 0;

            RecipeStepLane Echo(RecipeStepLane lane)
            {
                var steps = lane.Steps.ToList();
                for (var e = 1; e <= echoes; e++)
                    for (var i = 0; i < steps.Count; i++)
                    {
                        var src = lane.Steps[i]; // original only: echoes never echo
                        var at = i + offset * e;
                        if (src.Note == null || at >= steps.Count || steps[at].Note != null) continue;
                        steps[at] = new RecipeStep(src.Note, src.Gate, false, false,
                            Clamp01((src.Velocity ?? 0.8) * Math.Pow(mix, e)));
                        placed++;
                    }
                return lane with { Steps = steps };
            }

            var eff = r;
            if (r.Lanes?.Bass != null) eff = eff with { Lanes = eff.Lanes with { Bass = Echo(r.Lanes.Bass) } };
            if (r.Lanes?.BassB != null) eff = eff with { Lanes = eff.Lanes! with { BassB = Echo(r.Lanes.BassB) } };
            if (r.Lanes?.High != null) eff = eff with { Lanes = eff.Lanes with { High = Echo(r.Lanes.High) } };
            eff = eff with { Fx = (eff.Fx ?? r.Fx!) with { Delay = delay with { Enabled = false } } };

            if (placed == 0)
            {
                var chorus = eff.Fx.Chorus ?? new RecipeFxBlock(false, 0);
                eff = eff with { Fx = eff.Fx with { Chorus = new RecipeFxBlock(true, Math.Min(0.5, (chorus.Mix ?? 0) + 0.15)) } };
                subs.Add(new Substitution("delay", ResolveGrade.Approx, "chorus-instead-of-echo",
                    "Das Echo hat keinen Platz, dafür wird es breiter.",
                    "Delay missing and no free step for pattern echo: chorus instead."));
            }
            else
            {
                subs.Add(new Substitution("delay", ResolveGrade.Approx, "pattern-echo",
                    "Das Echo hüpft als leise Noten hinterher.",
                    $"Delay missing, replaced by {placed} quieter ghost notes {offset} steps later."));
            }
            return eff;
        }

        private static SoundRecipe NoiseFallback(SoundRecipe r, List<Substitution> subs)
        {
            var noise = r.Lanes?.Noise;
            if (noise?.Enabled != true) return r;
            var amount = Clamp01(noise.Amount ?? 0.3);
            // Partial patch (D1): missing drum lane stays missing; only ghost steps are added.
            var drums = r.Lanes!.Drums ?? new RecipeDrums(true, null, null, null, null);
            var hat = (drums.Hat ?? new double[16]).ToList();
            var clap = (drums.Clap ?? new double[16]).ToList();
            string rule, kids, beginner;

            switch (noise.Type)
            {
                case "rain":
                    var seed = r.Id.Aggregate(17, (a, c) => a * 31 + c);
                    for (var i = 0; i < 16; i++)
                        if (hat[i] == 0 && ((seed >> (i % 16)) & 1) == 1)
                            hat[i] = Clamp01(amount * (0.3 + 0.1 * (i % 4)));
                    rule = "rain-hat-ghosts";
                    kids = "Regen machen wir vorerst mit leisen Trommel-Tropfen.";
                    beginner = "Noise (rain) missing: deterministic hat ghost pattern seeded from the recipe id.";
                    break;
                case "metal":
                    var bass = r.Lanes.Bass?.Steps;
                    for (var i = 0; i < 16; i++)
                        if (bass != null && i < bass.Count && bass[i].Accent && clap[i] == 0)
                            clap[i] = Clamp01(0.4 + amount * 0.5);
                    rule = "metal-clap-accents";
                    kids = "Blech machen wir vorerst mit kurzen hellen Schlägen.";
                    beginner = "Noise (metal) missing: clap accents on the bass accent steps.";
                    break;
                default: // wind / air
                    for (var i = 0; i < 16; i += 4)
                        if (hat[i] == 0) hat[i] = Clamp01(amount * 0.25);
                    rule = "wind-hats-chorus";
                    kids = "Wind machen wir vorerst mit leisen Tropfen.";
                    beginner = "Noise (wind/air) missing: sparse quiet hats plus chorus; movement waits for an LFO.";
                    break;
            }

            var eff = r with
            {
                Lanes = r.Lanes with
                {
                    Noise = noise with { Enabled = false },
                    Drums = drums with { Enabled = true, Hat = hat, Clap = clap },
                },
            };
            if (rule == "wind-hats-chorus")
            {
                var fx = eff.Fx ?? new RecipeFx(null, null, null);
                var chorus = fx.Chorus ?? new RecipeFxBlock(false, 0);
                eff = eff with { Fx = fx with { Chorus = new RecipeFxBlock(true, Math.Min(0.5, (chorus.Mix ?? 0) + 0.15)) } };
            }
            subs.Add(new Substitution("noise", ResolveGrade.Approx, rule, kids, beginner));
            return eff;
        }

        private static SoundRecipe HighVoxFallback(SoundRecipe r, List<Substitution> subs)
        {
            if (r.Lanes?.High?.Enabled != true && r.Voices?.High?.Vox == null) return r;
            if (r.Voices?.High != null)
            {
                var high = r.Voices.High with
                {
                    Waveform = r.Voices.High.Waveform is "sine" or "triangle" ? r.Voices.High.Waveform : "triangle",
                    Vox = null,
                };
                subs.Add(new Substitution("highVox", ResolveGrade.Reduced, "high-waits-for-voice",
                    "Die Sing-Stimme übt noch, ihre Töne warten auf sie.",
                    "HIGH Vox missing and the app has no HIGH lane yet: lane muted and kept in the recipe, wakes up with the phase-2 HIGH voice."));
                var lanes2 = r.Lanes == null ? null
                    : r.Lanes with { High = r.Lanes.High == null ? null : r.Lanes.High with { Enabled = false } };
                return r with { Voices = r.Voices with { High = high }, Lanes = lanes2 };
            }
            var lanes = r.Lanes!;
            var chords = lanes.Chords ?? new RecipeChords(true, "minorPad", -22);
            subs.Add(new Substitution("highVox", ResolveGrade.Reduced, "high-muted-pad",
                "Die Sing-Stimme übt noch, dafür summt ein Polster.",
                "HIGH Vox missing and no high voice: lane muted, chord pad at -22 dB; lane stays in the recipe."));
            return r with { Lanes = lanes with { High = lanes.High == null ? null : lanes.High with { Enabled = false }, Chords = chords with { Enabled = true } } };
        }

        private static SoundRecipe FmFallback(SoundRecipe r, List<Substitution> subs)
        {
            if (r.Voices?.Bass?.Fm == null && r.Voices?.High?.Fm == null) return r;
            var eff = MapVoices(r, v => v.Fm == null ? v : v with
            {
                Waveform = "square",
                Resonance = Math.Min(0.95, (v.Resonance ?? 0.2) + 0.15),
                Drive = Clamp01((v.Drive ?? 0) + 0.2),
                CutoffHz = (v.CutoffHz ?? 1200) * 1.4,
                Amp = v.Amp?.DecayMs is { } d ? v.Amp with { DecayMs = d * 0.7 } : v.Amp,
                Fm = null,
            });
            subs.Add(new Substitution("fmMetal", ResolveGrade.Approx, "square-resonance",
                "Eisen machen wir vorerst mit eckigen Tönen und viel Quietschen.",
                "FM metal missing: square wave, more resonance and drive, brighter cutoff, shorter decay."));
            return eff;
        }

        private static SoundRecipe ChorusFallback(SoundRecipe r, List<Substitution> subs)
        {
            if (r.Fx?.Chorus?.Enabled != true) return r;
            var eff = MapVoices(r with { Fx = r.Fx with { Chorus = r.Fx.Chorus with { Enabled = false } } },
                v => LongerRelease(v, 1.2));
            subs.Add(new Substitution("chorus", ResolveGrade.Reduced, "release-instead-of-chorus",
                "Es wird etwas weniger breit, dafür klingt es länger nach.",
                "Chorus missing: longer release; no detune substitute, honestly reduced."));
            return eff;
        }

        private static SoundRecipe ChordsFallback(SoundRecipe r, List<Substitution> subs)
        {
            if (r.Lanes?.Chords?.Enabled != true) return r;
            subs.Add(new Substitution("chords", ResolveGrade.Reduced, "chords-off",
                "Das Polster fehlt noch, Bass und Trommeln tragen den Song.",
                "Chords missing: chord layer dropped, core keeps playing."));
            return r with { Lanes = r.Lanes with { Chords = r.Lanes.Chords with { Enabled = false } } };
        }

        private static SoundRecipe AcidFallback(SoundRecipe r, List<Substitution> subs)
        {
            subs.Add(new Substitution("acidCore", ResolveGrade.Reduced, "notes-without-acid",
                "Die Noten spielen, das Quietschen kommt später.",
                "Acid core missing: notes and gate play, accent and slide ignored."));
            RecipeStepLane Strip(RecipeStepLane lane) =>
                lane with { Steps = lane.Steps.Select(s => s with { Accent = false, Slide = false }).ToList() };
            var eff = r;
            if (r.Lanes?.Bass != null) eff = eff with { Lanes = eff.Lanes with { Bass = Strip(r.Lanes.Bass) } };
            if (r.Lanes?.BassB != null) eff = eff with { Lanes = eff.Lanes! with { BassB = Strip(r.Lanes.BassB) } };
            if (r.Lanes?.High != null) eff = eff with { Lanes = eff.Lanes with { High = Strip(r.Lanes.High) } };
            return eff;
        }
    }
}
