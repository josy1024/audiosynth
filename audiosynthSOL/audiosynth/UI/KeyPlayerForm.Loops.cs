using System.Diagnostics;
using Timer = System.Windows.Forms.Timer;

namespace audiosynth
{
    /// <summary>Loop pedal UI: BASS note loop (v0.3.1, key R) and mic loop (v0.3.2, key L).</summary>
    public partial class KeyPlayerForm
    {
        private const int KeyReleaseDelayMs = 50; // NoteOffTimer interval

        private Button btnLoop = null!;
        private Button btnLoopUndo = null!;

        private GroupBox grpMic = null!;
        private Button btnMic = null!;
        private Button btnMicOnTop = null!, btnMicNew = null!, btnMicClear = null!; // D80, D121
        private bool micSplitShown;
        private ComboBox cboMicBars = null!;
        private KnobControl knobMicGain = null!;
        private KnobControl knobMicVol = null!;
        private KnobControl knobMicFeedback = null!;
        private CheckBox chkMicFollow = null!;
        private CheckBox chkMicMonitor = null!;
        private CheckBox chkKaraoke = null!;
        private bool syncingMicSwitches; // KARAOKE / Monitor exclude each other without handler echo
        private bool karaokeHintShown; // D73: the howling line, once per app run
        private int lastKaraokeDuckCount;
        private Button btnVoice = null!;
        private Core.VoiceEffect? shownVoice; // ADVANCED + SIMPLE picker picture cache
        private readonly System.Collections.Generic.Dictionary<(Core.VoiceEffect, int), Image> voiceImages = new();
        private Button btnMicExport = null!;
        private DoubleBufferedPanel pnlMicMeter = null!;

        private MicInput? micInput;
        private readonly Timer micRetryTimer = new Timer { Interval = 5000 };

        /// <summary>A hold-to-clear switch: the rules live in <see cref="Core.HoldSwitch"/>, the timer here.</summary>
        private sealed class LoopSwitch
        {
            public readonly Timer HoldTimer = new Timer { Interval = Core.HoldSwitch.HoldToClearMs };
            public readonly Core.HoldSwitch State = new();
        }

        private readonly LoopSwitch bassSwitch = new();
        private readonly LoopSwitch micSwitch = new();
        private readonly LoopSwitch drumSwitch = new();
        private bool[]? drumLaneUndo;
        private double[]? drumLaneUndoLevels;
        private DrumInstrument drumLaneUndoInst;
        private bool lastUndoIsDrumLane;
        private LoopTarget lastLoopTarget = LoopTarget.BassLoop;
        private int lastPatternVersion = -1;
        private LoopState lastBassLoopState = (LoopState)(-1);
        private LoopState lastMicLoopState = (LoopState)(-1);
        // D69 tile paint: progress + level while recording, read by MicTile_Paint.
        private bool micTileRecording;
        private double micTileProgress;
        private float micTileLevel;
        private Core.MicPicture? lastMicPicture;
        private readonly System.Collections.Generic.Dictionary<Core.MicPicture, Image> micTileImages = new();
        private readonly System.Collections.Generic.Dictionary<Core.MicPicture, Image> micSimpleImages = new();

