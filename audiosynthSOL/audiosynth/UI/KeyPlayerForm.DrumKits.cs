using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// Drum kits (D21, josy 2026-12-19): five synthesized kits. "KIT ◀ Name ▶" sits in the
    /// drum group under the drum volume knobs; Einfach shows one big KIT button that steps
    /// to the next kit. A recipe's suggested kit is applied with the preview.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private Label lblDrumKitName = null!;
        private Button btnSimpleKit = null!;
        private DrumKit? engineKitBefore;

        private void BuildDrumKitControls()
        {
            var caption = new Label
            {
                Text = "KIT", Location = new Point(12, 144), AutoSize = true,
                Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold),
                ForeColor = UiColors.Drums,
            };
            var prev = KitArrow("◀", new Point(48, 138), -1);
            lblDrumKitName = new Label
            {
                Location = new Point(80, 138), Size = new Size(197, 28),
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold),
                ForeColor = Color.White, BackColor = UiColors.Panel,
            };
            var next = KitArrow("▶", new Point(281, 138), +1);
            grpBackingFx.Controls.AddRange(new Control[] { caption, prev, lblDrumKitName, next });

            btnSimpleKit = new Button
            {
                Location = SimplePanel.KitBounds.Location, Size = SimplePanel.KitBounds.Size,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
                Font = new Font("Segoe UI", UiFonts.Big, FontStyle.Bold), TabStop = false,
            };
            btnSimpleKit.FlatAppearance.BorderSize = 0;
            pnlSimple.Controls.Add(btnSimpleKit);
            PickMenu.OpensOnClick(btnSimpleKit, ShowKitMenu); // D118
            PickMenu.OpensOnClick(lblDrumKitName, ShowKitMenu);
            lblDrumKitName.Cursor = Cursors.Hand;
            foreach (var control in new Control[] { prev, next }) // D79: the arrows step
                control.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) ShowKitMenu(control); };

            RefreshDrumKitUi();
        }

        private Button KitArrow(string text, Point location, int direction)
        {
            var b = new Button
            {
                Text = text, Location = location, Size = new Size(28, 28),
                AccessibleName = direction < 0 ? UiText.KitPrevious : UiText.KitNext,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold), TabStop = false,
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => SetDrumKit(DrumKits.Step(synthEngine.Drums.Kit.Id, direction));
            return b;
        }

        /// <summary>D118: a click on the kit (SIMPLE button, ADVANCED name) opens the list; on the arrows a right-click (D79).</summary>
        private void ShowKitMenu(Control anchor)
        {
            var current = synthEngine.Drums.Kit.Id;
            int size = UiScaler.Px(28);
            var pictures = DrumKits.All.Select(kit => SimplePictures.Kit(SimplePanel.KitPicture(kit.Id), size)).ToList();
            var entries = DrumKits.All.Select((kit, i) => (PickEntry?)new PickEntry(kit.Name, kit.Id == current, () => SetDrumKit(kit), pictures[i])).ToList();
            var menu = PickMenu.Show(anchor, entries, size);
            menu.Disposed += (_, _) => pictures.ForEach(p => p.Dispose());
        }

        /// <summary>Switches the kit while the loop keeps playing.</summary>
        private void SetDrumKit(DrumKit kit)
        {
            synthEngine.Drums.Kit = kit;
            RefreshDrumKitUi();
        }

        private void RefreshDrumKitUi()
        {
            if (lblDrumKitName == null) return; // before BuildDrumKitControls
            var kit = synthEngine.Drums.Kit;
            lblDrumKitName.Text = $"{kit.Name} ▾";
            btnSimpleKit.Text = $"{kit.Name} ▾";
            // D46: a picture a 4-year-old knows (drum, elephant, lemon, teddy, robot).
            var oldPicture = btnSimpleKit.Image;
            btnSimpleKit.Image = SimplePictures.Kit(SimplePanel.KitPicture(kit.Id), UiScaler.Px(72));
            oldPicture?.Dispose();
            keyTips.SetToolTip(lblDrumKitName, kit.Description + " " + UiText.PickKitHint);
            keyTips.SetToolTip(btnSimpleKit, kit.Description + " " + UiText.PickKitHint);
        }
    }
}
