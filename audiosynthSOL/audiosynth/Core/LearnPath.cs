using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>One step as one view shows it: the question, what to do, the explanation after trying, and
    /// the controls it is about (registry addresses).</summary>
    public sealed record LearnView(string Question, string Try, string Why, params string[] Controls);

    public sealed record LearnStep(LearnView Simple, LearnView Advanced)
    {
        public LearnView For(bool simple) => simple ? Simple : Advanced;
    }

    /// <summary>One entry of the "? Help" menu: a few steps and the page in docs/learning that goes deeper.</summary>
    public sealed record Learning(string Title, string Page, params LearnStep[] Steps);

    /// <summary>
    /// The learning path "What happens if …?" (docs/specs/learn-path.md, D97 – D101). A new learning is one
    /// more entry here plus its page.
    /// </summary>
    public static class LearnPath
    {
        /// <summary>The fixed learning sound (D101): Disco Funk.</summary>
        public const string SoundId = "disco-funk";

        /// <summary>A control counts as tried once it moved this share of its range.</summary>
        public const double TriedShare = 0.10;

        private const string Tempo = DefaultParameters.Bpm, Volume = DefaultParameters.MasterVolume;

        public static IReadOnlyList<Learning> Learnings { get; } = new[]
        {
            new Learning("Loud and fast", "first-loud-and-fast.md",
                Step("What happens if it gets faster?",
                    "Drag Tempo to the rabbit, then to the snail.",
                    "Turn BPM up, then down.",
                    "More beats per minute. Same notes, more energy. Slow feels heavy, fast feels like running.",
                    Tempo),
                Step("What happens if it gets quieter?",
                    "Drag Volume to the small speaker, then back.",
                    "Turn MASTER down, then back.",
                    "Everything gets quieter together. The groove stays the same, only the loudness changes.",
                    Volume),
                Step("What happens if you change both?",
                    "Try slow and quiet. Then fast and loud.",
                    "Turn BPM and MASTER: slow and quiet, then fast and loud.",
                    "Slow and quiet calms down, fast and loud is a party. Two controls, two moods.",
                    Tempo, Volume)),
        };

        /// <summary>Every control any step uses, in both views.</summary>
        public static IReadOnlyList<string> Controls { get; } = Learnings.SelectMany(l => l.Steps)
            .SelectMany(s => s.Simple.Controls.Concat(s.Advanced.Controls)).Distinct().ToArray();

        /// <summary>The same question and controls in both views, only what to do is said differently.</summary>
        private static LearnStep Step(string question, string trySimple, string tryAdvanced, string why, params string[] controls) =>
            new(new LearnView(question, trySimple, why, controls), new LearnView(question, tryAdvanced, why, controls));
    }

    /// <summary>
    /// Where the player is on the path: back, next and what was tried. Every step starts from the same
    /// <see cref="Start"/> values, also with Back (D101). Knows no window.
    /// </summary>
    public sealed class LearnRun
    {
        private readonly ParameterRegistry registry;
        private readonly HashSet<string> moved = new(StringComparer.Ordinal);
        private int learning;
        private int step;

        /// <param name="start">The start value of every control in <see cref="LearnPath.Controls"/>.</param>
        public LearnRun(ParameterRegistry registry, IReadOnlyDictionary<string, double> start)
        {
            this.registry = registry;
            Start = start;
        }

        public IReadOnlyDictionary<string, double> Start { get; }

        public Learning Learning => LearnPath.Learnings[learning];
        public LearnStep Step => Learning.Steps[step];
        /// <summary>1-based inside the learning, for "Step 1 of 3".</summary>
        public int StepNumber => step + 1;

        public bool CanGoBack => learning > 0 || step > 0;
        public bool IsLast => learning == LearnPath.Learnings.Count - 1 && step == Learning.Steps.Length - 1;

        /// <summary>Jump to the first step of a learning (the menu).</summary>
        public void GoTo(Learning target)
        {
            learning = Math.Max(0, LearnPath.Learnings.ToList().IndexOf(target));
            step = 0;
            moved.Clear();
        }

        /// <summary>The next step, over the end of a learning into the next one. False on the last step.</summary>
        public bool Next()
        {
            if (IsLast) return false;
            if (step < Learning.Steps.Length - 1) step++;
            else { learning++; step = 0; }
            moved.Clear();
            return true;
        }

        public bool Back()
        {
            if (!CanGoBack) return false;
            if (step > 0) step--;
            else { learning--; step = Learning.Steps.Length - 1; }
            moved.Clear();
            return true;
        }

        /// <summary>A control shows a new value; it counts once it is clearly away from its start value.</summary>
        public void Moved(string address, double value)
        {
            if (!Start.TryGetValue(address, out double from)) return;
            var range = registry.Get(address);
            // The tiny margin forgives float rounding of a value right on the border.
            if (Math.Abs(value - from) >= (range.Maximum - range.Minimum) * LearnPath.TriedShare - 1e-6) moved.Add(address);
        }

        /// <summary>All controls of the step were moved: the explanation appears.</summary>
        public bool Tried(bool simple) => Step.For(simple).Controls.All(moved.Contains);
    }
}
