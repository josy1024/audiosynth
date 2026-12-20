using System.Collections.Generic;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>CommandHistory knob-echo guard: a knob set in code echoes its value
/// back into Execute; that echo must not add undo entries or clear redo.</summary>
public class CommandHistoryTests
{
    private const string Cutoff = DefaultParameters.BassCutoff;

    /// <summary>The UI knob echoes every value it is given back into Execute (like
    /// knobCutoff_ValueChanged). That echo must not add entries or clear redo.</summary>
    private static (GrooveboxState State, CommandHistory History) EchoingHistory()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        CommandHistory? history = null;
        history = new CommandHistory(state, (address, value) =>
            history!.Execute(GrooveboxCommand.Set(address, value)));
        return (state, history);
    }

    /// <summary>from #28</summary>
    [Fact]
    public void UndoThenRedoRestoresValuesDespiteKnobEcho()
    {
        var (state, history) = EchoingHistory();
        var start = state.Get(Cutoff);
        history.Execute(GrooveboxCommand.Set(Cutoff, 1200, CommandSource.Preset));
        history.Execute(GrooveboxCommand.Set(Cutoff, 300, CommandSource.Preset));

        Assert.True(history.Undo());
        Assert.Equal(1200, state.Get(Cutoff));
        Assert.True(history.CanRedo); // echo did not clear redo
        Assert.True(history.Redo());
        Assert.Equal(300, state.Get(Cutoff));
        Assert.True(history.Undo());
        Assert.True(history.Undo());
        Assert.Equal(start, state.Get(Cutoff));
        Assert.False(history.CanUndo); // no extra entries from echoes
    }

    /// <summary>from #28</summary>
    [Fact]
    public void PreviewAddsNoUndoEntryDespiteKnobEcho()
    {
        var (state, history) = EchoingHistory();
        history.ApplyWithoutUndo(new Dictionary<string, double> { [Cutoff] = 900 });
        Assert.Equal(900, state.Get(Cutoff));
        Assert.False(history.CanUndo);
        Assert.False(history.IsApplying);
    }
}
