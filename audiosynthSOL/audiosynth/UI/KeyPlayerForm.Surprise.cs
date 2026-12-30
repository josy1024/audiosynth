using System;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>What ADVANCED can do with a whole pattern: 🎲 Surprise (D132) and copy A ↔ B (D137).</summary>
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

        private Button btnCopyAToB = null!, btnCopyBToA = null!;

        /// <summary>D137: right of Chain, because a copy is the start of an answer that takes turns with A.</summary>
        private void BuildCopyPatternButtons()
        {
            cboArrangement.DropDownWidth = cboArrangement.Width; // the open list keeps its full width
            cboArrangement.Width = 147;
            btnCopyAToB = Make("A → B", 215, SequencerPatternChoice.PatternA, "A", "B");
            btnCopyBToA = Make("A ← B", 269, SequencerPatternChoice.PatternB, "B", "A");

            Button Make(string text, int x, SequencerPatternChoice from, string fromName, string toName)
            {
                var b = SmallButton(new Point(x, 135), new Size(52, 24));
                b.Text = text;
                keyTips.SetToolTip(b, UiText.CopyPatternTip(fromName, toName));
                b.Click += (_, _) =>
                {
                    undoHistory.SetNextLabel("Copy pattern");
                    synthEngine.Sequencer.CopyPattern(from);
                    UpdateAllStepButtons();
                    RefreshSimpleSteps(force: true);
                    lblStatusBar.Text = UiText.CopyPatternDone(fromName, toName);
                };
                grpSequencer.Controls.Add(b);
                return b;
            }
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
