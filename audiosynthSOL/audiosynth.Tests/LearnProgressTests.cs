using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>D138: what is done on the learning path, its file, the overview and the tip at the start.</summary>
public sealed class LearnProgressTests : IDisposable
{
    private readonly string dir = Path.Combine(Path.GetTempPath(), "audiosynth-learn-" + Guid.NewGuid().ToString("N"));
    private string ProgressFile => Path.Combine(dir, "learning.json");
    private static LearnPlace First => new(LearnPath.Learnings[0], 1);
    private static LearnPlace Second => new(LearnPath.Learnings[0], 2);

    public LearnProgressTests() => Directory.CreateDirectory(dir);

    public void Dispose()
    {
        try { Directory.Delete(dir, true); } catch (IOException) { }
    }

    [Fact]
    public void WithoutAFileNothingIsDoneAndNothingIsWritten()
    {
        var progress = LearnProgress.Load(Path.Combine(dir, "new", "learning.json"));
        Assert.Equal((0, 12), progress.Count(simple: true));
        Assert.Equal((0, 24), progress.Count(simple: false));
        Assert.Equal(First, progress.NextOpen(simple: true));
        Assert.True(progress.TipAtStart);
        Assert.False(Directory.Exists(Path.Combine(dir, "new")));
    }

    [Fact]
    public void MarksAndTheTipSurviveARestart()
    {
        var progress = LearnProgress.Load(Path.Combine(dir, "new", "learning.json")); // the folder is made too
        progress.Mark(First, true);
        progress.Mark(Second, true);
        progress.Mark(First, false); // taken back
        progress.SetTipAtStart(false);

        var again = LearnProgress.Load(Path.Combine(dir, "new", "learning.json"));
        Assert.False(again.IsDone(First));
        Assert.True(again.IsDone(Second));
        Assert.False(again.TipAtStart);
        Assert.Equal((1, 3), again.Count(LearnPath.Learnings[0]));
    }

    /// <summary>The names in the file must stay: a renamed page would lose the marks of everybody.</summary>
    [Fact]
    public void TheFileNamesAStepByItsPage()
    {
        LearnProgress.Load(ProgressFile).Mark(Second, true);
        Assert.Contains("\"first-loud-and-fast/2\"", File.ReadAllText(ProgressFile));
        var keys = LearnProgress.Places(simple: false).Select(p => p.Key).ToList();
        Assert.Equal(keys.Count, keys.Distinct().Count());
    }

    [Fact]
    public void ABrokenFileFallsBackToTheBackup()
    {
        var progress = LearnProgress.Load(ProgressFile);
        progress.Mark(First, true);
        progress.Mark(Second, true); // the file before it is learning.bak now
        File.WriteAllText(ProgressFile, "{ half a fi");

        var again = LearnProgress.Load(ProgressFile);
        Assert.True(again.IsDone(First));
        Assert.False(again.IsDone(Second));
        again.Mark(Second, true);
        Assert.Equal(2, LearnProgress.Load(ProgressFile).Count(simple: true).Done);
    }

    [Theory]
    [InlineData("")]
    [InlineData("null")]
    [InlineData("[1, 2]")]
    [InlineData("{ \"done\": 5, \"tipAtStart\": \"maybe\" }")]
    [InlineData("{ \"done\": [null, 7, {}] }")]
    public void StrangeContentMeansNothingDone(string json)
    {
        File.WriteAllText(ProgressFile, json);
        var progress = LearnProgress.Load(ProgressFile);
        Assert.Equal(0, progress.Count(simple: false).Done);
        Assert.True(progress.TipAtStart);
    }

    /// <summary>A newer version may know more steps; an older one must not throw their marks away.</summary>
    [Fact]
    public void MarksOfUnknownStepsStayInTheFile()
    {
        File.WriteAllText(ProgressFile, "{ \"learningVersion\": 1, \"done\": [\"first-swing/1\"] }");
        var progress = LearnProgress.Load(ProgressFile);
        Assert.Equal(0, progress.Count(simple: false).Done);
        progress.Mark(First, true);
        Assert.Contains("first-swing/1", File.ReadAllText(ProgressFile));
    }

    /// <summary>Locked at the start (backup, virus scanner): the marks in it are still there after the next save.</summary>
    [Fact]
    public void ALockedFileIsNeverWrittenOverUnseen()
    {
        var before = LearnProgress.Load(ProgressFile);
        before.Mark(First, true);
        before.SetTipAtStart(false);
        LearnProgress progress;
        using (new FileStream(ProgressFile, FileMode.Open, FileAccess.Read, FileShare.None))
        {
            progress = LearnProgress.Load(ProgressFile);
            Assert.ThrowsAny<IOException>(() => progress.Mark(Second, true));
            Assert.True(progress.IsDone(Second)); // stays for this run
        }
        progress.Mark(new LearnPlace(LearnPath.Learnings[0], 3), true);
        var again = LearnProgress.Load(ProgressFile);
        Assert.Equal((3, 3), again.Count(LearnPath.Learnings[0]));
        Assert.False(again.TipAtStart); // nobody touched it in the meantime
    }

