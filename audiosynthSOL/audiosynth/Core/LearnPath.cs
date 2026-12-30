using System;
using System.Collections.Generic;
using System.Linq;

namespace audiosynth.Core
{
    /// <summary>One step as one view shows it: the question, what to do, the explanation after trying, and
    /// the controls it is about (registry addresses).</summary>
    public sealed record LearnView(string Question, string Try, string Why, params string[] Controls);

    /// <param name="Simple">Null: the step needs controls that only ADVANCED has (D131).</param>
    public sealed record LearnStep(LearnView? Simple, LearnView Advanced)
    {
        public LearnView For(bool simple) => !simple ? Advanced
            : Simple ?? throw new InvalidOperationException("This step exists only in ADVANCED.");
    }

    /// <summary>One entry of the "? Help" menu: a few steps and the page in docs/learning that goes deeper.</summary>
    public sealed record Learning(string Title, string Page, params LearnStep[] Steps)
    {
        /// <summary>False: SIMPLE does not offer this learning (D131).</summary>
        public bool InSimple => Steps.All(s => s.Simple != null);

        /// <summary>The style that plays while this learning is open (D101, D134).</summary>
        public string SoundId { get; init; } = LearnPath.SoundId;
    }

    /// <summary>
    /// The learning path "What happens if …?" (docs/specs/learn-path.md, D97 – D101). A new learning is one
    /// more entry here plus its page.
    /// </summary>
    public static class LearnPath
    {
        /// <summary>The learning sound (D101): Disco Funk, unless a learning names its own.</summary>
        public const string SoundId = "disco-funk";

        /// <summary>D134: long notes over a dark filter, so WOBBLE is easy to hear. Disco Funk's notes are too short.</summary>
        private const string WobbleSoundId = "downhill";

        /// <summary>A control counts as tried once it moved this share of its range.</summary>
        public const double TriedShare = 0.10;

        private const string TakeTurnsWhy = "Switching parts off and on again builds a song: a part that comes back feels bigger.";

        private const string Tempo = DefaultParameters.Bpm, Volume = DefaultParameters.MasterVolume,
            Bass = DefaultParameters.BassVolume, Drums = DefaultParameters.DrumsVolume, Chords = DefaultParameters.ChordsVolume,
            Cutoff = DefaultParameters.BassCutoff, Resonance = DefaultParameters.BassResonance,
            Wobble = DefaultParameters.BassWobble, WobbleRate = DefaultParameters.BassWobbleRate,
            Sub = DefaultParameters.BassSubMix, Drive = DefaultParameters.BassDrive,
            Room = DefaultParameters.ReverbAmount, Echo = DefaultParameters.DelayAmount, Chorus = DefaultParameters.ChorusMix,
            Tune = DefaultParameters.DrumTune, Decay = DefaultParameters.DrumDecay, Natural = DefaultParameters.DrumsNatural;

