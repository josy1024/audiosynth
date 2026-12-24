namespace audiosynth
{
    /// <summary>
    /// Computer keyboard: two note layouts (note names / piano row) switched by the ⌨ button,
    /// and Tab / Shift+Tab for the waveform (X sat right next to the note key C).
    /// </summary>
    public partial class KeyPlayerForm
    {
        private KeyboardLayout keyLayout = KeyboardLayout.NoteNames;
        private KeyboardLayout? settingsLayout;   // start layout from the last settings load
        private Button btnKeyLayout = null!;

        /// <summary>Pick the layout after a settings load: the button choice stays unless the setting itself changed.</summary>
        private void ApplyLayoutFromSettings(List<string> warnings)
        {
            var start = settings.ComputerKeyboard.StartLayout;
            if (settingsLayout != start) keyLayout = start;
            settingsLayout = start;
            keyMap = settings.BuildKeyMap(keyLayout, warnings);
            UpdateKeyLayoutButton();
        }

        /// <summary>Switch the note layout live. Notes still sounding from the old keys are released first.</summary>
        private void SetKeyLayout(KeyboardLayout layout, bool showStatus)
        {
            ReleaseHeldNotes();
            keyLayout = layout;
            var warnings = new List<string>();
            keyMap = settings.BuildKeyMap(layout, warnings);
            UpdateKeyLayoutButton();
            if (showStatus) ShowSettingsMessage($"Keys: {KeyLayoutName(layout)} — {KeyLayoutHint(layout)}", warnings);
        }

        private void ReleaseHeldNotes()
        {
            foreach (var key in heldKeys.Where(keyMap.ContainsKey).ToList())
            {
                synthEngine.Enqueue(new NoteCommand { Action = NoteAction.NoteOff, Source = key, ReleaseDelayMs = KeyReleaseDelayMs });
                heldKeys.Remove(key);
            }
        }

        private static string KeyLayoutName(KeyboardLayout layout) =>
            layout == KeyboardLayout.PianoRow ? "piano row" : "note names";

        private static string KeyLayoutHint(KeyboardLayout layout) =>
            layout == KeyboardLayout.PianoRow
                ? "A S D F G H J K L Ö Ä = C D E F G A B C D E F, sharps W E T Z U O P Ü"
                : "C D E F G A B, sharps Q W V T U";

        private void UpdateKeyLayoutButton()
        {
            if (btnKeyLayout == null) return; // settings load before the layout is built
            btnKeyLayout.Text = $"⌨ Keys: {KeyLayoutName(keyLayout)}";
            keyTips.SetToolTip(btnKeyLayout,
                $"Note keys now: {KeyLayoutHint(keyLayout)}. Click = switch to {KeyLayoutName(Other(keyLayout))}.");
        }

        private static KeyboardLayout Other(KeyboardLayout layout) =>
            layout == KeyboardLayout.PianoRow ? KeyboardLayout.NoteNames : KeyboardLayout.PianoRow;

        private void BuildKeyLayoutButton(GroupBox parent, Point location, Size size)
        {
            btnKeyLayout = new Button
            {
                Location = location,
                Size = size,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(70, 75, 85),
                TabStop = false
            };
            btnKeyLayout.FlatAppearance.BorderSize = 0;
            btnKeyLayout.Click += (_, _) => SetKeyLayout(Other(keyLayout), showStatus: true);
            parent.Controls.Add(btnKeyLayout);
            UpdateKeyLayoutButton();
        }

        private string HelpText =>
            $"Play ({KeyLayoutName(keyLayout)}, switch with ⌨): {KeyLayoutHint(keyLayout)} · octave [-] / [+] · " +
            "Tab / Shift+Tab = next / previous waveform · overlapping keys glide.\r\n\r\n" + HelpTextRest;

        /// <summary>Tab never reaches KeyDown (WinForms uses it for focus), so the waveform keys are caught here.</summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (HandleLearnKey(keyData)) return true; // learn-path: most keys are off while a card is open
            if (keyData == (Keys.Control | Keys.K)) { TogglePalette(); return true; } // D103
            if (keyData == Keys.Tab) { CycleWaveType(+1); return true; }
            if (keyData == (Keys.Shift | Keys.Tab)) { CycleWaveType(-1); return true; }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void CycleWaveType(int step)
        {
            int count = comboBoxWaveType.Items.Count;
            if (count == 0) return;
            comboBoxWaveType.SelectedIndex = ((comboBoxWaveType.SelectedIndex + step) % count + count) % count;
        }
    }
}
