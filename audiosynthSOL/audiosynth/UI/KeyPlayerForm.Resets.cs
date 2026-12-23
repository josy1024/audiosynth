using System;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>Long press (1 s) on the lane, track and drum buttons above the steps empties what they stand for (D93).</summary>
    public partial class KeyPlayerForm
    {
        /// <summary>Left click = <paramref name="click"/>, held for 1 s = <paramref name="reset"/> instead.</summary>
        private void HoldToReset(Button b, Action click, Action reset)
        {
            var hold = new HoldClick();
            var timer = new System.Windows.Forms.Timer { Interval = HoldSwitch.HoldToClearMs };
            timer.Tick += (_, _) => { timer.Stop(); if (hold.TimerElapsed()) reset(); };
            b.MouseDown += (_, e) =>
            {
                if (e.Button != MouseButtons.Left) return;
                hold.Pressed();
                timer.Stop();
                timer.Start();
            };
            b.MouseUp += (_, _) => { timer.Stop(); hold.Released(); };
            b.Click += (_, _) =>
            {
                timer.Stop(); // a click handler may take a while: it must not turn into a hold
                if (!hold.SwallowClick()) click();
            };
            FormClosed += (_, _) => timer.Dispose();
        }

        private void BuildTrackResets()
        {
            btnModeBass.Click -= btnStepMode_Click;
            HoldToReset(btnModeBass, () => btnStepMode_Click(btnModeBass, EventArgs.Empty), ResetBassTrack);
            keyTips.SetToolTip(btnModeBass, StepReset.BassTip);
            foreach (var (button, inst) in new[]
            {
                (btnModeKick, DrumInstrument.Kick), (btnModeSnare, DrumInstrument.Snare),
                (btnModeHat, DrumInstrument.HiHat), (btnModeClap, DrumInstrument.Clap),
            })
            {
                button.Click -= btnStepMode_Click;
                HoldToReset(button, () => btnStepMode_Click(button, EventArgs.Empty), () =>
                {
                    selectedDrumInst = inst;
                    ShowDrumTrack();
                    undoHistory.SetNextLabel($"Reset {DrumName(inst)}");
                    ClearSelectedDrumLane();
                });
            }
        }

        private void ShowDrumTrack()
        {
            isDrumStepMode = true;
            UpdateStepModeButtonColors();
            UpdateLaneButtonColors();
            UpdateAllStepButtons();
        }

        private void ResetLane(StepLane lane)
        {
            string what = $"{(isHighTrack ? "HIGH" : "BASS")} {StepReset.LaneName(lane)}";
            undoHistory.SetNextLabel($"Reset {what}");
            if (isHighTrack)
            {
                var high = synthEngine.Groovebox.High;
                high.Line = StepReset.Lane(high.Line, lane);
            }
            else
            {
                var seq = synthEngine.Sequencer;
                var choice = seq.CurrentPatternChoice;
                seq.ImportPattern(choice, StepReset.Lane(seq.ExportPattern(choice), lane));
            }
            SelectLane(lane);
            lblStatusBar.Text = $"{what} reset on all steps — ↶ brings it back.";
        }

        private void ResetBassTrack()
        {
            btnStepMode_Click(btnModeBass, EventArgs.Empty);
            undoHistory.SetNextLabel("Reset BASS");
            synthEngine.Sequencer.ClearPattern(synthEngine.Sequencer.CurrentPatternChoice);
            UpdateAllStepButtons();
            lblStatusBar.Text = "BASS pattern cleared — ↶ brings it back.";
        }

        private void ResetHighTrack()
        {
            undoHistory.SetNextLabel("Reset HIGH");
            synthEngine.Groovebox.High.Line = null;
            SelectTrack(high: true);
            lblStatusBar.Text = "HIGH line cleared — ↶ brings it back.";
        }

        private void ResetDrumTrack()
        {
            undoHistory.SetNextLabel(SimplePanel.ResetDrumsLabel);
            SimplePanel.ResetDrums(synthEngine.Drums);
            MarkDrumPatternCustom();
            ShowDrumTrack();
            lblStatusBar.Text = "All drums cleared — ↶ brings them back.";
        }
    }
}
