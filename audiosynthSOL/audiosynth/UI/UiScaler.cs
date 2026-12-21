using System;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>D67 at run time: one factor for the whole app, set once at start.
    /// Code lays everything out at 100 %; <see cref="Apply"/> then grows bounds and text,
    /// <see cref="BeginPaint"/> grows what controls draw themselves.</summary>
    internal static class UiScaler
    {
        /// <summary>The factor (1 = 100 %).</summary>
        public static float Factor { get; private set; } = 1f;

        /// <summary>Reads the Windows scaling and the primary screen's work area. Call once before the first window.</summary>
        public static void Init()
        {
            float windowsScale = 1f;
            try
            {
                using var g = Graphics.FromHwnd(IntPtr.Zero);
                windowsScale = g.DpiX / 96f;
            }
            catch (Exception) { }
            var work = Screen.PrimaryScreen?.WorkingArea.Size ?? Size.Empty;
            Factor = UiScale.Override(Environment.GetEnvironmentVariable("AUDIOSYNTH_UI_SCALE"))
                     ?? UiScale.Fit(windowsScale, work);
        }

        public static int Px(int length) => UiScale.Px(length, Factor);

        /// <summary>A font for drawing inside <see cref="BeginPaint"/> (the transform grows it).</summary>
        public static Font PaintFont(string family, float points, FontStyle style = FontStyle.Regular) =>
            new(family, UiScale.FontPixels(points, 1f), style, GraphicsUnit.Pixel);

        /// <summary>Grows everything drawn after this call by the factor and returns the size to draw in, at 100 %.</summary>
        public static Size BeginPaint(Graphics g, Size client)
        {
            if (Factor == 1f) return client;
            g.ScaleTransform(Factor, Factor);
            return new Size((int)Math.Round(client.Width / Factor), (int)Math.Round(client.Height / Factor));
        }

        /// <summary>Grows a control laid out at 100 % (and everything in it): bounds and text.
        /// A form keeps its place; its client area grows.</summary>
        public static void Apply(Control root) => Apply(root, Factor);

        internal static void Apply(Control root, float factor)
        {
            if (factor == 1f) return;
            ScaleFonts(root, factor);
            // Scale grows the children and, for a form, its client area in one pass, so anchored
            // controls (the SIMPLE button on the right) keep their place relative to the edge.
            var minScroll = (root as ScrollableControl)?.AutoScrollMinSize ?? Size.Empty;
            root.Scale(new SizeF(factor, factor));
            if (root is ScrollableControl scrollable && !minScroll.IsEmpty)
                scrollable.AutoScrollMinSize = new Size(UiScale.Px(minScroll.Width, factor), UiScale.Px(minScroll.Height, factor));
        }

        // Text: every point font becomes a pixel font, grown by the factor. Pixel fonts are already
        // grown (or inherited from a grown parent, top-down), so applying twice changes nothing.
        private static void ScaleFonts(Control c, float factor)
        {
            var font = c.Font;
            if (font.Unit != GraphicsUnit.Pixel)
                c.Font = new Font(font.FontFamily, UiScale.FontPixels(font.SizeInPoints, factor), font.Style, GraphicsUnit.Pixel);
            foreach (Control child in c.Controls) ScaleFonts(child, factor);
        }
    }
}
