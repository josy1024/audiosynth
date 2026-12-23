namespace audiosynth
{
    /// <summary>Step-edit lanes (acid core D3): what the 16 step buttons edit in BASS mode.</summary>
    public enum StepLane { Note, Gate, Accent, Slide, Octave }

    /// <summary>Acid core (v0.3.0): 4th knob column "ACID", step-edit lane switch, step marks.</summary>
    public partial class KeyPlayerForm
    {
        private static readonly Color AccentColor = Color.FromArgb(255, 220, 60);
        private static readonly string[] NoteNames = { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" };

        private GroupBox grpAcid = null!;
        private KnobControl knobAccent = null!;
        private KnobControl knobSlide = null!;
        private KnobControl knobDrive = null!;
        private KnobControl knobSwing = null!;
        private KnobControl knobBpm = null!;
        private KnobControl knobSeqVol = null!;
        private KnobControl knobChordVol = null!;
        private readonly Button[] laneButtons = new Button[5];
        private StepLane selectedLane = StepLane.Note;

        private KnobControl MakeKnob(Control parent, string title, float min, float max, float value, string format,
            Color arc, string description, Point location, bool canBypass = false, bool snap = false)
        {
            var knob = new KnobControl
            {
                Location = location,
                Size = new Size(76, 80),
                Minimum = min,
                Maximum = max,
                Title = title,
                ValueFormat = format,
                ArcColor = arc,
                Description = description,
                CanBypass = canBypass,
                SnapToInteger = snap,
                TabStop = false
            };
            knob.Value = value;
            knob.DefaultValue = value;
            knob.DescriptionHovered += OnKnobHovered;
            parent.Controls.Add(knob);
            return knob;
        }

        /// <summary>Build the ACID column and the lane switch (runs before the engine settings are applied).</summary>
        private void BuildAcidControls()
        {
            grpAcid = new GroupBox
            {
                Text = "4. ACID",
                Location = new Point(1026, 138),
                Size = new Size(170, 272),
                ForeColor = grpSynth.ForeColor,
                Font = grpSynth.Font
            };
            Controls.Add(grpAcid);

            var acid = Color.FromArgb(255, 200, 40);
            knobAccent = MakeKnob(grpAcid, "ACCENT", 0f, 100f, 50f, "{0:F0}%", acid,
                "Accent: accented steps play +6 dB louder with this much extra filter envelope; runs of accents get brighter. Right-click = accents off.",
                new Point(4, 18), canBypass: true);
            knobSlide = MakeKnob(grpAcid, "SLIDE", 10f, 200f, 60f, "{0:F0} ms", acid,
                "Slide time: how long a slide (or overlapping keys) glides to the next note, the same for any interval.",
                new Point(88, 18));
            knobDrive = MakeKnob(grpAcid, "DRIVE", 0f, 100f, 0f, "{0:F0}%", Color.OrangeRed,
                "Drive: saturation before the filter. Changes the colour more than the level. Right-click = off.",
                new Point(4, 100), canBypass: true);
            knobSwing = MakeKnob(grpAcid, "SWING", 50f, 75f, 50f, "{0:F0}%", Color.MediumOrchid,
                "Swing: delays every second 16th, or every second 8th with the button below (50 = straight, 66 = shuffle). Bass, drums and chords follow. Right-click = straight.",
                new Point(88, 100), canBypass: true);
            knobBpm = MakeKnob(grpAcid, "BPM", (float)StepSequencer.MinBpm, (float)StepSequencer.MaxBpm, 125f, "{0:F0}", Color.LimeGreen,
                "Tempo 60–200 BPM. Wheel or drag up/down, Shift/Ctrl = fine, double-click = 125.",
                new Point(46, 182), snap: true); // moved into the mixer row by BuildLayout (#63)
            // MASTER VOL lives here now (column 4); the designer creates it
            grpBackingFx.Controls.Remove(knobMasterVol);
            knobMasterVol.Location = new Point(88, 182);
            knobMasterVol.Size = new Size(76, 80);
            grpAcid.Controls.Add(knobMasterVol);

            // Column 3, FX section: SEQ VOL | CHORUS WET | CHORD VOL, chord progression below
            var fxLine = new Panel { Location = new Point(12, 146), Size = new Size(301, 1), BackColor = Color.FromArgb(190, 196, 206) };
            var lblFx = new Label
            {
                Text = "FX",
                AutoSize = true,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(55, 65, 80),
                Location = new Point(12, 152)
            };
            grpBackingFx.Controls.Add(fxLine);
            grpBackingFx.Controls.Add(lblFx);

            knobSeqVol = MakeKnob(grpBackingFx, "SEQ VOL", 0f, 100f, 100f, "{0:F0}%", Color.DeepSkyBlue,
                "Bass line volume (sequencer and note loop). Live keys use KEYS/MIDI. Right-click = mute.",
                new Point(12, 172), canBypass: true);
            knobChorusDepth.Size = new Size(76, 80);
            knobChordVol = MakeKnob(grpBackingFx, "CHORD VOL", 0f, 100f, 45f, "{0:F0}%", Color.FromArgb(45, 160, 130),
                "Chord pad volume. Right-click = chords off / on (pick the progression below).",
                new Point(164, 172), canBypass: true);
            knobChordVol.IsBypassed = true; // chords start off, like before
            var lblChordProg = new Label
            {
                Text = "Chord progression:",
                AutoSize = true,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                Location = new Point(56, 259)
            };
            grpBackingFx.Controls.Add(lblChordProg);

            knobAccent.ValueChanged += knobAccent_Changed;
            knobAccent.BypassChanged += knobAccent_Changed;
            knobSlide.ValueChanged += knobSlide_Changed;
            knobDrive.ValueChanged += knobDrive_Changed;
            knobDrive.BypassChanged += knobDrive_Changed;
            knobSwing.ValueChanged += knobSwing_Changed;
            knobSwing.BypassChanged += knobSwing_Changed;
            knobBpm.ValueChanged += knobBpm_Changed;
            knobSeqVol.ValueChanged += knobSeqVol_Changed;
            knobSeqVol.BypassChanged += knobSeqVol_Changed;
            knobChordVol.ValueChanged += knobChordVol_Changed;
            knobChordVol.BypassChanged += knobChordVol_Changed;

            // Step-edit lane switch above the step grid
            string[] names = { "NOTE", "GATE", "ACCENT", "SLIDE", "OCT" };
            int[] widths = { 58, 58, 66, 58, 59 };
            int x = 14;
            for (int i = 0; i < names.Length; i++)
            {
                var lane = (StepLane)i;
                var b = new Button
                {
                    Text = names[i],
                    Location = new Point(x, 200),
                    Size = new Size(widths[i] - 2, 22),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                    ForeColor = Color.White,
                    TabStop = false
                };
                b.FlatAppearance.BorderSize = 0;
                HoldToReset(b, () => SelectLane(lane), () => ResetLane(lane)); // D93
                keyTips.SetToolTip(b, Core.StepReset.LaneTip(lane));
                laneButtons[i] = b;
                grpSequencer.Controls.Add(b);
                x += widths[i];
            }
            UpdateLaneButtonColors();
        }

        private void SelectLane(StepLane lane)
        {
            selectedLane = lane;
            isDrumStepMode = false; // the lanes edit the bass line
            UpdateStepModeButtonColors();
            UpdateLaneButtonColors();
            UpdateAllStepButtons();
        }

        private void UpdateLaneButtonColors()
        {
            for (int i = 0; i < laneButtons.Length; i++)
            {
                var b = laneButtons[i];
                if (b == null) continue;
                bool on = !isDrumStepMode && (int)selectedLane == i;
                b.BackColor = on ? LaneOnColor((StepLane)i) : UiColors.ButtonOff;
            }
        }

        /// <summary>Bass-mode click on step <paramref name="index"/> for the selected lane.</summary>
        private void EditBassStep(int index, MouseButtons button)
        {
            if (isHighTrack) { EditHighStep(index, button); return; } // the lanes edit HIGH (D19)
            var seq = synthEngine.Sequencer;
            bool left = button == MouseButtons.Left;
            bool right = button == MouseButtons.Right;
            switch (selectedLane)
            {
                case StepLane.Note:
                    if (left) seq.ToggleStepActive(index);
                    else if (right) seq.CycleStepNote(index);
                    break;
                case StepLane.Gate:
                    if (left) seq.CycleStepGate(index, +1);
                    else if (right) seq.CycleStepGate(index, -1);
                    break;
                case StepLane.Accent:
                    if (left || right) seq.ToggleStepAccent(index);
                    break;
                case StepLane.Slide:
                    if (left || right) seq.ToggleStepSlide(index);
                    break;
                case StepLane.Octave:
                    if (left) seq.CycleStepOctave(index, +1);
                    else if (right) seq.CycleStepOctave(index, -1);
                    break;
            }
        }

        private string NoteName(SequencerStep step)
        {
            // Root A1 = MIDI 33; show what you hear, transposition included
            int midi = 33 + step.TotalSemitones + synthEngine.Sequencer.TranspositionSemitones;
            midi = Math.Clamp(midi, 0, 127);
            return $"{NoteNames[midi % 12]}{midi / 12 - 1}";
        }

        private static string StepMarks(SequencerStep step)
        {
            string marks = "";
            if (step.Accent) marks += "A";
            if (step.Slide) marks += "↗";
            if (step.Octave > 0) marks += "▲";
            else if (step.Octave < 0) marks += "▼";
            return marks;
        }

        /// <summary>Text and border of a bass step; accent, slide and octave marks show on every lane.</summary>
        private void ApplyBassStepLook(Button btn, int i, SequencerStep step)
        {
            string value = selectedLane switch
            {
                StepLane.Gate => $"{step.GateLength * 100:0}%",
                StepLane.Accent => step.Accent ? "A" : "·",
                StepLane.Slide => step.Slide ? "↗" : "·",
                StepLane.Octave => step.Octave > 0 ? "▲" : step.Octave < 0 ? "▼" : "–",
                _ => NoteName(step)
            };
            string marks = selectedLane == StepLane.Note || selectedLane == StepLane.Gate ? StepMarks(step) : "";
            btn.Text = string.IsNullOrEmpty(marks) ? $"{i + 1}\r\n{value}" : $"{i + 1}\r\n{value}\r\n{marks}";
            btn.FlatAppearance.BorderSize = step.Accent ? 2 : 1;
            btn.FlatAppearance.BorderColor = step.Accent ? AccentColor : Color.FromArgb(70, 80, 95);
        }

        /// <summary>GATE lane: a bar on the right edge shows the gate length; a slide draws a link to the next step.</summary>
        private void StepButton_Paint(object? sender, PaintEventArgs e)
        {
            if (isDrumStepMode || isHighTrack || sender is not Button btn || btn.Tag is not int i) return;
            var step = synthEngine.Sequencer.GetStep(i);
            var g = e.Graphics;
            if (selectedLane == StepLane.Gate)
            {
                int h = (int)((btn.Height - 8) * step.GateLength);
                using var brush = new SolidBrush(Color.FromArgb(200, 120, 220, 255));
                g.FillRectangle(brush, btn.Width - 6, btn.Height - 4 - h, 3, h);
            }
            if (step.Slide)
            {
                using var pen = new Pen(Color.FromArgb(220, 120, 220, 255), 2);
                g.DrawLine(pen, btn.Width - 10, 4, btn.Width - 1, 4);
            }
        }

        private void knobAccent_Changed(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.AccentAmount = knobAccent.Value / 100f;
            synthEngine.BassVoice.AccentBypassed = knobAccent.IsBypassed;
        }

        private void knobSlide_Changed(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.SlideTimeMs = knobSlide.Value;
        }

        private void knobDrive_Changed(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Drive = knobDrive.Value / 100f;
            synthEngine.BassVoice.DriveBypassed = knobDrive.IsBypassed;
        }

        private void knobSwing_Changed(object? sender, EventArgs e)
        {
            synthEngine.Sequencer.Swing = knobSwing.IsBypassed ? StepSequencer.MinSwing : knobSwing.Value / 100.0;
        }

        private void knobBpm_Changed(object? sender, EventArgs e)
        {
            synthEngine.Sequencer.BPM = Math.Round(knobBpm.Value);
            synthEngine.Sequencer.RecalculateStepLength();
        }

        /// <summary>CHORD VOL: right-click (bypass) switches the chord pad off.</summary>
        private void knobChordVol_Changed(object? sender, EventArgs e)
        {
            bool on = !knobChordVol.IsBypassed;
            if (synthEngine.Chords.IsEnabled && !on) synthEngine.Chords.ReleaseAll();
            synthEngine.Chords.IsEnabled = on;
            synthEngine.Chords.Volume = knobChordVol.Value / 100f;
        }

        private void knobSeqVol_Changed(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Volume = knobSeqVol.IsBypassed ? 0f : knobSeqVol.Value / 100f;
        }

        /// <summary>Push all ACID knobs into the engine (startup, after "Reset Audio").</summary>
        private void ApplyAcidKnobsToEngine()
        {
            knobAccent_Changed(null, EventArgs.Empty);
            knobSlide_Changed(null, EventArgs.Empty);
            knobDrive_Changed(null, EventArgs.Empty);
            knobSwing_Changed(null, EventArgs.Empty);
            knobBpm_Changed(null, EventArgs.Empty);
            knobSeqVol_Changed(null, EventArgs.Empty);
            knobChordVol_Changed(null, EventArgs.Empty);
            if (knobKeysVol != null) knobKeysVol_Changed(null, EventArgs.Empty);
        }
    }
}
