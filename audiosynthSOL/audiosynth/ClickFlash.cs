using System;
using System.Drawing;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>Click feedback (#23): thin white ring around the clicked control,
    /// fading in about 150 ms. Mouse only. One overlay per form, UI timer only,
    /// never blocks the click.</summary>
    public sealed class ClickFlash : Control
    {
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
        private Rectangle ring;
        private int alpha;

        private ClickFlash(Form form)
        {
            Dock = DockStyle.Fill;
            BackColor = Color.Transparent;
            Enabled = false;
            form.Controls.Add(this);
            BringToFront();
            timer.Tick += (_, _) =>
            {
                alpha -= 26;
                if (alpha <= 0) { alpha = 0; timer.Stop(); }
                Invalidate(ring);
            };
        }

        public static ClickFlash Attach(Form form)
        {
            var flash = new ClickFlash(form);
            flash.Hook(form);
            form.ControlAdded += (_, e) => { if (e.Control != null) flash.Hook(e.Control); };
            return flash;
        }

        private void Hook(Control control)
        {
            if (control == this) return;
            control.MouseDown += (_, _) => Flash(control);
            foreach (Control child in control.Controls) Hook(child);
            control.ControlAdded += (_, e) => { if (e.Control != null) Hook(e.Control); };
        }

        public void Flash(Control control)
        {
            if (Parent == null) return;
            var topLeft = Parent.PointToClient(control.PointToScreen(Point.Empty));
            ring = new Rectangle(topLeft.X - 3, topLeft.Y - 3, control.Width + 6, control.Height + 6);
            alpha = 255;
            BringToFront();
            Invalidate(ring);
            timer.Start();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            if (alpha <= 0) return;
            using var pen = new Pen(Color.FromArgb(alpha, Color.White), 2.5f);
            e.Graphics.DrawRectangle(pen, ring);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x20; // WS_EX_TRANSPARENT: clicks pass through
                return cp;
            }
        }
    }
}
