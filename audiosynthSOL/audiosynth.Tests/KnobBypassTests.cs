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

    /// <summary>#221: CHORUS WET shows the chorus of a style.</summary>
    [Theory]
    [InlineData(true, 30, false, 30)]  // the style brings chorus: on, with its value
    [InlineData(false, 30, false, 30)]
    [InlineData(true, 0, true, 50)]    // no chorus, already off: stays off and keeps its own value
    [InlineData(false, 0, false, 0)]
    public void An_amount_from_a_style_shows_on_the_knob(bool wasOff, double amount, bool off, float value)
    {
        using var knob = new KnobControl { CanBypass = true, Minimum = 0, Maximum = 100, Value = 50 };
        knob.IsBypassed = wasOff;

        knob.SetAmount(amount);

        Assert.Equal(off, knob.IsBypassed);
        Assert.Equal(value, knob.Value);
    }
}
