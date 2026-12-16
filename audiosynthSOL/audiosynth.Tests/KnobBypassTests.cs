using audiosynth;
using Xunit;

namespace audiosynth.Tests;

public class KnobBypassTests
{
    [Fact]
    public void Knob_without_bypass_ignores_bypass_requests()
    {
        using var knob = new KnobControl();
        int events = 0;
        knob.BypassChanged += (_, _) => events++;

        knob.IsBypassed = true;

        Assert.False(knob.IsBypassed);
        Assert.Equal(0, events);
    }

    [Fact]
    public void Knob_with_bypass_switches_off_and_on_and_keeps_its_value()
    {
        using var knob = new KnobControl { CanBypass = true, Minimum = 0, Maximum = 100 };
        knob.Value = 42;

        knob.IsBypassed = true;
        Assert.True(knob.IsBypassed);
        knob.IsBypassed = false;

        Assert.False(knob.IsBypassed);
        Assert.Equal(42f, knob.Value);
    }
}
