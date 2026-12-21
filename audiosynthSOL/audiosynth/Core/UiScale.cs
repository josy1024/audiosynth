using System;
using System.Drawing;

namespace audiosynth.Core
{
    /// <summary>D67: the whole window grows by one factor. The layout is designed at 100 %
    /// (96 dpi); the factor is the Windows scaling, but at most so much that the window
    /// still fits the screen's work area, and never below 100 %.</summary>
    public static class UiScale
    {
        /// <summary>Client area of the main window at 100 %: ADVANCED 1210 × 634 plus the style bar (58).</summary>
        public static readonly Size DesignClient = new(1210, 692);

        /// <summary>Title bar and borders at 100 %; they grow with the Windows scaling.</summary>
        public static readonly Size Chrome = new(16, 39);

        /// <summary>The factor for a screen with this Windows scaling (1.5 = 150 %) and work area in pixels.</summary>
        public static float Fit(float windowsScale, Size workArea)
        {
            if (windowsScale <= 0f || workArea.Width <= 0 || workArea.Height <= 0) return 1f;
            float byWidth = (workArea.Width - Chrome.Width * windowsScale) / DesignClient.Width;
            float byHeight = (workArea.Height - Chrome.Height * windowsScale) / DesignClient.Height;
            float factor = Math.Min(windowsScale, Math.Min(byWidth, byHeight));
            return Math.Max(1f, factor);
        }

        /// <summary>A length at 100 %, grown by <paramref name="factor"/>.</summary>
        public static int Px(int length, float factor) => (int)Math.Round(length * factor);

        /// <summary>Font size in pixels for a size in points at 100 % (1 pt = 4/3 px at 96 dpi), grown by
        /// <paramref name="factor"/>. Pixel fonts ignore the Windows scaling, so text grows by the factor only.</summary>
        public static float FontPixels(float points, float factor) => points * 4f / 3f * factor;

        /// <summary>A factor forced by the environment variable AUDIOSYNTH_UI_SCALE (for example 1.4), or null.
        /// Lets you check a scaled window on a 100 % screen.</summary>
        public static float? Override(string? value)
        {
            if (string.IsNullOrWhiteSpace(value)) return null;
            if (!float.TryParse(value.Trim().TrimEnd('%'), System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out float f)) return null;
            if (f > 10f) f /= 100f; // "140" or "140%"
            return f is >= 0.5f and <= 4f ? f : null;
        }
    }
}
