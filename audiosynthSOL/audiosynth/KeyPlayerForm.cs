using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using audiosynth.Core;
using Timer = System.Windows.Forms.Timer;

namespace audiosynth
{
    public partial class KeyPlayerForm : Form
    {
        private readonly SynthEngine synthEngine;

        // P1.0b architecture frame: registry + state + commands. The cutoff knob is the
        // proof slice; further knobs migrate address by address (P1.4/P1.5 build on this).
        private readonly ParameterRegistry parameterRegistry = DefaultParameters.CreateRegistry();
        private readonly GrooveboxState grooveboxState;
        private readonly CommandHistory commandHistory;

        private int _currentOctave = 0;

        [System.ComponentModel.DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public int CurrentOctave
        {
            get => _currentOctave;
            set
            {
                if (value < -3) _currentOctave = -3;
                else if (value > 4) _currentOctave = 4;
                else _currentOctave = value;
            }
        }

        // Computer keyboard → MIDI note, from appsettings.json (ComputerKeyboard:NoteBindings)
        private Dictionary<Keys, int> keyMap = new();

        // App settings (layered appsettings.json) and live reload
        private readonly SettingsPaths settingsPaths = SettingsPaths.Default();
        private AppSettings settings = new();
        private readonly List<FileSystemWatcher> settingsWatchers = new();
        private readonly Timer settingsReloadTimer = new Timer { Interval = 400 };

        private readonly HashSet<Keys> heldKeys = new HashSet<Keys>();
        private readonly ConcurrentQueue<(string keyName, long timestamp)> keyHistory = new ConcurrentQueue<(string, long)>();
        private const int maxHistory = 10;
        private readonly Dictionary<Keys, Timer> noteOffTimers = new Dictionary<Keys, Timer>();
        private readonly System.Diagnostics.Stopwatch stopwatch = new System.Diagnostics.Stopwatch();

        // 16 Clickable Drum-Machine Style Step Buttons
        private readonly Button[] stepButtons = new Button[16];
        private readonly Timer envMeterTimer = new Timer();

        // PO-32 Inspired Drum Step Recorder State
        private bool isDrumStepMode = false;
        private DrumInstrument selectedDrumInst = DrumInstrument.Kick;
        private bool isDrumRecording = false;
        private bool isApplyingPreset = false;

        public KeyPlayerForm()
        {
            InitializeComponent();
            this.KeyPreview = true;

            var settingsWarnings = LoadSettings();
            synthEngine = new SynthEngine(this.waveformViewer, this.spectrumViewer, AudioOptions.From(settings.Audio));
            synthEngine.AudioStatusChanged += ShowAudioStatus;
            grooveboxState = new GrooveboxState(parameterRegistry);
            commandHistory = new CommandHistory(grooveboxState, ApplyParameterToEngine);
            EnableKnobBypass();

            BuildInteractiveStepButtons();
            BuildAcidControls();
            BuildLoopControls();
            BuildLayout();
            BuildStyleBar();
            BuildSimpleMode();
            BuildRoomDetails();
            BuildDrumKitControls();
            BuildGrooveSaveButton();
            BuildAudioPickers();
            BuildPolish();
            BuildHighTrack();
            ClickFlash.Attach(this);
            ApplyAcidKnobsToEngine();
            ApplyMicSettingsToEngine();
            isApplyingPreset = true;
            try
            {
                PopulateWaveTypeComboBox();
                PopulateSubWaveComboBox();
                PopulateDrumPatternComboBox();
                PopulateChordProgComboBox();
                PopulateArrangementComboBox();
            }
            finally
            {
                isApplyingPreset = false;
            }
            ResetSequencerUiCache();
            UpdateOctaveLabel();
            UpdateSoundShapingButtonAppearance();
            UpdateStepModeButtonColors();

            ShowAudioStatus(synthEngine.AudioStatus);
            ApplyStartupSettings(settingsWarnings);
            StartMouseWheelRouting();
            StartSettingsWatchers();

            envMeterTimer.Interval = 33; // ~30 fps live envelope telemetry
            envMeterTimer.Tick += (s, e) =>
            {
                pnlEnvMeter.Invalidate();
                UpdateSequencerUiFromEngine();
                UpdateLoopUiFromEngine();
            };
            envMeterTimer.Start();

            stopwatch.Start();
        }

        private void PopulateWaveTypeComboBox()
        {
            comboBoxWaveType.Items.Clear();
            comboBoxWaveType.Items.Add(WaveType.Saw);
            comboBoxWaveType.Items.Add(WaveType.Square);
            comboBoxWaveType.Items.Add(WaveType.Sine);
            comboBoxWaveType.Items.Add(WaveType.Triangle);
            comboBoxWaveType.Items.Add(WaveType.FM);
            comboBoxWaveType.Items.Add(WaveType.Noise);
            comboBoxWaveType.Items.Add(WaveType.Pulse);
            comboBoxWaveType.SelectedItem = WaveType.Saw;
        }

        private void PopulateSubWaveComboBox()
        {
            string[] waveNames = { "Copy Saw", "Square Wave", "Sine Wave" };

            cboSub1Wave.Items.Clear();
            cboSub1Wave.Items.AddRange(waveNames);
            cboSub1Wave.SelectedIndex = 0;

            cboSub2Wave.Items.Clear();
            cboSub2Wave.Items.AddRange(waveNames);
            cboSub2Wave.SelectedIndex = 0;
        }

        private void PopulateChordProgComboBox()
        {
            cboChordProg.Items.Clear();
            cboChordProg.Items.Add("Minor Pad (i-VI-III-VII)");
            cboChordProg.Items.Add("Acid Fifths");
            cboChordProg.Items.Add("Deep 7th Pad");
            cboChordProg.Items.Add("Octave Unison");
            cboChordProg.SelectedIndex = 0;
        }

        private void PopulateArrangementComboBox()
        {
            cboArrangement.Items.Clear();
            cboArrangement.Items.Add("Manual (No Chain)");
            cboArrangement.Items.Add("Chain: A -> B");
            cboArrangement.Items.Add("Chain: A -> A -> B -> B");
            cboArrangement.Items.Add("12-Bar (Root -> 4th -> 5th)");
            cboArrangement.SelectedIndex = 0;
        }

        private void BuildInteractiveStepButtons()
        {
            int colWidth = 36;
            int rowHeight = 64;

            for (int i = 0; i < 16; i++)
            {
                int index = i;
                int row = i / 8;
                int col = i % 8;

                var btn = new Button
                {
                    Name = $"btnStep_{i}",
                    Size = new Size(colWidth - 2, rowHeight - 4),
                    Location = new Point(4 + (col * colWidth), 5 + (row * rowHeight)),
                    Font = new Font("Segoe UI", 7.5F, FontStyle.Bold),
                    FlatStyle = FlatStyle.Flat,
                    TabStop = false,
                    Tag = index
                };
                btn.FlatAppearance.BorderSize = 1;
                btn.Paint += StepButton_Paint;
                btn.FlatAppearance.BorderColor = Color.FromArgb(70, 80, 95);

                btn.MouseDown += (s, e) =>
                {
                    if (e.Button == MouseButtons.Right)
                    {
                        // Right button: a click acts on release, a drag up/down changes the value
                        stepRightDrag = (index, e.Y, false);
                        return;
                    }
                    if (e.Button != MouseButtons.Left) return;
                    if (isDrumStepMode)
                    {
                        ClickDrumStep(index); // HAT: off → closed → open (D25)
                    }
                    else
                    {
                        EditBassStep(index, e.Button);
                    }
                    UpdateStepButtonAppearance(index, index == synthEngine.Groovebox.ActiveStepIndex);
                };
                btn.MouseMove += (s, e) =>
                {
                    if (stepRightDrag is not { } drag || drag.index != index || (e.Button & MouseButtons.Right) == 0) return;
                    int moved = drag.startY - e.Y; // up = positive
                    if (Math.Abs(moved) < StepDragPixels) return;
                    NudgeStep(index, Math.Sign(moved));
                    stepRightDrag = (index, e.Y, true);
                };
                btn.MouseUp += (s, e) =>
                {
                    if (e.Button != MouseButtons.Right || stepRightDrag is not { } drag) return;
                    stepRightDrag = null;
                    if (drag.moved || drag.index != index) return;
                    if (isDrumStepMode) synthEngine.Drums.TriggerInstrument(selectedDrumInst);
                    else EditBassStep(index, MouseButtons.Right);
                    UpdateStepButtonAppearance(index, index == synthEngine.Groovebox.ActiveStepIndex);
                };

                stepButtons[i] = btn;
                pnlStepIndicators.Controls.Add(btn);
                UpdateStepButtonAppearance(i, false);
            }
        }

        private void UpdateAllStepButtons()
        {
            int activeStep = synthEngine.Groovebox.ActiveStepIndex;
            for (int i = 0; i < 16; i++)
            {
                UpdateStepButtonAppearance(i, i == activeStep);
            }
        }

        private Color GetSelectedDrumColor()
        {
            return selectedDrumInst switch
            {
                _ => UiColors.Drums
            };
        }

        private void UpdateStepButtonAppearance(int i, bool isPlayingCursor)
        {
            if (i < 0 || i >= 16) return;

            Button? btn = stepButtons[i];
            if (btn == null) return;

            if (isDrumStepMode)
            {
                bool hitActive = synthEngine.Drums.GetStep(selectedDrumInst, i);
                bool open = hitActive && selectedDrumInst == DrumInstrument.HiHat && synthEngine.Drums.IsOpenHat(i);
                btn.Text = !hitActive ? $"{i + 1}\r\n·" : open ? $"{i + 1}\r\nO" : $"{i + 1}\r\n●"; // O = open hat (D25)
                btn.FlatAppearance.BorderSize = 1;
                btn.FlatAppearance.BorderColor = Color.FromArgb(70, 80, 95);

                if (isPlayingCursor)
                {
                    btn.BackColor = Color.FromArgb(80, 255, 120);
                    btn.ForeColor = Color.Black;
                }
                else if (hitActive)
                {
                    btn.BackColor = GetSelectedDrumColor();
                    btn.ForeColor = Color.White;
                }
                else
                {
                    btn.BackColor = (i % 4 == 0) ? Color.FromArgb(50, 56, 65) : Color.FromArgb(36, 40, 48);
                    btn.ForeColor = Color.Gray;
                }
                return;
            }

            if (isHighTrack) { ApplyHighStepLook(btn, i, isPlayingCursor); return; } // D19

            var step = synthEngine.Sequencer.GetStep(i);
            bool isActive = step.Active;
            ApplyBassStepLook(btn, i, step);

            if (isPlayingCursor)
            {
                btn.BackColor = Color.FromArgb(80, 255, 120); // Bright Neon Lime
                btn.ForeColor = Color.Black;
            }
            else if (isActive)
            {
                btn.BackColor = (i % 4 == 0) ? UiColors.BassStep : UiColors.BassStepBeat;
                btn.ForeColor = Color.White;
            }
            else
            {
                btn.BackColor = (i % 4 == 0) ? Color.FromArgb(50, 56, 65) : Color.FromArgb(36, 40, 48);
                btn.ForeColor = Color.Gray;
            }
        }

        private int lastDrawnStep = int.MinValue;
        private int lastArrangementVersion = -1;

        /// <summary>
        /// Called by the 33 ms UI timer: reads the sequencer position and arrangement from the engine
        /// and redraws only what changed. The audio thread never calls into the UI.
        /// </summary>
        private void UpdateSequencerUiFromEngine()
        {
            int version = synthEngine.Sequencer.ArrangementVersion;
            if (version != lastArrangementVersion)
            {
                lastArrangementVersion = version;
                SyncArrangementUi(); // also redraws the step buttons
                lastDrawnStep = synthEngine.Groovebox.ActiveStepIndex;
                return;
            }

            int step = synthEngine.Groovebox.ActiveStepIndex;
            if (step != lastDrawnStep)
            {
                lastDrawnStep = step;
                UpdateAllStepButtons();
            }
        }

        /// <summary>Force a full redraw on the next timer tick (start-up, after "Reset Audio").</summary>
        private void ResetSequencerUiCache()
        {
            lastDrawnStep = int.MinValue;
            lastArrangementVersion = -1;
        }

        private void ClearStepHighlights()
        {
            for (int i = 0; i < 16; i++)
            {
                UpdateStepButtonAppearance(i, false);
            }
        }

        private void KeyPlayerForm_FormClosing(object sender, FormClosingEventArgs e)
        {
            StopAutosave();
            StopUndo();
            SaveSession(SessionState.DefaultPath, quiet: true);
            StopMouseWheelRouting();
            DisposeLoopControls();
            foreach (var w in settingsWatchers) w.Dispose();
            settingsReloadTimer.Dispose();
            envMeterTimer.Stop();
            envMeterTimer.Dispose();
            synthEngine.StopAndDispose();
        }

        private void KeyPlayerForm_KeyDown(object sender, KeyEventArgs e)
        {
            // PO-32 Live Drum Step Punch on Spacebar
            if (e.KeyCode == Keys.Space && (isDrumStepMode || isDrumRecording))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                PunchLiveDrumHit(selectedDrumInst);
                return;
            }

            if (HandleLoopKeyDown(e))
            {
                e.Handled = true;
                e.SuppressKeyPress = true;
                return;
            }

            if (e.KeyCode == Keys.MediaPreviousTrack || e.KeyCode == Keys.OemMinus || e.KeyCode == Keys.Subtract)
            {
                CurrentOctave--;
                UpdateOctaveLabel();
                return;
            }

            if (e.KeyCode == Keys.MediaNextTrack || e.KeyCode == Keys.Oemplus || e.KeyCode == Keys.Add)
            {
                CurrentOctave++;
                UpdateOctaveLabel();
                return;
            }

            if (!heldKeys.Add(e.KeyCode))
            {
                return;
            }

            if (keyMap.TryGetValue(e.KeyCode, out int midiNote))
            {
                if (noteOffTimers.TryGetValue(e.KeyCode, out var existingTimer))
                {
                    existingTimer.Stop();
                    existingTimer.Dispose();
                    noteOffTimers.Remove(e.KeyCode);
                }

                float frequency = AdjustFrequencyForOctave((float)AppSettings.MidiNoteToFrequency(midiNote));
                WaveType currentWaveType = (WaveType)(comboBoxWaveType.SelectedItem ?? WaveType.Saw);

                synthEngine.Enqueue(new NoteCommand
                {
                    Action = NoteAction.NoteOn,
                    Source = e.KeyCode,
                    Frequency = frequency,
                    WaveType = currentWaveType
                });

                string keyName = e.KeyCode.ToString();
                long timestamp = stopwatch.ElapsedMilliseconds;

                if (keyHistory.Count >= maxHistory)
                {
                    keyHistory.TryDequeue(out _);
                }
                keyHistory.Enqueue((keyName, timestamp));
                UpdateKeyHistoryDisplay();
            }
        }

