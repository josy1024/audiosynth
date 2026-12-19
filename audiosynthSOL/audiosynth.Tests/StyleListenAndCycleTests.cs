using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    /// <summary>D33 (hold / right-click = listen in) and D34 (◀ ▶ styles in SIMPLE).</summary>
    public class StyleListenAndCycleTests
    {
        private static readonly string[] Ids = { "rainbow", "dino", "robot" };

        [Fact]
        public void NextAndPreviousWrapAround()
        {
            Assert.Equal(1, StyleCycle.Next(Ids, "rainbow", +1));
            Assert.Equal(0, StyleCycle.Next(Ids, "robot", +1));
            Assert.Equal(2, StyleCycle.Next(Ids, "rainbow", -1));
            Assert.Equal(0, StyleCycle.Next(Ids, "DINO", -1)); // ids ignore case
        }

        [Fact]
        public void WithoutACurrentStyleNextStartsFirstAndPreviousLast()
        {
            Assert.Equal(0, StyleCycle.Next(Ids, null, +1));
            Assert.Equal(2, StyleCycle.Next(Ids, "gone-own-recipe", -1));
            Assert.Equal(-1, StyleCycle.Next(System.Array.Empty<string>(), null, +1));
        }

        [Fact]
        public void AShortClickChooses()
        {
            var hold = new HoldClick();
            hold.Pressed();
            hold.Released();               // before 0.5 s
            Assert.False(hold.TimerElapsed());
            Assert.False(hold.SwallowClick());
        }

        [Fact]
        public void AHoldListensInAndSwallowsTheClick()
        {
            var hold = new HoldClick();
            hold.Pressed();
            Assert.True(hold.TimerElapsed());   // still down after 0.5 s: listen in
            Assert.False(hold.TimerElapsed());  // only once per press
            hold.Released();
            Assert.True(hold.SwallowClick());   // the click after the hold does not choose
            hold.Pressed();
            hold.Released();
            Assert.False(hold.SwallowClick());  // the next short click chooses again
        }
    }
}
