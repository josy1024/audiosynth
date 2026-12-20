using System.Diagnostics;
using Timer = System.Windows.Forms.Timer;

namespace audiosynth
{
    /// <summary>Loop pedal UI: BASS note loop (v0.3.1, key R) and mic loop (v0.3.2, key L).</summary>
    public partial class KeyPlayerForm
    {
        private const int HoldToClearMs = 1000;
        private const int KeyReleaseDelayMs = 50; // NoteOffTimer interval

        private Button btnLoop = null!;
        private Button btnLoopUndo = null!;

        private GroupBox grpMic = null!;
        private Button btnMic = null!;
        private ComboBox cboMicBars = null!;
        private KnobControl knobMicGain = null!;
        private KnobControl knobMicVol = null!;
        private KnobControl knobMicFeedback = null!;
        private CheckBox chkMicFollow = null!;
        private CheckBox chkMicMonitor = null!;
        private Button btnMicExport = null!;
        private DoubleBufferedPanel pnlMicMeter = null!;

        private MicInput? micInput;
        private readonly Timer micRetryTimer = new Timer { Interval = 5000 };

        /// <summary>One hold-to-clear switch (button or key): tap = toggle on release, hold 1 s = clear.</summary>
        private sealed class LoopSwitch
        {
            public readonly Timer HoldTimer = new Timer { Interval = HoldToClearMs };
            public bool IsDown;
            public bool Cleared;
        }

        private readonly LoopSwitch bassSwitch = new();
        private readonly LoopSwitch micSwitch = new();
        private readonly LoopSwitch drumSwitch = new();
        private bool[]? drumLaneUndo;
        private DrumInstrument drumLaneUndoInst;
        private bool lastUndoIsDrumLane;
        private LoopTarget lastLoopTarget = LoopTarget.BassLoop;
        private int lastPatternVersion = -1;
        private LoopState lastBassLoopState = (LoopState)(-1);
        private LoopState lastMicLoopState = (LoopState)(-1);

        private void BuildLoopControls()
        {
            // ● LOOP and ↶ next to the play button
            btnLoop = new Button
            {
                Text = "● LOOP",
                Location = new Point(208, 20),
                Size = new Size(70, 30),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White,
                TabStop = false
            };
            btnLoop.FlatAppearance.BorderSize = 0;
            WireHoldSwitch(btnLoop, bassSwitch, LoopTarget.BassLoop);
            grpSequencer.Controls.Add(btnLoop);

            btnLoopUndo = new Button
            {
                Text = "↶",
                Location = new Point(282, 20),
                Size = new Size(39, 30),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(70, 75, 85),
                TabStop = false
            };
            btnLoopUndo.FlatAppearance.BorderSize = 0;
            btnLoopUndo.Click += (_, _) => GlobalUndo(); // one undo (D24)
            grpSequencer.Controls.Add(btnLoopUndo);

            BuildMicControls();
        }

