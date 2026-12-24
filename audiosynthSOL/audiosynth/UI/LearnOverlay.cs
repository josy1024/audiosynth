using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>
    /// Fades the window while a learning step is open (docs/specs/learn-path.md D99, D100): one half-transparent
    /// owned window over the client area. It has holes for what stays in use, and it catches every click
    /// beside them. Never takes the keyboard away from the main window.
    /// </summary>
    public sealed class LearnOverlay : Form
    {
        private const int WS_EX_TOOLWINDOW = 0x80;
        private const int WS_EX_NOACTIVATE = 0x8000000;
        private const int WM_MOUSEACTIVATE = 0x21;
        private const int MA_NOACTIVATE = 3;
        private const double Fade = 0.78;
        internal static readonly Color FrameColor = Color.FromArgb(255, 150, 20);

        private readonly Form main;
        private Rectangle[] frames = Array.Empty<Rectangle>();

        public LearnOverlay(Form main)
        {
            this.main = main;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            Opacity = Fade;
            MouseDown += (_, _) => main.Activate(); // a click beside the holes still brings the app to the front
        }

        protected override bool ShowWithoutActivation => true;

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                return cp;
            }
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WM_MOUSEACTIVATE) { m.Result = MA_NOACTIVATE; return; }
            base.WndProc(ref m);
        }

        /// <summary>Cover the client area of the main window, except the holes. All rectangles in screen pixels.</summary>
        /// <param name="framed">Holes with the bright frame: the controls of the step.</param>
        public void Cover(Color back, IEnumerable<Rectangle> open, IEnumerable<Rectangle> framed)
        {
            var area = main.RectangleToScreen(main.ClientRectangle);
            if (area.Width <= 0 || area.Height <= 0) return;
            Rectangle Local(Rectangle r) { r.Offset(-area.X, -area.Y); return r; }

            var region = new Region(new Rectangle(Point.Empty, area.Size));
            foreach (var hole in open) region.Exclude(Local(hole));
            var inner = new List<Rectangle>();
            foreach (var hole in framed)
            {
                inner.Add(Local(hole));
                region.Exclude(Local(hole));
            }
            frames = inner.ToArray();
            BackColor = back;
            Bounds = area;
            var old = Region;
            Region = region;
            old?.Dispose();
            Invalidate();
            if (!Visible) Show(main); // owned: always above the main window, hidden and minimised with it
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int width = UiScaler.Px(4);
            using var pen = new Pen(FrameColor, width) { Alignment = PenAlignment.Inset };
            foreach (var hole in frames) e.Graphics.DrawRectangle(pen, Rectangle.Inflate(hole, width, width));
        }
    }
}