        private void BuildLoopControls()
        {
            // ● LOOP and ↶ next to the play button
            btnLoop = new Button
            {
                Text = "● LOOP",
                Location = new Point(208, 20),
                Size = new Size(70, 30),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold),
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
                Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
                TabStop = false
            };
            btnLoopUndo.FlatAppearance.BorderSize = 0;
            btnLoopUndo.Click += (_, _) => GlobalUndo(); // one undo (D24)
            grpSequencer.Controls.Add(btnLoopUndo);
            BuildSurpriseButton();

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
                Text = Core.UiText.SingClickRecord,
                Location = Core.LoopPanel.MicTileBounds.Location,
                Size = Core.LoopPanel.MicTileBounds.Size,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold),
                ForeColor = Color.White,
                TextImageRelation = TextImageRelation.ImageBeforeText,
                TabStop = false
            };
            btnMic.FlatAppearance.BorderSize = 0;
            btnMic.Paint += MicTile_Paint; // D69: progress bar + level dot while recording
            WireHoldSwitch(btnMic, micSwitch, LoopTarget.MicLoop);
            grpMic.Controls.Add(btnMic);
            // D80: the same split as in SIMPLE while the loop plays
            btnMicOnTop = MicSplitButton(grpMic, Core.SimplePanel.MicOnTopText, Core.LoopPanel.MicOnTopBounds,
                Core.MicPicture.MicrophonePlus, 24, UiFonts.Small, Core.SimplePanel.MicOnTopTip, LoopCommandKind.Toggle);
            btnMicNew = MicSplitButton(grpMic, Core.SimplePanel.MicNewText, Core.LoopPanel.MicNewBounds,
                Core.MicPicture.Microphone, 24, UiFonts.Small, Core.SimplePanel.MicNewTip, LoopCommandKind.Replace);
            btnMicClear = MicClearButton(grpMic, Core.LoopPanel.MicClearBounds, 24, UiFonts.Small);

            // Length of the next fresh take, under Export: the tile above it is full width (D69).
            // D74: Monitor + Karaoke share a row and the monitor picker sits under them,
            // so Export and Length moved down into the free room (group height unchanged).
            grpMic.Controls.Add(new Label
            {
                Text = "Length", Location = new Point(8, 289), Size = new Size(72, 18),
                Font = new Font("Segoe UI", UiFonts.Small), ForeColor = grpSynth.ForeColor,
            });
            cboMicBars = new PickBox
            {
                Font = new Font("Segoe UI", UiFonts.Small),
                DropDownStyle = ComboBoxStyle.DropDownList,
                Location = new Point(86, 286),
                Size = new Size(76, 21),
                TabStop = false
            };
            cboMicBars.Items.AddRange(new object[] { "1 bar", "2 bars", "4 bars" });
            cboMicBars.SelectedIndex = 1;
            grpMic.Controls.Add(cboMicBars);

            var mic = Color.FromArgb(240, 90, 120);
            knobMicGain = MakeKnob(grpMic, "MIC GAIN", -12f, 48f, DefaultMicGainDb, "{0:+0;-0;0} dB", mic,
                Core.UiText.MicrophoneInputGainSpeak, new Point(4, 68));
            knobMicVol = MakeKnob(grpMic, "MIC VOL", 0f, 200f, 100f, "{0:F0}%", mic,
                Core.UiText.MicLoopPlaybackVolume, new Point(88, 68), canBypass: true);
            knobMicFeedback = MakeKnob(grpMic, "FEEDBACK", -12f, 0f, -1f, "{0:F1} dB", mic,
                Core.UiText.FeedbackHowMuchQuieter, new Point(88, 68));

            pnlMicMeter = new DoubleBufferedPanel
            {
                Location = new Point(8, 150),
                Size = new Size(154, 10),
                BackColor = Color.FromArgb(32, 38, 48)
            };
            pnlMicMeter.Paint += pnlMicMeter_Paint;
            grpMic.Controls.Add(pnlMicMeter);

            chkMicFollow = new CheckBox
            {
                Text = "Follow slot",
                Checked = true,
                Location = new Point(8, 162),
                Size = new Size(154, 24),
                Font = new Font("Segoe UI", UiFonts.Small),
                TabStop = false
            };
            chkMicMonitor = new CheckBox
            {
                Text = "Monitor",
                Location = new Point(8, 185),
                Size = new Size(76, 24),
                Font = new Font("Segoe UI", UiFonts.Small),
                TabStop = false
            };
            // D74: KARAOKE checkbox next to Monitor. Always off at app start, never saved (D73).
            chkKaraoke = new CheckBox
            {
                Text = "Karaoke",
                Location = new Point(86, 185),
                Size = new Size(80, 24),
                Font = new Font("Segoe UI", UiFonts.Small),
                TabStop = false
            };
            grpMic.Controls.Add(chkMicFollow);
            grpMic.Controls.Add(chkMicMonitor);
            grpMic.Controls.Add(chkKaraoke);
            keyTips.SetToolTip(chkMicMonitor,
                Core.UiText.MonitorHearMicrophoneOn);
            keyTips.SetToolTip(chkKaraoke, Core.UiText.KaraokeTip);

            // D75: the voice picker in ADVANCED, under the monitor picker; click
            // cycles Normal → Hall → Echo → Robot → Monster → Mouse, picture + name.
            btnVoice = new Button
            {
                Text = Core.UiText.VoiceNormal,
                Image = VoiceImage(Core.VoiceEffect.Normal, UiScaler.Px(18)),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Location = new Point(8, 235),
                Size = new Size(154, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
                TabStop = false
            };
            btnVoice.FlatAppearance.BorderSize = 0;
            PickMenu.OpensOnClick(btnVoice, ShowVoiceMenu); // D118
            grpMic.Controls.Add(btnVoice);
            keyTips.SetToolTip(btnVoice, Core.UiText.VoiceTip);

            btnMicExport = new Button
            {
                Text = Core.UiText.ExportVoice,
                Location = new Point(8, 260),
                Size = new Size(154, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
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
                if (syncingMicSwitches) return;
                if (chkMicMonitor.Checked)
                {
                    if (chkKaraoke.Checked) SetKaraoke(false, announce: false); // D72: never both
                    if (!EnsureMicInput())
                    {
                        syncingMicSwitches = true;
                        chkMicMonitor.Checked = false;
                        syncingMicSwitches = false;
                    }
                }
                ApplyMicSettingsToEngine();
                ApplyMonitorCheckbox();
            };
            chkKaraoke.CheckedChanged += (_, _) =>
            {
                if (!syncingMicSwitches) SetKaraoke(chkKaraoke.Checked);
            };

            micRetryTimer.Tick += (_, _) => RetryMic();

            // Key 3: tap = drum ● REC on/off, hold 1 s = clear the selected drum's 16 steps
            drumSwitch.HoldTimer.Tick += (_, _) =>
            {
                drumSwitch.HoldTimer.Stop();
                if (drumSwitch.State.HoldElapsed()) ClearSelectedDrumLane();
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

        private int SelectedMicBars => Core.LoopPanel.MicBars(cboMicBars.SelectedIndex);

        /// <summary>Gain, volume, feedback, follow, monitor and latency compensation into the engine.</summary>
        private void ApplyMicSettingsToEngine()
        {
            var box = synthEngine.Groovebox;
            box.MicGain = Core.LoopPanel.DbToGain(knobMicGain.Value);
            box.MicLoopVolume = knobMicVol.IsBypassed || learnRun != null ? 0f : knobMicVol.Value / 100f;
            box.MicFollowSlot = chkMicFollow.Checked;
            box.MicMonitor = chkMicMonitor.Checked;
            box.Karaoke = chkKaraoke.Checked; // D72: after Monitor, KARAOKE wins if both were set
            float feedback = Core.LoopPanel.DbToGain(knobMicFeedback.Value);
            // D75: the voice delay (Monster / Mouse 5 ms, the rest 0) joins the
            // capture + output compensation, so the recorded click stays on its step.
            int latency = Core.LoopPanel.LatencySamples(synthEngine.Options.LatencyMs, MicInput.CaptureBufferMs,
                settings.Audio.MicOffsetMs, synthEngine.SampleRate) + box.VoiceEffectDelaySamples;
            foreach (var loop in new[] { box.MicLoopA, box.MicLoopB })
            {
                loop.Feedback = feedback;
                loop.LatencySamples = latency;
            }
            micInput?.Retarget(box.MicRing);
        }

        /// <summary>KARAOKE on/off (D72 – D74): one place for the SIMPLE button, the ADVANCED
        /// checkbox and the mic-lost path, so both views and the engine always agree.
        /// On switches Monitor off; a microphone that cannot start leaves it off.</summary>
        private void SetKaraoke(bool on, bool announce = true)
        {
            if (on && !EnsureMicInput())
            {
                syncingMicSwitches = true;
                chkKaraoke.Checked = false;
                syncingMicSwitches = false;
                synthEngine.Groovebox.Karaoke = false;
                RefreshSimpleKaraoke();
                return; // the status bar already says why the mic does not work
            }
            syncingMicSwitches = true;
            chkKaraoke.Checked = on;
            if (on) chkMicMonitor.Checked = false;
            syncingMicSwitches = false;
            if (on) synthEngine.SetMonitor(false); // headset output off too, not only the flag
            ApplyMicSettingsToEngine();
            RefreshSimpleKaraoke();
            if (!announce) return;
            if (on && !karaokeHintShown && AudioDevices.LooksLikeBuiltInSpeakers(synthEngine.MainOutputName))
            {
                karaokeHintShown = true;
                lblStatusBar.Text = Core.UiText.KaraokeHowlingHint; // D73: one line, first click
            }
            else
            {
                lblStatusBar.Text = on ? Core.UiText.KaraokeOn : Core.UiText.KaraokeOff;
            }
        }

        /// <summary>Voice effect (D75): one place for the SIMPLE picture button and the
        /// ADVANCED button, so both views, the engine and the loop latency agree.</summary>
        private void SetVoiceEffect(Core.VoiceEffect effect)
        {
            synthEngine.Groovebox.VoiceEffect = effect;
            ApplyMicSettingsToEngine(); // latency compensation follows the voice delay
            RefreshVoicePickers();
            lblStatusBar.Text = Core.UiText.VoiceStatus(Core.VoiceEffects.Name(effect));
        }

        /// <summary>Effect strength 1 to 5 (D77): the SIMPLE slider and the right-click menu land here.</summary>
        private void SetVoiceLevel(int level)
        {
            synthEngine.Groovebox.VoiceLevel = level;
            lblStatusBar.Text = Core.UiText.EffectStatus(Core.VoiceEffects.Name(synthEngine.Groovebox.VoiceEffect), level);
        }

        /// <summary>D118: a click on a Voice button picks the voice and its strength directly.</summary>
        private void ShowVoiceMenu(Control anchor)
        {
            var box = synthEngine.Groovebox;
            var entries = new System.Collections.Generic.List<PickEntry?>();
            foreach (var effect in Enum.GetValues<Core.VoiceEffect>())
                entries.Add(new(Core.VoiceEffects.Name(effect), effect == box.VoiceEffect, () => SetVoiceEffect(effect), VoiceImage(effect, UiScaler.Px(28))));
            entries.Add(null);
            for (int i = Core.VoiceEffects.MinLevel; i <= Core.VoiceEffects.MaxLevel; i++)
            {
                int level = i;
                entries.Add(new(Core.UiText.EffectLevel(level), level == box.VoiceLevel, () => SetVoiceLevel(level)));
            }
            PickMenu.Show(anchor, entries, UiScaler.Px(28));
        }

        /// <summary>Picture + name on both pickers; only redraws when the voice changed.</summary>
        private void RefreshVoicePickers()
        {
            var effect = synthEngine.Groovebox.VoiceEffect;
            if (shownVoice == effect) return;
            shownVoice = effect;
            btnVoice.Text = $"Voice: {Core.VoiceEffects.Name(effect)} ▾";
            btnVoice.Image = VoiceImage(effect, UiScaler.Px(18));
            btnVoice.BackColor = effect == Core.VoiceEffect.Normal
                ? UiColors.ButtonOff : Color.FromArgb(38, 120, 70);
            RefreshSimpleVoice();
        }

        private Image VoiceImage(Core.VoiceEffect effect, int size)
        {
            // One bitmap per voice and size: SIMPLE and ADVANCED share the cache.
            if (!voiceImages.TryGetValue((effect, size), out var image))
            {
                image = SimplePictures.Voice(effect, size);
                voiceImages[(effect, size)] = image;
            }
            return image;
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
                SetKaraoke(false, announce: false); // mic lost: KARAOKE off, status below says why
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

        private void WireHoldSwitch(Button button, LoopSwitch sw, LoopTarget target,
            LoopCommandKind tap = LoopCommandKind.Toggle)
        {
            sw.HoldTimer.Tick += (_, _) =>
            {
                sw.HoldTimer.Stop();
                if (sw.State.HoldElapsed()) SendLoopCommand(target, LoopCommandKind.Clear);
            };
            button.MouseDown += (_, e) => { if (e.Button == MouseButtons.Left) LoopSwitchDown(sw); };
            button.MouseUp += (_, e) => { if (e.Button == MouseButtons.Left) LoopSwitchUp(sw, target, tap); };
        }

        private static void LoopSwitchDown(LoopSwitch sw)
        {
            if (!sw.State.Down()) return; // key auto-repeat
            sw.HoldTimer.Stop();
            sw.HoldTimer.Start();
        }

        private void LoopSwitchUp(LoopSwitch sw, LoopTarget target, LoopCommandKind tap = LoopCommandKind.Toggle)
        {
            if (!sw.State.IsDown) return;
            sw.HoldTimer.Stop();
            if (sw.State.Up()) SendLoopCommand(target, tap);
        }

        private void SendLoopCommand(LoopTarget target, LoopCommandKind kind)
        {
            if (target == LoopTarget.MicLoop && kind is LoopCommandKind.Toggle or LoopCommandKind.Replace
                && !EnsureMicInput())
                return; // the status bar says why

            target = Core.LoopPanel.Retarget(target, isHighTrack); // loop 1 follows the track (D39)
            lastUndoIsDrumLane = false;
            if (kind is LoopCommandKind.Toggle or LoopCommandKind.Replace)
            {
                lastLoopTarget = target;
                // D5: pressing the switch while stopped starts the sequencer; recording begins on step 1
                if (!synthEngine.Sequencer.IsRunning) btnSeqPlayStop_Click(this, EventArgs.Empty);
            }

            var command = new LoopCommand
            {
                Kind = kind,
                Target = target,
                MicBars = SelectedMicBars,
                // D71: in SIMPLE, + On top (and key 5) stops after one round; ADVANCED runs on.
                MicOneRound = target == LoopTarget.MicLoop && kind == LoopCommandKind.Toggle && simpleMode,
            };

            // A mic pass or clear is a ↶ step (D24); the bass loop shows up as a pattern change.
            // Only a tap that arms a pass counts: stopping one or cancelling the wait is no step.
            if (target == LoopTarget.MicLoop)
            {
                var micState = synthEngine.Groovebox.CurrentMicLoop.State;
                if (kind == LoopCommandKind.Clear) RecordMicLoopStep(Core.UiText.MicLoopCleared, command);
                else if (kind == LoopCommandKind.Replace) RecordMicLoopStep("New mic take", command);
                else if (micState is LoopState.Empty or LoopState.Playing) RecordMicLoopStep("Mic loop pass", command);
            }

            synthEngine.Groovebox.Enqueue(command);

            if (kind == LoopCommandKind.Clear)
            {
                lastLoopTarget = target;
                lblStatusBar.Text = Core.LoopPanel.ClearedMessage(target);
            }
            else if (kind == LoopCommandKind.Replace)
            {
                lblStatusBar.Text = Core.UiText.NewTakeOldLoop;
            }
        }

        private void DrumSwitchUp()
        {
            if (!drumSwitch.State.IsDown) return;
            drumSwitch.HoldTimer.Stop();
            if (drumSwitch.State.Up()) btnDrumRecord_Click(this, EventArgs.Empty);
        }

        private void ClearSelectedDrumLane()
        {
            var inst = selectedDrumInst;
            drumLaneUndo = synthEngine.Drums.ExportLane(inst);
            drumLaneUndoLevels = synthEngine.Drums.ExportLaneLevels(inst);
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
                synthEngine.Drums.ImportLane(drumLaneUndoInst, drumLaneUndo, drumLaneUndoLevels);
                drumLaneUndo = null;
                lastUndoIsDrumLane = false;
                MarkDrumPatternCustom();
                UpdateAllStepButtons();
                lblStatusBar.Text = $"Undo: {DrumName(drumLaneUndoInst)} steps are back.";
                return;
            }

            synthEngine.Groovebox.Enqueue(new LoopCommand { Kind = LoopCommandKind.Undo, Target = lastLoopTarget });
            lblStatusBar.Text = Core.LoopPanel.UndoMessage(lastLoopTarget);
        }

        private static bool IsKey(Keys k, Keys digit, Keys numpad) => k == digit || k == numpad;

        /// <summary>Keyboard: 1 = note loop, 5 = mic loop (tap / hold 1 s = clear), 2 = trigger the selected drum,
        /// 3 = drum ● REC (hold 1 s = clear the selected drum), 4 = LOUD, Ctrl+Z = undo.</summary>
        private bool HandleLoopKeyDown(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.F1 && !e.Control && !e.Alt) // Help menu (learn-path D98)
            {
                ShowHelpMenu();
                return true;
            }
            if (e.KeyCode == Keys.F2 && !e.Control && !e.Alt) // SIMPLE ↔ ADVANCED (D45)
            {
                SetSimpleMode(!simpleMode);
                return true;
            }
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
            if (IsKey(e.KeyCode, Keys.D4, Keys.NumPad4)) // LOUD (D128)
            {
                if (heldKeys.Add(e.KeyCode)) PressLoud(); // no auto-repeat
                return true;
            }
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

            var (c1, t1) = Core.LoopPanel.Look(bassState, "LOOP 1", blink);
            SetButtonLook(btnLoop, c1, t1);

            // D68 – D69: one look for SIMPLE and ADVANCED; the slot is in the group title.
            var micLook = Core.LoopPanel.MicLook(micState,
                Core.LoopPanel.MicCountdown(box.ActiveStepIndex),
                Core.LoopPanel.MicBarNow(micLoop.Position, micLoop.LengthSamples, micLoop.Bars), micLoop.Bars);
            string micText = $"{micLook.big}\n{micLook.small}";
            string groupTitle = Core.LoopPanel.MicGroupTitle(slot);
            if (grpMic.Text != groupTitle) grpMic.Text = groupTitle;
            SetButtonLook(btnMic, micLook.color, micText);
            if (btnSimpleMic != null) SetButtonLook(btnSimpleMic, micLook.color, micText); // same loop in SIMPLE
            if (lastMicPicture != micLook.picture)
            {
                lastMicPicture = micLook.picture;
                btnMic.Image = MicTileImage(micTileImages, micLook.picture, 28);
                if (btnSimpleMic != null) btnSimpleMic.Image = MicTileImage(micSimpleImages, micLook.picture, 40);
            }
            RefreshMicSplit(micState); // D70, D80: + On top / New while playing

            // D69: progress bar + level dot while recording, on both tiles.
            bool recording = micLoop.IsRecording;
            micTileProgress = Core.LoopPanel.MicProgress(micLoop.Position, micLoop.LengthSamples);
            micTileLevel = Core.LoopPanel.MicLevelFraction(micInput?.IsRunning == true ? box.MicPeak : 0f);
            if (recording || micTileRecording)
            {
                btnMic.Invalidate();
                btnSimpleMic?.Invalidate();
            }
            micTileRecording = recording;

            RefreshLoud(blink);

            if (bassState != lastBassLoopState)
            {
                if (lastBassLoopState >= 0) ShowLoopMessage(Core.LoopPanel.BassLoopMessage(bassState));
                lastBassLoopState = bassState;
            }
            if (micState != lastMicLoopState)
            {
                if (lastMicLoopState >= 0) ShowLoopMessage(Core.LoopPanel.MicLoopMessage(micState, slot, micLoop.Bars, simpleMode));
                lastMicLoopState = micState;
            }

            int version = synthEngine.Sequencer.PatternVersion;
            if (version != lastPatternVersion)
            {
                lastPatternVersion = version;
                UpdateAllStepButtons();
            }

            if (micInput?.IsRunning == true) pnlMicMeter.Invalidate();

            // D73: the feedback guard says so in the status bar when it turns KARAOKE down.
            int ducks = box.KaraokeDuckCount;
            if (ducks < lastKaraokeDuckCount) lastKaraokeDuckCount = ducks; // engine rebuilt
            else if (ducks > lastKaraokeDuckCount)
            {
                lastKaraokeDuckCount = ducks;
                if (box.Karaoke) lblStatusBar.Text = Core.UiText.KaraokeGuardDucked;
            }
        }

        private static void SetButtonLook(Button b, Color color, string text)
        {
            if (b.BackColor != color) b.BackColor = color;
            if (b.Text != text) b.Text = text;
        }

        /// <summary>State pictures, drawn once per picture and size (D67: through UiScaler).</summary>
        private static Image MicTileImage(
            System.Collections.Generic.Dictionary<Core.MicPicture, Image> cache, Core.MicPicture picture, int size)
        {
            if (!cache.TryGetValue(picture, out var image))
                cache[picture] = image = SimplePictures.MicState(picture, UiScaler.Px(size));
            return image;
        }

        /// <summary>D123: the pictures of the mic and the voice are drawn for one look; draw them again.</summary>
        private void ForgetLookPictures()
        {
            var old = micTileImages.Values.Concat(micSimpleImages.Values).Concat(voiceImages.Values).ToList();
            micTileImages.Clear();
            micSimpleImages.Clear();
            voiceImages.Clear();
            var mic = lastMicPicture ?? Core.MicPicture.Microphone;
            btnMic.Image = MicTileImage(micTileImages, mic, 28);
            btnSimpleMic.Image = MicTileImage(micSimpleImages, mic, 40);
            var effect = synthEngine.Groovebox.VoiceEffect;
            btnVoice.Image = VoiceImage(effect, UiScaler.Px(18));
            btnSimpleVoice.Image = VoiceImage(effect, UiScaler.Px(52));
            foreach (var image in old) image.Dispose();
        }

        /// <summary>D70: while playing, the tile is + On top, New and Clear (D121), in SIMPLE and ADVANCED (D80); else the one tile.
        /// A button that hides while held forgets the press, so no clear fires from nowhere.</summary>
        private void RefreshMicSplit(LoopState micState)
        {
            if (btnSimpleMic == null || btnSimpleMicOnTop == null || btnSimpleMicNew == null || btnSimpleMicClear == null) return;
            bool split = Core.SimplePanel.MicTileSplit(micState);
            // Own flag: Visible is always false while the other view is shown, and every tick would cancel the press.
            if (micSplitShown == split) return;
            micSplitShown = split;
            if (micSwitch.State.IsDown)
            {
                micSwitch.HoldTimer.Stop();
                micSwitch.State.Cancel();
            }
            btnSimpleMic.Visible = !split;
            btnSimpleMicOnTop.Visible = btnSimpleMicNew.Visible = btnSimpleMicClear.Visible = split;
            btnMic.Visible = !split;
            btnMicOnTop.Visible = btnMicNew.Visible = btnMicClear.Visible = split;
        }

        /// <summary>D69: while recording, a bar fills along the tile's lower edge over the loop
        /// length and a level dot moves with the mic peak, so a dead microphone shows at once.
        /// Sizes follow the (already scaled) control, so 150 % grows with it.</summary>
        private void MicTile_Paint(object? sender, PaintEventArgs e)
        {
            if (!micTileRecording || sender is not Button tile) return;
            var g = e.Graphics;
            int w = tile.ClientSize.Width, h = tile.ClientSize.Height;
            int barHeight = Math.Max(4, h / 12);
            using (var track = new SolidBrush(Color.FromArgb(120, 0, 0, 0)))
                g.FillRectangle(track, 0, h - barHeight, w, barHeight);
            using (var fill = new SolidBrush(Color.White))
                g.FillRectangle(fill, 0, h - barHeight, (int)(w * micTileProgress), barHeight);
            int r = Math.Max(4, h / 10);
            float cx = r + micTileLevel * Math.Max(0, w - 2 * r);
            float cy = h - barHeight - r - 2;
            using var dot = new SolidBrush(Color.FromArgb(250, 220, 60));
            g.FillEllipse(dot, cx - r, cy - r, r * 2, r * 2);
            using var edge = new Pen(Color.White, 2);
            g.DrawEllipse(edge, cx - r, cy - r, r * 2, r * 2);
        }

        private void ShowLoopMessage(string? message)
        {
            if (!string.IsNullOrEmpty(message)) lblStatusBar.Text = message;
        }

        /// <summary>Default mic gain: typical laptop / USB mics peak around −25 dBFS.</summary>
        private const float DefaultMicGainDb = 18f;

        private void pnlMicMeter_Paint(object? sender, PaintEventArgs e)
        {
            float peak = micInput?.IsRunning == true ? synthEngine.Groovebox.MicPeak : 0f;
            int w = pnlMicMeter.ClientSize.Width;
            int h = pnlMicMeter.ClientSize.Height;
            int filled = (int)(w * Core.LoopPanel.MeterFraction(peak));
            var color = Core.LoopPanel.MeterColor(peak);
            using (var brush = new SolidBrush(color))
                e.Graphics.FillRectangle(brush, 0, 0, filled, h);

            // Target mark at −12 dBFS: turn MIC GAIN up until your voice reaches it
            int mark = (int)(w * Core.LoopPanel.MeterFraction(Core.LoopPanel.DbToGain(Core.LoopPanel.MeterTargetDb)));
            using var pen = new Pen(Color.Gold);
            e.Graphics.DrawLine(pen, mark, 0, mark, h);
        }

        private void btnMicExport_Click(object? sender, EventArgs e)
        {
            var loop = synthEngine.Groovebox.CurrentMicLoop;
            if (loop.IsRecording)
            {
                lblStatusBar.Text = Core.UiText.MicLoopRecordingPress;
                return;
            }
            var samples = loop.ExportSamples();
            if (samples.Length == 0)
            {
                lblStatusBar.Text = Core.UiText.SlotIsEmpty;
                return;
            }

            string slot = synthEngine.Sequencer.CurrentPatternChoice == SequencerPatternChoice.PatternA ? "A" : "B";
            using var dlg = new SaveFileDialog
            {
                Filter = "WAV audio (*.wav)|*.wav",
                Title = Core.UiText.ExportMicLoop,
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
            foreach (var image in micTileImages.Values) image.Dispose();
            foreach (var image in micSimpleImages.Values) image.Dispose();
            foreach (var image in voiceImages.Values) image.Dispose();
            micTileImages.Clear();
            micSimpleImages.Clear();
        }
    }
}