        private void BuildMicControls()
        {
            grpMic = new GroupBox
            {
                Text = "5. MIC LOOP",
                Location = new Point(1026, 414),
                Size = new Size(170, 284),
                ForeColor = grpSynth.ForeColor,
                Font = grpSynth.Font
            };
            Controls.Add(grpMic);

            btnMic = new Button
            {
                Text = "● MIC",
                Location = new Point(8, 18),
                Size = new Size(76, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White,
                TabStop = false
            };
            btnMic.FlatAppearance.BorderSize = 0;
            WireHoldSwitch(btnMic, micSwitch, LoopTarget.MicLoop);
            grpMic.Controls.Add(btnMic);

            cboMicBars = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(90, 20),
                Size = new Size(72, 21),
                TabStop = false
            };
            cboMicBars.Items.AddRange(new object[] { "1 bar", "2 bars", "4 bars" });
            cboMicBars.SelectedIndex = 1;
            grpMic.Controls.Add(cboMicBars);

            var mic = Color.FromArgb(240, 90, 120);
            knobMicGain = MakeKnob(grpMic, "MIC GAIN", -12f, 48f, DefaultMicGainDb, "{0:+0;-0;0} dB", mic,
                "Microphone input gain. Speak and turn it up until the meter reaches the yellow mark; red = too loud.", new Point(4, 48));
            knobMicVol = MakeKnob(grpMic, "MIC VOL", 0f, 200f, 100f, "{0:F0}%", mic,
                "Mic loop playback volume. Right-click = mute.", new Point(88, 48), canBypass: true);
            knobMicFeedback = MakeKnob(grpMic, "FEEDBACK", -12f, 0f, -1f, "{0:F1} dB", mic,
                "Overdub feedback: how much quieter older layers get on every DUB pass (0 dB = no fade).", new Point(4, 146));

            pnlMicMeter = new DoubleBufferedPanel
            {
                Location = new Point(8, 132),
                Size = new Size(154, 10),
                BackColor = Color.FromArgb(32, 38, 48)
            };
            pnlMicMeter.Paint += pnlMicMeter_Paint;
            grpMic.Controls.Add(pnlMicMeter);

            chkMicFollow = new CheckBox
            {
                Text = "Follow slot",
                Checked = true,
                Location = new Point(86, 156),
                Size = new Size(80, 18),
                Font = new Font("Segoe UI", 8F),
                TabStop = false
            };
            chkMicMonitor = new CheckBox
            {
                Text = "Monitor",
                Location = new Point(86, 180),
                Size = new Size(80, 18),
                Font = new Font("Segoe UI", 8F),
                TabStop = false
            };
            grpMic.Controls.Add(chkMicFollow);
            grpMic.Controls.Add(chkMicMonitor);

            btnMicExport = new Button
            {
                Text = "Export WAV…",
                Location = new Point(8, 236),
                Size = new Size(154, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(70, 75, 85),
                TabStop = false
            };
            btnMicExport.FlatAppearance.BorderSize = 0;
            btnMicExport.Click += btnMicExport_Click;
            grpMic.Controls.Add(btnMicExport);

            knobMicGain.ValueChanged += (_, _) => ApplyMicSettingsToEngine();
            knobMicVol.ValueChanged += (_, _) => ApplyMicSettingsToEngine();
            knobMicVol.BypassChanged += (_, _) => ApplyMicSettingsToEngine();
            knobMicFeedback.ValueChanged += (_, _) => ApplyMicSettingsToEngine();
            chkMicFollow.CheckedChanged += (_, _) => ApplyMicSettingsToEngine();
            chkMicMonitor.CheckedChanged += (_, _) =>
            {
                if (chkMicMonitor.Checked && !EnsureMicInput()) chkMicMonitor.Checked = false;
                ApplyMicSettingsToEngine();
                ApplyMonitorCheckbox();
            };

            micRetryTimer.Tick += (_, _) => RetryMic();

            // Key 3: tap = drum ● REC on/off, hold 1 s = clear the selected drum's 16 steps
            drumSwitch.HoldTimer.Tick += (_, _) =>
            {
                drumSwitch.HoldTimer.Stop();
                if (!drumSwitch.IsDown) return;
                drumSwitch.Cleared = true;
                ClearSelectedDrumLane();
            };
            // ● REC button: click = record on/off, hold 1 s = clear the selected drum (same as key 3)
            btnDrumRecord.MouseDown += (_, e) =>
            {
                if (e.Button == MouseButtons.Left) LoopSwitchDown(drumSwitch);
            };
            btnDrumRecord.MouseUp += (_, e) =>
            {
                if (e.Button == MouseButtons.Left) DrumSwitchUp();
            };
        }

        private int SelectedMicBars => cboMicBars.SelectedIndex switch { 0 => 1, 2 => 4, _ => 2 };

        /// <summary>Gain, volume, feedback, follow, monitor and latency compensation into the engine.</summary>
        private void ApplyMicSettingsToEngine()
        {
            var box = synthEngine.Groovebox;
            box.MicGain = MathF.Pow(10f, knobMicGain.Value / 20f);
            box.MicLoopVolume = knobMicVol.IsBypassed ? 0f : knobMicVol.Value / 100f;
            box.MicFollowSlot = chkMicFollow.Checked;
            box.MicMonitor = chkMicMonitor.Checked;
            float feedback = MathF.Pow(10f, knobMicFeedback.Value / 20f);
            int latencyMs = synthEngine.Options.LatencyMs + MicInput.CaptureBufferMs + settings.Audio.MicOffsetMs;
            int latency = Math.Max(0, latencyMs * synthEngine.SampleRate / 1000);
            foreach (var loop in new[] { box.MicLoopA, box.MicLoopB })
            {
                loop.Feedback = feedback;
                loop.LatencySamples = latency;
            }
            micInput?.Retarget(box.MicRing);
        }

        /// <summary>Start the microphone on first use (so Windows asks only when you want the mic).</summary>
        private bool EnsureMicInput()
        {
            micInput ??= new MicInput(synthEngine.Groovebox.MicRing, synthEngine.SampleRate);
            if (micInput.IsRunning) return true;
            micInput.Failed -= OnMicFailed;
            micInput.Failed += OnMicFailed;
            micInput.Retarget(synthEngine.Groovebox.MicRing);
            bool ok = micInput.Start(out string message);
            lblStatusBar.Text = message;
            return ok;
        }

        private void OnMicFailed(string message)
        {
            if (IsDisposed || !IsHandleCreated) return;
            BeginInvoke(new Action(() =>
            {
                micInput?.Stop();
                lblStatusBar.Text = $"{message} — retrying… (mic loops are kept)";
                micRetryTimer.Start();
            }));
        }

        private void RetryMic()
        {
            if (micInput == null) { micRetryTimer.Stop(); return; }
            if (micInput.Start(out string message))
            {
                micRetryTimer.Stop();
                lblStatusBar.Text = $"Microphone restored — {message}";
            }
        }

        private void WireHoldSwitch(Button button, LoopSwitch sw, LoopTarget target)
        {
            sw.HoldTimer.Tick += (_, _) =>
            {
                sw.HoldTimer.Stop();
                if (!sw.IsDown) return;
                sw.Cleared = true;
                SendLoopCommand(target, LoopCommandKind.Clear);
            };
            button.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) LoopSwitchDown(sw); };
            button.MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) LoopSwitchUp(sw, target); };
        }

        private static void LoopSwitchDown(LoopSwitch sw)
        {
            if (sw.IsDown) return;
            sw.IsDown = true;
            sw.Cleared = false;
            sw.HoldTimer.Stop();
            sw.HoldTimer.Start();
        }

        private void LoopSwitchUp(LoopSwitch sw, LoopTarget target)
        {
            if (!sw.IsDown) return;
            sw.IsDown = false;
            sw.HoldTimer.Stop();
            if (!sw.Cleared) SendLoopCommand(target, LoopCommandKind.Toggle);
        }

        private void SendLoopCommand(LoopTarget target, LoopCommandKind kind)
        {
            if (target == LoopTarget.MicLoop && kind == LoopCommandKind.Toggle && !EnsureMicInput())
                return; // the status bar says why

            if (target == LoopTarget.BassLoop && isHighTrack) target = LoopTarget.HighLoop; // loop 1 follows the track (D39)
            lastUndoIsDrumLane = false;
            if (kind == LoopCommandKind.Toggle)
            {
                lastLoopTarget = target;
                // D5: pressing the switch while stopped starts the sequencer; recording begins on step 1
                if (!synthEngine.Sequencer.IsRunning) btnSeqPlayStop_Click(this, EventArgs.Empty);
            }

            // A mic pass or clear is a ↶ step (D24); the bass loop shows up as a pattern change.
            if (target == LoopTarget.MicLoop && kind == LoopCommandKind.Clear) RecordMicLoopStep("Mic loop cleared");
            else if (target == LoopTarget.MicLoop && kind == LoopCommandKind.Toggle && !synthEngine.Groovebox.CurrentMicLoop.IsRecording)
                RecordMicLoopStep("Mic loop pass");

            synthEngine.Groovebox.Enqueue(new LoopCommand { Kind = kind, Target = target, MicBars = SelectedMicBars });

            if (kind == LoopCommandKind.Clear)
            {
                lastLoopTarget = target;
                lblStatusBar.Text = target == LoopTarget.HighLoop
                    ? "HIGH loop cleared — Ctrl+Z / ↶ brings it back."
                    : target == LoopTarget.BassLoop
                    ? "Note loop cleared (pattern emptied) — Ctrl+Z / ↶ brings it back."
                    : "Mic loop cleared — Ctrl+Z / ↶ brings it back.";
            }
        }

        private void DrumSwitchUp()
        {
            if (!drumSwitch.IsDown) return;
            drumSwitch.IsDown = false;
            drumSwitch.HoldTimer.Stop();
            if (!drumSwitch.Cleared) btnDrumRecord_Click(this, EventArgs.Empty);
        }

        private void ClearSelectedDrumLane()
        {
            var inst = selectedDrumInst;
            drumLaneUndo = synthEngine.Drums.ExportLane(inst);
            drumLaneUndoInst = inst;
            lastUndoIsDrumLane = true;
            synthEngine.Drums.ClearLane(inst);
            MarkDrumPatternCustom();
            UpdateAllStepButtons();
            lblStatusBar.Text = $"{DrumName(inst)} steps cleared — Ctrl+Z / ↶ brings them back.";
        }

        private static string DrumName(DrumInstrument inst) => inst switch
        {
            DrumInstrument.Kick => "KICK",
            DrumInstrument.Snare => "SNARE",
            DrumInstrument.HiHat => "HAT",
            _ => "CLAP"
        };

        private void UndoLastLoop()
        {
            if (lastUndoIsDrumLane && drumLaneUndo != null)
            {
                synthEngine.Drums.ImportLane(drumLaneUndoInst, drumLaneUndo);
                drumLaneUndo = null;
                lastUndoIsDrumLane = false;
                MarkDrumPatternCustom();
                UpdateAllStepButtons();
                lblStatusBar.Text = $"Undo: {DrumName(drumLaneUndoInst)} steps are back.";
                return;
            }

            synthEngine.Groovebox.Enqueue(new LoopCommand { Kind = LoopCommandKind.Undo, Target = lastLoopTarget });
            lblStatusBar.Text = lastLoopTarget == LoopTarget.BassLoop ? "Undo: note loop back to before the last pass." : "Undo: mic loop back to before the last pass.";
        }

        private static bool IsKey(Keys k, Keys digit, Keys numpad) => k == digit || k == numpad;

        /// <summary>Keyboard: 1 = note loop, 5 = mic loop (tap / hold 1 s = clear), 2 = trigger the selected drum,
        /// 3 = drum ● REC (hold 1 s = clear the selected drum), Ctrl+Z = undo.</summary>
        private bool HandleLoopKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F3 && !e.Control && !e.Alt) // status history (D27)
            {
                ShowStatusHistory();
                return true;
            }
            // One undo (D24): Ctrl+Z, Ctrl+Y / Ctrl+Shift+Z; a recording loop takes back its last pass.
            if (e.Control && e.KeyCode == Keys.Z)
            {
                if (e.Shift) GlobalRedo(); else GlobalUndo();
                return true;
            }
            if (e.Control && e.KeyCode == Keys.Y)
            {
                GlobalRedo();
                return true;
            }
            if (e.Control || e.Alt) return false;
            if (IsKey(e.KeyCode, Keys.D1, Keys.NumPad1)) { LoopSwitchDown(bassSwitch); return true; }
            if (IsKey(e.KeyCode, Keys.D5, Keys.NumPad5)) { LoopSwitchDown(micSwitch); return true; }
            if (IsKey(e.KeyCode, Keys.D3, Keys.NumPad3)) { LoopSwitchDown(drumSwitch); return true; }
            if (IsKey(e.KeyCode, Keys.D2, Keys.NumPad2))
            {
                if (!heldKeys.Contains(e.KeyCode)) // no auto-repeat machine gun
                {
                    heldKeys.Add(e.KeyCode);
                    PunchLiveDrumHit(selectedDrumInst);
                }
                return true;
            }
            return false;
        }

        private void HandleLoopKeyUp(KeyEventArgs e)
        {
            if (IsKey(e.KeyCode, Keys.D1, Keys.NumPad1)) LoopSwitchUp(bassSwitch, LoopTarget.BassLoop);
            else if (IsKey(e.KeyCode, Keys.D5, Keys.NumPad5)) LoopSwitchUp(micSwitch, LoopTarget.MicLoop);
            else if (IsKey(e.KeyCode, Keys.D3, Keys.NumPad3)) DrumSwitchUp();
        }

        private static (Color color, string text) LoopLook(LoopState state, string name, bool blink) => state switch
        {
            LoopState.ArmedRec => (blink ? Color.Crimson : Color.FromArgb(90, 40, 40), $"● {name}"),
            LoopState.Recording => (Color.Crimson, "● REC"),
            LoopState.Playing => (Color.ForestGreen, "▶ PLAY"),
            LoopState.ArmedDub => (blink ? Color.DarkOrange : Color.FromArgb(90, 60, 20), "● DUB"),
            LoopState.Dubbing => (Color.DarkOrange, "● DUB"),
            _ => (Color.FromArgb(70, 75, 85), $"● {name}")
        };

        /// <summary>UI timer: loop button states, blinking while armed, step buttons after recording, mic meter.</summary>
        private void UpdateLoopUiFromEngine()
        {
            var box = synthEngine.Groovebox;
            bool blink = (Environment.TickCount64 / 250) % 2 == 0;

            var bassState = isHighTrack ? box.HighLoop.State : box.BassLoop.State; // loop 1 follows the track (D39)
            if (isHighTrack && box.HighLoop.IsRecording) UpdateAllStepButtons(); // recorded notes appear as you play
            var micLoop = box.CurrentMicLoop;
            var micState = micLoop.State;
            string slot = synthEngine.Sequencer.CurrentPatternChoice == SequencerPatternChoice.PatternA ? "A" : "B";

            var (c1, t1) = LoopLook(bassState, "LOOP 1", blink);
            SetButtonLook(btnLoop, c1, t1);

            var (c2, t2) = LoopLook(micState, "MIC", blink);
            string micText = micState switch
            {
                LoopState.Empty => $"● MIC {slot}",
                // While recording: which bar of how many, so you know when it starts playing back
                LoopState.Recording => $"● REC {MicBarNow(micLoop)}/{micLoop.Bars}",
                _ => $"{t2} {slot}"
            };
            SetButtonLook(btnMic, c2, micText);

            if (bassState != lastBassLoopState)
            {
                if (lastBassLoopState >= 0) ShowLoopMessage(BassLoopMessage(bassState));
                lastBassLoopState = bassState;
            }
            if (micState != lastMicLoopState)
            {
                if (lastMicLoopState >= 0) ShowLoopMessage(MicLoopMessage(micState, slot, micLoop.Bars));
                lastMicLoopState = micState;
            }

            int version = synthEngine.Sequencer.PatternVersion;
            if (version != lastPatternVersion)
            {
                lastPatternVersion = version;
                UpdateAllStepButtons();
            }

            if (micInput?.IsRunning == true) pnlMicMeter.Invalidate();
        }

        private static void SetButtonLook(Button b, Color color, string text)
        {
            if (b.BackColor != color) b.BackColor = color;
            if (b.Text != text) b.Text = text;
        }

        private static int MicBarNow(MicLoop loop)
        {
            int barLength = Math.Max(1, loop.LengthSamples / Math.Max(1, loop.Bars));
            return Math.Clamp(loop.Position / barLength + 1, 1, loop.Bars);
        }

        private void ShowLoopMessage(string? message)
        {
            if (!string.IsNullOrEmpty(message)) lblStatusBar.Text = message;
        }

        private static string? BassLoopMessage(LoopState state) => state switch
        {
            LoopState.ArmedRec => "Note loop armed — recording starts on step 1 of the next bar. Play on the note keys.",
            LoopState.Recording => "Note loop REC — play now; notes land on the steps of this pattern. Press 1 to play it back.",
            LoopState.Playing => "Note loop plays (it is the pattern). Press 1 to overdub, hold 1 to clear, Ctrl+Z = undo.",
            LoopState.ArmedDub => "Note loop: overdub starts on the next bar…",
            LoopState.Dubbing => "Note loop DUB — played steps are replaced, the rest stays. Press 1 to stop.",
            LoopState.Empty => "Note loop empty — press 1 to record.",
            _ => null
        };

        private static string? MicLoopMessage(LoopState state, string slot, int bars) => state switch
        {
            LoopState.ArmedRec => $"Mic loop {slot} armed — recording starts on step 1 of the next bar.",
            LoopState.Recording => $"Mic loop {slot} REC — sing / play now. After {bars} bar{(bars == 1 ? "" : "s")} it plays back by itself.",
            LoopState.Playing => $"Mic loop {slot} plays with the sequencer while Pattern {slot} runs (MIC VOL sets the level). Press 5 to overdub, hold 5 to clear.",
            LoopState.ArmedDub => $"Mic loop {slot}: overdub starts on the next bar…",
            LoopState.Dubbing => $"Mic loop {slot} DUB — your new take is layered on top. Press 5 to stop.",
            LoopState.Empty => $"Mic loop {slot} empty — press 5 (or ● MIC) to record.",
            _ => null
        };

        /// <summary>Default mic gain: typical laptop / USB mics peak around −25 dBFS.</summary>
        private const float DefaultMicGainDb = 18f;
        private const float MeterFloorDb = -60f;
        private const float MeterTargetDb = -12f;

        /// <summary>Meter position 0…1 on a dB scale (−60 … 0 dBFS), so quiet signals still show.</summary>
        public static float MeterFraction(float peak)
        {
            if (peak <= 0f) return 0f;
            float db = 20f * MathF.Log10(peak);
            return Math.Clamp((db - MeterFloorDb) / -MeterFloorDb, 0f, 1f);
        }

        private void pnlMicMeter_Paint(object? sender, PaintEventArgs e)
        {
            float peak = micInput?.IsRunning == true ? synthEngine.Groovebox.MicPeak : 0f;
            int w = pnlMicMeter.ClientSize.Width;
            int h = pnlMicMeter.ClientSize.Height;
            int filled = (int)(w * MeterFraction(peak));
            var color = peak >= 0.95f ? Color.Red : peak >= 0.25f ? Color.Gold : Color.SpringGreen;
            using (var brush = new SolidBrush(color))
                e.Graphics.FillRectangle(brush, 0, 0, filled, h);

            // Target mark at −12 dBFS: turn MIC GAIN up until your voice reaches it
            int mark = (int)(w * MeterFraction(MathF.Pow(10f, MeterTargetDb / 20f)));
            using var pen = new Pen(Color.Gold);
            e.Graphics.DrawLine(pen, mark, 0, mark, h);
        }

        private void btnMicExport_Click(object? sender, EventArgs e)
        {
            var loop = synthEngine.Groovebox.CurrentMicLoop;
            if (loop.IsRecording)
            {
                lblStatusBar.Text = "Mic loop is recording — press ● MIC (or 5) first, then export.";
                return;
            }
            var samples = loop.ExportSamples();
            if (samples.Length == 0)
            {
                lblStatusBar.Text = "This slot has no mic loop yet — record one with ● MIC (or 5).";
                return;
            }

            string slot = synthEngine.Sequencer.CurrentPatternChoice == SequencerPatternChoice.PatternA ? "A" : "B";
            using var dlg = new SaveFileDialog
            {
                Filter = "WAV audio (*.wav)|*.wav",
                Title = "Export mic loop",
                FileName = $"mic_loop_{slot}.wav"
            };
            if (dlg.ShowDialog() != DialogResult.OK) return;
            try
            {
                WavWriter.WriteMono16(dlg.FileName, samples, synthEngine.SampleRate);
                double seconds = samples.Length / (double)synthEngine.SampleRate;
                lblStatusBar.Text = $"Mic loop {slot} exported to {Path.GetFileName(dlg.FileName)} ({seconds:0.0} s, {loop.Bars} bar{(loop.Bars == 1 ? "" : "s")})";
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                lblStatusBar.Text = $"Export failed: {ex.Message}";
            }
        }

        private void DisposeLoopControls()
        {
            micRetryTimer.Dispose();
            bassSwitch.HoldTimer.Dispose();
            micSwitch.HoldTimer.Dispose();
            drumSwitch.HoldTimer.Dispose();
            micInput?.Dispose();
            micInput = null;
        }
    }
}
