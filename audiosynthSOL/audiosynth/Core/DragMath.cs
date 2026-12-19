using System;

namespace audiosynth.Core
{
    /// <summary>Knob drag precision (#23): sideways distance makes the drag finer,
    /// 1x at the knob edge down to 0.1x at 200 px, Shift/Ctrl multiplies on top.</summary>
    public static class DragMath
    {
        public static double SideFactor(double sideDistancePx)
        {
            var t = Math.Clamp(sideDistancePx / 200.0, 0.0, 1.0);
            return 1.0 - 0.9 * t;
        }

        public static double DragStep(double range, double deltaY, double sideDistancePx, bool fine)
            => range / 120.0 * deltaY * SideFactor(sideDistancePx) * (fine ? 0.15 : 1.0);
    }
}
