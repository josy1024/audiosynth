using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace audiosynth
{
    /// <summary>One line of a <see cref="PickMenu"/>: text, tick on the current one, what a click does, a picture, a tooltip.</summary>
    public sealed record PickEntry(string Text, bool Current, Action Pick, Image? Picture = null, string? Tip = null);

    /// <summary>
    /// The list behind the Kit and Voice buttons: a click opens it (D118), a right-click too (D79).
    /// One menu for all of them; an empty entry is a separator line.
    /// </summary>
    public static class PickMenu
    {
        public static ContextMenuStrip Build(IEnumerable<PickEntry?> entries, int pictureSize)
        {
            var menu = new ContextMenuStrip
            {
                ShowCheckMargin = true, ShowImageMargin = true, ImageScalingSize = new Size(pictureSize, pictureSize),
            };
            UiTheme.Apply(menu);
            foreach (var entry in entries)
            {
                if (entry == null) { menu.Items.Add(new ToolStripSeparator()); continue; }
                var item = new ToolStripMenuItem(entry.Text, entry.Picture) { Checked = entry.Current, ToolTipText = entry.Tip };
                item.Click += (_, _) => entry.Pick();
                menu.Items.Add(item);
            }
            return menu;
        }

        /// <summary>Left click, right-click and the keyboard open the list of <paramref name="control"/>.</summary>
        public static void OpensOnClick(Control control, Action<Control> open)
        {
            bool button = control is ButtonBase;
            if (button) control.Click += (_, _) => open(control); // left click or Space / Enter
            control.MouseUp += (_, e) =>
            {
                if (e.Button == MouseButtons.Right || (!button && e.Button == MouseButtons.Left)) open(control);
            };
        }

        /// <summary>Opens below <paramref name="anchor"/>; the menu disposes itself after closing. Pictures stay the caller's.</summary>
        public static ContextMenuStrip Show(Control anchor, IEnumerable<PickEntry?> entries, int pictureSize)
        {
            var menu = Build(entries, pictureSize);
            menu.Closed += (_, _) => anchor.BeginInvoke(new Action(menu.Dispose)); // after the click ran
            menu.Show(anchor, new Point(0, anchor.Height));
            return menu;
        }
    }
}
