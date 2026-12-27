using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>D132: Surprise in ADVANCED varies only the selected pattern, starting from that pattern itself.</summary>
public sealed class SurprisePatternTests
{
    private const SequencerPatternChoice A = SequencerPatternChoice.PatternA, B = SequencerPatternChoice.PatternB;
    private static readonly IReadOnlyList<int> Minor = RecipeLoader.ScaleDegrees("minor");

    private static SequencerStep[] Line(params int[] notes) =>
        Enumerable.Range(0, 16).Select(i => i % 2 == 0 ? new SequencerStep(true, notes[i / 2 % notes.Length]) : SequencerStep.Empty).ToArray();

    private static int Changed(SequencerStep[] a, SequencerStep[] b) => Enumerable.Range(0, 16).Count(i => !a[i].Equals(b[i]));

    [Theory]
    [InlineData(A, B)]
    [InlineData(B, A)]
    public void Only_the_selected_pattern_changes(SequencerPatternChoice selected, SequencerPatternChoice other)
    {
        var seq = new MasterGrooveboxProvider(44100).Sequencer;
        seq.ImportPattern(A, Line(0, 3));
        seq.ImportPattern(B, Line(7, 5));
        seq.CurrentPatternChoice = selected;
        var (before, untouched) = (seq.ExportPattern(selected), seq.ExportPattern(other));

        new SurprisePattern(new Random(1)).Apply(seq, Minor);

        Assert.InRange(Changed(before, seq.ExportPattern(selected)), 1, 4);
        Assert.Equal(untouched, seq.ExportPattern(other));
    }

    [Fact]
    public void Many_clicks_never_drift_away_from_the_pattern()
    {
        var seq = new MasterGrooveboxProvider(44100).Sequencer;
        var own = Line(0, 3, 7);
        seq.ImportPattern(A, own);
        var surprise = new SurprisePattern(new Random(2));
        for (int click = 0; click < 50; click++)
        {
            surprise.Apply(seq, Minor);
            Assert.InRange(Changed(own, seq.ExportPattern(A)), 1, 4);
        }
    }

    [Fact]
    public void Each_pattern_keeps_its_own_start_when_you_switch_back_and_forth()
    {
        var seq = new MasterGrooveboxProvider(44100).Sequencer;
        var (lineA, lineB) = (Line(0, 3), Line(12, 10));
        seq.ImportPattern(A, lineA);
        seq.ImportPattern(B, lineB);
        var surprise = new SurprisePattern(new Random(3));
        for (int click = 0; click < 40; click++)
        {
            seq.CurrentPatternChoice = click % 2 == 0 ? A : B;
            surprise.Apply(seq, Minor);
        }
        Assert.InRange(Changed(lineA, seq.ExportPattern(A)), 1, 4);
        Assert.InRange(Changed(lineB, seq.ExportPattern(B)), 1, 4);
    }

    /// <summary>A note set by hand, another style or an undo: from there on that is the pattern.</summary>
    [Fact]
    public void An_edit_becomes_the_new_start()
    {
        var seq = new MasterGrooveboxProvider(44100).Sequencer;
        seq.ImportPattern(A, Line(0));
        var surprise = new SurprisePattern(new Random(4));
        surprise.Apply(seq, Minor);
        var other = Line(5, 8, 10);
        seq.ImportPattern(A, other);
        for (int click = 0; click < 10; click++) surprise.Apply(seq, Minor);
        Assert.InRange(Changed(other, seq.ExportPattern(A)), 1, 4);
    }

    [Fact]
    public void New_notes_stay_in_the_scale()
    {
        var pentatonic = RecipeLoader.ScaleDegrees("majorPentatonic");
        for (int seed = 0; seed < 100; seed++)
        {
            var seq = new MasterGrooveboxProvider(44100).Sequencer;
            seq.ImportPattern(A, Line(0, 4, 7));
            new SurprisePattern(new Random(seed)).Apply(seq, pentatonic);
            Assert.All(seq.ExportPattern(A).Where(s => s.Active), s => Assert.Contains(s.NoteOffset % 12, pentatonic));
        }
    }
}
