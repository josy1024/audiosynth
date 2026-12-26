using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// The chord sound button next to the Chords list (D87, D88: click = Pad / E-Piano, right-click =
    /// sound and rhythm) and the 1/16 | 1/8 button under SWING (D89).
    /// </summary>
    public partial class KeyPlayerForm
    {
        private Button btnChordSound = null!;
        private Label btnSwingGrid = null!;

        private void BuildJazzControls()
        {
            cboChordProg.Size = new Size(112, 21);
            cboChordProg.DropDownWidth = 172; // the open list shows the long names
            btnChordSound = SmallButton(new Point(180, 293), new Size(58, 21));
            btnChordSound.Click += (_, _) => SetChordSound(synthEngine.Chords.Sound == ChordSound.Pad ? ChordSound.EPiano : ChordSound.Pad);
            btnChordSound.MouseUp += (_, e) => { if (e.Button == MouseButtons.Right) ShowChordMenu(); };
            grpBackingFx.Controls.Add(btnChordSound);
            keyTips.SetToolTip(btnChordSound, UiText.ChordSoundTip);

            // A Label: a Button this flat (16 px) cuts its text off.
            btnSwingGrid = new Label
            {
                Location = new Point(100, 174), Size = new Size(52, 16), Cursor = Cursors.Hand,
                TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold),
            };
            btnSwingGrid.Click += (_, _) => SetSwingEighths(!synthEngine.Sequencer.SwingEighths);
            grpAcid.Controls.Add(btnSwingGrid);
            btnSwingGrid.BringToFront();
            keyTips.SetToolTip(btnSwingGrid, UiText.SwingGridTip);

            SetChordSound(synthEngine.Chords.Sound);
            SetSwingEighths(synthEngine.Sequencer.SwingEighths);
        }

        private static Button SmallButton(Point location, Size size)
        {
            var b = new Button
            {
                Location = location, Size = size, FlatStyle = FlatStyle.Flat, TabStop = false,
                Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold), ForeColor = Color.White, BackColor = UiColors.ButtonOff,
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        private void ShowChordMenu()
        {
            var chords = synthEngine.Chords;
            var entries = new List<PickEntry?>();
            entries.AddRange(Enum.GetValues<ChordSound>().Select(s =>
                (PickEntry?)new PickEntry(UiText.ChordSoundName((int)s), chords.Sound == s, () => SetChordSound(s))));
            entries.Add(null);
            entries.AddRange(Enum.GetValues<ChordRhythm>().Select(r =>
                (PickEntry?)new PickEntry(UiText.ChordRhythmName((int)r), chords.Rhythm == r, () => SetChordRhythm(r))));
            PickMenu.Show(btnChordSound, entries, UiScaler.Px(16));
        }

        private void SetChordSound(ChordSound sound)
        {
            synthEngine.Chords.Sound = sound;
            if (btnChordSound == null) return; // before BuildJazzControls
            btnChordSound.Text = UiText.ChordSoundName((int)sound);
            btnChordSound.BackColor = sound == ChordSound.EPiano ? UiColors.Keys : UiColors.ButtonOff;
        }

        private void SetChordRhythm(ChordRhythm rhythm) => synthEngine.Chords.Rhythm = rhythm;

        private void SetSwingEighths(bool eighths)
        {
            synthEngine.Sequencer.SwingEighths = eighths;
            if (btnSwingGrid == null) return;
            btnSwingGrid.Text = eighths ? "1/8" : "1/16";
            btnSwingGrid.BackColor = eighths ? UiColors.Acid : UiColors.ButtonOff;
            btnSwingGrid.ForeColor = eighths ? Color.Black : Color.White;
        }
    }
}
