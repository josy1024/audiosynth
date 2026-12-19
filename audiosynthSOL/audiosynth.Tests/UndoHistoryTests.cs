using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#46 / ui-cleanup D24: one undo for every change, whole-state steps.</summary>
public sealed class UndoHistoryTests
{
    private static readonly DateTime T0 = new(2026, 12, 19, 20, 0, 0);
    private static DateTime At(double seconds) => T0.AddSeconds(seconds);

    private static string S(int cutoff, int bpm = 125) => $"{{\"Cutoff\":{cutoff},\"Bpm\":{bpm}}}";

    private static UndoHistory Started(string start)
    {
        var h = new UndoHistory();
        h.Observe(start, T0, suspended: false);
        return h;
    }

    [Fact]
    public void The_start_state_is_no_step()
    {
        var h = Started(S(100));
        Assert.False(h.Observe(S(100), At(5), false));
        Assert.False(h.CanUndo);
    }

    [Fact]
    public void One_knob_drag_is_one_step()
    {
        var h = Started(S(100));
        for (int i = 1; i <= 10; i++) Assert.False(h.Observe(S(100 + i * 10), At(i * 0.1), false));
        Assert.True(h.Observe(S(200), At(1.7), false)); // quiet for 0.6 s
        Assert.Single(h.Steps);

        var r = h.Undo(S(200), At(2));
        Assert.Equal(S(100), r!.Snapshot);
        Assert.False(h.CanUndo);
    }

    [Fact]
    public void Redo_brings_the_change_back_and_a_new_change_drops_redo()
    {
        var h = Started(S(100));
        h.Observe(S(200), At(1), false);
        h.Observe(S(200), At(2), false);
        h.Undo(S(200), At(3));
        Assert.True(h.CanRedo);
        Assert.Equal(S(200), h.Redo(S(100), At(4))!.Snapshot);

        h.Undo(S(200), At(5));
        h.Observe(S(150), At(6), false);
        h.Observe(S(150), At(7), false);
        Assert.False(h.CanRedo);
    }

    [Fact]
    public void Undo_right_after_a_change_takes_that_change_back()
    {
        var h = Started(S(100));
        h.Observe(S(130), At(0.2), false); // not settled yet
        var r = h.Undo(S(130), At(0.3));
        Assert.Equal(S(100), r!.Snapshot);
        Assert.True(h.CanRedo);
    }

    [Fact]
    public void Suspended_changes_become_one_step_with_the_label_when_resumed()
    {
        var h = Started(S(100));
        h.SetNextLabel("Style: Disco");
        Assert.False(h.Observe(S(300, 120), At(1), suspended: true));   // preview
        Assert.False(h.Observe(S(310, 120), At(5), suspended: true));
        Assert.False(h.Observe(S(310, 120), At(6), suspended: false));  // just resumed: settle first
        Assert.True(h.Observe(S(310, 120), At(6.7), suspended: false));
        Assert.Equal("Style: Disco", h.Steps[0].Label);
        Assert.Equal(S(100), h.Undo(S(310, 120), At(7))!.Snapshot);
    }

    [Fact]
    public void A_preview_that_is_taken_back_leaves_no_step()
    {
        var h = Started(S(100));
        h.SetNextLabel("Style: Disco");
        h.Observe(S(300), At(1), suspended: true);
        h.Observe(S(100), At(2), suspended: false); // Back
        Assert.False(h.Observe(S(100), At(5), false));
        Assert.False(h.CanUndo);
    }

    [Fact]
    public void An_action_step_runs_on_undo_and_cannot_be_redone()
    {
        var h = Started(S(100));
        int undone = 0;
        h.RecordAction("Mic loop pass", () => undone++, At(1));
        Assert.Equal("Mic loop pass", h.Steps[0].Label);

        var r = h.Undo(S(100), At(2));
        Assert.Null(r!.Snapshot);
        Assert.Equal(1, undone);
        Assert.False(h.CanRedo);
    }

    [Fact]
    public void At_most_100_steps_are_kept()
    {
        var h = Started(S(0));
        for (int i = 1; i <= 120; i++)
        {
            h.Observe(S(i), At(i), false);
            h.Observe(S(i), At(i + 0.7), false);
        }
        Assert.Equal(UndoHistory.MaxSteps, h.Steps.Count);
        Assert.Equal(S(119), h.Undo(S(120), At(200))!.Snapshot);
    }

    [Fact]
    public void Undo_to_a_step_in_the_list_goes_back_several_steps()
    {
        var h = Started(S(1));
        for (int i = 2; i <= 4; i++) { h.Observe(S(i), At(i), false); h.Observe(S(i), At(i + 0.7), false); }
        var r = h.UndoSteps(3, S(4), At(10));
        Assert.Equal(S(1), r!.Snapshot);
        Assert.Equal(3, h.RedoCount);
    }

    [Fact]
    public void After_applying_a_step_the_normalised_state_is_no_new_step()
    {
        var h = Started(S(100));
        h.Observe(S(200), At(1), false);
        h.Observe(S(200), At(2), false);
        h.Undo(S(200), At(3));
        h.AdoptCurrent("{\"Cutoff\":100,\"Bpm\":125,\"Extra\":0}"); // what the UI reads back
        Assert.False(h.Observe("{\"Cutoff\":100,\"Bpm\":125,\"Extra\":0}", At(9), false));
        Assert.True(h.CanRedo);
    }

    [Theory]
    [InlineData("{\"Cutoff\":1}", "{\"Cutoff\":2}", "Cutoff")]
    [InlineData("{\"PatternANotes\":[1],\"PatternAGates\":[1]}", "{\"PatternANotes\":[2],\"PatternAGates\":[2]}", "Pattern A")]
    [InlineData("{\"Bpm\":120,\"Swing\":50,\"DrumGridFlat\":[true]}", "{\"Bpm\":121,\"Swing\":55,\"DrumGridFlat\":[false]}", "Tempo, Swing +1")]
    [InlineData("{\"Sub1Mix\":1}", "{\"Sub1Mix\":2}", "Sub 1 mix")]
    public void Steps_are_named_after_what_changed(string before, string after, string label)
    {
        Assert.Equal(label, UndoHistory.Describe(before, after));
    }
}
