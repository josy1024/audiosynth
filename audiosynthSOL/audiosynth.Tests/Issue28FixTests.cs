using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#28 rest + #33 regressions: undo echo guard, never overwrite own recipes,
/// own recipes don't cap MASTER, Einfach log slider, click flash must not crash startup.</summary>
public class Issue28FixTests : IDisposable
{
    private const string Cutoff = DefaultParameters.BassCutoff;
    private readonly string own = Path.Combine(Path.GetTempPath(), "audiosynth-28-" + Guid.NewGuid());
    public void Dispose() { if (Directory.Exists(own)) Directory.Delete(own, true); }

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

    [Fact]
    public void PreviewAddsNoUndoEntryDespiteKnobEcho()
    {
        var (state, history) = EchoingHistory();
        history.ApplyWithoutUndo(new Dictionary<string, double> { [Cutoff] = 900 });
        Assert.Equal(900, state.Get(Cutoff));
        Assert.False(history.CanUndo);
        Assert.False(history.IsApplying);
    }

    [Fact]
    public void SavingTheSameTitleTwiceKeepsBothRecipes()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var first = RecipeImport.SaveOwn("Mein Loop", "eins", state, own);
        var second = RecipeImport.SaveOwn("Mein Loop", "zwei", state, own);
        var third = RecipeImport.SaveOwn("Mein Loop", "drei", state, own);

        Assert.True(second.Success, string.Join("; ", second.Errors));
        Assert.Equal("mein-loop", first.Recipe!.Id);
        Assert.Equal("mein-loop-2", second.Recipe!.Id);
        Assert.Equal("Mein Loop 2", second.Recipe.Title);
        Assert.Equal("mein-loop-3", third.Recipe!.Id);
        Assert.Contains(second.Warnings, w => w.Contains(UiText.AlreadyExistedMarker));
        Assert.Equal(3, Directory.GetFiles(own, "*.json").Length);
        Assert.Contains("eins", File.ReadAllText(first.FilePath!));
    }

    [Fact]
    public void ImportWithTheIdOfAShippedStyleGetsANumber()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var result = RecipeImport.SaveOwn("Classic Acid", "meins", state, own,
            takenIds: new[] { "classic-acid" });
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Equal("classic-acid-2", result.Recipe!.Id);
        Assert.False(File.Exists(Path.Combine(own, "classic-acid.json")));
    }

    [Fact]
    public void FreeIdStaysWithinTheIdLimit()
    {
        var longId = new string('a', 64);
        var (id, n) = RecipeImport.FreeId(longId, candidate => candidate == longId);
        Assert.Equal(2, n);
        Assert.True(id.Length <= 64);
        Assert.EndsWith("-2", id);
    }

    [Fact]
    public void OwnBeginnerRecipeDoesNotCapMaster()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var saved = RecipeImport.SaveOwn("Laut", "x", state, own);
        Assert.True(saved.Success, string.Join("; ", saved.Errors));
        var plan = new RecipeApplier(state, new CommandHistory(state, (_, _) => { }))
            .Plan(RecipeResolver.Resolve(saved.Recipe!));
        Assert.Null(plan.MasterCeilingDb);
    }

    [Theory]
    [InlineData(40)]
    [InlineData(440)]
    [InlineData(1200)]
    [InlineData(5000)]
    public void KlangSliderRoundTrips(double hz)
    {
        var back = SimpleScale.ToHz(SimpleScale.ToPosition(hz));
        Assert.InRange(back, hz * 0.995, hz * 1.005);
    }

    [Fact]
    public void KlangSliderIsLogarithmic()
    {
        // The middle of the slider is ~447 Hz, not 2520 Hz (linear).
        Assert.InRange(SimpleScale.ToHz(SimpleScale.Steps / 2), 430, 460);
    }

    [Fact]
    public void ClickFlashAttachDoesNotThrow()
    {
        // #33 crashed in the KeyPlayerForm constructor right here.
        using var form = new Form();
        form.Controls.Add(new Button());
        var ex = Record.Exception(() => ClickFlash.Attach(form));
        Assert.Null(ex);
    }

    [Fact]
    public void ClickFlashRingSurroundsTheControl()
    {
        var ring = ClickFlash.RingBounds(new Rectangle(100, 50, 40, 20));
        var grow = ClickFlash.Gap + ClickFlash.Thickness;
        Assert.Equal(new Rectangle(100 - grow, 50 - grow, 40 + 2 * grow, 20 + 2 * grow), ring);
    }
}