        private void KeyPlayerForm_KeyUp(object sender, KeyEventArgs e)
        {
            HandleLoopKeyUp(e);
            if (heldKeys.Remove(e.KeyCode))
            {
                if (keyMap.ContainsKey(e.KeyCode))
                {
                    var timer = new Timer();
                    timer.Interval = KeyReleaseDelayMs;
                    timer.Tag = e.KeyCode;
                    timer.Tick += NoteOffTimer_Tick;

                    noteOffTimers[e.KeyCode] = timer;
                    timer.Start();
                }
            }

            if (e.KeyCode == Keys.ShiftKey || e.KeyCode == Keys.LShiftKey || e.KeyCode == Keys.RShiftKey ||
                e.KeyCode == Keys.ControlKey || e.KeyCode == Keys.LControlKey || e.KeyCode == Keys.RControlKey ||
                e.KeyCode == Keys.LWin || e.KeyCode == Keys.RWin || e.KeyCode == Keys.Menu)
            {
                return;
            }

            string keyName = e.KeyCode.ToString() + " (up)";
            long timestamp = stopwatch.ElapsedMilliseconds;

            if (keyHistory.Count >= maxHistory)
            {
                keyHistory.TryDequeue(out _);
            }
            keyHistory.Enqueue((keyName, timestamp));
            UpdateKeyHistoryDisplay();
        }

