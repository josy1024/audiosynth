using System;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>D132: 🎲 Surprise in ADVANCED, next to Pattern A / B.</summary>
    public partial class KeyPlayerForm
    {
        private Button btnSurprise = null!;
        private readonly SurprisePattern surprisePattern = new(new Random());

        private void BuildSurpriseButton()
        {
            btnSurprise = new Button
            {
                Text = "Surprise", Image = SimplePictures.Dice(UiScaler.Px(20)),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Location = new Point(207, 54), Size = new Size(114, 27),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                BackColor = Color.FromArgb(120, 70, 160), Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold),
            };
            btnSurprise.FlatAppearance.BorderSize = 0;
            btnSurprise.Click += (_, _) => SurpriseSelectedPattern();
            keyTips.SetToolTip(btnSurprise, UiText.SurprisePatternTip);
            grpSequencer.Controls.Add(btnSurprise);
        }

        /// <summary>Varies the selected pattern only; the drums belong to A and B, so they stay. One ↶ step.</summary>
        private void SurpriseSelectedPattern()
        {
            undoHistory.SetNextLabel("Surprise");
            var changed = surprisePattern.Apply(synthEngine.Sequencer, RecipeLoader.ScaleDegrees(simpleStyleEntry?.Recipe.Music?.Scale));
            UpdateAllStepButtons();
            RefreshSimpleSteps(force: true);
            lblStatusBar.Text = UiText.SurprisePatternDone(changed == SequencerPatternChoice.PatternA ? "A" : "B");
        }
    }
}
