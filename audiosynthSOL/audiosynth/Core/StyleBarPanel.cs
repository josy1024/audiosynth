using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>
    /// The style bar and style popup logic (#95, moved out of KeyPlayerForm.StyleBar.cs): the state
    /// snapshot taken before a preview, the popup pages and cards, the preview card text, and turning a
    /// recipe's bass, drums and root into engine values. Window-free, so tested.
    /// </summary>
    public static class StyleBarPanel
    {
        /// <summary>D58: picking a style turns Chords on, unless the style switches its chords lane off.</summary>
        public static bool StyleWantsChords(SoundRecipe recipe) => recipe.Lanes?.Chords?.Enabled != false;

        /// <summary>D66: a fresh start and every style set NATURAL here (20 % since D112) ("klingt meist besser").</summary>
        public const float StyleNatural = 20f;

        /// <summary>Amount knobs whose right-click (bypass) means "off": the snapshot stores 0 for them.</summary>
        public static IReadOnlySet<string> AmountAddresses { get; } = new HashSet<string>(StringComparer.Ordinal)
        {
            DefaultParameters.ChorusMix,
            DefaultParameters.ReverbAmount,
            DefaultParameters.DelayAmount,
            DefaultParameters.BassMetal,
            DefaultParameters.BassWobble,
            DefaultParameters.NoiseAmount,
            DefaultParameters.DrumDrive,
        };

        /// <summary>
        /// What the player hears, for every registered setting, so Back after a preview restores the
        /// player's values and not stale ones (#18). Bypassed amount knobs count as 0.
        /// </summary>
        public static Dictionary<string, double> SnapshotValues(ParameterRegistry registry,
            Func<string, double> read, Func<string, bool> isBypassed)
        {
            var values = new Dictionary<string, double>(StringComparer.Ordinal);
            foreach (var definition in registry.All)
            {
                string a = definition.Address;
                values[a] = AmountAddresses.Contains(a) && isBypassed(a) ? 0 : read(a);
            }
            return values;
        }

        // ---------------- style popup ----------------

        /// <summary>Cards per page, still no scrolling (josy, #28).</summary>
        public const int StylesPerPage = 15;

        public static int PageCount(int entries) => Math.Max(1, (entries + StylesPerPage - 1) / StylesPerPage);

        /// <summary>First entry and how many entries page <paramref name="page"/> shows.</summary>
        public static (int first, int count) PageRange(int page, int entries)
        {
            int first = page * StylesPerPage;
            return (first, Math.Max(0, Math.Min(entries, first + StylesPerPage) - first));
        }

        /// <summary>Card position for slot 0 … 14: three rows of five.</summary>
        public static Point CardLocation(int slot) => new(24 + (slot % 5) * 208, 72 + (slot / 5) * 168);

        /// <summary>Card text: title, then BPM (when known) and where the style comes from.</summary>
        public static string CardText(string title, double? bpm, string sourceLabel) =>
            $"{title}\r\n{(bpm != null ? bpm.Value.ToString("0") + " BPM" : "")} · {sourceLabel}";

        /// <summary>Kids cards green, all others blue.</summary>
        public static Color CardColor(string audience) =>
            audience == "kids" ? Color.FromArgb(30, 77, 51) : Color.FromArgb(38, 54, 92);

        public static string PageLabel(int page, int pageCount) => $"Page {page + 1} of {pageCount}";

        // ---------------- preview card ----------------

        /// <summary>The preview card: title and source, summary, substitutions in the audience's words, try-next tips.</summary>
        public static string PreviewText(SoundRecipe recipe, string sourceLabel, IEnumerable<Substitution> substitutions)
        {
            var subs = substitutions.Select(s => recipe.Intent.Audience == "kids" ? s.MessageKids : s.MessageBeginner).ToList();
            return $"{recipe.Title}  ({sourceLabel})\r\n{recipe.Explanation.Summary}\r\n" +
                (subs.Count > 0 ? string.Join(" ", subs) + "\r\n" : "") +
                "Probier: " + string.Join(" · ", recipe.Explanation.TryNext);
        }

        public static string AbLabel(bool isB) => isB ? "A / B: B" : "A / B: A";

        // ---------------- recipe → engine ----------------

        /// <summary>Root note (MIDI) to frequency: A4 = MIDI 69 = 440 Hz.</summary>
        public static double MidiToHz(int midi) => 440.0 * Math.Pow(2, (midi - 69) / 12.0);

        /// <summary>A recipe bass lane as sequencer steps; a rest is an empty step, gate defaults to 65 %.</summary>
        public static SequencerStep[] BassSteps(RecipeStepLane lane) => lane.Steps.Select(s => s.Note == null
            ? SequencerStep.Empty
            : new SequencerStep(true, s.Note.Value, (float)(s.Gate ?? 0.65), s.Accent, s.Slide)).ToArray();

        /// <summary>A recipe drum lane (velocities) as on/off steps; quiet ghost notes from 0.05 stay audible (#18).</summary>
        public static bool[] DrumSteps(IReadOnlyList<double> lane) => lane.Select(v => v >= 0.05).ToArray();

        /// <summary>D111: hit strengths per lane (kick, snare, hat, clap; null = no such lane). The style's loudest
        /// hit is full, the others relative to it: how loud the drums are is the mixer's job.</summary>
        public static double[]?[] DrumLevels(RecipeDrums? lanes)
        {
            var all = new[] { lanes?.Kick, lanes?.Snare, lanes?.Hat, lanes?.Clap };
            double loudest = all.Where(l => l != null).SelectMany(l => l!).DefaultIfEmpty(0).Max();
            return all.Select(l => l?.Select(v => v >= 0.05 ? v / loudest : 1.0).ToArray()).ToArray();
        }

        /// <summary>A recipe's drum lanes into the drum machine; missing lanes stay as they are.
        /// A hat lane brings its own open hats or the normal ones, not the ones that were there before (#150).</summary>
        public static void ApplyDrumLanes(DrumMachine drums, RecipeDrums lanes)
        {
            var levels = DrumLevels(lanes);
            void Lane(DrumInstrument instrument, IReadOnlyList<double>? lane)
            {
                if (lane != null) drums.ImportLane(instrument, DrumSteps(lane), levels[(int)instrument]);
            }
            Lane(DrumInstrument.Kick, lanes.Kick);
            Lane(DrumInstrument.Snare, lanes.Snare);
            Lane(DrumInstrument.HiHat, lanes.Hat);
            Lane(DrumInstrument.Clap, lanes.Clap);
            if (lanes.Hat != null) drums.ImportOpenHats(lanes.OpenHat is { } open ? DrumSteps(open) : null); // null = the normal ones
        }
    }
}