        /// <summary>A part of the song that a step switches off and on: right-click in ADVANCED, the Music (= bass)
        /// or Drums button in SIMPLE.</summary>
        public static bool IsPart(string address) => address is Bass or Drums or Chords;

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
            // SIMPLE: Music is bass, chords and HIGH together (D60); ADVANCED: BASS is only the bass.
            new Learning("Who is playing?", "first-who-is-playing.md",
                new LearnStep(
                    new LearnView("What happens without the music?",
                        "Click Music, listen, then click it again.",
                        "Only the drums are left. You hear the beat, but no tune.",
                        Bass),
                    new LearnView("What happens without the bass?",
                        "Right-click BASS: it is off. Right-click again: it is back.",
                        "The low end is gone, the groove feels light. The bass carries the song.",
                        Bass)),
                Step("What happens without the drums?",
                    "Click Drums, listen, then click it again.",
                    "Right-click DRUMS: they are off. Right-click again: they are back.",
                    "The notes play on, but nothing counts for you any more.",
                    Drums),
                new LearnStep(
                    new LearnView("What happens if they take turns?",
                        "Switch Music and Drums off and on, one after the other.",
                        TakeTurnsWhy, Bass, Drums),
                    new LearnView("What happens if they take turns?",
                        "Right-click BASS, DRUMS and CHORDS off and on, one after the other.",
                        TakeTurnsWhy, Bass, Drums, Chords))),
            new Learning("Dark and bright", "first-dark-and-bright.md",
                Step("What happens if the sound goes dark?",
                    "Drag Sound slowly to the moon.",
                    "Turn CUTOFF slowly down.",
                    "A filter takes the high tones away, like music through a wall.",
                    Cutoff),
                Step("What happens if it opens up?",
                    "Drag Sound slowly to the sun.",
                    "Turn CUTOFF slowly up.",
                    "The high tones come back. It sounds closer and sharper.",
                    Cutoff),
                new LearnStep(
                    new LearnView("What fits together?",
                        "Try dark and slow. Then bright and fast.",
                        "Dark and slow is night, bright and fast is day.",
                        Cutoff, Tempo),
                    new LearnView("What happens with more RESONANCE?",
                        "Turn RESONANCE up, then move CUTOFF.",
                        "Resonance lifts the tones right at the cutoff, so the filter starts to sing.",
                        Cutoff, Resonance))),
            new Learning("Build a drop", "first-build-a-drop.md",
                Step("What happens if the drums wait?",
                    "Switch Drums off, count to 8, then switch them on again.",
                    "Right-click DRUMS: off. Count to 8. Right-click again: on.",
                    "Something is missing, so you wait for it. When the drums return, they feel bigger.",
                    Drums),
                Step("What happens if dark slowly turns bright?",
                    "Drag Sound to the moon, then very slowly to the sun.",
                    "Turn CUTOFF down, then very slowly up.",
                    "It sounds like something is coming closer. Musicians call this a build-up.",
                    Cutoff),
                Step("Can you build a drop?",
                    "Drums off, Sound to the moon. Slowly to the sun, then Drums on!",
                    "DRUMS off, CUTOFF down. Turn CUTOFF slowly up, then DRUMS on!",
                    "First less, then brighter, then everything at once: that is a drop.",
                    Drums, Cutoff)),
            // Only in ADVANCED from here on (D131).
            new Learning("Make it wobble", "first-make-it-wobble.md",
                AdvancedStep("What happens if the filter moves by itself?",
                    "Turn WOBBLE up slowly.",
                    "Something turns CUTOFF for you: open, closed, open, closed. Synth people call this helper an LFO.",
                    Wobble),
                AdvancedStep("What happens if it moves faster?",
                    "Turn WOBBLE up, then click the button next to it: 1/4, 1/8, 1/16.",
                    "1/4 is one wave per beat, 1/16 is four. It stays in time, so it feels like a rhythm of its own.",
                    Wobble, WobbleRate),
                AdvancedStep("What happens if you open it up?",
                    "Turn WOBBLE up, then turn CUTOFF slowly up and down again.",
                    "CUTOFF is the middle, WOBBLE swings around it. Dark and slow growls, bright and fast chirps.",
                    Wobble, Cutoff)) { SoundId = WobbleSoundId },
            new Learning("Thick and rough", "first-thick-and-rough.md", // D135, also the next two
                AdvancedStep("What happens with a deeper tone below?",
                    "Turn SUB1 MIX up, then down.",
                    "A second tone plays along, one octave lower. The bass gets thicker.",
                    Sub),
                AdvancedStep("What happens if the bass gets rough?",
                    "Turn DRIVE in the ACID box up, then down.",
                    "Drive pushes the sound until it starts to scratch, like a small speaker turned up too far.",
                    Drive),
                AdvancedStep("What happens with both?",
                    "Turn SUB1 MIX and DRIVE up, one after the other.",
                    "Thick gives weight, rough gives bite. Together the bass sounds big and wild.",
                    Sub, Drive)),
            new Learning("Near and far", "first-near-and-far.md",
                AdvancedStep("What happens in a bigger room?",
                    "Turn ROOM up, then down.",
                    "Sound bounces off the walls. A lot of room sounds far away, little room sounds close.",
                    Room),
                AdvancedStep("What happens if the sound comes back?",
                    "Turn ECHO up, then down.",
                    "Echo repeats what you heard, a bit quieter each time, like a shout in the mountains.",
                    Echo),
                AdvancedStep("What happens if the bass becomes a choir?",
                    "Turn CHORUS WET down, then all the way up.",
                    "A copy that wobbles a little plays along. One bass sounds like several, and wider.",
                    Chorus)),
            new Learning("Funny drums", "first-funny-drums.md",
                AdvancedStep("What happens if the drums shrink?",
                    "Turn TUNE up, then down.",
                    "High drums sound small, like toys. Low drums sound big, like a giant.",
                    Tune),
                AdvancedStep("What happens if every hit is short?",
                    "Turn DECAY down, then up.",
                    "Decay is how long a hit rings. Short is dry and funny, long is big and boomy.",
                    Decay),
                AdvancedStep("What happens if a machine plays?",
                    "Turn NATURAL down to 0, then up.",
                    "At 0 it is a strict machine. Turned up, the hits differ a little, as if a person plays.",
                    Natural)),
        };

