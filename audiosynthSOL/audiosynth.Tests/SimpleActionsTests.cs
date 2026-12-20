using System;
using System.Linq;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#113: SIMPLE Reset Drums + Clear All. Window-free logic in SimplePanel;
/// undo is the whole-state snapshot history (D24), one labelled step each.</summary>
public sealed class SimpleActionsTests
{
    private static (StepSequencer bass, DrumMachine drums, VoxVoice high) Filled()
    {
        var bass = new StepSequencer(new MonoBassVoice(44100), 44100);
        bass.SetStep(SequencerPatternChoice.PatternA, 0, new SequencerStep(true, 0));
        bass.SetStep(SequencerPatternChoice.PatternA, 4, new SequencerStep(true, 7, accent: true));
        bass.SetStep(SequencerPatternChoice.PatternB, 8, new SequencerStep(true, 3));
        var drums = new DrumMachine { Pattern = DrumPatternType.House };
        drums.SetOpenHat(2, true);
        var high = new VoxVoice(44100);
        var line = new HighStep[VoxVoice.StepCount];
        line[0] = new HighStep(true, 24, 0.8f, 0.8f);
        line[8] = new HighStep(true, 27, 0.8f, 1.0f);
        high.Line = line;
        return (bass, drums, high);
    }

    [Fact]
    public void Reset_drums_empties_only_the_drums()
    {
        var (bass, drums, high) = Filled();
        Assert.Contains(true, drums.ExportGridFlat());

        SimplePanel.ResetDrums(drums);

        Assert.DoesNotContain(true, drums.ExportGridFlat());
        Assert.DoesNotContain(true, drums.ExportOpenHats());
        Assert.Equal(DrumPatternType.Custom, drums.Pattern);
        // bass A+B and HIGH untouched
        Assert.True(bass.GetStep(SequencerPatternChoice.PatternA, 0).Active);
        Assert.True(bass.GetStep(SequencerPatternChoice.PatternA, 4).Accent);
        Assert.True(bass.GetStep(SequencerPatternChoice.PatternB, 8).Active);
        Assert.NotNull(high.Line);
        Assert.True(high.Line![0].Active);
    }

    [Fact]
    public void Clear_all_empties_bass_high_and_drums()
    {
        var (bass, drums, high) = Filled();

        SimplePanel.ClearAll(bass, drums, high);

        foreach (var choice in new[] { SequencerPatternChoice.PatternA, SequencerPatternChoice.PatternB })
            Assert.All(bass.ExportPattern(choice), s => Assert.False(s.Active));
        Assert.DoesNotContain(true, drums.ExportGridFlat());
        Assert.DoesNotContain(true, drums.ExportOpenHats());
        Assert.Null(high.Line);
    }

    [Fact]
    public void Clear_all_keeps_the_high_settings()
    {
        var (bass, drums, high) = Filled();
        var settings = high.Settings with { Harmony = VoxHarmony.Fifth };
        high.Settings = settings;

        SimplePanel.ClearAll(bass, drums, high);

        Assert.Equal(settings, high.Settings); // knobs/settings are not patterns
    }

    [Theory]
    [InlineData("Reset drums")]
    [InlineData("Clear all")]
    public void Clearing_is_one_labelled_undo_step(string label)
    {
        // The form feeds preset-JSON snapshots to UndoHistory (D24); a clear changes
        // the snapshot once, so it settles into exactly one step with its label,
        // and undo hands back the exact before-snapshot.
        var history = new UndoHistory();
        var t0 = new DateTime(2026, 12, 20, 14, 48, 0);
        Assert.False(history.Observe("{\"DrumGridFlat\":[true]}", t0, suspended: false));

        history.SetNextLabel(label);
        history.Observe("{\"DrumGridFlat\":[false]}", t0.AddMilliseconds(200), suspended: false);
        Assert.True(history.Observe("{\"DrumGridFlat\":[false]}",
            t0.AddMilliseconds(200) + UndoHistory.SettleTime, suspended: false));

        Assert.Single(history.Steps);
        Assert.Equal(label, history.Steps[0].Label);
        var undo = history.Undo("{\"DrumGridFlat\":[false]}", t0.AddSeconds(5));
        Assert.NotNull(undo);
        Assert.Equal("{\"DrumGridFlat\":[true]}", undo!.Snapshot);
        Assert.Equal(label, undo.Label);
        Assert.False(history.CanUndo);
    }

    [Fact]
    public void Action_buttons_sit_right_of_the_grid_away_from_play()
    {
        int gridRight = SimplePanel.StepLocation(7).X + SimplePanel.StepSize;
        foreach (var location in new[] { SimplePanel.ResetDrumsLocation, SimplePanel.ClearAllLocation })
        {
            Assert.True(location.X >= gridRight, "right of the big grid");
            Assert.True(location.X + SimplePanel.ActionSize.Width <= 1210, "inside the window");
            Assert.True(location.Y + SimplePanel.ActionSize.Height <= 576, "inside the SIMPLE panel");
        }
        Assert.True(SimplePanel.ClearAllLocation.Y >=
            SimplePanel.ResetDrumsLocation.Y + SimplePanel.ActionSize.Height, "stacked, no overlap");
    }
}
