using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// HIGH track (loop-pedal D19, D26, D38, D39; josy 2026-12-20):
    /// - the track switch reads BASS | HIGH | DRUMS; with HIGH selected the step buttons and lanes
    ///   edit the HIGH line, live keys play the Vox voice and the loop switch (1) records the HIGH loop;
    /// - box 1 becomes "1. HIGH Vox" with VOWEL, VIBRATO, BRIGHTNESS, ATTACK, RELEASE and HARMONY;
    /// - VOX VOL joins the mixer row.
    /// Everything lands in the HIGH line and Vox settings, which the preset snapshot already
    /// carries: saved with the sound and the session, and part of undo.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private bool isHighTrack;
        private Button btnTrackHigh = null!;
        private Panel pnlVox = null!;
        private KnobControl knobVoxVowel = null!, knobVoxVibrato = null!, knobVoxBright = null!, knobVoxAttack = null!, knobVoxRelease = null!;
        private Button btnVoxHarmony = null!;
        private KnobControl knobVoxVol = null!;
        private Button btnHighVox = null!, btnHighPiano = null!;
        private VoxTone sungTone = VoxTone.Vox; // what Vox goes back to: a style may bring a sine "pling"
        private bool syncingVox;
        private string bassBoxTitle = "1. Bass Sound";

        private void BuildHighTrack()
        {
            // --- Track switch BASS | HIGH | DRUMS (D19) ---
            btnTrackHigh = new Button
            {
                Text = "HIGH", Location = new Point(90, 174), Size = new Size(74, 22),
                FlatStyle = FlatStyle.Flat, Font = btnModeBass.Font, ForeColor = Color.White,
                BackColor = UiColors.ButtonOff, TabStop = false,
            };
            btnTrackHigh.FlatAppearance.BorderSize = 0;
            HoldToReset(btnTrackHigh, () => SelectTrack(high: true), ResetHighTrack); // D93
            grpSequencer.Controls.Add(btnTrackHigh);
            keyTips.SetToolTip(btnTrackHigh, "HIGH track: the steps, live keys and loop 1 go to the HIGH voice (Vox or E-Piano). Hold 1 s = empty the HIGH line.");
            BuildTrackResets();
            btnTrackDrums.Location = new Point(166, 174);
            foreach (Control c in grpSequencer.Controls)
                if (c is Label l && l.Text == "track") l.Location = new Point(246, 178);

            // --- Box 1 becomes "1. HIGH Vox" (D26) ---
            pnlVox = new Panel
            {
                Location = new Point(4, 18), Size = new Size(grpSynth.ClientSize.Width - 8, grpSynth.ClientSize.Height - 22),
                BackColor = grpSynth.BackColor, Visible = false,
            };
            KnobControl Vox(string title, int col, int row, float min, float max, float value, string format, string tip)
            {
                var k = new KnobControl
                {
                    Location = new Point(8 + col * 80, 8 + row * 88), Size = new Size(76, 80),
                    Minimum = min, Maximum = max, Value = value, DefaultValue = value, Title = title,
                    ValueFormat = format, ArcColor = UiColors.High, Description = tip,
                };
                k.ValueChanged += (_, _) => VoxKnobsToEngine();
                pnlVox.Controls.Add(k);
                return k;
            }
            var d = VoxSettings.Default;
            knobVoxVowel = Vox("VOWEL", 0, 0, 0f, 100f, d.Vowel * 100, "{0:F0}%", "Vowel: A … E … I … O … U.");
            knobVoxVibrato = Vox("VIBRATO", 1, 0, 0f, 100f, d.Vibrato * 100, "{0:F0}%", "Vibrato: how much the voice wobbles; on the E-Piano the loudness (tremolo).");
            knobVoxBright = Vox("BRIGHTNESS", 2, 0, 0f, 100f, d.Brightness * 100, "{0:F0}%", "Brightness: soft … bright, a little breath on top.");
            knobVoxAttack = Vox("ATTACK", 0, 1, 1f, 1000f, d.AttackMs, "{0:F0} ms", "Attack: how slowly each note swells in.");
            knobVoxRelease = Vox("RELEASE", 1, 1, 5f, 2000f, d.ReleaseMs, "{0:F0} ms", "Release: how long a note fades after it ends.");
            btnVoxHarmony = new Button
            {
                Location = new Point(8 + 2 * 80, 8 + 88 + 24), Size = new Size(76, 30),
                FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White, BackColor = UiColors.High, TabStop = false,
            };
            btnVoxHarmony.FlatAppearance.BorderSize = 0;
            btnVoxHarmony.Click += (_, _) =>
            {
                var s = synthEngine.Groovebox.High.Settings;
                synthEngine.Groovebox.High.Settings = s with { Harmony = HighTrackPanel.NextHarmony(s.Harmony) };
                SyncVoxKnobs();
            };
            pnlVox.Controls.Add(btnVoxHarmony);
            pnlVox.Controls.Add(new Label
            {
                Text = "HARMONY", Location = new Point(8 + 2 * 80, 8 + 88 + 6), Size = new Size(76, 16),
                TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = grpSynth.ForeColor,
            });
            keyTips.SetToolTip(btnVoxHarmony, "Harmony: Unison / +3rd / +5th / Triad (1-3-5); the third follows the key.");

            // --- Sound of the HIGH track: Vox | E-Piano (D91) ---
            pnlVox.Controls.Add(new Label
            {
                Text = "SOUND", Location = new Point(8, 196), Size = new Size(76, 28),
                TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                ForeColor = grpSynth.ForeColor,
            });
            btnHighVox = SmallButton(new Point(88, 196), new Size(76, 28));
            btnHighVox.Text = "Vox";
            btnHighVox.Click += (_, _) => SetHighTone(sungTone);
            btnHighPiano = SmallButton(new Point(168, 196), new Size(76, 28));
            btnHighPiano.Text = "E-Piano";
            btnHighPiano.Click += (_, _) => SetHighTone(VoxTone.EPiano);
            pnlVox.Controls.Add(btnHighVox);
            pnlVox.Controls.Add(btnHighPiano);
            keyTips.SetToolTip(btnHighVox, UiText.HighVoxTip);
            keyTips.SetToolTip(btnHighPiano, UiText.HighPianoTip);
            grpSynth.Controls.Add(pnlVox);
            pnlVox.BringToFront();

            // --- VOX VOL in the mixer (D26): after CHORDS, the strip 4 px tighter so eight fit ---
            knobVoxVol = MakeKnob(grpMixer, "VOX VOL", 0f, 100f, 50f, "{0:F0}%", UiColors.High,
                "HIGH volume (Vox or E-Piano). Right-click = mute.", Point.Empty, canBypass: true);
            knobVoxVol.ValueChanged += (_, _) => ApplyVoxVol();
            knobVoxVol.BypassChanged += (_, _) => ApplyVoxVol();
            var strip = new[] { knobSeqVol, knobKeysVol, knobDrumMasterVol, knobChordVol, knobVoxVol, knobMicVol, knobBpm, knobMasterVol };
            for (int i = 0; i < strip.Length; i++)
            {
                strip[i].Size = new Size(76, 80);
                strip[i].Location = new Point(12 + i * 92, 18);
            }
            ApplyVoxVol();
            SyncVoxKnobs();
        }

        /// <summary>BASS / HIGH from the track switch; DRUMS goes through the drum mode as before.</summary>
        private void SelectTrack(bool high)
        {
            isHighTrack = high;
            isDrumStepMode = false;
            synthEngine.Groovebox.LiveToHigh = high;
            lastBassLoopState = (LoopState)(-1); // the loop button now shows the other loop: no message
            UpdateStepModeButtonColors();
            UpdateLaneButtonColors();
            UpdateAllStepButtons();
        }

        /// <summary>Called from ShowTrackRow: button colours, box 1 contents, live routing.</summary>
        private void ShowHighTrackState()
        {
            if (btnTrackHigh == null) return;
            bool high = HighTrackPanel.IsHighShown(isHighTrack, isDrumStepMode);
            if (isDrumStepMode && isHighTrack) { isHighTrack = false; }
            synthEngine.Groovebox.LiveToHigh = high;
            btnTrackHigh.BackColor = high ? UiColors.High : UiColors.ButtonOff;
            if (high) btnModeBass.BackColor = UiColors.ButtonOff;
            if (pnlVox.Visible != high)
            {
                if (high) { bassBoxTitle = grpSynth.Text; SyncVoxKnobs(); }
                else grpSynth.Text = bassBoxTitle;
                pnlVox.Visible = high;
                if (high) grpSynth.Text = HighTrackPanel.BoxTitle(synthEngine.Groovebox.High.Settings.Tone);
            }
        }

        private Color LaneOnColor(StepLane lane) =>
            isHighTrack ? UiColors.High : lane == StepLane.Accent ? UiColors.Acid : UiColors.Bass;

        // ---------------- steps ----------------

        private void EditHighStep(int index, MouseButtons button)
        {
            var high = synthEngine.Groovebox.High;
            bool left = button == MouseButtons.Left;
            var line = HighTrackPanel.Click(high.Line, selectedLane, index, left);
            high.Line = line;
            if (HighTrackPanel.PlaysPreview(selectedLane, left, line, index)) PreviewHighStep(line![index]);
        }

        private void NudgeHighStep(int index, int dir)
        {
            var high = synthEngine.Groovebox.High;
            high.Line = HighTrackPanel.Drag(high.Line, selectedLane, index, dir);
        }

        /// <summary>A short taste of the note you just set, while stopped (like the bass steps).</summary>
        private void PreviewHighStep(HighStep step)
        {
            if (synthEngine.Sequencer.IsRunning) return;
            double hz = HighTrackPanel.StepHz(synthEngine.Sequencer.BaseRootFrequency, step.NoteOffset, synthEngine.Sequencer.TranspositionSemitones);
            synthEngine.Groovebox.High.LiveNoteOn(hz, step.Velocity);
            var t = new System.Windows.Forms.Timer { Interval = 250 };
            t.Tick += (_, _) => { t.Stop(); t.Dispose(); synthEngine.Groovebox.High.LiveNoteOff(); };
            t.Start();
        }

        private void ApplyHighStepLook(Button btn, int i, bool isPlayingCursor)
        {
            var line = synthEngine.Groovebox.High.Line;
            var s = line?[i] ?? default;
            string value = HighTrackPanel.StepValue(s, selectedLane, synthEngine.Sequencer.TranspositionSemitones);
            btn.Text = $"{i + 1}\r\n{value}";
            bool accent = s.Active && HighLineEdit.IsAccent(s);
            btn.FlatAppearance.BorderSize = accent ? 2 : 1;
            btn.FlatAppearance.BorderColor = accent ? AccentColor : Color.FromArgb(70, 80, 95);
            if (isPlayingCursor) { btn.BackColor = UiColors.Playing; btn.ForeColor = Color.Black; }
            else if (s.Active) { btn.BackColor = i % 4 == 0 ? UiColors.High : UiColors.HighBeat; btn.ForeColor = Color.White; }
            else { btn.BackColor = i % 4 == 0 ? Color.FromArgb(50, 56, 65) : Color.FromArgb(36, 40, 48); btn.ForeColor = Color.Gray; }
        }


        // ---------------- Vox knobs ----------------

        private void VoxKnobsToEngine()
        {
            if (syncingVox) return;
            var high = synthEngine.Groovebox.High;
            high.Settings = HighTrackPanel.FromKnobs(high.Settings, knobVoxVowel.Value, knobVoxVibrato.Value,
                knobVoxBright.Value, knobVoxAttack.Value, knobVoxRelease.Value);
        }

        /// <summary>Knobs follow the engine (style, preset, undo); no echo back.</summary>
        private void SyncVoxKnobs()
        {
            if (knobVoxVowel == null) return;
            var s = synthEngine.Groovebox.High.Settings;
            var k = HighTrackPanel.ToKnobs(s);
            syncingVox = true;
            knobVoxVowel.Value = k.vowel;
            knobVoxVibrato.Value = k.vibrato;
            knobVoxBright.Value = k.brightness;
            knobVoxAttack.Value = k.attackMs;
            knobVoxRelease.Value = k.releaseMs;
            syncingVox = false;
            btnVoxHarmony.Text = HighTrackPanel.HarmonyName(s.Harmony);

            bool piano = s.Tone == VoxTone.EPiano;
            if (!piano) sungTone = s.Tone;
            btnHighVox.BackColor = piano ? UiColors.ButtonOff : UiColors.High;
            btnHighPiano.BackColor = piano ? UiColors.High : UiColors.ButtonOff;
            knobVoxVowel.Visible = knobVoxAttack.Visible = HighTrackPanel.UsesVowelAndAttack(s.Tone);
            if (HighTrackPanel.IsHighShown(isHighTrack, isDrumStepMode)) grpSynth.Text = HighTrackPanel.BoxTitle(s.Tone);
        }

        /// <summary>Vox or E-Piano (D91). The knobs keep their values, so switching back sounds as before.</summary>
        private void SetHighTone(VoxTone tone)
        {
            var high = synthEngine.Groovebox.High;
            high.Settings = high.Settings with { Tone = tone };
            SyncVoxKnobs();
        }

        private void ApplyVoxVol() =>
            synthEngine.Groovebox.High.Volume = HighTrackPanel.Volume(knobVoxVol.Value, knobVoxVol.IsBypassed);
    }
}
