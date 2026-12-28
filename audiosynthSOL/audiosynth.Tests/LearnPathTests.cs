using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>The learning path (docs/specs/learn-path.md, stage 2): order, start values, "tried", places and keys.</summary>
public class LearnPathTests
{
    private static readonly ParameterRegistry Registry = DefaultParameters.CreateRegistry();

    private static LearnRun Run() => new(Registry, new Dictionary<string, double>
    {
        [DefaultParameters.Bpm] = 116,
        [DefaultParameters.MasterVolume] = 40,
        [DefaultParameters.BassVolume] = 60,
        [DefaultParameters.DrumsVolume] = 60,
        [DefaultParameters.ChordsVolume] = 40,
        [DefaultParameters.BassCutoff] = 1600,
        [DefaultParameters.BassResonance] = 2,
        [DefaultParameters.BassWobble] = 0,
        [DefaultParameters.BassWobbleRate] = 1,
        [DefaultParameters.DrumTune] = 0,
        [DefaultParameters.DrumsNatural] = StyleBarPanel.StyleNatural,
    });

    private static string RepoFile(params string[] parts)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "docs", "learning"))) dir = dir.Parent;
        return Path.Combine(new[] { dir!.FullName }.Concat(parts).ToArray());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void NextWalksEveryStepAndBackTheSameWay(bool simple)
    {
        var run = Run();
        var there = new List<LearnStep> { run.Step };
        Assert.False(run.CanGoBack);
        Assert.False(run.Back());
        while (run.Next(simple)) there.Add(run.Step);
        Assert.Equal(LearnPath.Learnings.Where(l => !simple || l.InSimple).SelectMany(l => l.Steps), there);
        Assert.True(run.IsLast(simple));

        var back = new List<LearnStep> { run.Step };
        while (run.Back()) back.Add(run.Step);
        there.Reverse();
        Assert.Equal(there, back);
    }

    [Fact]
    public void TheMenuStartsALearningAtItsFirstStep()
    {
        var run = Run();
        run.Next(simple: true);
        run.GoTo(LearnPath.Learnings[0]);
        Assert.Equal(1, run.StepNumber);
        Assert.Same(LearnPath.Learnings[0], run.Learning);
    }

    /// <summary>BPM goes from 60 to 200, so 10 % are 14 beats.</summary>
    [Theory]
    [InlineData(116, false)]
    [InlineData(129, false)]
    [InlineData(130, true)]
    [InlineData(103, false)]
    [InlineData(102, true)]
    public void TriedNeedsAClearMoveUpOrDown(double bpm, bool tried)
    {
        var run = Run();
        run.Moved(DefaultParameters.Bpm, bpm);
        Assert.Equal(tried, run.Tried(simple: true));
        Assert.Equal(tried, run.Tried(simple: false));
    }

    [Fact]
    public void AStepWithTwoControlsWantsBothAndForgetsTheStepBefore()
    {
        var run = Run();
        run.Moved(DefaultParameters.Bpm, 180);
        run.Next(simple: true);
        run.Next(simple: true);
        Assert.Equal(2, run.Step.For(true).Controls.Length);
        run.Moved(DefaultParameters.MasterVolume, 10);
        Assert.False(run.Tried(true)); // BPM was moved in step 1, not here
        run.Moved(DefaultParameters.Bpm, 180);
        run.Moved(DefaultParameters.Bpm, 116); // turned back: tried stays tried
        Assert.True(run.Tried(true));
    }

    [Fact]
    public void EveryStepHasTextsAndControlsInBothViews()
    {
        foreach (var step in LearnPath.Learnings.SelectMany(l => l.Steps))
            foreach (var view in new[] { step.Simple, step.Advanced }.OfType<LearnView>())
            {
                Assert.EndsWith("?", view.Question);
                Assert.False(string.IsNullOrWhiteSpace(view.Try));
                Assert.False(string.IsNullOrWhiteSpace(view.Why));
                Assert.NotEmpty(view.Controls);
                Assert.All(view.Controls, a => Assert.True(ParameterKnobs.KnobFields.ContainsKey(a) || a == DefaultParameters.BassWobbleRate, a));
            }
    }

    [Fact]
    public void SwitchingAPartOffCountsAsTried()
    {
        var run = Run();
        run.GoTo(LearnPath.Learnings[1]);
        run.SwitchedOff(DefaultParameters.DrumsVolume); // faded in this step
        Assert.False(run.Tried(true));
        run.SwitchedOff(DefaultParameters.BassVolume);
        Assert.True(run.Tried(true));
        Assert.True(run.Tried(false));
    }

    /// <summary>Taking turns: SIMPLE has two switches, ADVANCED has CHORDS too.</summary>
    [Fact]
    public void TakingTurnsWantsEveryPartOfItsView()
    {
        var run = Run();
        run.GoTo(LearnPath.Learnings[1]);
        run.Next(simple: true);
        run.Next(simple: true);
        run.SwitchedOff(DefaultParameters.BassVolume);
        run.SwitchedOff(DefaultParameters.DrumsVolume);
        Assert.True(run.Tried(true));
        Assert.False(run.Tried(false));
        run.SwitchedOff(DefaultParameters.ChordsVolume);
        Assert.True(run.Tried(false));
    }

    /// <summary>A turned RESONANCE or a bass at 0 % cannot be put back in SIMPLE, so it starts again there.</summary>
    [Fact]
    public void ChangingTheViewKeepsOnlyWhatBothViewsCanTurn()
    {
        var run = Run();
        Assert.DoesNotContain(DefaultParameters.Bpm, run.ResetOnViewChange());
        run.GoTo(LearnPath.Learnings[1]);
        Assert.Contains(DefaultParameters.BassVolume, run.ResetOnViewChange());
        Assert.Contains(DefaultParameters.ChordsVolume, run.ResetOnViewChange());
        run.GoTo(LearnPath.Learnings[2]);
        run.Next(simple: true);
        run.Next(simple: true);
        Assert.Contains(DefaultParameters.BassResonance, run.ResetOnViewChange());
        Assert.Contains(DefaultParameters.Bpm, run.ResetOnViewChange());
        Assert.DoesNotContain(DefaultParameters.BassCutoff, run.ResetOnViewChange());
    }

    [Fact]
    public void EveryControlHasAPlaceInSimpleOutsideTheCard()
    {
        foreach (var address in LearnPath.Learnings.SelectMany(l => l.Steps).SelectMany(s => s.Simple?.Controls ?? []).Distinct())
            Assert.False(SimplePanel.LearnCardBounds.IntersectsWith(SimplePanel.LearnControlBounds(address)), address);
        // The frame (6 px) around Music and Drums stays off the button between them.
        var bass = SimplePanel.TrackRowSlot(SimplePanel.TabSlot(SimpleTrack.Bass));
        Assert.False(bass.IntersectsWith(Rectangle.Inflate(SimplePanel.LearnControlBounds(DefaultParameters.BassVolume), 4, 0)));
        Assert.False(bass.IntersectsWith(Rectangle.Inflate(SimplePanel.LearnControlBounds(DefaultParameters.DrumsVolume), 4, 0)));
    }

    /// <summary>The drop needs both: the drums off and the filter moved.</summary>
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TheDropWantsTheDrumsAndTheFilter(bool simple)
    {
        var run = Run();
        run.GoTo(LearnPath.Learnings.Single(l => l.Title == "Build a drop"));
        run.Next(simple: true);
        run.Next(simple: true);
        Assert.Equal(simple, run.IsLast(simple)); // ADVANCED goes on (D131)
        run.SwitchedOff(DefaultParameters.DrumsVolume);
        Assert.False(run.Tried(simple));
        run.Moved(DefaultParameters.BassCutoff, 300);
        Assert.True(run.Tried(simple));
    }

    /// <summary>D97, D108 and D131: four learnings in both views, more only in ADVANCED, one to three steps each.</summary>
    [Fact]
    public void ThePathHasItsLearnings()
    {
        Assert.Equal(new[] { "Loud and fast", "Who is playing?", "Dark and bright", "Build a drop" },
            LearnPath.Learnings.Where(l => l.InSimple).Select(l => l.Title));
        Assert.Equal(new[] { "Make it wobble", "Thick and rough", "Near and far", "Funny drums" },
            LearnPath.Learnings.Skip(4).Select(l => l.Title));
        Assert.All(LearnPath.Learnings.Skip(4), l => Assert.All(l.Steps, s => Assert.Null(s.Simple)));
        Assert.All(LearnPath.Learnings, l => Assert.InRange(l.Steps.Length, 1, 3));
    }

    /// <summary>Someone in ADVANCED at the end of the drop who switches to SIMPLE is done there.</summary>
    [Fact]
    public void SimpleEndsAfterTheDropAndAdvancedGoesOn()
    {
        var run = Run();
        run.GoTo(LearnPath.Learnings.Single(l => l.Title == "Build a drop"));
        while (run.StepNumber < 3) run.Next(simple: false);
        Assert.False(run.Next(simple: true));
        Assert.Equal("Build a drop", run.Learning.Title);
        Assert.True(run.Next(simple: false));
        Assert.Equal("Make it wobble", run.Learning.Title);
        Assert.True(run.Back());
        Assert.Equal("Build a drop", run.Learning.Title);
    }

    /// <summary>One click on the speed counts, in both directions; the knob has to move too.</summary>
    [Theory]
    [InlineData(0)]
    [InlineData(2)]
    public void AClickOnTheWobbleSpeedCounts(int rate)
    {
        var run = Run();
        run.GoTo(LearnPath.Learnings.Single(l => l.Title == "Make it wobble"));
        run.Next(simple: false);
        run.Moved(DefaultParameters.BassWobbleRate, 1); // the start value, set by the app itself
        run.Moved(DefaultParameters.BassWobble, 60);
        Assert.False(run.Tried(false));
        run.Moved(DefaultParameters.BassWobbleRate, rate);
        Assert.True(run.Tried(false));
    }

    [Fact]
    public void EveryLearningHasItsPage()
    {
        foreach (var learning in LearnPath.Learnings)
            Assert.True(File.Exists(RepoFile("docs", "learning", learning.Page)), learning.Page);
    }

    /// <summary>The path starts at 116 BPM, so there is room to both sides on the slider.</summary>
    [Fact]
    public void ThePracticeSoundIsDiscoFunkAndPlaysEverything()
    {
        var recipe = RecipeLibrary.LoadDefault().Entries.Single(e => e.Id == LearnPath.SoundId).Recipe;
        Assert.Equal(116, recipe.Music!.Bpm);
        Assert.NotNull(recipe.Lanes!.Bass);
        Assert.NotNull(recipe.Lanes.Drums);
        Assert.True(StyleBarPanel.StyleWantsChords(recipe));
        Assert.Null(RecipeImport.FullState(recipe));
    }

    /// <summary>D135: the practice sound leaves room to turn the knobs clearly, also NATURAL down to 0.</summary>
    [Fact]
    public void TheDrumKnobsCount()
    {
        var run = Run();
        run.GoTo(LearnPath.Learnings.Single(l => l.Title == "Funny drums"));
        run.Moved(DefaultParameters.DrumTune, 2); // 2 of 24 semitones: not clear yet
        Assert.False(run.Tried(false));
        run.Moved(DefaultParameters.DrumTune, 3);
        Assert.True(run.Tried(false));
        run.Next(simple: false);
        run.Next(simple: false);
        run.Moved(DefaultParameters.DrumsNatural, 0);
        Assert.True(run.Tried(false));
        Assert.True(run.IsLast(false));
    }

    /// <summary>D134: only the wobble brings its own sound; long, dark bass notes make it easy to hear.</summary>
    [Fact]
    public void MakeItWobblePlaysDownhill()
    {
        Assert.All(LearnPath.Learnings.Where(l => l.Title != "Make it wobble"), l => Assert.Equal(LearnPath.SoundId, l.SoundId));
        var wobble = LearnPath.Learnings.Single(l => l.Title == "Make it wobble");
        Assert.Equal("downhill", wobble.SoundId);
        var recipe = RecipeLibrary.LoadDefault().Entries.Single(e => e.Id == wobble.SoundId).Recipe;
        Assert.NotNull(recipe.Lanes!.Bass);
        Assert.Null(RecipeImport.FullState(recipe));
    }

    /// <summary>The next learning brings another sound: its values are the start, and loading it counts as nothing tried.</summary>
    [Fact]
    public void AnotherSoundBringsItsOwnStartValues()
    {
        var run = Run();
        run.GoTo(LearnPath.Learnings.Single(l => l.Title == "Make it wobble"));
        while (run.StepNumber < 3) run.Next(simple: false);
        var start = run.Start.ToDictionary(p => p.Key, p => p.Value);
        start[DefaultParameters.BassCutoff] = 300;
        run.Moved(DefaultParameters.BassCutoff, 300); // the window loads the sound
        run.UseSound(start);
        run.Moved(DefaultParameters.BassWobble, 60);
        Assert.False(run.Tried(false));
        run.Moved(DefaultParameters.BassCutoff, 1600); // the start value of the sound before
        Assert.True(run.Tried(false));
    }

    [Fact]
    public void TheCardInSimpleCoversNoPlayButtonAndNoSlider()
    {
        var card = SimplePanel.LearnCardBounds;
        Assert.False(card.IntersectsWith(new Rectangle(40, 12, 130, 84))); // Play
        foreach (var slider in new[] { "tempo", "sound", "volume", "effect" })
            Assert.False(card.IntersectsWith(SimplePanel.SliderRow(slider)), slider);
        // It lies on the steps and leaves the buttons right of them alone.
        Assert.True(card.Right < SimplePanel.MicLoopBounds.X);
    }

    [Fact]
    public void ASliderRowHoldsTheWholeSliderAndNotItsNeighbour()
    {
        foreach (var slider in new[] { "tempo", "volume" })
        {
            var (label, left, track, right) = SimplePanel.SliderLayout(slider);
            var row = SimplePanel.SliderRow(slider);
            Assert.True(row.Contains(label) && row.Contains(left) && row.Contains(track));
            Assert.True(row.Contains(new Rectangle(right, new Size(SimplePanel.SliderPictureSize, SimplePanel.SliderPictureSize))));
        }
        Assert.False(SimplePanel.SliderRow("tempo").IntersectsWith(SimplePanel.SliderRow("volume")));
        Assert.False(SimplePanel.SliderRow("tempo").IntersectsWith(SimplePanel.SliderRow("sound")));
    }

    [Theory]
    [InlineData(Keys.F1, false, false, "Pass")]
    [InlineData(Keys.F2, false, false, "Pass")]
    [InlineData(Keys.F3, false, false, "Pass")]
    [InlineData(Keys.Escape, false, false, "Close")]
    [InlineData(Keys.Control | Keys.Z, false, false, "Reset")]
    [InlineData(Keys.Control | Keys.Z, true, false, "Reset")]   // Z is a piano key in one layout
    [InlineData(Keys.Control | Keys.Y, false, false, "Block")]
    [InlineData(Keys.D, true, false, "Pass")]
    [InlineData(Keys.D1, false, false, "Block")]                // loop
    [InlineData(Keys.D3, false, false, "Block")]                // drum REC
    [InlineData(Keys.Space, false, false, "Block")]
    [InlineData(Keys.OemMinus, false, false, "Block")]          // octave
    [InlineData(Keys.Tab, false, false, "Block")]               // waveform
    [InlineData(Keys.Left, false, true, "Pass")]                // a slider of the step
    [InlineData(Keys.Left, false, false, "Block")]
    [InlineData(Keys.Alt | Keys.F4, false, false, "Pass")]
    public void OnlyHarmlessKeysWorkWhileACardIsOpen(Keys key, bool piano, bool onSlider, string expected) =>
        Assert.Equal(expected, KeyPlayerForm.LearnKeyFor(key, piano, onSlider).ToString());
}
