using System;
using System.Collections.Generic;
using System.Drawing;
using System.Runtime.CompilerServices;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>
    /// The look of the windows, dark (D114) or light (D120). One pass over the finished window gives the plain Windows
    /// controls the named colours of <see cref="UiColors"/>; a control that already has a readable colour keeps it.
    /// </summary>
    public static class UiTheme
    {
        /// <summary>D123: the other look at once, without building the window again: sound, loops and undo go on.</summary>
        public static void Switch(bool light, IEnumerable<Form> forms)
        {
            if (light == UiColors.Light) return;
            var pairs = UiColors.ToOtherLook();
            UiColors.Light = light;
            foreach (var form in forms)
            {
                form.SuspendLayout();
                Switch(form, pairs);
                form.ResumeLayout();
                form.Invalidate(true);
            }
        }

        private static readonly ConditionalWeakTable<Control, Func<Image>> pictures = new();
        private static readonly ConditionalWeakTable<Control, object> ownText = new();

        /// <summary>A picture that is drawn again when the look changes.</summary>
        public static void Picture(Control c, Func<Image> draw)
        {
            pictures.AddOrUpdate(c, draw);
            var old = c is PictureBox box ? box.Image : ((ButtonBase)c).Image;
            if (c is PictureBox target) target.Image = draw(); else ((ButtonBase)c).Image = draw();
            old?.Dispose();
        }

        private static void Switch(Control c, Dictionary<int, Color> pairs)
        {
            if (pairs.TryGetValue(c.BackColor.ToArgb(), out var back)) c.BackColor = back;
            if (c is Button b)
            {
                if (pairs.TryGetValue(b.FlatAppearance.BorderColor.ToArgb(), out var border)) b.FlatAppearance.BorderColor = border;
                if (!IsPlainText(b) && pairs.TryGetValue(b.ForeColor.ToArgb(), out var sign)) b.ForeColor = sign;
                KeepReadable(b);
            }
            else if (pairs.TryGetValue(c.ForeColor.ToArgb(), out var fore)) c.ForeColor = fore;
            if (c is Label or CheckBox or RadioButton) KeepLabelReadable(c);
            if (pictures.TryGetValue(c, out var draw)) Picture(c, draw);
            foreach (Control child in c.Controls) Switch(child, pairs);
        }

        /// <summary>A label with its own colour shows it where it can be read, else the plain text colour.</summary>
        private static void KeepLabelReadable(Control c)
        {
            if (ownText.TryGetValue(c, out var own) && c.ForeColor.ToArgb() == UiColors.Text.ToArgb()) c.ForeColor = (Color)own;
            if (UiColors.Contrast(c.ForeColor, Behind(c)) >= UiColors.Readable) return;
            ownText.AddOrUpdate(c, c.ForeColor);
            c.ForeColor = UiColors.Text;
        }

        public static void Apply(Form form)
        {
            form.BackColor = UiColors.Window;
            form.ForeColor = UiColors.Text;
            foreach (Control c in form.Controls) Apply(c);
        }

        private static void Apply(Control c)
        {
            switch (c)
            {
                case Button { FlatStyle: not FlatStyle.Flat } plain:
                    if (plain.UseVisualStyleBackColor || plain.BackColor.GetBrightness() > 0.9f)
                    {
                        plain.UseVisualStyleBackColor = false;
                        plain.BackColor = UiColors.ButtonOff;
                    }
                    plain.FlatStyle = FlatStyle.Flat;
                    plain.FlatAppearance.BorderColor = UiColors.Border;
                    plain.FlatAppearance.BorderSize = 1;
                    plain.ForeColor = UiColors.TextOn(plain.BackColor);
                    break;
                case Button { FlatAppearance.BorderColor.IsEmpty: true, Parent: GroupBox } flat:
                    flat.FlatAppearance.BorderColor = UiColors.Border; // else a frame in the text colour
                    break;
                case Panel panel when panel.BackColor.ToArgb() == SystemColors.Control.ToArgb():
                    panel.BackColor = UiColors.Window; // copied the light Windows grey while it was built
                    break;
                case GroupBox group:
                    group.ForeColor = UiColors.Text;
                    group.Paint += PaintGroup;
                    break;
                case Label or CheckBox or RadioButton:
                    KeepLabelReadable(c);
                    break;
            }
            if (c is Button button)
            {
                KeepReadable(button);
                button.BackColorChanged += (_, _) => KeepReadable(button);
            }
            foreach (Control child in c.Controls) Apply(child);
        }

        private static Color Behind(Control c) => c.BackColor.A == 255 ? c.BackColor : UiColors.Window;

        /// <summary>Windows draws the frame of a group nearly white on dark; here it is a quiet line.</summary>
        private static void PaintGroup(object? sender, PaintEventArgs e)
        {
            var group = (GroupBox)sender!;
            e.Graphics.Clear(group.BackColor);
            int top = group.Font.Height / 2;
            using (var pen = new Pen(UiColors.Border))
                e.Graphics.DrawRectangle(pen, 0, top, group.Width - 1, group.Height - top - 1);
            var text = new Rectangle(new Point(8, 0), TextRenderer.MeasureText(e.Graphics, group.Text, group.Font));
            using (var back = new SolidBrush(group.BackColor)) e.Graphics.FillRectangle(back, text);
            TextRenderer.DrawText(e.Graphics, group.Text, group.Font, text, group.ForeColor);
        }

        /// <summary>Screen readers (D117): a button that shows only a sign or a picture is named by its tooltip,
        /// a list by the label the search uses. Texts that say it themselves stay.</summary>
        public static void NameControls(Control root, Func<Control, string?> tip, Func<Control, string?> label)
        {
            foreach (Control c in root.Controls)
            {
                if (c is ButtonBase or ListControl or TrackBar && string.IsNullOrEmpty(c.AccessibleName) && !SaysItself(c))
                    c.AccessibleName = FirstSentence(label(c)) ?? FirstSentence(tip(c));
                NameControls(c, tip, label);
            }
        }

        private static bool SaysItself(Control c) => c is ButtonBase && System.Linq.Enumerable.Count(c.Text, char.IsLetter) >= 2;

        internal static string? FirstSentence(string? text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            int end = text.IndexOfAny(new[] { '.', '—', ':', '(' });
            return (end > 0 ? text[..end] : text).Trim();
        }

        /// <summary>A button that lights up in a source colour gets dark text, and white again when it is off.
        /// Other text colours (the grey of an empty step) stay.</summary>
        private static void KeepReadable(Button b)
        {
            if (IsPlainText(b)) b.ForeColor = UiColors.TextOn(b.BackColor);
        }

        private static bool IsPlainText(Button b) =>
            b.ForeColor.ToArgb() == Color.White.ToArgb() || b.ForeColor.ToArgb() == UiColors.TextDark.ToArgb();

        /// <summary>Every menu looks the same: dark, like the window.</summary>
        public static void Apply(ContextMenuStrip menu)
        {
            menu.Renderer = new MenuRenderer();
            void Colours() { menu.BackColor = UiColors.Panel; menu.ForeColor = UiColors.Text; }
            Colours();
            menu.Opening += (_, _) => Colours(); // the look may have changed since
            menu.Font = new Font("Segoe UI", UiFonts.Normal);
        }

        private sealed class MenuRenderer() : ToolStripProfessionalRenderer(new MenuColors())
        {
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = e.Item.Enabled ? UiColors.Text : UiColors.TextQuiet; // messages in the F3 list are not clickable
                base.OnRenderItemText(e);
            }

            protected override void OnRenderItemCheck(ToolStripItemImageRenderEventArgs e)
            {
                using var brush = new SolidBrush(UiColors.Dot);
                float size = Math.Min(e.ImageRectangle.Width, e.ImageRectangle.Height) * 0.4f;
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(brush, e.ImageRectangle.X + (e.ImageRectangle.Width - size) / 2, e.ImageRectangle.Y + (e.ImageRectangle.Height - size) / 2, size, size);
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground => UiColors.Panel;
            public override Color ImageMarginGradientBegin => UiColors.Panel;
            public override Color ImageMarginGradientMiddle => UiColors.Panel;
            public override Color ImageMarginGradientEnd => UiColors.Panel;
            public override Color MenuItemSelected => UiColors.Border;
            public override Color MenuItemBorder => UiColors.TextQuiet;
            public override Color MenuBorder => UiColors.Border;
            public override Color SeparatorDark => UiColors.Border;
            public override Color SeparatorLight => UiColors.Panel;
        }
    }
}
