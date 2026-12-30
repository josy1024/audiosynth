using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>LOUD (D127, D128): key 4 and a button in both views. Quiet verse, loud chorus.</summary>
    public partial class KeyPlayerForm
    {
        private Button btnLoud = null!, btnSimpleLoud = null!;
        private LoudSound? loudSound; // set = the loud values are on the knobs
        private StyleEffect? loudEffect; // what the press found; the bar may start much later

        private Button MakeLoudButton(Control parent, Rectangle bounds, float fontSize)
        {
            var b = new Button
            {
                Text = "LOUD", Bounds = bounds, FlatStyle = FlatStyle.Flat, TabStop = false,
                BackColor = UiColors.ButtonOff, ForeColor = UiColors.Text, Font = new Font("Segoe UI", fontSize, FontStyle.Bold),
            };
            b.Click += (_, _) => PressLoud();
            keyTips.SetToolTip(b, UiText.LoudTip);
            parent.Controls.Add(b);
            return b;
        }

        private void PressLoud()
        {
            if (learnRun != null) { lblStatusBar.Text = UiText.LoudNotWhileLearning; return; }
            var loud = synthEngine.Groovebox.Loud;
            if (loudSound == null) loudEffect = StyleEffectOf(previewEntry ?? FindStyleEntry(currentStyleId));
            loud.Press(synthEngine.Sequencer.IsRunning);
            lblStatusBar.Text = UiText.LoudMessage(loud.State);
            RefreshLoud(blink: true);
        }

        /// <summary>Bring the knobs in line with the switch. Runs on the window's thread, right after the bar line.</summary>
        private void SyncLoudSound()
        {
            bool isLoud = synthEngine.Groovebox.Loud.IsLoud;
            if (isLoud && loudSound == null && loudEffect != null)
            {
                var values = loudEffect.LoudValues(a =>
                    StyleBarPanel.AmountAddresses.Contains(a) && IsParameterBypassed(a) ? 0 : ReadParameterFromUi(a));
                var sound = new LoudSound(parameterRegistry, values.Keys, ReadParameterFromUi, IsParameterBypassed);
                parameterWriter.Apply(values);
                ApplyAcidKnobsToEngine();
                sound.LoudIsSet(ReadParameterFromUi, IsParameterBypassed);
                loudSound = sound;
            }
            else if (!isLoud && loudSound is { } sound)
            {
                sound.LetGoOfTouched(ReadParameterFromUi, IsParameterBypassed);
                loudSound = null;
                parameterWriter.Apply(sound.Quiet.ToDictionary(q => q.Address, q => q.Value));
                foreach (var q in sound.Quiet)
                    if (ParameterKnobs.KnobFields.ContainsKey(q.Address)) KnobFor(q.Address).IsBypassed = q.Off;
                ApplyAcidKnobsToEngine(); // a knob that is off stays off in the engine
            }
        }

        /// <summary>LOUD off and the quiet sound back, at once: another sound comes, or ↶.</summary>
        private void EndLoud()
        {
            synthEngine.Groovebox.Loud.Cancel();
            SyncLoudSound();
        }

        private void LoudChanged()
        {
            if (!InvokeRequired) SyncLoudSound();
            else if (IsHandleCreated && !IsDisposed)
            {
                try { BeginInvoke(new Action(SyncLoudSound)); }
                catch (InvalidOperationException) { } // the window closes right now
            }
        }

        /// <summary>UI timer: button look, and no waiting for a bar that never comes.</summary>
        private void RefreshLoud(bool blink)
        {
            if (btnLoud == null) return;
            var loud = synthEngine.Groovebox.Loud;
            if (!synthEngine.Sequencer.IsRunning) loud.OnBarStarted();
            var (back, fore) = LoopPanel.LoudLook(loud.State, blink);
            foreach (var b in new[] { btnLoud, btnSimpleLoud })
            {
                if (b == null) continue;
                SetButtonLook(b, back, b.Text);
                if (b.ForeColor != fore) b.ForeColor = fore;
            }
        }
    }
}
