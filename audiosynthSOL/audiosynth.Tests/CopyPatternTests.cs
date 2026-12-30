using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>D137: copy Pattern A to B or B to A.</summary>
public sealed class CopyPatternTests
{
    private const SequencerPatternChoice A = SequencerPatternChoice.PatternA, B = SequencerPatternChoice.PatternB;

    private static SequencerStep[] Line(int note) => Enumerable.Range(0, 16)
        .Select(i => i % 3 == 0 ? new SequencerStep(true, note + i, 0.4f, accent: i % 2 == 0, slide: i % 2 == 1, octave: i % 2) : SequencerStep.Empty).ToArray();

    [Theory]
    [InlineData(A, B)]
    [InlineData(B, A)]
    public void The_other_pattern_becomes_an_exact_copy(SequencerPatternChoice from, SequencerPatternChoice to)
    {
        var seq = new MasterGrooveboxProvider(44100).Sequencer;
        seq.ImportPattern(from, Line(0));
        seq.ImportPattern(to, Line(5));
        seq.CurrentPatternChoice = A;

        seq.CopyPattern(from);

        Assert.Equal(Line(0), seq.ExportPattern(from));
        Assert.Equal(Line(0), seq.ExportPattern(to));
        Assert.Equal(A, seq.CurrentPatternChoice); // you stay where you are
    }

    [Fact]
    public void After_the_copy_both_patterns_change_on_their_own()
    {
        var seq = new MasterGrooveboxProvider(44100).Sequencer;
        seq.ImportPattern(A, Line(0));
        seq.CopyPattern(A);
        seq.CurrentPatternChoice = B;

        seq.SetStepSlide(0, true);

        Assert.True(seq.GetStep(B, 0).Slide);
        Assert.False(seq.GetStep(A, 0).Slide);
    }
}