        private void NoteOffTimer_Tick(object? sender, EventArgs e)
        {
            if (sender is not Timer timer) return;

            timer.Stop();
            timer.Dispose();

            if (timer.Tag is Keys key && noteOffTimers.ContainsKey(key))
            {
                synthEngine.Enqueue(new NoteCommand
                {
                    Action = NoteAction.NoteOff,
                    Source = key,
                    ReleaseDelayMs = KeyReleaseDelayMs
                });

                noteOffTimers.Remove(key);
            }
        }

        private float AdjustFrequencyForOctave(float baseFreq)
        {
            return (float)(baseFreq * Math.Pow(2.0, CurrentOctave));
        }

        private void UpdateKeyHistoryDisplay()
        {
            if (!textBoxHistory.Visible) return; // the key log is hidden since v0.4.0
            var historyArray = keyHistory.ToArray().Reverse();
            var historyLines = historyArray.Select(item => $"{item.keyName} at {item.timestamp}ms");
            textBoxHistory.Text = string.Join(Environment.NewLine, historyLines);
        }

        private void UpdateOctaveLabel()
        {
            int displayOctave = 3 + CurrentOctave;
            labelOctave.Text = $"Octave: {displayOctave}";
        }

        private void btnOctaveDown_Click(object sender, EventArgs e)
        {
            CurrentOctave--;
            UpdateOctaveLabel();
        }

        private void btnOctaveUp_Click(object sender, EventArgs e)
        {
            CurrentOctave++;
            UpdateOctaveLabel();
        }

        private void Reset_Click(object sender, EventArgs e) => ResetAudio();

        /// <summary>New engine + output (optionally with new audio settings); the whole UI state is re-applied.</summary>
        private void ResetAudio(AudioOptions? newOptions = null)
        {
            // Snapshot everything the new engine needs: knob values, patterns, drum grid, toggles
            var snapshot = CaptureCurrentPreset("Reset snapshot");
            var patternA = synthEngine.Sequencer.ExportPattern(SequencerPatternChoice.PatternA);
            var patternB = synthEngine.Sequencer.ExportPattern(SequencerPatternChoice.PatternB);
            bool soundShaping = synthEngine.BassVoice.SoundShapingEnabled;
            float chordVolume = synthEngine.Chords.Volume;

            synthEngine.Reset(newOptions);
            ApplyEngineSettings(snapshot, patternA, patternB, soundShaping, chordVolume);
            heldKeys.Clear();
            textBoxHistory.Text = string.Empty;
            ClearStepHighlights();
            btnSeqPlayStop.Text = "▶ START SEQUENCER";
            btnSeqPlayStop.BackColor = Color.ForestGreen;
            ResetSequencerUiCache();
            lastBassLoopState = (LoopState)(-1);
            lastMicLoopState = (LoopState)(-1);
            lastPatternVersion = -1;
        }

        /// <summary>
        /// Push the whole UI state into a freshly created engine (after "Reset Audio").
        /// Every knob runs its own handler, so the engine gets exactly what the knob shows, bypass included.
        /// </summary>
        private void ApplyEngineSettings(GrooveboxPreset s, SequencerStep[] patternA, SequencerStep[] patternB, bool soundShaping, float chordVolume)
        {
            var voice = synthEngine.BassVoice;
            if (comboBoxWaveType.SelectedItem is WaveType selectedType) voice.Waveform = selectedType;
            voice.UseAntiAliasing = chkAntiAliasing.Checked;
            voice.SoundShapingEnabled = soundShaping;
            chkFilter24dB_CheckedChanged(null, EventArgs.Empty);
            cboSub1Wave_SelectedIndexChanged(null, EventArgs.Empty);
            cboSub2Wave_SelectedIndexChanged(null, EventArgs.Empty);

            knobCutoff_ValueChanged(null, EventArgs.Empty);
            knobCutoff_BypassChanged(null, EventArgs.Empty);
            knobResonance_ValueChanged(null, EventArgs.Empty);
            knobResonance_BypassChanged(null, EventArgs.Empty);
            knobEnvMod_ValueChanged(null, EventArgs.Empty);
            knobEnvMod_BypassChanged(null, EventArgs.Empty);
            knobFilterAttack_ValueChanged(null, EventArgs.Empty);
            knobFilterDecay_ValueChanged(null, EventArgs.Empty);
            knobFilterSustain_ValueChanged(null, EventArgs.Empty);
            knobAmpAttack_ValueChanged(null, EventArgs.Empty);
            knobAmpDecay_ValueChanged(null, EventArgs.Empty);
            knobAmpSustain_ValueChanged(null, EventArgs.Empty);
            knobAmpRelease_ValueChanged(null, EventArgs.Empty);
            knobSub1Mix_ValueChanged(null, EventArgs.Empty);
            knobSub1Mix_BypassChanged(null, EventArgs.Empty);
            knobSub1Pitch_ValueChanged(null, EventArgs.Empty);
            knobSub2Mix_ValueChanged(null, EventArgs.Empty);
            knobSub2Mix_BypassChanged(null, EventArgs.Empty);
            knobSub2Pitch_ValueChanged(null, EventArgs.Empty);

            ApplyAcidKnobsToEngine();
            ApplyMicSettingsToEngine();
            synthEngine.Sequencer.ImportPattern(SequencerPatternChoice.PatternA, patternA);
            synthEngine.Sequencer.ImportPattern(SequencerPatternChoice.PatternB, patternB);
            synthEngine.Sequencer.CurrentPatternChoice = (SequencerPatternChoice)s.PatternChoice;
            synthEngine.Sequencer.TranspositionSemitones = s.TranspositionSemitones;
            synthEngine.Sequencer.Arrangement = (ArrangementMode)s.Arrangement;

            synthEngine.Drums.IsEnabled = s.DrumsEnabled;
            synthEngine.Drums.Pattern = (DrumPatternType)s.DrumPattern;
            if (s.DrumGridFlat != null) synthEngine.Drums.ImportGridFlat(s.DrumGridFlat);
            synthEngine.Drums.ImportOpenHats(s.DrumOpenHat);
            synthEngine.Drums.Kit = Core.DrumKits.OrDefault(s.DrumKit);
            RefreshDrumKitUi();
            ApplyNatural();
            ApplyRoom();
            ApplyRoomDetails();
            ApplyEcho();
            ApplyMetal();
            ApplyNoise(); // fresh engine inherits knob + type (Reset Audio)
            knobDrumMasterVol_ValueChanged(null, EventArgs.Empty);
            knobKickVol_ValueChanged(null, EventArgs.Empty);
            knobSnareVol_ValueChanged(null, EventArgs.Empty);
            knobHatVol_ValueChanged(null, EventArgs.Empty);
            knobClapVol_ValueChanged(null, EventArgs.Empty);

            synthEngine.Chorus.IsEnabled = s.ChorusEnabled;
            knobChorusDepth_ValueChanged(null, EventArgs.Empty);

            synthEngine.Chords.IsEnabled = s.ChordsEnabled;
            synthEngine.Chords.Progression = (ChordProgressionType)s.ChordProgression;
            synthEngine.Chords.Volume = chordVolume;

            knobMasterVol_ValueChanged(null, EventArgs.Empty);
        }

