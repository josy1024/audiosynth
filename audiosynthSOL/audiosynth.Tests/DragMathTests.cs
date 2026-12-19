using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    public class DragMathTests
    {
        [Fact] public void NearKnobIsFullSpeed()
            => Assert.Equal(120.0 / 120.0, DragMath.DragStep(120, 1, 0, false), 6);

        [Fact] public void At200PxIsTenth()
            => Assert.Equal(0.1, DragMath.DragStep(120, 1, 200, false), 6);

        [Fact] public void Beyond200PxStaysTenth()
            => Assert.Equal(0.1, DragMath.DragStep(120, 1, 500, false), 6);

        [Fact] public void ShiftMultipliesOnTop()
            => Assert.Equal(0.15, DragMath.DragStep(120, 1, 0, true), 6);

        [Fact] public void HalfwayIsBetween()
        {
            var step = DragMath.DragStep(120, 1, 100, false);
            Assert.True(step > 0.1 && step < 1.0);
        }
    }
}
