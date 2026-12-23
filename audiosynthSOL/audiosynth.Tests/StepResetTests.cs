using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Long press on the lane buttons (D93).</summary>
public class StepResetTests
{
    private static SequencerStep[] Bass() =>
        Enumerable.Range(0, 16).Select(i => new SequencerStep(true, 5, 0.3f, accent: true, slide: true, octave: 1)).ToArray();

    [Theory]
    [InlineData(StepLane.Note)]
    [InlineData(StepLane.Gate)]
    [InlineData(StepLane.Accent)]
    [InlineData(StepLane.Slide)]
    [InlineData(StepLane.Octave)]
    public void A_bass_lane_is_reset_on_all_steps_and_the_others_stay(StepLane lane)
    {
        var before = Bass();
        foreach (var s in StepReset.Lane(before, lane))
        {
            Assert.Equal(lane != StepLane.Note, s.Active);
            Assert.Equal(lane == StepLane.Note ? 0 : 5, s.NoteOffset);
            Assert.Equal(lane == StepLane.Gate ? SequencerStep.Empty.GateLength : 0.3f, s.GateLength);
            Assert.Equal(lane != StepLane.Accent, s.Accent);
            Assert.Equal(lane != StepLane.Slide, s.Slide);
            Assert.Equal(lane == StepLane.Octave ? 0 : 1, s.Octave);
        }
        Assert.True(before[0].Active); // works on a copy
    }

    [Fact]
    public void High_lanes_reset_and_note_empties_the_line()
    {
        var line = new HighStep[16];
        line[3] = new HighStep(true, 43, 0.2f, 1f); // root + 7, three octaves up
        line[5] = new HighStep(true, -5, 0.2f, 1f); // root + 7, below the root
        Assert.Null(StepReset.Lane(line, StepLane.Note));
        Assert.Equal(new HighStep(true, 43, HighLineEdit.DefaultGate, 1f), StepReset.Lane(line, StepLane.Gate)![3]);
        Assert.Equal(new HighStep(true, 43, 0.2f, HighLineEdit.NormalVelocity), StepReset.Lane(line, StepLane.Accent)![3]);
        Assert.Equal(31, StepReset.Lane(line, StepLane.Octave)![3].NoteOffset);
        Assert.Equal(31, StepReset.Lane(line, StepLane.Octave)![5].NoteOffset);
        Assert.Equal(line, StepReset.Lane(line, StepLane.Slide));
        Assert.False(StepReset.Lane(line, StepLane.Gate)![0].Active);
        Assert.Null(StepReset.Lane((HighStep[]?)null, StepLane.Gate));
    }
}