        /// <summary>Audio output state (WASAPI / fallback / lost / restored) goes to the status bar only.</summary>
        private void ShowAudioStatus(string status)
        {
            if (IsDisposed || string.IsNullOrEmpty(status)) return;
            if (InvokeRequired)
            {
                if (IsHandleCreated) BeginInvoke(new Action(() => ShowAudioStatus(status)));
                return;
            }
            lblStatusBar.Text = status;
        }

        /// <summary>Knobs with a clear "effect off" meaning get right-click bypass (spec v0.1.1, Decision 12).</summary>
        private void EnableKnobBypass()
        {
            foreach (var knob in new[]
            {
                knobCutoff, knobResonance, knobEnvMod, knobSub1Mix, knobSub2Mix,
                knobDrumMasterVol, knobKickVol, knobSnareVol, knobHatVol, knobClapVol, knobChorusDepth,
                knobMasterVol // right-click MASTER = mute everything (josy 2026-12-19)
            })
            {
                knob.CanBypass = true;
            }
        }

        // =============================================================
        // WAVEFORM & SOUND SHAPING TOGGLES
        // =============================================================

        private void comboBoxWaveType_SelectedIndexChanged(object sender, EventArgs e)
        {
            if (comboBoxWaveType.SelectedItem is WaveType selectedType)
            {
                synthEngine.BassVoice.Waveform = selectedType;
            }
        }

        private void btnSoundShapingToggle_Click(object sender, EventArgs e)
        {
            bool newState = !synthEngine.BassVoice.SoundShapingEnabled;
            synthEngine.BassVoice.SoundShapingEnabled = newState;
            UpdateSoundShapingButtonAppearance();
        }

        private void UpdateSoundShapingButtonAppearance()
        {
            bool isShaping = synthEngine.BassVoice.SoundShapingEnabled;
            if (isShaping)
            {
                btnSoundShapingToggle.Text = "⚡ SOUND SHAPING: ON (Filter & Sub)";
                btnSoundShapingToggle.BackColor = Color.FromArgb(30, 140, 60); // Vibrant Green
                labelWaveTypeMode.Text = "Mode: Shaped Sound (Resonant LPF Active)";
                grpSynth.Text = "1. Bass Sound";
            }
            else
            {
                btnSoundShapingToggle.Text = "⚪ SOUND SHAPING: BYPASSED (Pure Wave)";
                btnSoundShapingToggle.BackColor = Color.FromArgb(70, 75, 85); // Dim Slate Gray
                labelWaveTypeMode.Text = "Mode: Pure Raw Wave (Filter & Sub Bypassed)";
                grpSynth.Text = "1. Bass Sound (pure wave, filter off)";
            }
        }

        private void chkAntiAliasing_CheckedChanged(object sender, EventArgs e)
        {
            synthEngine.BassVoice.UseAntiAliasing = chkAntiAliasing.Checked;
        }

        // =============================================================
        // GROUP 1: ROTARY KNOB EVENT HANDLERS
        // =============================================================

        private void knobCutoff_ValueChanged(object? sender, EventArgs e)
        {
            // Proof slice (P1.0b): this knob changes the engine only via registry + command.
            // Preset/session loads count as Preset source, hand turns coalesce into one undo step.
            var source = isApplyingPreset ? CommandSource.Preset : CommandSource.Hand;
            commandHistory.Execute(GrooveboxCommand.Set(DefaultParameters.BassCutoff, knobCutoff.Value, source));
        }

        /// <summary>Hands one clamped parameter value to the engine. The audio thread only ever
        /// receives plain values like this — never commands, JSON or file access.</summary>
        private void ApplyParameterToEngine(string address, double value)
        {
            switch (address)
            {
                case DefaultParameters.BassCutoff: synthEngine.BassVoice.BaseCutoff = value; if (Math.Abs(knobCutoff.Value - value) > 0.5) knobCutoff.Value = (float)value; break;
                case "transport.bpm": synthEngine.Sequencer.BPM = value; knobBpm.Value = (float)value; break;
                case "transport.swing": synthEngine.Sequencer.Swing = value / 100.0; knobSwing.Value = (float)value; break;
                case "bass.filter.resonance": synthEngine.BassVoice.Resonance = value; knobResonance.Value = (float)value; break;
                case "bass.drive": synthEngine.BassVoice.Drive = (float)(value / 100.0); knobDrive.Value = (float)value; break;
                case "bass.accent": synthEngine.BassVoice.AccentAmount = (float)(value / 100.0); knobAccent.Value = (float)value; break;
                case "bass.slideMs": synthEngine.BassVoice.SlideTimeMs = (float)value; knobSlide.Value = (float)value; break;
                case "fx.reverb.size": knobRoomSize.Value = (float)value; ApplyRoomDetails(); break;
                case "fx.reverb.decay": knobRoomDecay.Value = (float)value; ApplyRoomDetails(); break;
                case "fx.reverb.predelay": knobRoomPredelay.Value = (float)value; ApplyRoomDetails(); break;
                case "fx.reverb.amount": if (value > 0) knobRoom.IsBypassed = false; knobRoom.Value = (float)value; ApplyRoom(); break;
                case "bass.fm.amount": if (value > 0) knobMetal.IsBypassed = false; knobMetal.Value = (float)value; ApplyMetal(); break;
                case "bass.fm.ratio": synthEngine.BassVoice.MetalRatio = value; break;
                case "fx.delay.amount": if (value > 0) knobEcho.IsBypassed = false; knobEcho.Value = (float)value; ApplyEcho(); break;
                case "fx.delay.time": synthEngine.EchoSixteenths = value; break;
                case "fx.noise.amount": if (value > 0) knobNoise.IsBypassed = false; knobNoise.Value = (float)value; ApplyNoise(); break;
                case "fx.noise.type": SetNoiseType((Core.NoiseType)Math.Clamp((int)Math.Round(value), 0, 3)); break;
                case "fx.noise.filterHz": noiseFilterHz = value; ApplyNoise(); break;
                case "fx.noise.movement": noiseMovement = value; ApplyNoise(); break;
                case "fx.noise.volumeDb": noiseVolumeDb = value; ApplyNoise(); break;
                case "fx.chorus.mix": synthEngine.Chorus.IsEnabled = value > 0; synthEngine.Chorus.WetMix = (float)(value / 100.0); break;
                case "mixer.bassVolume": knobSeqVol.Value = (float)value; break;
                case "mixer.drumsVolume": knobDrumMasterVol.Value = (float)value; break;
                case "mixer.chordsVolume": knobChordVol.Value = (float)value; break;
                // The bass sound and chord progression a style describes (josy 2026-12-20)
                case DefaultParameters.BassWaveform: if (comboBoxWaveType.Items.Contains((WaveType)(int)Math.Round(value))) comboBoxWaveType.SelectedItem = (WaveType)(int)Math.Round(value); break;
                case DefaultParameters.BassSubMix: knobSub1Mix.Value = (float)value; break;
                case DefaultParameters.BassAmpAttack: knobAmpAttack.Value = (float)value; break;
                case DefaultParameters.BassAmpDecay: knobAmpDecay.Value = (float)value; break;
                case DefaultParameters.BassAmpSustain: knobAmpSustain.Value = (float)value; break;
                case DefaultParameters.BassAmpRelease: knobAmpRelease.Value = (float)value; break;
                case DefaultParameters.BassFilterAttack: knobFilterAttack.Value = (float)value; break;
                case DefaultParameters.BassFilterDecay: knobFilterDecay.Value = (float)value; break;
                case DefaultParameters.BassFilterSustain: knobFilterSustain.Value = (float)value; break;
                case DefaultParameters.BassEnvDepth: knobEnvMod.Value = (float)value; break;
                case DefaultParameters.ChordsProgression: cboChordProg.SelectedIndex = Math.Clamp((int)Math.Round(value), 0, cboChordProg.Items.Count - 1); break;
            }
        }

