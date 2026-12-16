namespace audiosynth
{
    partial class KeyPlayerForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            waveformViewer = new WaveformViewer();
            spectrumViewer = new SpectrumViewer();
            lblStatusBar = new Label();
            labelAppTitle = new Label();
            labelWaveform = new Label();
            comboBoxWaveType = new ComboBox();
            chkAntiAliasing = new CheckBox();
            labelOctave = new Label();
            btnOctaveDown = new Button();
            btnOctaveUp = new Button();
            Reset = new Button();
            labelWaveTypeMode = new Label();
            
            // Group 1: Synth Sound Shaping (Row 1: Cutoff, Res, EnvDepth, EnvDecay; Row 2: Sub1Mix+Pitch, Sub2Mix+Pitch, Release)
            grpSynth = new GroupBox();
            knobCutoff = new KnobControl();
            knobResonance = new KnobControl();
            knobEnvMod = new KnobControl();
            knobFilterDecay = new KnobControl();
            knobSub1Mix = new KnobControl();
            knobSub1Pitch = new KnobControl();
            knobSub2Mix = new KnobControl();
            knobSub2Pitch = new KnobControl();
            knobFilterAttack = new KnobControl();
            knobFilterSustain = new KnobControl();
            knobAmpAttack = new KnobControl();
            knobAmpDecay = new KnobControl();
            knobAmpSustain = new KnobControl();
            knobAmpRelease = new KnobControl();
            chkFilter24dB = new CheckBox();
            pnlEnvMeter = new DoubleBufferedPanel();
            lblSub1Wave = new Label();
            cboSub1Wave = new ComboBox();
            lblSub2Wave = new Label();
            cboSub2Wave = new ComboBox();

            // Group 2: Step Sequencer & Arpeggiator
            grpSequencer = new GroupBox();
            btnSeqPlayStop = new Button();
            lblBpm = new Label();
            trackBarBpm = new TrackBar();
            rbPatternA = new RadioButton();
            rbPatternB = new RadioButton();
            lblTranspose = new Label();
            btnTransposeRoot = new Button();
            btnTransposeFourth = new Button();
            btnTransposeFifth = new Button();
            lblArpTitle = new Label();
            txtArpOffsets = new TextBox();
            btnApplyArp = new Button();
            lblStepsHeader = new Label();
            btnModeBass = new Button();
            btnModeKick = new Button();
            btnModeSnare = new Button();
            btnModeHat = new Button();
            btnModeClap = new Button();
            btnDrumRecord = new Button();
            pnlStepIndicators = new Panel();

            // Group 3: Backing Drums, Chords & Master FX
            grpBackingFx = new GroupBox();
            btnDrumsToggle = new Button();
            lblDrumPattern = new Label();
            cboDrumPattern = new ComboBox();
            knobDrumMasterVol = new KnobControl();
            knobKickVol = new KnobControl();
            knobSnareVol = new KnobControl();
            knobHatVol = new KnobControl();
            knobClapVol = new KnobControl();
            btnChorusToggle = new Button();
            knobChorusDepth = new KnobControl();
            knobMasterVol = new KnobControl();
            btnChordsToggle = new Button();
            cboChordProg = new ComboBox();
            lblChordVol = new Label();
            trackBarChordVol = new TrackBar();

            // Arrangement & Presets Bar
            pnlArrangePresets = new Panel();
            lblArrange = new Label();
            cboArrangement = new ComboBox();
            lblPreset = new Label();
            cboFactoryPreset = new ComboBox();
            btnSavePreset = new Button();
            btnLoadPreset = new Button();
            btnSaveState = new Button();
            btnRestoreState = new Button();
            btnSettings = new Button();

            // Footer
            textBoxHistory = new TextBox();
            lblFooterInfo = new Label();

            // Legacy hidden bindings for backward compatibility
            btnSoundShapingToggle = new Button();
            chkSoundShaping = new CheckBox();
            chkSubSquare = new CheckBox();
            ModulatorFrequencyTrackBar = new TrackBar();
            modulationIndexTrackBar = new TrackBar();
            comboBoxFmMultiplier = new ComboBox();
            labelModulationIndex = new Label();
            labelFmMultiplier = new Label();
            label1 = new Label();
            FM = new Label();
            Instrument = new Label();
            trackBarCutoff = new TrackBar();
            trackBarResonance = new TrackBar();
            trackBarEnvMod = new TrackBar();
            trackBarFilterDecay = new TrackBar();
            trackBarSubMix = new TrackBar();
            trackBarAmpRelease = new TrackBar();
            trackBarKickVol = new TrackBar();
            trackBarSnareHatVol = new TrackBar();
            trackBarChorusDepth = new TrackBar();
            trackBarMasterVol = new TrackBar();
            chkDrumsEnabled = new CheckBox();
            chkChorusEnabled = new CheckBox();

            ((System.ComponentModel.ISupportInitialize)trackBarBpm).BeginInit();
            grpSynth.SuspendLayout();
            grpSequencer.SuspendLayout();
            grpBackingFx.SuspendLayout();
            SuspendLayout();

            // 
            // waveformViewer (Left Half - Royal Blue Oscilloscope, ~10 waves)
            // 
            waveformViewer.Location = new Point(14, 10);
            waveformViewer.Name = "waveformViewer";
            waveformViewer.Size = new Size(325, 98);
            waveformViewer.TabIndex = 0;

            // 
            // spectrumViewer (Right Half - Continuous Copper/Amber Harmonic Spectrum)
            // 
            spectrumViewer.Location = new Point(348, 10);
            spectrumViewer.Name = "spectrumViewer";
            spectrumViewer.Size = new Size(325, 98);
            spectrumViewer.TabIndex = 1;

            // 
            // lblStatusBar (Dedicated live status / tooltip bar below Oscilloscope & Spectrum)
            // 
            lblStatusBar.BackColor = Color.FromArgb(18, 22, 30);
            lblStatusBar.BorderStyle = BorderStyle.FixedSingle;
            lblStatusBar.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            lblStatusBar.ForeColor = Color.FromArgb(255, 200, 95);
            lblStatusBar.Location = new Point(14, 112);
            lblStatusBar.Name = "lblStatusBar";
            lblStatusBar.Padding = new Padding(6, 0, 6, 0);
            lblStatusBar.Size = new Size(659, 22);
            lblStatusBar.TabIndex = 16;
            lblStatusBar.Text = "Ready — Hover or turn any knob for live parameter status (Right-click knob to Bypass).";
            lblStatusBar.TextAlign = ContentAlignment.MiddleLeft;

            // 
            // labelAppTitle
            // 
            labelAppTitle.AutoSize = true;
            labelAppTitle.Font = new Font("Segoe UI", 12.5F, FontStyle.Bold);
            labelAppTitle.ForeColor = Color.SteelBlue;
            labelAppTitle.Location = new Point(685, 8);
            labelAppTitle.Name = "labelAppTitle";
            labelAppTitle.Size = new Size(185, 23);
            labelAppTitle.TabIndex = 2;
            labelAppTitle.Text = "Acid Bass Groovebox";

            // 
            // labelWaveform
            // 
            labelWaveform.AutoSize = true;
            labelWaveform.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            labelWaveform.Location = new Point(685, 33);
            labelWaveform.Name = "labelWaveform";
            labelWaveform.Size = new Size(144, 13);
            labelWaveform.TabIndex = 3;
            labelWaveform.Text = "Waveform (Press X to cycle):";

            // 
            // comboBoxWaveType
            // 
            comboBoxWaveType.DropDownStyle = ComboBoxStyle.DropDownList;
            comboBoxWaveType.Font = new Font("Segoe UI", 8.5F);
            comboBoxWaveType.FormattingEnabled = true;
            comboBoxWaveType.Location = new Point(685, 50);
            comboBoxWaveType.Name = "comboBoxWaveType";
            comboBoxWaveType.Size = new Size(160, 21);
            comboBoxWaveType.TabIndex = 4;
            comboBoxWaveType.TabStop = false;
            comboBoxWaveType.SelectedIndexChanged += comboBoxWaveType_SelectedIndexChanged;
            comboBoxWaveType.KeyPress += comboBoxWaveType_KeyPress;

            // 
            // chkAntiAliasing
            // 
            chkAntiAliasing.AutoSize = true;
            chkAntiAliasing.Font = new Font("Segoe UI", 8.25F);
            chkAntiAliasing.Location = new Point(685, 78);
            chkAntiAliasing.Name = "chkAntiAliasing";
            chkAntiAliasing.Size = new Size(157, 17);
            chkAntiAliasing.TabIndex = 5;
            chkAntiAliasing.TabStop = false;
            chkAntiAliasing.Text = "Anti-Aliased (PolyBLEP)";
            chkAntiAliasing.UseVisualStyleBackColor = true;
            chkAntiAliasing.Checked = true;
            chkAntiAliasing.CheckedChanged += chkAntiAliasing_CheckedChanged;

            // 
            // labelOctave
            // 
            labelOctave.AutoSize = true;
            labelOctave.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            labelOctave.Location = new Point(860, 31);
            labelOctave.Name = "labelOctave";
            labelOctave.Size = new Size(66, 17);
            labelOctave.TabIndex = 6;
            labelOctave.Text = "Octave: 4";

            // 
            // btnOctaveDown
            // 
            btnOctaveDown.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnOctaveDown.Location = new Point(860, 49);
            btnOctaveDown.Name = "btnOctaveDown";
            btnOctaveDown.Size = new Size(30, 24);
            btnOctaveDown.TabIndex = 7;
            btnOctaveDown.TabStop = false;
            btnOctaveDown.Text = "-";
            btnOctaveDown.UseVisualStyleBackColor = true;
            btnOctaveDown.Click += btnOctaveDown_Click;

            // 
            // btnOctaveUp
            // 
            btnOctaveUp.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnOctaveUp.Location = new Point(894, 49);
            btnOctaveUp.Name = "btnOctaveUp";
            btnOctaveUp.Size = new Size(30, 24);
            btnOctaveUp.TabIndex = 8;
            btnOctaveUp.TabStop = false;
            btnOctaveUp.Text = "+";
            btnOctaveUp.UseVisualStyleBackColor = true;
            btnOctaveUp.Click += btnOctaveUp_Click;

            // 
            // Reset
            // 
            Reset.BackColor = Color.IndianRed;
            Reset.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            Reset.ForeColor = Color.White;
            Reset.Location = new Point(934, 49);
            Reset.Name = "Reset";
            Reset.Size = new Size(86, 24);
            Reset.TabIndex = 9;
            Reset.TabStop = false;
            Reset.Text = "Reset Audio";
            Reset.UseVisualStyleBackColor = false;
            Reset.Click += Reset_Click;
            // 
            // btnSettings
            // 
            btnSettings.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnSettings.Location = new Point(934, 20);
            btnSettings.Name = "btnSettings";
            btnSettings.Size = new Size(86, 24);
            btnSettings.TabStop = false;
            btnSettings.Text = "⚙ Settings";
            btnSettings.UseVisualStyleBackColor = true;
            btnSettings.Click += btnSettings_Click;

            // 
            // labelWaveTypeMode
            // 
            labelWaveTypeMode.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
            labelWaveTypeMode.ForeColor = Color.DimGray;
            labelWaveTypeMode.Location = new Point(860, 78);
            labelWaveTypeMode.Name = "labelWaveTypeMode";
            labelWaveTypeMode.Size = new Size(160, 39);
            labelWaveTypeMode.TabIndex = 10;
            labelWaveTypeMode.Text = "Mode: Pure Clean Saw Wave";

            // -------------------------------------------------------------
            // GROUP 1: SYNTH SOUND SHAPING (FIRST IN ROW: CUTOFF, END 2 ENV)
            // -------------------------------------------------------------
            grpSynth.Controls.Add(knobCutoff);
            grpSynth.Controls.Add(knobResonance);
            grpSynth.Controls.Add(knobEnvMod);
            grpSynth.Controls.Add(knobFilterDecay);
            grpSynth.Controls.Add(knobSub1Mix);
            grpSynth.Controls.Add(knobSub1Pitch);
            grpSynth.Controls.Add(knobSub2Mix);
            grpSynth.Controls.Add(knobSub2Pitch);
            grpSynth.Controls.Add(chkFilter24dB);
            grpSynth.Controls.Add(knobFilterAttack);
            grpSynth.Controls.Add(knobFilterSustain);
            grpSynth.Controls.Add(knobAmpAttack);
            grpSynth.Controls.Add(knobAmpDecay);
            grpSynth.Controls.Add(knobAmpSustain);
            grpSynth.Controls.Add(knobAmpRelease);
            grpSynth.Controls.Add(pnlEnvMeter);
            grpSynth.Controls.Add(lblSub1Wave);
            grpSynth.Controls.Add(cboSub1Wave);
            grpSynth.Controls.Add(lblSub2Wave);
            grpSynth.Controls.Add(cboSub2Wave);
            grpSynth.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            grpSynth.Location = new Point(14, 138);
            grpSynth.Name = "grpSynth";
            grpSynth.Size = new Size(325, 400);
            grpSynth.TabIndex = 11;
            grpSynth.TabStop = false;
            grpSynth.Text = "1. Sound Shaping (Right-Click Knob to Bypass)";

            // Row 1: Cutoff, Resonance, and the 2 Envelopes (Bipolar Env Depth, Env Decay)
            knobCutoff.Location = new Point(4, 20);
            knobCutoff.Size = new Size(76, 80);
            knobCutoff.Minimum = 40f;
            knobCutoff.Maximum = 5000f;
            knobCutoff.Value = 1200f;
            knobCutoff.DefaultValue = 1200f;
            knobCutoff.Title = "CUTOFF";
            knobCutoff.ValueFormat = "{0:F0} Hz";
            knobCutoff.ArcColor = Color.FromArgb(245, 145, 45);
            knobCutoff.Description = "Low-Pass Filter Cutoff: Removes high frequencies. Right-click to bypass filter.";
            knobCutoff.ValueChanged += knobCutoff_ValueChanged;
            knobCutoff.BypassChanged += knobCutoff_BypassChanged;
            knobCutoff.DescriptionHovered += OnKnobHovered;

            knobResonance.Location = new Point(84, 20);
            knobResonance.Size = new Size(76, 80);
            knobResonance.Minimum = 0.5f;
            knobResonance.Maximum = 14f;
            knobResonance.Value = 1.0f; // Clean flat resonance on start
            knobResonance.DefaultValue = 1.0f;
            knobResonance.Title = "RESONANCE";
            knobResonance.ValueFormat = "{0:F1} Q";
            knobResonance.ArcColor = Color.FromArgb(245, 145, 45);
            knobResonance.Description = "Resonance (Q): Boosts frequency peak at cutoff. Right-click to flatten.";
            knobResonance.ValueChanged += knobResonance_ValueChanged;
            knobResonance.BypassChanged += knobResonance_BypassChanged;
            knobResonance.DescriptionHovered += OnKnobHovered;

            knobEnvMod.Location = new Point(164, 20);
            knobEnvMod.Size = new Size(76, 80);
            knobEnvMod.Minimum = -6.5f;
            knobEnvMod.Maximum = 6.5f;
            knobEnvMod.Value = 0.0f; // 0 by default for pure clean saw
            knobEnvMod.DefaultValue = 0.0f;
            knobEnvMod.Title = "ENV DEPTH";
            knobEnvMod.ValueFormat = "{0:+0.0;-0.0;0.0} oct";
            knobEnvMod.ArcColor = Color.FromArgb(220, 130, 40);
            knobEnvMod.Description = "Bipolar Filter Env Depth (-6.5..+6.5 oct): Snaps filter open (+) or closed (-).";
            knobEnvMod.ValueChanged += knobEnvMod_ValueChanged;
            knobEnvMod.BypassChanged += knobEnvMod_BypassChanged;
            knobEnvMod.DescriptionHovered += OnKnobHovered;

            knobFilterDecay.Location = new Point(244, 20);
            knobFilterDecay.Size = new Size(76, 80);
            knobFilterDecay.Minimum = 0.02f;
            knobFilterDecay.Maximum = 1.20f;
            knobFilterDecay.Value = 0.22f;
            knobFilterDecay.DefaultValue = 0.22f;
            knobFilterDecay.Title = "FLT DECAY";
            knobFilterDecay.ValueFormat = "{0:F2} s";
            knobFilterDecay.ArcColor = Color.FromArgb(220, 130, 40);
            knobFilterDecay.Description = "Filter Envelope Decay: How fast filter closes down after key strike.";
            knobFilterDecay.ValueChanged += knobFilterDecay_ValueChanged;
            knobFilterDecay.DescriptionHovered += OnKnobHovered;

            // Row 2: 2 Sub-Mix Knobs + 2 Pitch Knobs (Snap semitones, Shift/Ctrl = between-step fine!)
            knobSub1Mix.Location = new Point(14, 102);
            knobSub1Mix.Size = new Size(70, 80);
            knobSub1Mix.Minimum = 0f;
            knobSub1Mix.Maximum = 100f;
            knobSub1Mix.Value = 0f; // 0% clean start
            knobSub1Mix.DefaultValue = 0f;
            knobSub1Mix.Title = "SUB1 MIX";
            knobSub1Mix.ValueFormat = "{0:F0}%";
            knobSub1Mix.ArcColor = Color.DodgerBlue;
            knobSub1Mix.Description = "Sub-Oscillator 1 Mix. Right-click to mute.";
            knobSub1Mix.ValueChanged += knobSub1Mix_ValueChanged;
            knobSub1Mix.BypassChanged += knobSub1Mix_BypassChanged;
            knobSub1Mix.DescriptionHovered += OnKnobHovered;

            knobSub1Pitch.Location = new Point(89, 102);
            knobSub1Pitch.Size = new Size(70, 80);
            knobSub1Pitch.Minimum = -24f;
            knobSub1Pitch.Maximum = 24f;
            knobSub1Pitch.Value = -12f; // Default: -1 octave
            knobSub1Pitch.DefaultValue = -12f;
            knobSub1Pitch.SnapToInteger = true;
            knobSub1Pitch.Title = "SUB1 PITCH";
            knobSub1Pitch.ValueFormat = "{0:+0;-0;0} st";
            knobSub1Pitch.ArcColor = Color.CornflowerBlue;
            knobSub1Pitch.Description = "Sub 1 Pitch (-24..+24 st). Hold Shift/Ctrl for between-step fine tuning.";
            knobSub1Pitch.ValueChanged += knobSub1Pitch_ValueChanged;
            knobSub1Pitch.DescriptionHovered += OnKnobHovered;

            knobSub2Mix.Location = new Point(164, 102);
            knobSub2Mix.Size = new Size(70, 80);
            knobSub2Mix.Minimum = 0f;
            knobSub2Mix.Maximum = 100f;
            knobSub2Mix.Value = 0f; // 0% clean start
            knobSub2Mix.DefaultValue = 0f;
            knobSub2Mix.Title = "SUB2 MIX";
            knobSub2Mix.ValueFormat = "{0:F0}%";
            knobSub2Mix.ArcColor = Color.DodgerBlue;
            knobSub2Mix.Description = "Sub-Oscillator 2 Mix. Right-click to mute.";
            knobSub2Mix.ValueChanged += knobSub2Mix_ValueChanged;
            knobSub2Mix.BypassChanged += knobSub2Mix_BypassChanged;
            knobSub2Mix.DescriptionHovered += OnKnobHovered;

            knobSub2Pitch.Location = new Point(239, 102);
            knobSub2Pitch.Size = new Size(70, 80);
            knobSub2Pitch.Minimum = -24f;
            knobSub2Pitch.Maximum = 24f;
            knobSub2Pitch.Value = -24f; // Default: -2 octaves
            knobSub2Pitch.DefaultValue = -24f;
            knobSub2Pitch.SnapToInteger = true;
            knobSub2Pitch.Title = "SUB2 PITCH";
            knobSub2Pitch.ValueFormat = "{0:+0;-0;0} st";
            knobSub2Pitch.ArcColor = Color.CornflowerBlue;
            knobSub2Pitch.Description = "Sub 2 Pitch (-24..+24 st). Hold Shift/Ctrl for between-step fine tuning.";
            knobSub2Pitch.ValueChanged += knobSub2Pitch_ValueChanged;
            knobSub2Pitch.DescriptionHovered += OnKnobHovered;

            // Row 3: Sub Waveform Selectors + 12dB/24dB Filter Slope Toggle
            lblSub1Wave.AutoSize = true;
            lblSub1Wave.Font = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            lblSub1Wave.ForeColor = Color.DarkSlateBlue;
            lblSub1Wave.Location = new Point(12, 184);
            lblSub1Wave.Name = "lblSub1Wave";
            lblSub1Wave.Size = new Size(65, 12);
            lblSub1Wave.Text = "Sub 1 Wave:";

            cboSub1Wave.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSub1Wave.Font = new Font("Segoe UI", 8F);
            cboSub1Wave.FormattingEnabled = true;
            cboSub1Wave.Location = new Point(12, 198);
            cboSub1Wave.Name = "cboSub1Wave";
            cboSub1Wave.Size = new Size(105, 21);
            cboSub1Wave.TabIndex = 8;
            cboSub1Wave.TabStop = false;
            cboSub1Wave.SelectedIndexChanged += cboSub1Wave_SelectedIndexChanged;

            lblSub2Wave.AutoSize = true;
            lblSub2Wave.Font = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            lblSub2Wave.ForeColor = Color.DarkSlateBlue;
            lblSub2Wave.Location = new Point(124, 184);
            lblSub2Wave.Name = "lblSub2Wave";
            lblSub2Wave.Size = new Size(65, 12);
            lblSub2Wave.Text = "Sub 2 Wave:";

            cboSub2Wave.DropDownStyle = ComboBoxStyle.DropDownList;
            cboSub2Wave.Font = new Font("Segoe UI", 8F);
            cboSub2Wave.FormattingEnabled = true;
            cboSub2Wave.Location = new Point(124, 198);
            cboSub2Wave.Name = "cboSub2Wave";
            cboSub2Wave.Size = new Size(105, 21);
            cboSub2Wave.TabIndex = 9;
            cboSub2Wave.TabStop = false;
            cboSub2Wave.SelectedIndexChanged += cboSub2Wave_SelectedIndexChanged;

            chkFilter24dB.AutoSize = true;
            chkFilter24dB.Checked = true;
            chkFilter24dB.CheckState = CheckState.Checked;
            chkFilter24dB.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            chkFilter24dB.ForeColor = Color.FromArgb(180, 90, 20);
            chkFilter24dB.Location = new Point(236, 200);
            chkFilter24dB.Name = "chkFilter24dB";
            chkFilter24dB.Size = new Size(80, 17);
            chkFilter24dB.TabIndex = 10;
            chkFilter24dB.TabStop = false;
            chkFilter24dB.Text = "24dB LPF";
            chkFilter24dB.UseVisualStyleBackColor = true;
            chkFilter24dB.CheckedChanged += chkFilter24dB_CheckedChanged;

            // Row 4: Full Filter & Amp Envelope Controls (FLT ATK, FLT SUS, AMP ATK, AMP DEC)
            knobFilterAttack.Location = new Point(14, 224);
            knobFilterAttack.Size = new Size(70, 80);
            knobFilterAttack.Minimum = 0.002f;
            knobFilterAttack.Maximum = 0.50f;
            knobFilterAttack.Value = 0.002f;
            knobFilterAttack.DefaultValue = 0.002f;
            knobFilterAttack.Title = "FLT ATK";
            knobFilterAttack.ValueFormat = "{0:F3} s";
            knobFilterAttack.ArcColor = Color.FromArgb(220, 130, 40);
            knobFilterAttack.Description = "Filter Envelope Attack: Time for filter to snap open on key press.";
            knobFilterAttack.ValueChanged += knobFilterAttack_ValueChanged;
            knobFilterAttack.DescriptionHovered += OnKnobHovered;

            knobFilterSustain.Location = new Point(89, 224);
            knobFilterSustain.Size = new Size(70, 80);
            knobFilterSustain.Minimum = 0f;
            knobFilterSustain.Maximum = 100f;
            knobFilterSustain.Value = 15f;
            knobFilterSustain.DefaultValue = 15f;
            knobFilterSustain.Title = "FLT SUS";
            knobFilterSustain.ValueFormat = "{0:F0}%";
            knobFilterSustain.ArcColor = Color.FromArgb(220, 130, 40);
            knobFilterSustain.Description = "Filter Envelope Sustain: Cutoff hold level while key is held.";
            knobFilterSustain.ValueChanged += knobFilterSustain_ValueChanged;
            knobFilterSustain.DescriptionHovered += OnKnobHovered;

            knobAmpAttack.Location = new Point(164, 224);
            knobAmpAttack.Size = new Size(70, 80);
            knobAmpAttack.Minimum = 0.002f;
            knobAmpAttack.Maximum = 0.80f;
            knobAmpAttack.Value = 0.002f;
            knobAmpAttack.DefaultValue = 0.002f;
            knobAmpAttack.Title = "AMP ATK";
            knobAmpAttack.ValueFormat = "{0:F3} s";
            knobAmpAttack.ArcColor = Color.SpringGreen;
            knobAmpAttack.Description = "Loudness Attack: Fade-in time when key is pressed (0.002s = snappy pluck).";
            knobAmpAttack.ValueChanged += knobAmpAttack_ValueChanged;
            knobAmpAttack.DescriptionHovered += OnKnobHovered;

            knobAmpDecay.Location = new Point(239, 224);
            knobAmpDecay.Size = new Size(70, 80);
            knobAmpDecay.Minimum = 0.02f;
            knobAmpDecay.Maximum = 1.50f;
            knobAmpDecay.Value = 0.35f;
            knobAmpDecay.DefaultValue = 0.35f;
            knobAmpDecay.Title = "AMP DEC";
            knobAmpDecay.ValueFormat = "{0:F2} s";
            knobAmpDecay.ArcColor = Color.SpringGreen;
            knobAmpDecay.Description = "Loudness Decay: Time to drop from peak to Amp Sustain level.";
            knobAmpDecay.ValueChanged += knobAmpDecay_ValueChanged;
            knobAmpDecay.DescriptionHovered += OnKnobHovered;

            // Row 5: Amp Sustain, Amp Release + Live Dual-Envelope Meter
            knobAmpSustain.Location = new Point(14, 308);
            knobAmpSustain.Size = new Size(70, 80);
            knobAmpSustain.Minimum = 0f;
            knobAmpSustain.Maximum = 100f;
            knobAmpSustain.Value = 45f;
            knobAmpSustain.DefaultValue = 45f;
            knobAmpSustain.Title = "AMP SUS";
            knobAmpSustain.ValueFormat = "{0:F0}%";
            knobAmpSustain.ArcColor = Color.SpringGreen;
            knobAmpSustain.Description = "Loudness Sustain: Hold level while key is held (0% = pluck, 50% = half, 100% = full).";
            knobAmpSustain.ValueChanged += knobAmpSustain_ValueChanged;
            knobAmpSustain.DescriptionHovered += OnKnobHovered;

            knobAmpRelease.Location = new Point(89, 308);
            knobAmpRelease.Size = new Size(70, 80);
            knobAmpRelease.Minimum = 0.02f;
            knobAmpRelease.Maximum = 0.80f;
            knobAmpRelease.Value = 0.12f;
            knobAmpRelease.DefaultValue = 0.12f;
            knobAmpRelease.Title = "AMP REL";
            knobAmpRelease.ValueFormat = "{0:F2} s";
            knobAmpRelease.ArcColor = Color.SpringGreen;
            knobAmpRelease.Description = "Loudness Release: Fade-out time after releasing key.";
            knobAmpRelease.ValueChanged += knobAmpRelease_ValueChanged;
            knobAmpRelease.DescriptionHovered += OnKnobHovered;

            pnlEnvMeter.BackColor = Color.FromArgb(16, 20, 28);
            pnlEnvMeter.BorderStyle = BorderStyle.FixedSingle;
            pnlEnvMeter.Location = new Point(166, 314);
            pnlEnvMeter.Name = "pnlEnvMeter";
            pnlEnvMeter.Size = new Size(146, 68);
            pnlEnvMeter.TabIndex = 11;
            pnlEnvMeter.Paint += pnlEnvMeter_Paint;

            // -------------------------------------------------------------
            // GROUP 2: STEP SEQUENCER & ARPEGGIATOR
            // -------------------------------------------------------------
            grpSequencer.Controls.Add(btnSeqPlayStop);
            grpSequencer.Controls.Add(lblBpm);
            grpSequencer.Controls.Add(trackBarBpm);
            grpSequencer.Controls.Add(rbPatternA);
            grpSequencer.Controls.Add(rbPatternB);
            grpSequencer.Controls.Add(lblTranspose);
            grpSequencer.Controls.Add(btnTransposeRoot);
            grpSequencer.Controls.Add(btnTransposeFourth);
            grpSequencer.Controls.Add(btnTransposeFifth);
            grpSequencer.Controls.Add(lblArpTitle);
            grpSequencer.Controls.Add(txtArpOffsets);
            grpSequencer.Controls.Add(btnApplyArp);
            grpSequencer.Controls.Add(btnModeBass);
            grpSequencer.Controls.Add(btnModeKick);
            grpSequencer.Controls.Add(btnModeSnare);
            grpSequencer.Controls.Add(btnModeHat);
            grpSequencer.Controls.Add(btnModeClap);
            grpSequencer.Controls.Add(btnDrumRecord);
            grpSequencer.Controls.Add(pnlStepIndicators);
            grpSequencer.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            grpSequencer.Location = new Point(348, 138);
            grpSequencer.Name = "grpSequencer";
            grpSequencer.Size = new Size(335, 400);
            grpSequencer.TabIndex = 12;
            grpSequencer.TabStop = false;
            grpSequencer.Text = "2. 16-Step Sequencer & Arp";

            // Play/Stop Button
            btnSeqPlayStop.BackColor = Color.ForestGreen;
            btnSeqPlayStop.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            btnSeqPlayStop.ForeColor = Color.White;
            btnSeqPlayStop.Location = new Point(14, 20);
            btnSeqPlayStop.Name = "btnSeqPlayStop";
            btnSeqPlayStop.Size = new Size(307, 30);
            btnSeqPlayStop.TabIndex = 0;
            btnSeqPlayStop.TabStop = false;
            btnSeqPlayStop.Text = "▶ START SEQUENCER";
            btnSeqPlayStop.UseVisualStyleBackColor = false;
            btnSeqPlayStop.Click += btnSeqPlayStop_Click;

            // BPM Slider
            lblBpm.AutoSize = true;
            lblBpm.Font = new Font("Segoe UI", 8.5F);
            lblBpm.Location = new Point(14, 54);
            lblBpm.Name = "lblBpm";
            lblBpm.Size = new Size(115, 15);
            lblBpm.Text = "Tempo: 125 BPM";

            trackBarBpm.AutoSize = false;
            trackBarBpm.Location = new Point(14, 70);
            trackBarBpm.Maximum = 175;
            trackBarBpm.Minimum = 70;
            trackBarBpm.Name = "trackBarBpm";
            trackBarBpm.Size = new Size(307, 30);
            trackBarBpm.TabIndex = 1;
            trackBarBpm.TabStop = false;
            trackBarBpm.TickFrequency = 10;
            trackBarBpm.Value = 125;
            trackBarBpm.Scroll += trackBarBpm_Scroll;
            trackBarBpm.ValueChanged += trackBarBpm_Scroll;

            // Pattern Selection
            rbPatternA.AutoSize = true;
            rbPatternA.Checked = true;
            rbPatternA.Font = new Font("Segoe UI", 8.5F);
            rbPatternA.Location = new Point(18, 105);
            rbPatternA.Name = "rbPatternA";
            rbPatternA.Size = new Size(155, 19);
            rbPatternA.TabIndex = 2;
            rbPatternA.TabStop = false;
            rbPatternA.Text = "Pattern A (Acid Drive)";
            rbPatternA.UseVisualStyleBackColor = true;
            rbPatternA.CheckedChanged += rbPattern_CheckedChanged;

            rbPatternB.AutoSize = true;
            rbPatternB.Font = new Font("Segoe UI", 8.5F);
            rbPatternB.Location = new Point(180, 105);
            rbPatternB.Name = "rbPatternB";
            rbPatternB.Size = new Size(140, 19);
            rbPatternB.TabIndex = 3;
            rbPatternB.TabStop = false;
            rbPatternB.Text = "Pattern B (Bounce)";
            rbPatternB.UseVisualStyleBackColor = true;
            rbPatternB.CheckedChanged += rbPattern_CheckedChanged;

            // Transposition Section (Root, 4th, 5th)
            lblTranspose.AutoSize = true;
            lblTranspose.Font = new Font("Segoe UI", 8F);
            lblTranspose.Location = new Point(14, 129);
            lblTranspose.Name = "lblTranspose";
            lblTranspose.Size = new Size(205, 13);
            lblTranspose.TabIndex = 4;
            lblTranspose.Text = "Real-Time Transposition (Root, 4th, 5th):";

            btnTransposeRoot.BackColor = Color.LightSkyBlue;
            btnTransposeRoot.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnTransposeRoot.Location = new Point(14, 145);
            btnTransposeRoot.Name = "btnTransposeRoot";
            btnTransposeRoot.Size = new Size(95, 26);
            btnTransposeRoot.TabIndex = 5;
            btnTransposeRoot.TabStop = false;
            btnTransposeRoot.Text = "Root (0st)";
            btnTransposeRoot.UseVisualStyleBackColor = false;
            btnTransposeRoot.Click += btnTransposeRoot_Click;

            btnTransposeFourth.BackColor = Color.WhiteSmoke;
            btnTransposeFourth.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnTransposeFourth.Location = new Point(120, 145);
            btnTransposeFourth.Name = "btnTransposeFourth";
            btnTransposeFourth.Size = new Size(95, 26);
            btnTransposeFourth.TabIndex = 6;
            btnTransposeFourth.TabStop = false;
            btnTransposeFourth.Text = "4th (+5st)";
            btnTransposeFourth.UseVisualStyleBackColor = false;
            btnTransposeFourth.Click += btnTransposeFourth_Click;

            btnTransposeFifth.BackColor = Color.WhiteSmoke;
            btnTransposeFifth.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnTransposeFifth.Location = new Point(226, 145);
            btnTransposeFifth.Name = "btnTransposeFifth";
            btnTransposeFifth.Size = new Size(95, 26);
            btnTransposeFifth.TabIndex = 7;
            btnTransposeFifth.TabStop = false;
            btnTransposeFifth.Text = "5th (+7st)";
            btnTransposeFifth.UseVisualStyleBackColor = false;
            btnTransposeFifth.Click += btnTransposeFifth_Click;

            // Arpeggiator / Custom Pitch Sequence Box
            lblArpTitle.AutoSize = true;
            lblArpTitle.Font = new Font("Segoe UI", 8F);
            lblArpTitle.Location = new Point(14, 177);
            lblArpTitle.Name = "lblArpTitle";
            lblArpTitle.Size = new Size(245, 13);
            lblArpTitle.TabIndex = 8;
            lblArpTitle.Text = "Custom Arp Range / Offsets (e.g. 0, 12, 2):";

            txtArpOffsets.Font = new Font("Consolas", 8.5F);
            txtArpOffsets.Location = new Point(14, 193);
            txtArpOffsets.Name = "txtArpOffsets";
            txtArpOffsets.Size = new Size(160, 21);
            txtArpOffsets.TabIndex = 9;
            txtArpOffsets.Text = "0, 12, 2";

            btnApplyArp.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnApplyArp.Location = new Point(180, 192);
            btnApplyArp.Name = "btnApplyArp";
            btnApplyArp.Size = new Size(141, 23);
            btnApplyArp.TabIndex = 10;
            btnApplyArp.TabStop = false;
            btnApplyArp.Text = "Arp / Copy to Steps";
            btnApplyArp.UseVisualStyleBackColor = true;
            btnApplyArp.Click += btnApplyArp_Click;

            // PO-32 Inspired Drum Step Recorder / Bass Step Mode Strip
            btnModeBass.BackColor = Color.FromArgb(40, 120, 200);
            btnModeBass.FlatStyle = FlatStyle.Flat;
            btnModeBass.Font = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            btnModeBass.ForeColor = Color.White;
            btnModeBass.Location = new Point(14, 222);
            btnModeBass.Name = "btnModeBass";
            btnModeBass.Size = new Size(44, 22);
            btnModeBass.TabStop = false;
            btnModeBass.Text = "BASS";
            btnModeBass.UseVisualStyleBackColor = false;
            btnModeBass.Click += btnStepMode_Click;

            btnModeKick.BackColor = Color.FromArgb(55, 60, 70);
            btnModeKick.FlatStyle = FlatStyle.Flat;
            btnModeKick.Font = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            btnModeKick.ForeColor = Color.White;
            btnModeKick.Location = new Point(60, 222);
            btnModeKick.Name = "btnModeKick";
            btnModeKick.Size = new Size(46, 22);
            btnModeKick.TabStop = false;
            btnModeKick.Text = "KICK";
            btnModeKick.UseVisualStyleBackColor = false;
            btnModeKick.Click += btnStepMode_Click;

            btnModeSnare.BackColor = Color.FromArgb(55, 60, 70);
            btnModeSnare.FlatStyle = FlatStyle.Flat;
            btnModeSnare.Font = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            btnModeSnare.ForeColor = Color.White;
            btnModeSnare.Location = new Point(108, 222);
            btnModeSnare.Name = "btnModeSnare";
            btnModeSnare.Size = new Size(50, 22);
            btnModeSnare.TabStop = false;
            btnModeSnare.Text = "SNARE";
            btnModeSnare.UseVisualStyleBackColor = false;
            btnModeSnare.Click += btnStepMode_Click;

            btnModeHat.BackColor = Color.FromArgb(55, 60, 70);
            btnModeHat.FlatStyle = FlatStyle.Flat;
            btnModeHat.Font = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            btnModeHat.ForeColor = Color.White;
            btnModeHat.Location = new Point(160, 222);
            btnModeHat.Name = "btnModeHat";
            btnModeHat.Size = new Size(42, 22);
            btnModeHat.TabStop = false;
            btnModeHat.Text = "HAT";
            btnModeHat.UseVisualStyleBackColor = false;
            btnModeHat.Click += btnStepMode_Click;

            btnModeClap.BackColor = Color.FromArgb(55, 60, 70);
            btnModeClap.FlatStyle = FlatStyle.Flat;
            btnModeClap.Font = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            btnModeClap.ForeColor = Color.White;
            btnModeClap.Location = new Point(204, 222);
            btnModeClap.Name = "btnModeClap";
            btnModeClap.Size = new Size(46, 22);
            btnModeClap.TabStop = false;
            btnModeClap.Text = "CLAP";
            btnModeClap.UseVisualStyleBackColor = false;
            btnModeClap.Click += btnStepMode_Click;

            btnDrumRecord.BackColor = Color.FromArgb(65, 45, 45);
            btnDrumRecord.FlatStyle = FlatStyle.Flat;
            btnDrumRecord.Font = new Font("Segoe UI", 7.25F, FontStyle.Bold);
            btnDrumRecord.ForeColor = Color.White;
            btnDrumRecord.Location = new Point(256, 222);
            btnDrumRecord.Name = "btnDrumRecord";
            btnDrumRecord.Size = new Size(65, 22);
            btnDrumRecord.TabStop = false;
            btnDrumRecord.Text = "● REC";
            btnDrumRecord.UseVisualStyleBackColor = false;
            btnDrumRecord.Click += btnDrumRecord_Click;

            pnlStepIndicators.BackColor = Color.FromArgb(20, 24, 28);
            pnlStepIndicators.BorderStyle = BorderStyle.FixedSingle;
            pnlStepIndicators.Location = new Point(14, 248);
            pnlStepIndicators.Name = "pnlStepIndicators";
            pnlStepIndicators.Size = new Size(307, 138);
            pnlStepIndicators.TabIndex = 11;

            // -------------------------------------------------------------
            // GROUP 3: BACKING DRUMS & MASTER FX
            // -------------------------------------------------------------
            grpBackingFx.Controls.Add(btnDrumsToggle);
            grpBackingFx.Controls.Add(lblDrumPattern);
            grpBackingFx.Controls.Add(cboDrumPattern);
            grpBackingFx.Controls.Add(knobDrumMasterVol);
            grpBackingFx.Controls.Add(knobKickVol);
            grpBackingFx.Controls.Add(knobSnareVol);
            grpBackingFx.Controls.Add(knobHatVol);
            grpBackingFx.Controls.Add(knobClapVol);
            grpBackingFx.Controls.Add(btnChorusToggle);
            grpBackingFx.Controls.Add(knobChorusDepth);
            grpBackingFx.Controls.Add(knobMasterVol);
            grpBackingFx.Controls.Add(btnChordsToggle);
            grpBackingFx.Controls.Add(cboChordProg);
            grpBackingFx.Controls.Add(lblChordVol);
            grpBackingFx.Controls.Add(trackBarChordVol);
            grpBackingFx.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            grpBackingFx.Location = new Point(692, 138);
            grpBackingFx.Name = "grpBackingFx";
            grpBackingFx.Size = new Size(325, 400);
            grpBackingFx.TabIndex = 13;
            grpBackingFx.TabStop = false;
            grpBackingFx.Text = "3. Backing Drums & Master FX";

            // Front Drum Toggle Button
            btnDrumsToggle.BackColor = Color.FromArgb(70, 75, 85);
            btnDrumsToggle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnDrumsToggle.ForeColor = Color.White;
            btnDrumsToggle.Location = new Point(12, 20);
            btnDrumsToggle.Name = "btnDrumsToggle";
            btnDrumsToggle.Size = new Size(301, 28);
            btnDrumsToggle.TabIndex = 0;
            btnDrumsToggle.TabStop = false;
            btnDrumsToggle.Text = "⚪ DRUM MACHINE: OFF (Click to Enable)";
            btnDrumsToggle.UseVisualStyleBackColor = false;
            btnDrumsToggle.Click += btnDrumsToggle_Click;

            // Drum Groove Pattern Selector
            lblDrumPattern.AutoSize = true;
            lblDrumPattern.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblDrumPattern.Location = new Point(12, 56);
            lblDrumPattern.Name = "lblDrumPattern";
            lblDrumPattern.Size = new Size(78, 13);
            lblDrumPattern.Text = "Drum Groove:";

            cboDrumPattern.DropDownStyle = ComboBoxStyle.DropDownList;
            cboDrumPattern.Font = new Font("Segoe UI", 8.25F);
            cboDrumPattern.FormattingEnabled = true;
            cboDrumPattern.Location = new Point(96, 52);
            cboDrumPattern.Name = "cboDrumPattern";
            cboDrumPattern.Size = new Size(217, 21);
            cboDrumPattern.TabIndex = 1;
            cboDrumPattern.TabStop = false;
            cboDrumPattern.SelectedIndexChanged += cboDrumPattern_SelectedIndexChanged;

            // 4 Drum Volume Knobs (Drum Master, Kick, Snare, Hi-Hat)
            knobDrumMasterVol.Location = new Point(12, 82);
            knobDrumMasterVol.Size = new Size(60, 82);
            knobDrumMasterVol.Minimum = 0f;
            knobDrumMasterVol.Maximum = 100f;
            knobDrumMasterVol.Value = 80f;
            knobDrumMasterVol.DefaultValue = 80f;
            knobDrumMasterVol.Title = "DRUM VOL";
            knobDrumMasterVol.ValueFormat = "{0:F0}%";
            knobDrumMasterVol.ArcColor = Color.DarkOrange;
            knobDrumMasterVol.Description = "Drum machine master volume. Right-click to mute all drums.";
            knobDrumMasterVol.ValueChanged += knobDrumMasterVol_ValueChanged;
            knobDrumMasterVol.BypassChanged += knobDrumMasterVol_ValueChanged;
            knobDrumMasterVol.DescriptionHovered += OnKnobHovered;

            knobKickVol.Location = new Point(72, 82);
            knobKickVol.Size = new Size(60, 82);
            knobKickVol.Minimum = 0f;
            knobKickVol.Maximum = 100f;
            knobKickVol.Value = 100f;
            knobKickVol.DefaultValue = 100f;
            knobKickVol.Title = "KICK";
            knobKickVol.ValueFormat = "{0:F0}%";
            knobKickVol.ArcColor = Color.FromArgb(240, 100, 50);
            knobKickVol.Description = "Kick drum volume. Right-click to mute kick.";
            knobKickVol.ValueChanged += knobKickVol_ValueChanged;
            knobKickVol.BypassChanged += knobKickVol_ValueChanged;
            knobKickVol.DescriptionHovered += OnKnobHovered;

            knobSnareVol.Location = new Point(132, 82);
            knobSnareVol.Size = new Size(60, 82);
            knobSnareVol.Minimum = 0f;
            knobSnareVol.Maximum = 100f;
            knobSnareVol.Value = 80f;
            knobSnareVol.DefaultValue = 80f;
            knobSnareVol.Title = "SNARE";
            knobSnareVol.ValueFormat = "{0:F0}%";
            knobSnareVol.ArcColor = Color.FromArgb(240, 100, 50);
            knobSnareVol.Description = "Snare drum volume. Right-click to mute snare.";
            knobSnareVol.ValueChanged += knobSnareVol_ValueChanged;
            knobSnareVol.BypassChanged += knobSnareVol_ValueChanged;
            knobSnareVol.DescriptionHovered += OnKnobHovered;

            knobHatVol.Location = new Point(192, 82);
            knobHatVol.Size = new Size(60, 82);
            knobHatVol.Minimum = 0f;
            knobHatVol.Maximum = 100f;
            knobHatVol.Value = 65f;
            knobHatVol.DefaultValue = 65f;
            knobHatVol.Title = "HI-HAT";
            knobHatVol.ValueFormat = "{0:F0}%";
            knobHatVol.ArcColor = Color.FromArgb(240, 100, 50);
            knobHatVol.Description = "Closed & open hi-hat volume. Right-click to mute hats.";
            knobHatVol.ValueChanged += knobHatVol_ValueChanged;
            knobHatVol.BypassChanged += knobHatVol_ValueChanged;
            knobHatVol.DescriptionHovered += OnKnobHovered;
            // 
            // knobClapVol
            // 
            knobClapVol.Location = new Point(252, 82);
            knobClapVol.Size = new Size(60, 82);
            knobClapVol.Minimum = 0f;
            knobClapVol.Maximum = 100f;
            knobClapVol.Value = 85f;
            knobClapVol.DefaultValue = 85f;
            knobClapVol.Title = "CLAP";
            knobClapVol.ValueFormat = "{0:F0}%";
            knobClapVol.ArcColor = Color.FromArgb(240, 100, 50);
            knobClapVol.Description = "Hand clap volume. Right-click to mute claps.";
            knobClapVol.ValueChanged += knobClapVol_ValueChanged;
            knobClapVol.BypassChanged += knobClapVol_ValueChanged;
            knobClapVol.DescriptionHovered += OnKnobHovered;

            // Front Chorus Toggle Button
            btnChorusToggle.BackColor = Color.FromArgb(70, 75, 85);
            btnChorusToggle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            btnChorusToggle.ForeColor = Color.White;
            btnChorusToggle.Location = new Point(12, 178);
            btnChorusToggle.Name = "btnChorusToggle";
            btnChorusToggle.Size = new Size(301, 28);
            btnChorusToggle.TabIndex = 3;
            btnChorusToggle.TabStop = false;
            btnChorusToggle.Text = "⚪ STEREO CHORUS: OFF (Click to Enable)";
            btnChorusToggle.UseVisualStyleBackColor = false;
            btnChorusToggle.Click += btnChorusToggle_Click;

            // Chorus & Master Volume Knobs
            knobChorusDepth.Location = new Point(46, 220);
            knobChorusDepth.Minimum = 0f;
            knobChorusDepth.Maximum = 100f;
            knobChorusDepth.Value = 50f;
            knobChorusDepth.DefaultValue = 50f;
            knobChorusDepth.Title = "CHORUS WET";
            knobChorusDepth.ValueFormat = "{0:F0}%";
            knobChorusDepth.ArcColor = Color.FromArgb(160, 100, 240);
            knobChorusDepth.Description = "Chorus wet mix. Right-click to bypass.";
            knobChorusDepth.ValueChanged += knobChorusDepth_ValueChanged;
            knobChorusDepth.BypassChanged += knobChorusDepth_ValueChanged;
            knobChorusDepth.DescriptionHovered += OnKnobHovered;

            knobMasterVol.Location = new Point(188, 220);
            knobMasterVol.Minimum = 0f;
            knobMasterVol.Maximum = 100f;
            knobMasterVol.Value = 100f;
            knobMasterVol.DefaultValue = 100f;
            knobMasterVol.Title = "MASTER VOL";
            knobMasterVol.ValueFormat = "{0:F0}%";
            knobMasterVol.ArcColor = Color.LimeGreen;
            knobMasterVol.Description = "Master groovebox output volume.";
            knobMasterVol.ValueChanged += knobMasterVol_ValueChanged;
            knobMasterVol.DescriptionHovered += OnKnobHovered;

            // Polyphonic Chord / Pad Layer (Bottom of Group 3)
            btnChordsToggle.BackColor = Color.FromArgb(70, 75, 85);
            btnChordsToggle.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            btnChordsToggle.ForeColor = Color.White;
            btnChordsToggle.Location = new Point(12, 314);
            btnChordsToggle.Name = "btnChordsToggle";
            btnChordsToggle.Size = new Size(142, 26);
            btnChordsToggle.TabStop = false;
            btnChordsToggle.Text = "⚪ CHORDS: OFF";
            btnChordsToggle.UseVisualStyleBackColor = false;
            btnChordsToggle.Click += btnChordsToggle_Click;

            cboChordProg.DropDownStyle = ComboBoxStyle.DropDownList;
            cboChordProg.Font = new Font("Segoe UI", 8.25F);
            cboChordProg.FormattingEnabled = true;
            cboChordProg.Location = new Point(160, 316);
            cboChordProg.Name = "cboChordProg";
            cboChordProg.Size = new Size(153, 21);
            cboChordProg.TabStop = false;
            cboChordProg.SelectedIndexChanged += cboChordProg_SelectedIndexChanged;

            lblChordVol.AutoSize = true;
            lblChordVol.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblChordVol.Location = new Point(12, 350);
            lblChordVol.Name = "lblChordVol";
            lblChordVol.Text = "Chord Vol: 45%";

            ((System.ComponentModel.ISupportInitialize)trackBarChordVol).BeginInit();
            trackBarChordVol.AutoSize = false;
            trackBarChordVol.Location = new Point(108, 346);
            trackBarChordVol.Maximum = 100;
            trackBarChordVol.Minimum = 0;
            trackBarChordVol.Name = "trackBarChordVol";
            trackBarChordVol.Size = new Size(205, 26);
            trackBarChordVol.TabStop = false;
            trackBarChordVol.TickFrequency = 20;
            trackBarChordVol.Value = 45;
            trackBarChordVol.Scroll += trackBarChordVol_Scroll;
            ((System.ComponentModel.ISupportInitialize)trackBarChordVol).EndInit();

            // -------------------------------------------------------------
            // ARRANGEMENT & PRESETS BAR
            // -------------------------------------------------------------
            pnlArrangePresets.BackColor = Color.FromArgb(232, 236, 242);
            pnlArrangePresets.BorderStyle = BorderStyle.FixedSingle;
            pnlArrangePresets.Location = new Point(14, 544);
            pnlArrangePresets.Name = "pnlArrangePresets";
            pnlArrangePresets.Size = new Size(1003, 34);
            pnlArrangePresets.Controls.Add(lblArrange);
            pnlArrangePresets.Controls.Add(cboArrangement);
            pnlArrangePresets.Controls.Add(lblPreset);
            pnlArrangePresets.Controls.Add(cboFactoryPreset);
            pnlArrangePresets.Controls.Add(btnSavePreset);
            pnlArrangePresets.Controls.Add(btnLoadPreset);
            pnlArrangePresets.Controls.Add(btnSaveState);
            pnlArrangePresets.Controls.Add(btnRestoreState);

            lblArrange.AutoSize = true;
            lblArrange.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblArrange.Location = new Point(10, 9);
            lblArrange.Text = "Arrangement:";

            cboArrangement.DropDownStyle = ComboBoxStyle.DropDownList;
            cboArrangement.Font = new Font("Segoe UI", 8.5F);
            cboArrangement.Location = new Point(98, 6);
            cboArrangement.Size = new Size(225, 21);
            cboArrangement.TabStop = false;
            cboArrangement.SelectedIndexChanged += cboArrangement_SelectedIndexChanged;

            lblPreset.AutoSize = true;
            lblPreset.Font = new Font("Segoe UI", 8.5F, FontStyle.Bold);
            lblPreset.Location = new Point(350, 9);
            lblPreset.Text = "Preset:";

            cboFactoryPreset.DropDownStyle = ComboBoxStyle.DropDownList;
            cboFactoryPreset.Font = new Font("Segoe UI", 8.5F);
            cboFactoryPreset.Location = new Point(400, 6);
            cboFactoryPreset.Size = new Size(210, 21);
            cboFactoryPreset.TabStop = false;
            cboFactoryPreset.SelectedIndexChanged += cboFactoryPreset_SelectedIndexChanged;

            btnSavePreset.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            btnSavePreset.Location = new Point(620, 5);
            btnSavePreset.Size = new Size(100, 24);
            btnSavePreset.TabStop = false;
            btnSavePreset.Text = "Save JSON...";
            btnSavePreset.UseVisualStyleBackColor = true;
            btnSavePreset.Click += btnSavePreset_Click;

            btnLoadPreset.Font = new Font("Segoe UI", 8.25F, FontStyle.Bold);
            btnLoadPreset.Location = new Point(724, 5);
            btnLoadPreset.Size = new Size(100, 24);
            btnLoadPreset.TabStop = false;
            btnLoadPreset.Text = "Load JSON...";
            btnLoadPreset.UseVisualStyleBackColor = true;
            btnLoadPreset.Click += btnLoadPreset_Click;

            btnSaveState.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnSaveState.Location = new Point(830, 5);
            btnSaveState.Name = "btnSaveState";
            btnSaveState.Size = new Size(84, 24);
            btnSaveState.TabStop = false;
            btnSaveState.Text = "Save State";
            btnSaveState.UseVisualStyleBackColor = true;
            btnSaveState.Click += btnSaveState_Click;

            btnRestoreState.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            btnRestoreState.Location = new Point(918, 5);
            btnRestoreState.Name = "btnRestoreState";
            btnRestoreState.Size = new Size(84, 24);
            btnRestoreState.TabStop = false;
            btnRestoreState.Text = "Restore State";
            btnRestoreState.UseVisualStyleBackColor = true;
            btnRestoreState.Click += btnRestoreState_Click;

            // -------------------------------------------------------------
            // FOOTER: NOTE HISTORY & PERFORMANCE TIPS
            // -------------------------------------------------------------
            textBoxHistory.BackColor = Color.FromArgb(245, 247, 250);
            textBoxHistory.Font = new Font("Consolas", 8.5F);
            textBoxHistory.Location = new Point(14, 584);
            textBoxHistory.Multiline = true;
            textBoxHistory.Name = "textBoxHistory";
            textBoxHistory.ReadOnly = true;
            textBoxHistory.ScrollBars = ScrollBars.Vertical;
            textBoxHistory.Size = new Size(325, 114);
            textBoxHistory.TabIndex = 14;
            textBoxHistory.TabStop = false;

            lblFooterInfo.BorderStyle = BorderStyle.FixedSingle;
            lblFooterInfo.Font = new Font("Segoe UI", 9F);
            lblFooterInfo.Location = new Point(348, 584);
            lblFooterInfo.Name = "lblFooterInfo";
            lblFooterInfo.Padding = new Padding(8);
            lblFooterInfo.Size = new Size(669, 114);
            lblFooterInfo.TabIndex = 15;
            lblFooterInfo.Text = "Keyboard: C, D, E, F, G, A, B | Sharps: Q, W, V, T, U | Octaves: [-] / [+] | Shift/Ctrl + Drag Knob = Fine Tuning\r\nPO-32 Drum Recorder: Select KICK / SNARE / HAT / CLAP to edit steps, or arm ● REC and press Space to punch live hits!\r\nTrack Building: Enable CHORDS + Arrangement Chain (A->B / 12-Bar), or load/save full Groovebox Presets above.";

            // Invisible legacy controls for backward compatibility
            btnSoundShapingToggle.Visible = false;
            chkSoundShaping.Visible = false;
            chkSubSquare.Visible = false;
            chkDrumsEnabled.Visible = false;
            chkChorusEnabled.Visible = false;
            trackBarCutoff.Visible = false;
            trackBarResonance.Visible = false;
            trackBarEnvMod.Visible = false;
            trackBarFilterDecay.Visible = false;
            trackBarSubMix.Visible = false;
            trackBarAmpRelease.Visible = false;
            trackBarKickVol.Visible = false;
            trackBarSnareHatVol.Visible = false;
            trackBarChorusDepth.Visible = false;
            trackBarMasterVol.Visible = false;
            ModulatorFrequencyTrackBar.Visible = false;
            modulationIndexTrackBar.Visible = false;
            comboBoxFmMultiplier.Visible = false;
            labelModulationIndex.Visible = false;
            labelFmMultiplier.Visible = false;
            label1.Visible = false;
            FM.Visible = false;
            Instrument.Visible = false;

            // KeyPlayerForm
            AutoScaleDimensions = new SizeF(7F, 15F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(1034, 710);
            Controls.Add(lblFooterInfo);
            Controls.Add(textBoxHistory);
            Controls.Add(pnlArrangePresets);
            Controls.Add(grpBackingFx);
            Controls.Add(grpSequencer);
            Controls.Add(grpSynth);
            Controls.Add(Reset);
            Controls.Add(btnSettings);
            Controls.Add(labelWaveTypeMode);
            Controls.Add(btnOctaveUp);
            Controls.Add(btnOctaveDown);
            Controls.Add(labelOctave);
            Controls.Add(chkAntiAliasing);
            Controls.Add(comboBoxWaveType);
            Controls.Add(labelWaveform);
            Controls.Add(labelAppTitle);
            Controls.Add(spectrumViewer);
            Controls.Add(waveformViewer);
            Controls.Add(lblStatusBar);
            Controls.Add(btnSoundShapingToggle);
            Controls.Add(chkSoundShaping);
            Controls.Add(chkSubSquare);
            Controls.Add(chkDrumsEnabled);
            Controls.Add(chkChorusEnabled);
            Controls.Add(trackBarCutoff);
            Controls.Add(trackBarResonance);
            Controls.Add(trackBarEnvMod);
            Controls.Add(trackBarFilterDecay);
            Controls.Add(trackBarSubMix);
            Controls.Add(trackBarAmpRelease);
            Controls.Add(trackBarKickVol);
            Controls.Add(trackBarSnareHatVol);
            Controls.Add(trackBarChorusDepth);
            Controls.Add(trackBarMasterVol);
            Controls.Add(ModulatorFrequencyTrackBar);
            Controls.Add(modulationIndexTrackBar);
            Controls.Add(comboBoxFmMultiplier);
            Controls.Add(labelModulationIndex);
            Controls.Add(labelFmMultiplier);
            Controls.Add(label1);
            Controls.Add(FM);
            Controls.Add(Instrument);
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Name = "KeyPlayerForm";
            StartPosition = FormStartPosition.CenterScreen;
            Text = "Acid Bass Groovebox";
            FormClosing += KeyPlayerForm_FormClosing;
            KeyDown += KeyPlayerForm_KeyDown;
            KeyUp += KeyPlayerForm_KeyUp;
            ((System.ComponentModel.ISupportInitialize)trackBarBpm).EndInit();
            grpSynth.ResumeLayout(false);
            grpSynth.PerformLayout();
            grpSequencer.ResumeLayout(false);
            grpSequencer.PerformLayout();
            grpBackingFx.ResumeLayout(false);
            ResumeLayout(false);
            PerformLayout();
        }

        private WaveformViewer waveformViewer;
        private SpectrumViewer spectrumViewer;
        private Label lblStatusBar;
        private Label labelAppTitle;
        private Label labelWaveform;
        private ComboBox comboBoxWaveType;
        private CheckBox chkAntiAliasing;
        private Label labelOctave;
        private Button btnOctaveDown;
        private Button btnOctaveUp;
        private Button Reset;
        private Label labelWaveTypeMode;

        private GroupBox grpSynth;
        private KnobControl knobCutoff;
        private KnobControl knobResonance;
        private KnobControl knobEnvMod;
        private KnobControl knobFilterDecay;
        private KnobControl knobSub1Mix;
        private KnobControl knobSub1Pitch;
        private KnobControl knobSub2Mix;
        private KnobControl knobSub2Pitch;
        private KnobControl knobFilterAttack;
        private KnobControl knobFilterSustain;
        private KnobControl knobAmpAttack;
        private KnobControl knobAmpDecay;
        private KnobControl knobAmpSustain;
        private KnobControl knobAmpRelease;
        private CheckBox chkFilter24dB;
        private DoubleBufferedPanel pnlEnvMeter;
        private Label lblSub1Wave;
        private ComboBox cboSub1Wave;
        private Label lblSub2Wave;
        private ComboBox cboSub2Wave;

        private GroupBox grpSequencer;
        private Button btnSeqPlayStop;
        private Label lblBpm;
        private TrackBar trackBarBpm;
        private RadioButton rbPatternA;
        private RadioButton rbPatternB;
        private Label lblTranspose;
        private Button btnTransposeRoot;
        private Button btnTransposeFourth;
        private Button btnTransposeFifth;
        private Label lblArpTitle;
        private TextBox txtArpOffsets;
        private Button btnApplyArp;
        private Label lblStepsHeader;
        private Button btnModeBass;
        private Button btnModeKick;
        private Button btnModeSnare;
        private Button btnModeHat;
        private Button btnModeClap;
        private Button btnDrumRecord;
        private Panel pnlStepIndicators;

        private GroupBox grpBackingFx;
        private Button btnDrumsToggle;
        private Label lblDrumPattern;
        private ComboBox cboDrumPattern;
        private KnobControl knobDrumMasterVol;
        private Button btnChorusToggle;
        private KnobControl knobKickVol;
        private KnobControl knobSnareVol;
        private KnobControl knobHatVol;
        private KnobControl knobClapVol;
        private KnobControl knobChorusDepth;
        private KnobControl knobMasterVol;
        private Button btnChordsToggle;
        private ComboBox cboChordProg;
        private Label lblChordVol;
        private TrackBar trackBarChordVol;

        private Panel pnlArrangePresets;
        private Label lblArrange;
        private ComboBox cboArrangement;
        private Label lblPreset;
        private ComboBox cboFactoryPreset;
        private Button btnSavePreset;
        private Button btnLoadPreset;
        private Button btnSaveState;
        private Button btnRestoreState;
        private Button btnSettings;

        private TextBox textBoxHistory;
        private Label lblFooterInfo;

        // Legacy compatibility
        private Button btnSoundShapingToggle;
        private CheckBox chkSoundShaping;
        private CheckBox chkSubSquare;
        private CheckBox chkDrumsEnabled;
        private CheckBox chkChorusEnabled;
        private TrackBar trackBarCutoff;
        private TrackBar trackBarResonance;
        private TrackBar trackBarEnvMod;
        private TrackBar trackBarFilterDecay;
        private TrackBar trackBarSubMix;
        private TrackBar trackBarAmpRelease;
        private TrackBar trackBarKickVol;
        private TrackBar trackBarSnareHatVol;
        private TrackBar trackBarChorusDepth;
        private TrackBar trackBarMasterVol;
        private TrackBar ModulatorFrequencyTrackBar;
        private TrackBar modulationIndexTrackBar;
        private ComboBox comboBoxFmMultiplier;
        private Label labelModulationIndex;
        private Label labelFmMultiplier;
        private Label label1;
        private Label FM;
        private Label Instrument;
    }
}