    [Fact]
    public void ALearningGoesOnAtItsFirstOpenStep()
    {
        var progress = LearnProgress.Load(ProgressFile);
        progress.Mark(First, true);
        Assert.Equal(Second, progress.StartOf(LearnPath.Learnings[0]));
        Assert.Equal(Second, progress.NextOpen(simple: true));
        foreach (var place in LearnProgress.Places(simple: true)) progress.Mark(place, true);
        Assert.Equal(First, progress.StartOf(LearnPath.Learnings[0])); // all done: from the start again
        Assert.Null(progress.NextOpen(simple: true));
        Assert.Equal("Make it wobble", progress.NextOpen(simple: false)!.Learning.Title); // ADVANCED has more (D131)
    }

    [Fact]
    public void ThePathJumpsToAStepAndKnowsItsPlace()
    {
        var run = new LearnRun(DefaultParameters.CreateRegistry(), new Dictionary<string, double>());
        run.GoTo(LearnPath.Learnings[1], 3);
        Assert.Equal(new LearnPlace(LearnPath.Learnings[1], 3), run.Place);
        run.GoTo(LearnPath.Learnings[1], 99);
        Assert.Equal(3, run.StepNumber);
        run.GoTo(LearnPath.Learnings[0]);
        Assert.Equal(First, run.Place);
    }

    [Fact]
    public void TheMenuSaysHowFarALearningIs()
    {
        Assert.Equal("Loud and fast", UiText.LearnMenuEntry("Loud and fast", (0, 3)));
        Assert.Equal("Loud and fast  (1 of 3)", UiText.LearnMenuEntry("Loud and fast", (1, 3)));
        Assert.Equal("Loud and fast  ✓", UiText.LearnMenuEntry("Loud and fast", (3, 3)));
    }

    // ---------------- overview and tip ----------------

    [Theory]
    [InlineData(true, 12)]
    [InlineData(false, 24)]
    public void TheOverviewShowsEveryStepOfTheViewAndSavesATick(bool simple, int steps)
    {
        var progress = LearnProgress.Load(ProgressFile);
        using var window = new LearnPathWindow(progress, simple, change => change());
        var ticks = window.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<CheckBox>()).ToList();
        Assert.Equal(steps, ticks.Count);
        Assert.All(ticks, t => Assert.False(t.Checked));
        ticks[0].Checked = true;
        Assert.True(LearnProgress.Load(ProgressFile).IsDone(First));
        Assert.Contains(window.Controls.OfType<Label>(), l => l.Text == $"1 of {steps} steps done");
        ticks[0].Checked = false;
        Assert.False(LearnProgress.Load(ProgressFile).IsDone(First));
        Assert.True(window.Height <= UiScaler.Px(752), $"{window.Height} px");
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void TextsOfTheOverviewFit(bool simple)
    {
        using var window = new LearnPathWindow(LearnProgress.Load(ProgressFile), simple, change => change());
        AssertTextsFit(window);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(23)]
    public void TextsOfTheTipFit(int done)
    {
        using var tip = new LearnTip();
        tip.Ask((done, 24));
        AssertTextsFit(tip);
    }

    /// <summary>Under ? Help, over the visualizers in ADVANCED; in SIMPLE only over the style card.</summary>
    [Fact]
    public void TheTipCoversNoControlThatIsNeeded()
    {
        var inSimple = LearnTip.Place with { Y = LearnTip.Place.Y - 58 };
        Assert.False(inSimple.IntersectsWith(new Rectangle(40, 12, 130, 84))); // Play
        foreach (var bounds in new[] { SimplePanel.KitBounds, SimplePanel.VoiceBounds, SimplePanel.KaraokeBounds, SimplePanel.LearnCardBounds })
            Assert.False(inSimple.IntersectsWith(bounds), bounds.ToString());
        Assert.True(LearnTip.Place.Top >= 54 && LearnTip.Place.Bottom <= 164); // top bar, and the place of the preview card
    }

    private static void AssertTextsFit(Control parent)
    {
        foreach (Control c in parent.Controls)
        {
            Assert.True(new Rectangle(Point.Empty, parent.ClientSize).Contains(c.Bounds), $"{c.Text}: {c.Bounds} in {parent.ClientSize}");
            AssertTextsFit(c);
            if (c.Text.Length == 0) continue;
            int room = c.Width - (c is CheckBox ? 20 : 0);
            var need = TextRenderer.MeasureText(c.Text, c.Font, new Size(room, int.MaxValue), TextFormatFlags.WordBreak);
            Assert.True(need.Width <= room && need.Height <= c.Height, $"\"{c.Text}\" needs {need}, has {room} × {c.Height}");
        }
    }
}