        private void knobResonance_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Resonance = knobResonance.Value;
        }

        private void knobEnvMod_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.FilterEnvAmount = knobEnvMod.Value;
        }

        private void knobFilterDecay_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.FilterDecay = knobFilterDecay.Value;
        }

        private void knobFilterAttack_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.FilterAttack = knobFilterAttack.Value;
        }

        private void knobFilterSustain_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.FilterSustain = knobFilterSustain.Value / 100.0f;
        }

        private void knobAmpAttack_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.AmpAttack = knobAmpAttack.Value;
        }

        private void knobAmpDecay_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.AmpDecay = knobAmpDecay.Value;
        }

        private void knobAmpSustain_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.AmpSustain = knobAmpSustain.Value / 100.0f;
        }

        private void chkFilter24dB_CheckedChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.IsFilter24dB = chkFilter24dB.Checked;
            chkFilter24dB.Text = chkFilter24dB.Checked ? "24dB LPF" : "12dB LPF";
        }

        private void pnlEnvMeter_Paint(object? sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            int w = pnlEnvMeter.ClientSize.Width;
            int h = pnlEnvMeter.ClientSize.Height;

            float flt = Math.Clamp(synthEngine.BassVoice.CurrentFilterEnvLevel, 0f, 1f);
            float amp = Math.Clamp(synthEngine.BassVoice.CurrentAmpEnvLevel, 0f, 1f);
            double cutoff = synthEngine.BassVoice.CurrentModulatedCutoff;

            using var lblFont = new Font("Segoe UI", 7f, FontStyle.Bold);
            using var lblBrush = new SolidBrush(Color.FromArgb(185, 195, 210));
            using var trackBrush = new SolidBrush(Color.FromArgb(32, 38, 48));
            using var fltBrush = new SolidBrush(Color.FromArgb(245, 155, 45));
            using var ampBrush = new SolidBrush(Color.SpringGreen);

            g.DrawString("LIVE ENVELOPES", lblFont, lblBrush, 4, 2);

            // Filter Env Bar
            g.DrawString("FLT", lblFont, fltBrush, 4, 17);
            g.FillRectangle(trackBrush, 30, 19, w - 36, 9);
            g.FillRectangle(fltBrush, 30, 19, (int)((w - 36) * flt), 9);

            // Amp Env Bar
            g.DrawString("AMP", lblFont, ampBrush, 4, 33);
            g.FillRectangle(trackBrush, 30, 35, w - 36, 9);
            g.FillRectangle(ampBrush, 30, 35, (int)((w - 36) * amp), 9);

            string cutoffText = cutoff > 20.0 ? $"LPF: {cutoff:F0} Hz" : "LPF: BYPASSED";
            g.DrawString(cutoffText, lblFont, lblBrush, 4, h - 16);
        }

        private void knobSub1Mix_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Sub1Mix = knobSub1Mix.Value / 100.0f;
        }

        private void knobSub1Mix_BypassChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Sub1Bypassed = knobSub1Mix.IsBypassed;
        }

        private void knobSub1Pitch_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Sub1PitchSemitones = knobSub1Pitch.Value;
        }

        private void knobSub2Mix_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Sub2Mix = knobSub2Mix.Value / 100.0f;
        }

        private void knobSub2Mix_BypassChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Sub2Bypassed = knobSub2Mix.IsBypassed;
        }

        private void knobSub2Pitch_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Sub2PitchSemitones = knobSub2Pitch.Value;
        }

        private void knobAmpRelease_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.AmpRelease = knobAmpRelease.Value;
        }

        // =============================================================
        // GROUP 2: SEQUENCER EVENT HANDLERS
        // =============================================================

        private void btnSeqPlayStop_Click(object sender, EventArgs e)
        {
            if (synthEngine.Sequencer.IsRunning)
            {
                synthEngine.Sequencer.Stop();
                synthEngine.Chords.ReleaseAll();
                btnSeqPlayStop.Text = "▶ START SEQUENCER";
                btnSeqPlayStop.BackColor = Color.ForestGreen;
                ClearStepHighlights();
            }
            else
            {
                synthEngine.Sequencer.Start();
                btnSeqPlayStop.Text = "⏹ STOP SEQUENCER";
                btnSeqPlayStop.BackColor = Color.Crimson;
            }
        }

        // =============================================================
        // PO-32 INSPIRED DRUM STEP RECORDER
        // =============================================================

        private void btnStepMode_Click(object? sender, EventArgs e)
        {
            if (sender == btnModeBass)
            {
                isDrumStepMode = false;
                isHighTrack = false; // BASS | HIGH | DRUMS (D19)
            }
            else
            {
                isDrumStepMode = true;
                if (sender == btnModeKick) selectedDrumInst = DrumInstrument.Kick;
                else if (sender == btnModeSnare) selectedDrumInst = DrumInstrument.Snare;
                else if (sender == btnModeHat) selectedDrumInst = DrumInstrument.HiHat;
                else if (sender == btnModeClap) selectedDrumInst = DrumInstrument.Clap;

                PunchLiveDrumHit(selectedDrumInst);
            }

            UpdateStepModeButtonColors();
            UpdateLaneButtonColors();
            UpdateAllStepButtons();
        }

        private void btnDrumRecord_Click(object? sender, EventArgs e)
        {
            isDrumRecording = !isDrumRecording;
            if (isDrumRecording && !isDrumStepMode)
            {
                isDrumStepMode = true;
                UpdateStepModeButtonColors();
                UpdateAllStepButtons();
            }
            UpdateStepModeButtonColors();
            UpdateLaneButtonColors();
            lblStatusBar.Text = isDrumRecording
                ? "PO-32 REC ARMED — Click KICK/SNARE/HAT/CLAP or press Space while playing to punch live hits!"
                : "PO-32 REC OFF — Click any step button (1-16) to toggle hits.";
        }

        private void PunchLiveDrumHit(DrumInstrument inst)
        {
            synthEngine.Drums.TriggerInstrument(inst);

            if (isDrumRecording && (synthEngine.Sequencer.IsRunning || synthEngine.Drums.IsEnabled))
            {
                int step = synthEngine.Groovebox.ActiveStepIndex;
                if (step >= 0 && step < 16)
                {
                    synthEngine.Drums.SetStep(inst, step, true);
                    MarkDrumPatternCustom();
                    UpdateStepButtonAppearance(step, true);
                }
            }
        }

        private void UpdateStepModeButtonColors()
        {
            // REC lives on the DRUMS track row: leaving that track disarms it, so it never records while hidden
            if (!isDrumStepMode) isDrumRecording = false;

            Color inactive = UiColors.ButtonOff;
            btnModeBass.BackColor = !isDrumStepMode ? UiColors.Bass : inactive;
            btnModeKick.BackColor = (isDrumStepMode && selectedDrumInst == DrumInstrument.Kick) ? UiColors.Drums : inactive;
            btnModeSnare.BackColor = (isDrumStepMode && selectedDrumInst == DrumInstrument.Snare) ? UiColors.Drums : inactive;
            btnModeHat.BackColor = (isDrumStepMode && selectedDrumInst == DrumInstrument.HiHat) ? UiColors.Drums : inactive;
            btnModeClap.BackColor = (isDrumStepMode && selectedDrumInst == DrumInstrument.Clap) ? UiColors.Drums : inactive;

            btnDrumRecord.BackColor = isDrumRecording ? Color.Crimson : Color.FromArgb(65, 45, 45);
            btnDrumRecord.Text = isDrumRecording ? "● REC ON" : "● REC 3";
            ShowTrackRow();
        }

        private void SyncArrangementUi()
        {
            isApplyingPreset = true;
            rbPatternA.Checked = synthEngine.Sequencer.CurrentPatternChoice == SequencerPatternChoice.PatternA;
            rbPatternB.Checked = synthEngine.Sequencer.CurrentPatternChoice == SequencerPatternChoice.PatternB;
            isApplyingPreset = false;

            int st = synthEngine.Sequencer.TranspositionSemitones;
            btnTransposeRoot.BackColor = st == 0 ? Color.LightSkyBlue : Color.WhiteSmoke;
            btnTransposeFourth.BackColor = st == 5 ? Color.LightSkyBlue : Color.WhiteSmoke;
            btnTransposeFifth.BackColor = st == 7 ? Color.LightSkyBlue : Color.WhiteSmoke;

            UpdateAllStepButtons();
        }

        private void rbPattern_CheckedChanged(object sender, EventArgs e)
        {
            if (isApplyingPreset) return;
            if (rbPatternA.Checked)
            {
                synthEngine.Sequencer.CurrentPatternChoice = SequencerPatternChoice.PatternA;
            }
            else if (rbPatternB.Checked)
            {
                synthEngine.Sequencer.CurrentPatternChoice = SequencerPatternChoice.PatternB;
            }
            UpdateAllStepButtons();
        }

        private void btnTransposeRoot_Click(object sender, EventArgs e)
        {
            synthEngine.Sequencer.TranspositionSemitones = 0;
            btnTransposeRoot.BackColor = Color.LightSkyBlue;
            btnTransposeFourth.BackColor = Color.WhiteSmoke;
            btnTransposeFifth.BackColor = Color.WhiteSmoke;
        }

        private void btnTransposeFourth_Click(object sender, EventArgs e)
        {
            synthEngine.Sequencer.TranspositionSemitones = 5; // 4th
            btnTransposeRoot.BackColor = Color.WhiteSmoke;
            btnTransposeFourth.BackColor = Color.LightSkyBlue;
            btnTransposeFifth.BackColor = Color.WhiteSmoke;
        }

        private void btnTransposeFifth_Click(object sender, EventArgs e)
        {
            synthEngine.Sequencer.TranspositionSemitones = 7; // 5th
            btnTransposeRoot.BackColor = Color.WhiteSmoke;
            btnTransposeFourth.BackColor = Color.WhiteSmoke;
            btnTransposeFifth.BackColor = Color.LightSkyBlue;
        }

        // =============================================================
        // GROUP 3: BACKING DRUMS & FX EVENT HANDLERS (KNOBS & TOGGLES)
        // =============================================================

        // =============================================================
        // POLYPHONIC CHORDS, ARRANGEMENT & PRESETS (PHASE 4)
        // =============================================================

        private void cboChordProg_SelectedIndexChanged(object? sender, EventArgs e)
        {
            synthEngine.Chords.Progression = (ChordProgressionType)Math.Clamp(cboChordProg.SelectedIndex, 0, 3);
        }

        private void cboArrangement_SelectedIndexChanged(object? sender, EventArgs e)
        {
            synthEngine.Sequencer.Arrangement = (ArrangementMode)Math.Clamp(cboArrangement.SelectedIndex, 0, 3);
        }

        private GrooveboxPreset CaptureCurrentPreset(string name)
        {
            var patA = synthEngine.Sequencer.ExportPattern(SequencerPatternChoice.PatternA);
            var patB = synthEngine.Sequencer.ExportPattern(SequencerPatternChoice.PatternB);

            var preset = new GrooveboxPreset
            {
                PresetVersion = GrooveboxPreset.CurrentVersion,
                Name = name,
                SoundShapingEnabled = synthEngine.BassVoice.SoundShapingEnabled,
                Octave = CurrentOctave,
                Waveform = (int)(WaveType)(comboBoxWaveType.SelectedItem ?? WaveType.Saw),
                UseAntiAliasing = chkAntiAliasing.Checked,
                Sub1Mix = knobSub1Mix.Value,
                Sub1Bypassed = knobSub1Mix.IsBypassed,
                Sub1Pitch = knobSub1Pitch.Value,
                Sub1Wave = cboSub1Wave.SelectedIndex,
                Sub2Mix = knobSub2Mix.Value,
                Sub2Bypassed = knobSub2Mix.IsBypassed,
                Sub2Pitch = knobSub2Pitch.Value,
                Sub2Wave = cboSub2Wave.SelectedIndex,
                Cutoff = knobCutoff.Value,
                CutoffBypassed = knobCutoff.IsBypassed,
                Resonance = knobResonance.Value,
                ResonanceBypassed = knobResonance.IsBypassed,
                EnvDepth = knobEnvMod.Value,
                EnvModBypassed = knobEnvMod.IsBypassed,
                FilterAttack = knobFilterAttack.Value,
                FilterDecay = knobFilterDecay.Value,
                FilterSustain = knobFilterSustain.Value,
                Filter24dB = chkFilter24dB.Checked,
                AmpAttack = knobAmpAttack.Value,
                AmpDecay = knobAmpDecay.Value,
                AmpSustain = knobAmpSustain.Value,
                AmpRelease = knobAmpRelease.Value,
                Bpm = (int)Math.Round(knobBpm.Value),
                Swing = knobSwing.Value,
                SwingBypassed = knobSwing.IsBypassed,
                Drive = knobDrive.Value,
                DriveBypassed = knobDrive.IsBypassed,
                AccentAmount = knobAccent.Value,
                AccentBypassed = knobAccent.IsBypassed,
                SlideTimeMs = knobSlide.Value,
                SeqVol = knobSeqVol.Value,
                SeqVolBypassed = knobSeqVol.IsBypassed,
                KeysVol = knobKeysVol.Value,
                KeysVolBypassed = knobKeysVol.IsBypassed,
                PatternChoice = (int)synthEngine.Sequencer.CurrentPatternChoice,
                TranspositionSemitones = synthEngine.Sequencer.TranspositionSemitones,
                Arrangement = (int)synthEngine.Sequencer.Arrangement,
                DrumsEnabled = !knobDrumMasterVol.IsBypassed,
                DrumPattern = (int)synthEngine.Drums.Pattern,
                DrumMasterVol = knobDrumMasterVol.Value,
                DrumMasterBypassed = knobDrumMasterVol.IsBypassed,
                KickVol = knobKickVol.Value,
                KickBypassed = knobKickVol.IsBypassed,
                SnareVol = knobSnareVol.Value,
                SnareBypassed = knobSnareVol.IsBypassed,
                HatVol = knobHatVol.Value,
                HatBypassed = knobHatVol.IsBypassed,
                ClapVol = knobClapVol.Value,
                ClapBypassed = knobClapVol.IsBypassed,
                DrumGridFlat = synthEngine.Drums.ExportGridFlat(),
                DrumOpenHat = synthEngine.Drums.ExportOpenHats(),
                DrumKit = synthEngine.Drums.Kit.Id,
                NaturalAmount = knobNatural.Value,
                NaturalBypassed = knobNatural.IsBypassed,
                HighVox = Core.HighVoxMapping.ToPreset(synthEngine.Groovebox.High.Line, synthEngine.Groovebox.High.Settings),
                VoxVolume = knobVoxVol.Value,
                VoxBypassed = knobVoxVol.IsBypassed,
                ChorusEnabled = !knobChorusDepth.IsBypassed,
                ChorusWet = knobChorusDepth.Value,
                ChorusWetBypassed = knobChorusDepth.IsBypassed,
                ReverbAmount = knobRoom.Value,
                ReverbBypassed = knobRoom.IsBypassed,
                ReverbSize = knobRoomSize.Value,
                ReverbDecay = knobRoomDecay.Value,
                ReverbPredelayMs = knobRoomPredelay.Value,
                EchoAmount = knobEcho.Value,
                EchoBypassed = knobEcho.IsBypassed,
                EchoSixteenths = synthEngine.EchoSixteenths,
                MetalAmount = knobMetal.Value,
                MetalBypassed = knobMetal.IsBypassed,
                MetalRatio = synthEngine.BassVoice.MetalRatio,
                NoiseAmount = knobNoise.Value,
                NoiseBypassed = knobNoise.IsBypassed,
                NoiseType = Core.NoiseLane.TypeName(noiseType),
                NoiseFilterHz = (float)noiseFilterHz,
                NoiseMovement = (float)noiseMovement,
                NoiseVolumeDb = (float)noiseVolumeDb,
                ChordsEnabled = !knobChordVol.IsBypassed,
                ChordProgression = (int)synthEngine.Chords.Progression,
                ChordVolume = (int)MathF.Round(knobChordVol.Value),
                MasterVol = knobMasterVol.Value
            };
            PresetManager.StoreSteps(preset, SequencerPatternChoice.PatternA, patA);
            PresetManager.StoreSteps(preset, SequencerPatternChoice.PatternB, patB);
            return preset;
        }

        private void ApplyPreset(GrooveboxPreset p)
        {
            PresetManager.Sanitize(p);
            isApplyingPreset = true;
            try
            {
                comboBoxWaveType.SelectedItem = (WaveType)p.Waveform;
                synthEngine.BassVoice.SoundShapingEnabled = p.SoundShapingEnabled;
                if (p.Octave.HasValue)
                {
                    CurrentOctave = p.Octave.Value;
                    UpdateOctaveLabel();
                }
                chkAntiAliasing.Checked = p.UseAntiAliasing;

                knobCutoff.Value = p.Cutoff;
                knobCutoff.IsBypassed = p.CutoffBypassed;
                knobResonance.Value = p.Resonance;
                knobResonance.IsBypassed = p.ResonanceBypassed;
                knobEnvMod.Value = p.EnvDepth;
                knobEnvMod.IsBypassed = p.EnvModBypassed;
                knobFilterAttack.Value = p.FilterAttack;
                knobFilterDecay.Value = p.FilterDecay;
                knobFilterSustain.Value = p.FilterSustain;
                chkFilter24dB.Checked = p.Filter24dB;

                knobAmpAttack.Value = p.AmpAttack;
                knobAmpDecay.Value = p.AmpDecay;
                knobAmpSustain.Value = p.AmpSustain;
                knobAmpRelease.Value = p.AmpRelease;

                knobSub1Mix.Value = p.Sub1Mix;
                knobSub1Mix.IsBypassed = p.Sub1Bypassed;
                knobSub1Pitch.Value = p.Sub1Pitch;
                cboSub1Wave.SelectedIndex = Math.Clamp(p.Sub1Wave, 0, 2);

                knobSub2Mix.Value = p.Sub2Mix;
                knobSub2Mix.IsBypassed = p.Sub2Bypassed;
                knobSub2Pitch.Value = p.Sub2Pitch;
                cboSub2Wave.SelectedIndex = Math.Clamp(p.Sub2Wave, 0, 2);

                knobBpm.Value = p.Bpm;
                knobSwing.Value = p.Swing;
                knobSwing.IsBypassed = p.SwingBypassed;
                knobDrive.Value = p.Drive;
                knobDrive.IsBypassed = p.DriveBypassed;
                knobAccent.Value = p.AccentAmount;
                knobAccent.IsBypassed = p.AccentBypassed;
                knobSlide.Value = p.SlideTimeMs;
                knobSeqVol.Value = p.SeqVol;
                knobSeqVol.IsBypassed = p.SeqVolBypassed;
                knobKeysVol.Value = p.KeysVol;
                knobKeysVol.IsBypassed = p.KeysVolBypassed;
                ApplyAcidKnobsToEngine();
                cboArrangement.SelectedIndex = Math.Clamp(p.Arrangement, 0, 3);
                synthEngine.Sequencer.Arrangement = (ArrangementMode)cboArrangement.SelectedIndex;
                synthEngine.Sequencer.CurrentPatternChoice = (SequencerPatternChoice)p.PatternChoice;
                synthEngine.Sequencer.TranspositionSemitones = p.TranspositionSemitones;

                var stepsA = PresetManager.StepsA(p);
                if (stepsA != null) synthEngine.Sequencer.ImportPattern(SequencerPatternChoice.PatternA, stepsA);
                var stepsB = PresetManager.StepsB(p);
                if (stepsB != null) synthEngine.Sequencer.ImportPattern(SequencerPatternChoice.PatternB, stepsB);

                synthEngine.Drums.IsEnabled = p.DrumsEnabled;
                var grooveType = (DrumPatternType)Math.Clamp(p.DrumPattern, 0, (int)DrumPatternType.Shuffle);
                SelectGroove(grooveType);
                synthEngine.Drums.Pattern = grooveType;
                if (p.DrumGridFlat != null) synthEngine.Drums.ImportGridFlat(p.DrumGridFlat);
                synthEngine.Drums.ImportOpenHats(p.DrumOpenHat);
                SetDrumKit(Core.DrumKits.OrDefault(p.DrumKit));
                SetHighVox(Core.HighVoxMapping.FromPreset(p.HighVox));
                if (knobVoxVol != null)
                {
                    knobVoxVol.Value = Math.Clamp(p.VoxVolume, 0f, 100f);
                    knobVoxVol.IsBypassed = p.VoxBypassed;
                    ApplyVoxVol();
                }
                knobDrumMasterVol.Value = p.DrumMasterVol;
                // The knob's bypass is the drums on/off switch now (old presets: either flag means off)
                knobDrumMasterVol.IsBypassed = !p.DrumsEnabled || p.DrumMasterBypassed;
                knobKickVol.Value = p.KickVol;
                knobKickVol.IsBypassed = p.KickBypassed;
                knobSnareVol.Value = p.SnareVol;
                knobSnareVol.IsBypassed = p.SnareBypassed;
                knobHatVol.Value = p.HatVol;
                knobHatVol.IsBypassed = p.HatBypassed;
                knobClapVol.Value = p.ClapVol;
                knobClapVol.IsBypassed = p.ClapBypassed;

                synthEngine.Chorus.IsEnabled = p.ChorusEnabled;
                knobChorusDepth.Value = p.ChorusWet;
                knobChorusDepth.IsBypassed = !p.ChorusEnabled || p.ChorusWetBypassed;
                knobRoom.Value = p.ReverbAmount;
                knobRoom.IsBypassed = p.ReverbBypassed;
                knobRoomSize.Value = p.ReverbSize;
                knobRoomDecay.Value = p.ReverbDecay;
                knobRoomPredelay.Value = p.ReverbPredelayMs;
                ApplyRoomDetails();
                ApplyRoom();
                synthEngine.EchoSixteenths = p.EchoSixteenths;
                knobEcho.Value = p.EchoAmount;
                knobEcho.IsBypassed = p.EchoBypassed;
                ApplyEcho();
                synthEngine.BassVoice.MetalRatio = p.MetalRatio;
                knobMetal.Value = p.MetalAmount;
                knobMetal.IsBypassed = p.MetalBypassed;
                ApplyMetal();
                knobNatural.Value = p.NaturalAmount;
                knobNatural.IsBypassed = p.NaturalBypassed;
                ApplyNatural();
                knobNoise.Value = p.NoiseAmount;
                knobNoise.IsBypassed = p.NoiseBypassed;
                noiseType = Core.NoiseLane.TryParseType(p.NoiseType, out var presetNoiseType)
                    ? presetNoiseType : Core.NoiseType.Wind;
                noiseFilterHz = p.NoiseFilterHz;
                noiseMovement = p.NoiseMovement;
                noiseVolumeDb = p.NoiseVolumeDb;
                ApplyNoise();

                synthEngine.Chords.IsEnabled = p.ChordsEnabled;
                if (!p.ChordsEnabled) synthEngine.Chords.ReleaseAll();
                cboChordProg.SelectedIndex = Math.Clamp(p.ChordProgression, 0, 3);
                synthEngine.Chords.Progression = (ChordProgressionType)cboChordProg.SelectedIndex;
                knobChordVol.Value = Math.Clamp(p.ChordVolume, 0, 100);
                knobChordVol.IsBypassed = !p.ChordsEnabled;

                knobMasterVol.Value = p.MasterVol;

                knobDrumMasterVol_ValueChanged(null, EventArgs.Empty);
                knobChorusDepth_ValueChanged(null, EventArgs.Empty);
                knobChordVol_Changed(null, EventArgs.Empty);
                UpdateSoundShapingButtonAppearance();
                SyncArrangementUi();
            }
            finally
            {
                isApplyingPreset = false;
            }
        }

        private void knobDrumMasterVol_ValueChanged(object? sender, EventArgs e)
        {
            // Right-click on DRUM VOL = drum machine off / on
            synthEngine.Drums.IsEnabled = !knobDrumMasterVol.IsBypassed;
            synthEngine.Drums.MasterVolume = knobDrumMasterVol.Value / 100.0f;
        }

        private void knobKickVol_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.Drums.KickVolume = knobKickVol.IsBypassed ? 0f : knobKickVol.Value / 100.0f;
        }

        private void knobSnareVol_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.Drums.SnareVolume = knobSnareVol.IsBypassed ? 0f : knobSnareVol.Value / 100.0f;
        }

        private void knobHatVol_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.Drums.HatVolume = knobHatVol.IsBypassed ? 0f : knobHatVol.Value / 100.0f;
        }

        private void knobClapVol_ValueChanged(object? sender, EventArgs e)
        {
            synthEngine.Drums.ClapVolume = knobClapVol.IsBypassed ? 0f : knobClapVol.Value / 100.0f;
        }

        private void knobChorusDepth_ValueChanged(object? sender, EventArgs e)
        {
            // Right-click on CHORUS WET = stereo chorus off / on
            synthEngine.Chorus.IsEnabled = !knobChorusDepth.IsBypassed;
            synthEngine.Chorus.WetMix = knobChorusDepth.Value / 100.0f;
        }

        private void knobMasterVol_ValueChanged(object? sender, EventArgs e)
        {
            ApplyMasterCeiling(); // D17: user value, kids ceiling on top
            // Right-click MASTER = mute: separate flag, knob value unchanged, dragging while
            // muted updates the value and stays silent until right-click unmutes. Also runs
            // after Reset Audio, so a fresh engine inherits the mute the knob shows.
            synthEngine.Groovebox.MasterMuted = knobMasterVol.IsBypassed;
            RefreshSimpleMuteLabel();
        }

        // =============================================================
        // KNOB BYPASS HANDLERS (Right-Click on Knob)
        // =============================================================

        private void knobCutoff_BypassChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.CutoffBypassed = knobCutoff.IsBypassed;
            UpdateSoundShapingButtonAppearance();
        }

        private void knobResonance_BypassChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.ResonanceBypassed = knobResonance.IsBypassed;
        }

        private void knobEnvMod_BypassChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.EnvModBypassed = knobEnvMod.IsBypassed;
        }

        // =============================================================
        // SUB WAVEFORM DROPDOWNS (new cboSub1Wave / cboSub2Wave)
        // =============================================================

        private void cboSub1Wave_SelectedIndexChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Sub1Waveform = cboSub1Wave.SelectedIndex switch
            {
                1 => SubOscWaveType.Square,
                2 => SubOscWaveType.Sine,
                _ => SubOscWaveType.CopyPrimary
            };
        }

        private void cboSub2Wave_SelectedIndexChanged(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.Sub2Waveform = cboSub2Wave.SelectedIndex switch
            {
                1 => SubOscWaveType.Square,
                2 => SubOscWaveType.Sine,
                _ => SubOscWaveType.CopyPrimary
            };
        }

        // =============================================================
        // ARPEGGIATOR / CUSTOM PITCH SEQUENCE
        // =============================================================

        private void btnApplyArp_Click(object? sender, EventArgs e)
        {
            string csv = txtArpOffsets.Text.Trim();
            if (string.IsNullOrEmpty(csv)) return;

            synthEngine.Sequencer.ApplyCustomPitchSequence(csv);
            UpdateAllStepButtons();
        }

        // =============================================================
        // KNOB DESCRIPTION HOVER BAR
        // =============================================================

        private void OnKnobHovered(object? sender, string description)
        {
            // Show live parameter value & description in the dedicated status bar below Oscilloscope/Spectrum
            // Hover texts are not messages: they stay out of the status history (D27)
            if (lblStatusBar.InvokeRequired)
                lblStatusBar.BeginInvoke(new Action(() => { lastHoverText = description; lblStatusBar.Text = description; }));
            else
            {
                lastHoverText = description;
                lblStatusBar.Text = description;
            }
        }

        // Legacy compatibility stubs
        private void comboBoxWaveType_KeyPress(object sender, KeyPressEventArgs e) => e.Handled = true;
        private void comboBoxFmMultiplier_SelectedIndexChanged(object sender, EventArgs e) { }
        private void ModulatorFrequencyTrackBar_Scroll(object sender, EventArgs e) { }
        private void modulationIndexTrackBar_Scroll(object sender, EventArgs e) { }
        private void label1_Click(object sender, EventArgs e) { }
        private void chkSoundShaping_CheckedChanged(object sender, EventArgs e) { }
        private void chkSubSquare_CheckedChanged(object sender, EventArgs e) { }
        private void chkDrumsEnabled_CheckedChanged(object sender, EventArgs e) { }
        private void chkChorusEnabled_CheckedChanged(object sender, EventArgs e) { }
        private void trackBarCutoff_Scroll(object sender, EventArgs e) { }
        private void trackBarResonance_Scroll(object sender, EventArgs e) { }
        private void trackBarEnvMod_Scroll(object sender, EventArgs e) { }
        private void trackBarFilterDecay_Scroll(object sender, EventArgs e) { }
        private void trackBarSubMix_Scroll(object sender, EventArgs e) { }
        private void trackBarAmpRelease_Scroll(object sender, EventArgs e) { }
        private void trackBarKickVol_Scroll(object sender, EventArgs e) { }
        private void trackBarSnareHatVol_Scroll(object sender, EventArgs e) { }
        private void trackBarChorusDepth_Scroll(object sender, EventArgs e) { }
        private void trackBarMasterVol_Scroll(object sender, EventArgs e) { }
    }
}
