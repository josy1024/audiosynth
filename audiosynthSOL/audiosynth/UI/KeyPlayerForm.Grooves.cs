using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// Drum grooves (docs/specs/ui-cleanup.md D25, #47): built-in grooves, own grooves from
    /// <c>%APPDATA%\AudioSynth\grooves</c> in the same list, 💾 Save groove, open hi-hat per step.
    /// </summary>
    public partial class KeyPlayerForm
    {
        /// <summary>One entry of the Drum Groove list: a built-in groove or an own one.</summary>
        private sealed record GrooveItem(string Text, DrumPatternType Type, OwnGroove? Own = null)
        {
            public override string ToString() => Text;
        }

        private static readonly (string Text, DrumPatternType Type)[] BuiltInGrooves =
        {
            ("House (4-on-Floor)", DrumPatternType.House),
            ("Acid / Electro", DrumPatternType.AcidElectro),
            ("Breakbeat", DrumPatternType.Breakbeat),
            ("Half-Time", DrumPatternType.HalfTime),
            ("Minimal", DrumPatternType.Minimal),
            ("Disco", DrumPatternType.Disco),
            ("Hip-Hop", DrumPatternType.HipHop),
            ("Reggaeton", DrumPatternType.Reggaeton),
            ("Techno", DrumPatternType.Techno),
            ("Rock", DrumPatternType.Rock),
            ("Shuffle", DrumPatternType.Shuffle),
            ("DnB Two-Step", DrumPatternType.DnbTwoStep),
            ("DnB Rolling", DrumPatternType.DnbRolling),
            ("Custom (PO-32)", DrumPatternType.Custom),
        };

        private void PopulateDrumPatternComboBox()
        {
            var keep = cboDrumPattern.SelectedItem as GrooveItem;
            bool wasApplying = isApplyingPreset;
            isApplyingPreset = true;
            cboDrumPattern.BeginUpdate();
            cboDrumPattern.Items.Clear();
            foreach (var (text, type) in BuiltInGrooves) cboDrumPattern.Items.Add(new GrooveItem(text, type));

            var problems = new List<string>();
            foreach (var own in GrooveLibrary.List(GrooveLibrary.DefaultFolder(), problems))
                cboDrumPattern.Items.Add(new GrooveItem("★ " + own.Name, DrumPatternType.Custom, own));
            cboDrumPattern.EndUpdate();

            if (keep?.Own != null) SelectOwnGroove(keep.Own.Path);
            else SelectGroove(keep?.Type ?? DrumPatternType.House);
            isApplyingPreset = wasApplying;
            if (problems.Count > 0) lblStatusBar.Text = "Some grooves could not be read: " + string.Join("; ", problems.Take(2));
        }

        /// <summary>Show a built-in groove (or Custom) in the list without loading it again.</summary>
        private void SelectGroove(DrumPatternType type)
        {
            for (int i = 0; i < cboDrumPattern.Items.Count; i++)
                if (cboDrumPattern.Items[i] is GrooveItem { Own: null } g && g.Type == type)
                {
                    cboDrumPattern.SelectedIndex = i;
                    return;
                }
        }

        private void SelectOwnGroove(string path)
        {
            for (int i = 0; i < cboDrumPattern.Items.Count; i++)
                if (cboDrumPattern.Items[i] is GrooveItem { Own: { } own } && own.Path == path)
                {
                    cboDrumPattern.SelectedIndex = i;
                    return;
                }
        }

        private void cboDrumPattern_SelectedIndexChanged(object? sender, EventArgs e)
        {
            if (isApplyingPreset || cboDrumPattern.SelectedItem is not GrooveItem item) return;

            if (item.Own != null)
            {
                synthEngine.Drums.ImportGridFlat(item.Own.Grid); // Pattern = Custom
                synthEngine.Drums.ImportLevels(item.Own.Levels);
                synthEngine.Drums.ImportOpenHats(item.Own.OpenHat);
                lblStatusBar.Text = $"Groove \"{item.Own.Name}\" loaded.";
            }
            else
            {
                synthEngine.Drums.Pattern = item.Type;
            }

            if (isDrumStepMode) UpdateAllStepButtons();
        }

        private void MarkDrumPatternCustom()
        {
            bool wasApplying = isApplyingPreset;
            isApplyingPreset = true;
            SelectGroove(DrumPatternType.Custom);
            isApplyingPreset = wasApplying;
        }

        private void BuildGrooveSaveButton()
        {
            cboDrumPattern.Size = new Size(155, 21);
            var save = new Button
            {
                Text = "💾 Save", Location = new Point(255, 23), Size = new Size(58, 23),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                BackColor = Color.FromArgb(70, 75, 85), // white text needs a dark button
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
            };
            save.FlatAppearance.BorderColor = Color.FromArgb(70, 80, 95);
            save.Click += (_, _) => SaveGrooveUi();
            keyTips.SetToolTip(save, "Save the drum steps as your own groove (in %APPDATA%\\AudioSynth\\grooves).");
            grpBackingFx.Controls.Add(save);
        }

        private void SaveGrooveUi()
        {
            var name = PromptText("Name of your groove:", "My groove");
            if (string.IsNullOrWhiteSpace(name)) return;
            try
            {
                var saved = GrooveLibrary.Save(GrooveLibrary.DefaultFolder(), name,
                    synthEngine.Drums.ExportGridFlat(), synthEngine.Drums.ExportOpenHats(), synthEngine.Drums.ExportLevels());
                PopulateDrumPatternComboBox();
                bool wasApplying = isApplyingPreset;
                isApplyingPreset = true; // the steps are already playing
                SelectOwnGroove(saved.Path);
                isApplyingPreset = wasApplying;
                lblStatusBar.Text = $"Groove saved as \"{saved.Name}\": it is in the Drum Groove list.";
            }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException or ArgumentException)
            {
                lblStatusBar.Text = "Groove not saved: " + ex.Message;
            }
        }

        /// <summary>
        /// Left-click on a drum step. On the HAT lane a click goes off → closed → open → off (D25);
        /// the other lanes switch on / off as before.
        /// </summary>
        private void ClickDrumStep(int index)
        {
            var drums = synthEngine.Drums;
            if (selectedDrumInst != DrumInstrument.HiHat)
            {
                drums.ToggleStep(selectedDrumInst, index);
            }
            else if (!drums.GetStep(DrumInstrument.HiHat, index))
            {
                drums.SetStep(DrumInstrument.HiHat, index, true);
                drums.SetOpenHat(index, false);
            }
            else if (!drums.IsOpenHat(index))
            {
                drums.SetOpenHat(index, true);
            }
            else
            {
                drums.SetStep(DrumInstrument.HiHat, index, false);
                drums.SetOpenHat(index, false);
            }
            MarkDrumPatternCustom();
        }
    }
}
