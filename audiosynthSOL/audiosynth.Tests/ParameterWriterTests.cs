using System.Collections.Generic;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>The writer hands every value on once; the echo of a knob set in code is not a new change (#28).</summary>
public class ParameterWriterTests
{
    private const string Cutoff = DefaultParameters.BassCutoff;

    [Fact]
    public void TheEchoOfAKnobSetInCodeIsIgnored()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var handedOn = new List<double>();
        ParameterWriter? writer = null;
        writer = new ParameterWriter(state, (address, value) =>
        {
            handedOn.Add(value);
            writer!.SetFromControl(address, value + 1); // like knobCutoff_ValueChanged, a little rounded
        });

        writer.Apply(new Dictionary<string, double> { [Cutoff] = 900 });
        writer.SetFromControl(Cutoff, 300);

        Assert.Equal(new[] { 900.0, 300.0 }, handedOn);
        Assert.Equal(300, state.Get(Cutoff));
        Assert.False(writer.IsApplying);
    }

    [Fact]
    public void AFailingEngineCallDoesNotLeaveTheWriterClosed()
    {
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        bool fail = true;
        var writer = new ParameterWriter(state, (_, _) => { if (fail) throw new System.InvalidOperationException(); });
        Assert.Throws<System.InvalidOperationException>(() => writer.SetFromControl(Cutoff, 900));
        fail = false;
        writer.SetFromControl(Cutoff, 300);
        Assert.Equal(300, state.Get(Cutoff));
    }
}
