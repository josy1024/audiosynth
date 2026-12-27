using System;
using System.Drawing;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>
    /// A closed list in the look of <see cref="PickMenu"/> (D115): dark, a small ▾, and in the open list a green
    /// dot on the current entry. It behaves like any ComboBox (keys, wheel, screen reader).
    /// </summary>
    public sealed class PickBox : ComboBox
    {
        private const int DotColumn = 16;

        /// <summary>Entry height at 100 %: Windows adds 6 px, so the closed list is 24 px high (#183).</summary>
        private const int EntryHeight = 18;

        public PickBox()
        {
            DropDownStyle = ComboBoxStyle.DropDownList;
            DrawMode = DrawMode.OwnerDrawFixed;
            FlatStyle = FlatStyle.Flat;
            BackColor = UiColors.ButtonOff;
            ForeColor = UiColors.Text;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        /// <summary>An owner-drawn list does not follow the font by itself (the window grows its fonts, D67).</summary>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            ItemHeight = Math.Max(Font.Height + 1, UiScaler.Px(EntryHeight));
        }

        protected override void OnSelectedIndexChanged(EventArgs e)
        {
            Invalidate();
            base.OnSelectedIndexChanged(e);
        }

        /// <summary>The entry that was chosen when the list opened. Windows moves <see cref="ComboBox.SelectedIndex"/>
        /// with the mouse while the list is open, so that one cannot tell where the dot belongs (#208).</summary>
        private int chosen = -1;

        protected override void OnDropDown(EventArgs e)
        {
            chosen = SelectedIndex;
            base.OnDropDown(e);
        }

        protected override void OnGotFocus(EventArgs e) { base.OnGotFocus(e); Invalidate(); }
        protected override void OnLostFocus(EventArgs e) { base.OnLostFocus(e); Invalidate(); }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            using (var pen = new Pen(Focused ? UiColors.TextQuiet : UiColors.Border))
                g.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
            int arrow = Height * 3 / 4;
            var color = Enabled ? ForeColor : UiColors.TextQuiet;
            TextRenderer.DrawText(g, SelectedIndex >= 0 ? GetItemText(SelectedItem) : "", Font, new Rectangle(3, 0, Width - arrow - 3, Height), color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "▾", Font, new Rectangle(Width - arrow, 0, arrow, Height), color,
                TextFormatFlags.VerticalCenter | TextFormatFlags.HorizontalCenter | TextFormatFlags.NoPadding);
        }

        protected override void OnDrawItem(DrawItemEventArgs e)
        {
            if (e.Index < 0) return;
            bool hot = (e.State & DrawItemState.Selected) != 0;
            using (var back = new SolidBrush(hot ? UiColors.Border : UiColors.Panel)) e.Graphics.FillRectangle(back, e.Bounds);
            if (e.Index == chosen)
            {
                int size = e.Bounds.Height * 2 / 5;
                using var dot = new SolidBrush(UiColors.Dot);
                e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                e.Graphics.FillEllipse(dot, e.Bounds.X + (DotColumn - size) / 2, e.Bounds.Y + (e.Bounds.Height - size) / 2, size, size);
            }
            var text = new Rectangle(e.Bounds.X + DotColumn, e.Bounds.Y, e.Bounds.Width - DotColumn, e.Bounds.Height);
            TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, text, UiColors.Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }
}
