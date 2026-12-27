using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>Click feedback (#23): thin ring, white on dark and dark on light, around the clicked control,
    /// fading out in about 150 ms. Mouse only, never blocks the click.
    /// The ring is a small borderless window shaped like a frame (window region),
    /// click-through and never activated. A WinForms overlay control with a
    /// transparent BackColor is not possible: WinForms throws (startup crash in #33).</summary>
    public sealed class ClickFlash
    {
        public const int Gap = 3;        // px between control and ring
        public const int Thickness = 3;  // ring width in px
        private const int DurationMs = 150;
        private const int TickMs = 15;

        private readonly Form owner;
        private readonly System.Windows.Forms.Timer timer = new() { Interval = TickMs };
        private RingWindow? window;
        private int ticksLeft;

        private ClickFlash(Form owner)
        {
            this.owner = owner;
            timer.Tick += (_, _) => Fade();
            owner.FormClosed += (_, _) =>
            {
                timer.Stop();
                timer.Dispose();
                window?.Dispose();
                window = null;
            };
        }

        /// <summary>Hooks MouseDown of the form and every control in it, now and later.</summary>
        public static ClickFlash Attach(Form form)
        {
            var flash = new ClickFlash(form);
            flash.Hook(form);
            return flash;
        }

        /// <summary>Screen rectangle of the ring around a control at <paramref name="screenBounds"/>.</summary>
        public static Rectangle RingBounds(Rectangle screenBounds, int thickness = Thickness)
        {
            var grow = Gap + thickness;
            return Rectangle.Inflate(screenBounds, grow, grow);
        }

        private void Hook(Control control)
        {
            if (control is KnobControl knob) knob.MouseDown += (_, _) => knob.FlashRing(); // #76: the knob's own ring
            else if (control is not Form) control.MouseDown += (_, _) => Flash(control);
            foreach (Control child in control.Controls) Hook(child);
            control.ControlAdded += (_, e) => { if (e.Control != null) Hook(e.Control); };
        }

        public void Flash(Control control)
        {
            if (control.IsDisposed || !control.IsHandleCreated || !control.Visible || owner.IsDisposed) return;
            try
            {
                var bounds = RingBounds(control.RectangleToScreen(control.ClientRectangle));
                window ??= new RingWindow(UiColors.Text, Thickness);
                window.BackColor = UiColors.Text; // the look may have changed (D123)
                window.ShowRing(owner, bounds);
                ticksLeft = DurationMs / TickMs;
                timer.Start();
            }
            catch (Exception)
            {
                // Feedback only: never let it break a click.
                window?.Hide();
            }
        }

        private void Fade()
        {
            if (window == null || ticksLeft <= 0)
            {
                timer.Stop();
                window?.Hide();
                return;
            }
            ticksLeft--;
            window.Opacity = Math.Max(0, ticksLeft * TickMs / (double)DurationMs);
        }

        /// <summary>A frame around something, click-through; also the frame of a palette jump (command-palette D104).</summary>
        internal sealed class RingWindow : Form
        {
            private const int WS_EX_TRANSPARENT = 0x20;
            private const int WS_EX_LAYERED = 0x80000;
            private const int WS_EX_TOOLWINDOW = 0x80;
            private const int WS_EX_NOACTIVATE = 0x8000000;

            /// <summary>Not 1: at exactly 1 WinForms never tells Windows the opacity, and a layered window
            /// without one is not drawn at all.</summary>
            internal const double Shown = 0.99;

            private readonly int thickness;

            public RingWindow(Color color, int thickness)
            {
                this.thickness = thickness;
                FormBorderStyle = FormBorderStyle.None;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.Manual;
                BackColor = color;
                Opacity = Shown;
            }

            protected override bool ShowWithoutActivation => true;

            protected override CreateParams CreateParams
            {
                get
                {
                    var cp = base.CreateParams;
                    cp.ExStyle |= WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
                    return cp;
                }
            }

            public void ShowRing(Form owner, Rectangle bounds)
            {
                Bounds = bounds;
                using (var path = new GraphicsPath { FillMode = FillMode.Alternate })
                {
                    path.AddRectangle(new Rectangle(Point.Empty, bounds.Size));
                    path.AddRectangle(Rectangle.Inflate(new Rectangle(Point.Empty, bounds.Size), -thickness, -thickness));
                    var old = Region;
                    Region = new Region(path);
                    old?.Dispose();
                }
                Opacity = Shown;
                if (!Visible)
                {
                    // Owned windows stay above their owner; no TopMost over other apps.
                    Owner = owner;
                    Show();
                }
            }
        }
    }
}