        /// <summary>Every control any step uses, in both views.</summary>
        public static IReadOnlyList<string> Controls { get; } = Learnings.SelectMany(l => l.Steps)
            .SelectMany(s => s.Advanced.Controls.Concat(s.Simple?.Controls ?? Array.Empty<string>())).Distinct().ToArray();

        /// <summary>The same question and controls in both views, only what to do is said differently.</summary>
        private static LearnStep Step(string question, string trySimple, string tryAdvanced, string why, params string[] controls) =>
            new(new LearnView(question, trySimple, why, controls), new LearnView(question, tryAdvanced, why, controls));

        private static LearnStep AdvancedStep(string question, string todo, string why, params string[] controls) =>
            new(null, new LearnView(question, todo, why, controls));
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

        /// <summary>The values of the learning sound that plays now.</summary>
        public IReadOnlyDictionary<string, double> Start { get; private set; }

        /// <summary>Another learning sound was loaded (D134): its values are the start now. Loading moved the
        /// controls, that does not count as tried.</summary>
        public void UseSound(IReadOnlyDictionary<string, double> start)
        {
            Start = start;
            moved.Clear();
        }

        public Learning Learning => LearnPath.Learnings[learning];
        public LearnStep Step => Learning.Steps[step];
        /// <summary>1-based inside the learning, for "Step 1 of 3".</summary>
        public int StepNumber => step + 1;

        public bool CanGoBack => learning > 0 || step > 0;
        /// <summary>SIMPLE ends earlier: the learnings after it are only in ADVANCED (D131).</summary>
        public bool IsLast(bool simple) => step == Learning.Steps.Length - 1 && NextLearning(simple) < 0;

        /// <summary>The next learning this view offers, -1 after the last.</summary>
        private int NextLearning(bool simple)
        {
            for (int i = learning + 1; i < LearnPath.Learnings.Count; i++)
                if (!simple || LearnPath.Learnings[i].InSimple) return i;
            return -1;
        }

        /// <summary>Where the player is, as the progress counts it (D138).</summary>
        public LearnPlace Place => new(Learning, StepNumber);

        /// <summary>Jump to a step of a learning (menu, overview), the first one unless told otherwise.</summary>
        public void GoTo(Learning target, int stepNumber = 1)
        {
            learning = Math.Max(0, LearnPath.Learnings.ToList().IndexOf(target));
            step = Math.Clamp(stepNumber, 1, Learning.Steps.Length) - 1;
            moved.Clear();
        }

        /// <summary>The next step, over the end of a learning into the next one. False on the last step.</summary>
        public bool Next(bool simple)
        {
            if (IsLast(simple)) return false;
            if (step < Learning.Steps.Length - 1) step++;
            else { learning = NextLearning(simple); step = 0; }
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

        /// <summary>A control was switched off (right-click, Music, Drums): that counts as tried too. Only "off" does,
        /// every step starts with everything on.</summary>
        public void SwitchedOff(string address)
        {
            if (Start.ContainsKey(address)) moved.Add(address);
        }

        /// <summary>After SIMPLE / ADVANCED was switched: what the new view cannot show or put back starts again.
        /// Parts always do; other values stay only if the step uses them in both views.</summary>
        public IEnumerable<string> ResetOnViewChange() => Start.Keys.Where(a =>
            LearnPath.IsPart(a) || Step.Simple?.Controls.Contains(a) != true || !Step.Advanced.Controls.Contains(a));

        /// <summary>All controls of the step were moved: the explanation appears.</summary>
        public bool Tried(bool simple) => Step.For(simple).Controls.All(moved.Contains);
    }
}
