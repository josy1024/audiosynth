using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>One line of the palette: name, where it is, its value now.</summary>
    public sealed record PaletteLine(string Text, string Where, string Value, Action Open);

    /// <summary>
    /// The <c>&gt;_</c> palette (docs/specs/command-palette.md D103): a text field with results below. Its own window, so
    /// typing never reaches the piano, loop and drum keys of the main window. Closes on Esc, Ctrl+K or a click beside it.
    /// </summary>
    public sealed class CommandPalette : Form
    {
        public const int WidthAt100 = 600;
        private const int FieldHeight = 48, LineHeight = 38, Edge = 1;
        private static Color Back => UiColors.Panel;
        private static Color Chosen => UiColors.Adapt(Color.FromArgb(52, 72, 110));
        private static Color Border => UiColors.Adapt(Color.FromArgb(110, 122, 145));
        private static Color Quiet => UiColors.TextQuiet;

        private readonly Func<string, IReadOnlyList<PaletteLine>> search;
        private readonly TextBox field = new();
        private readonly ListBox list = new();
        private readonly Label note = new();
        private bool closing;

        public CommandPalette(Func<string, IReadOnlyList<PaletteLine>> search)
        {
            this.search = search;
            FormBorderStyle = FormBorderStyle.None;
            AutoScaleMode = AutoScaleMode.None;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.Manual;
            BackColor = Border; // shows as the 1 px edge
            Text = UiText.PaletteTip;

            var top = new Panel { BackColor = Back };
            var sign = new Label
            {
                Text = UiText.PaletteButton, ForeColor = UiColors.Adapt(Color.FromArgb(255, 180, 80)), BackColor = Back,
                Font = UiScaler.PaintFont("Consolas", 14F * UiScaler.Factor, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter,
            };
            field.BorderStyle = BorderStyle.None;
            field.BackColor = Back;
            field.ForeColor = UiColors.Text;
            field.Font = UiScaler.PaintFont("Segoe UI", UiFonts.Title * UiScaler.Factor);
            field.PlaceholderText = UiText.PalettePlaceholder;
            field.AccessibleName = UiText.PalettePlaceholder;
            field.TextChanged += (_, _) => Fill();

            list.BorderStyle = BorderStyle.None;
            list.BackColor = Back;
            list.DrawMode = DrawMode.OwnerDrawFixed;
            list.IntegralHeight = false;
            list.ItemHeight = UiScaler.Px(LineHeight);
            list.TabStop = false;
            list.Font = UiScaler.PaintFont("Segoe UI", UiFonts.Button * UiScaler.Factor);
            list.DrawItem += DrawLine;
            list.MouseMove += (_, e) => { int i = list.IndexFromPoint(e.Location); if (i >= 0 && i != list.SelectedIndex) list.SelectedIndex = i; };
            list.MouseClick += (_, e) => { if (list.IndexFromPoint(e.Location) >= 0) OpenSelected(); };

            note.BackColor = Back;
            note.ForeColor = Quiet;
            note.Font = list.Font;
            note.TextAlign = ContentAlignment.MiddleLeft;
            note.Padding = new Padding(UiScaler.Px(14), 0, 0, 0);

            int width = UiScaler.Px(WidthAt100), high = UiScaler.Px(FieldHeight);
            top.SetBounds(Edge, Edge, width - 2 * Edge, high);
            sign.SetBounds(0, 0, UiScaler.Px(48), high);
            field.SetBounds(UiScaler.Px(50), (high - field.PreferredHeight) / 2, top.Width - UiScaler.Px(64), field.PreferredHeight);
            top.Controls.Add(sign);
            top.Controls.Add(field);
            Controls.Add(top);
            Controls.Add(list);
            Controls.Add(note);
            ClientSize = new Size(width, high);
            Fill();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80; // WS_EX_TOOLWINDOW: not in Alt+Tab
                return cp;
            }
        }

        private void Fill()
        {
            var lines = search(field.Text);
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var line in lines) list.Items.Add(line);
            if (lines.Count > 0) list.SelectedIndex = 0;
            list.EndUpdate();

            list.Visible = lines.Count > 0;
            note.Visible = !list.Visible;
            note.Text = string.IsNullOrWhiteSpace(field.Text) ? UiText.PaletteStart : UiText.PaletteNothing;
            int y = Edge + UiScaler.Px(FieldHeight) + Edge;
            int height = UiScaler.Px(LineHeight) * Math.Max(1, lines.Count);
            var area = new Rectangle(Edge, y, ClientSize.Width - 2 * Edge, height);
            list.Bounds = area;
            note.Bounds = area;
            ClientSize = new Size(ClientSize.Width, y + height + Edge);
        }

        private void DrawLine(object? sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || list.Items[e.Index] is not PaletteLine line) return;
            using (var back = new SolidBrush((e.State & DrawItemState.Selected) != 0 ? Chosen : Back))
                e.Graphics.FillRectangle(back, e.Bounds);
            var area = Rectangle.Inflate(e.Bounds, -UiScaler.Px(14), 0);
            const TextFormatFlags flags = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
            int left = area.Width * 42 / 100, middle = area.Width * 35 / 100;
            using var bold = new Font(list.Font, FontStyle.Bold);
            TextRenderer.DrawText(e.Graphics, line.Text, bold, new Rectangle(area.X, area.Y, left, area.Height), UiColors.Text, flags);
            TextRenderer.DrawText(e.Graphics, line.Where, list.Font, new Rectangle(area.X + left, area.Y, middle, area.Height), Quiet, flags);
            TextRenderer.DrawText(e.Graphics, line.Value, list.Font,
                new Rectangle(area.X + left + middle, area.Y, area.Width - left - middle, area.Height), UiColors.Text, flags | TextFormatFlags.Right);
        }

        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            switch (keyData)
            {
                case Keys.Escape:
                case Keys.Control | Keys.K: CloseOnce(); return true;
                case Keys.Enter: OpenSelected(); return true;
                case Keys.Down: Choose(+1); return true;
                case Keys.Up: Choose(-1); return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Choose(int step)
        {
            int count = list.Items.Count;
            if (count > 0) list.SelectedIndex = (list.SelectedIndex + step + count) % count;
        }

        private void OpenSelected()
        {
            if (list.SelectedItem is not PaletteLine line) return;
            CloseOnce();
            line.Open();
        }

        protected override void OnDeactivate(EventArgs e)
        {
            base.OnDeactivate(e);
            CloseOnce(); // a click beside it, or another app
        }

        private void CloseOnce()
        {
            if (closing) return; // closing deactivates the window, which closes it
            closing = true;
            Close();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                field.Font.Dispose();
                list.Font.Dispose();
            }
            base.Dispose(disposing);
        }
    }
}
