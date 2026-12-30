namespace audiosynth
{
    /// <summary>
    /// v0.3 layout: mixer row with every volume, BASS / HIGH / DRUMS track switch above the steps,
    /// chain (arrangement) inside the sequencer, help behind a "?" button, one color per sound source.
    /// Runs after the designer, ACID and loop controls are built, before the settings are applied.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private GroupBox grpMixer = null!;
        private KnobControl knobKeysVol = null!;
        private Button btnTrackDrums = null!;
        private readonly ToolTip keyTips = new() { InitialDelay = 300 };

        private void BuildLayout()
        {
            // 634 + 58 style bar + title fits 752 (#26); the preset row is gone (D22), the mixer moved up 30 px.
            ClientSize = new Size(Math.Min(1210, Screen.PrimaryScreen!.WorkingArea.Width), Math.Min(634, Screen.PrimaryScreen.WorkingArea.Height)); AutoScroll = true;
            // --- 1. Clutter out: key log, footer help, arp range, mode label ---
            textBoxHistory.Visible = false;
            lblFooterInfo.Visible = false;
            labelWaveTypeMode.Visible = false;
            lblArpTitle.Visible = false;
            txtArpOffsets.Visible = false;
            btnApplyArp.Visible = false;

            // --- 2. Chain (arrangement) moves into the sequencer, where the arp range was ---
            pnlArrangePresets.Controls.Remove(lblArrange);
            pnlArrangePresets.Controls.Remove(cboArrangement);
            lblArrange.Text = "Chain:";
            lblArrange.Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold);
            lblArrange.Location = new Point(14, 140);
            cboArrangement.Location = new Point(64, 136);
            cboArrangement.Size = new Size(257, 21);
            grpSequencer.Controls.Add(lblArrange);
            grpSequencer.Controls.Add(cboArrangement);
            BuildCopyPatternButtons(); // narrows the list
            // The rest of that bar was the preset row: Save / Open live in the top bar now (D22).
            Controls.Remove(pnlArrangePresets);
            pnlArrangePresets.Dispose();

            // --- 3. Track switch BASS | DRUMS; the row below shows the lanes or the drum pads ---
            btnModeBass.Location = new Point(14, 171);
            btnModeBass.Size = new Size(74, 24);
            btnModeBass.Text = "BASS";
            btnTrackDrums = new Button
            {
                Text = "DRUMS",
                Location = new Point(90, 171),
                Size = new Size(74, 24),
                FlatStyle = FlatStyle.Flat,
                Font = btnModeBass.Font,
                ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
                TabStop = false
            };
            btnTrackDrums.FlatAppearance.BorderSize = 0;
            HoldToReset(btnTrackDrums, ShowDrumTrack, ResetDrumTrack); // D93
            keyTips.SetToolTip(btnTrackDrums, Core.StepReset.DrumsTip);
            grpSequencer.Controls.Add(btnTrackDrums);
            var trackHint = new Label
            {
                Text = "track",
                AutoSize = true,
                Font = new Font("Segoe UI", UiFonts.Small),
                ForeColor = Color.FromArgb(110, 120, 135),
                Location = new Point(170, 176)
            };
            grpSequencer.Controls.Add(trackHint);

            int x = 14;
            foreach (var (b, w) in new[] { (btnModeKick, 58), (btnModeSnare, 58), (btnModeHat, 58), (btnModeClap, 58), (btnDrumRecord, 63) })
            {
                b.Location = new Point(x, 198);
                b.Size = new Size(w, 24);
                x += w + 2;
            }
            btnModeHat.Text = "HAT";

            // --- 4. Mixer row at the bottom (josy 2026-12-19, replaces the column of #26:
            // ACID and MIC LOOP covered it). Visualizers get 28 px flatter, the three
            // columns and the preset bar move up, ACID + MIC start at the top right.
            const int up = 28;
            waveformViewer.Height -= up;
            spectrumViewer.Height -= up;
            foreach (var c in new Control[] { lblStatusBar, grpSynth, grpSequencer, grpBackingFx })
                c.Top -= up;
            grpAcid.Location = new Point(1026, 10);   // 10 … 209: BPM moved to the mixer (#63), 24 px for the swing button (#183)
            grpAcid.Height = 199;
            // Closer rows leave room for the 1/16 | 1/8 button under the SWING value (D89).
            knobAccent.Top = knobSlide.Top = 16;
            knobDrive.Top = knobSwing.Top = 95;
            grpMic.Location = new Point(1026, 210);   // 210 … 523 (height set below)

            grpMixer = new GroupBox
            {
                Text = "MIXER",
                Location = new Point(14, 526), // right under MIC LOOP (ends at 520)
                Size = new Size(1182, 104),
                ForeColor = grpSynth.ForeColor,
                Font = grpSynth.Font
            };
            Controls.Add(grpMixer);

            knobKeysVol = MakeKnob(grpMixer, "KEYS/MIDI", 0f, 100f, 100f, "{0:F0}%", UiColors.Keys,
                Core.UiText.KeysMidiVolumeLevel,
                Point.Empty, canBypass: true);
            knobKeysVol.ValueChanged += knobKeysVol_Changed;
            knobKeysVol.BypassChanged += knobKeysVol_Changed;

            knobSeqVol.Title = "BASS";
            knobSeqVol.Description = Core.UiText.BassVolume;
            knobDrumMasterVol.Title = "DRUMS";
            knobChordVol.Title = "CHORDS";
            knobMicVol.Title = "MIC LOOP";
            knobMasterVol.Title = "MASTER";

            // #63 (josy 2026-12-19): BPM sits in the mixer row, right next to MASTER
            var strip = new[] { knobSeqVol, knobKeysVol, knobDrumMasterVol, knobChordVol, knobMicVol, knobBpm, knobMasterVol };
            for (int i = 0; i < strip.Length; i++)
            {
                var k = strip[i];
                k.Parent?.Controls.Remove(k);
                k.Size = new Size(76, 80);
                k.Location = new Point(12 + i * 96, 18);
                grpMixer.Controls.Add(k);
            }

            BuildKeyLayoutButton(grpMixer, new Point(760, 24), new Size(140, 28)); // right of the knobs

            // D126: crunch for the whole kit; box 3 is full, so it sits right of the Keys button
            knobDrumDrive = MakeKnob(grpMixer, "DRUM DRIVE", 0f, 100f, 0f, "{0:F0}%", UiColors.Drums,
                Core.UiText.DriveWholeDrumKit, new Point(916, 18), canBypass: true);
            knobDrumDrive.ValueChanged += (_, _) => ApplyDrumDrive();
            knobDrumDrive.BypassChanged += (_, _) => ApplyDrumDrive();

            // D128: right of DRUM DRIVE
            btnLoud = MakeLoudButton(grpMixer, new Rectangle(1012, 32, 150, 48), UiFonts.Title);
            btnLoud.Text = "LOUD  4";
            synthEngine.Groovebox.Loud.Changed += LoudChanged;

            // --- 5. The columns without their volume knobs ---
            int dx = 12;
            foreach (var k in new[] { knobKickVol, knobSnareVol, knobHatVol, knobClapVol })
            {
                k.Location = new Point(dx, 52);
                dx += 76;
            }
            // FX section 34 px lower: room for the drum KIT row (D21) under the drum knobs.
            foreach (Control c in grpBackingFx.Controls)
                if (c.Top >= 146) c.Top += 34;
            knobChorusDepth.Location = new Point(8, 206);
            // D29 reverb, named ROOM (josy 2026-12-19): next to CHORUS WET, chord progression one row lower
            knobRoom = new KnobControl { Location = new Point(86, 206), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = 0f, DefaultValue = 0f, Title = "ROOM",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Fx, CanBypass = true,
                Description = Core.UiText.RoomReverbMoreBigger };
            knobRoom.ValueChanged += (_, _) => ApplyRoom();
            knobRoom.BypassChanged += (_, _) => ApplyRoom();
            grpBackingFx.Controls.Add(knobRoom);
            // D28 Natural drums: one amount knob next to ROOM (free FX-row slot).
            // 0 = today's sound; more = Feel, filters, 808 hat, stereo + room,
            // drum bus + kick sidechain. Right-click = off (back to today).
            knobNatural = new KnobControl { Location = new Point(164, 206), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = Core.StyleBarPanel.StyleNatural, DefaultValue = Core.StyleBarPanel.StyleNatural, Title = "NATURAL", // D66
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Drums, CanBypass = true,
                Description = Core.UiText.NaturalDrums };
            knobNatural.ValueChanged += (_, _) => ApplyNatural();
            knobNatural.BypassChanged += (_, _) => ApplyNatural();
            grpBackingFx.Controls.Add(knobNatural);
            // Phase 2.2 noise lane (D29 type + amount): fourth FX knob, type
            // button under it. The FX row is now 4 knobs at 78 px pitch inside
            // the 325 px group; chord progression combo narrows to fit.
            knobNoise = new KnobControl { Location = new Point(242, 206), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = 0f, DefaultValue = 0f, Title = "NOISE",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Fx, CanBypass = true,
                Description = Core.UiText.NoiseBedRainWind };
            knobNoise.ValueChanged += (_, _) => ApplyNoise();
            knobNoise.BypassChanged += (_, _) => ApplyNoise();
            grpBackingFx.Controls.Add(knobNoise);
            btnNoiseType = new Button
            {
                Text = "Wind",
                Location = new Point(242, 288),
                Size = new Size(76, 24),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", UiFonts.Small, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
                TabStop = false
            };
            btnNoiseType.FlatAppearance.BorderSize = 0;
            btnNoiseType.Click += (_, _) => SetNoiseType((Core.NoiseType)(((int)noiseType + 1) % 4));
            grpBackingFx.Controls.Add(btnNoiseType);
            keyTips.SetToolTip(btnNoiseType, Core.UiText.NoiseTypeClickCycles);
            foreach (Control c in grpBackingFx.Controls)
            {
                if (c is Label l && l.Text == Core.UiText.ChordProgression) { l.Text = "Chords:"; l.Location = new Point(10, 291); }
            }
            // D35: "Chords:" and the list share one line (left of the NOISE type button),
            // so the ECHO / METAL row fits below them under CHORUS WET and ROOM.
            cboChordProg.Location = new Point(64, 288);
            BuildJazzControls(); // narrows the list for the Pad / E-Piano button (D87)
            knobEcho = new KnobControl { Location = new Point(8, 316), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = 0f, DefaultValue = 0f, Title = "ECHO",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Fx, CanBypass = true,
                Description = Core.UiText.EchoRepeatsTimeWith };
            knobEcho.ValueChanged += (_, _) => ApplyEcho();
            knobEcho.BypassChanged += (_, _) => ApplyEcho();
            grpBackingFx.Controls.Add(knobEcho);
            knobMetal = new KnobControl { Location = new Point(86, 316), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = 0f, DefaultValue = 0f, Title = "METAL",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Fx, CanBypass = true,
                Description = Core.UiText.MetalTurnsBassInto };
            knobMetal.ValueChanged += (_, _) => ApplyMetal();
            knobMetal.BypassChanged += (_, _) => ApplyMetal();
            grpBackingFx.Controls.Add(knobMetal);
            // WOBBLE (D130): the LFO on CUTOFF sits in box 1, the envelope bars get smaller for it
            knobWobble = new KnobControl { Location = new Point(164, 308), Size = new Size(70, 80),
                Minimum = 0f, Maximum = 100f, Value = 0f, DefaultValue = 0f, Title = "WOBBLE",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Bass, CanBypass = true,
                Description = Core.UiText.WobbleMovesCutoff };
            knobWobble.ValueChanged += (_, _) => ApplyWobble();
            knobWobble.BypassChanged += (_, _) => ApplyWobble();
            grpSynth.Controls.Add(knobWobble);
            btnWobbleRate = SmallButton(new Point(239, 314), new Size(72, 24));
            btnWobbleRate.Click += (_, _) => SetWobbleRate((synthEngine.BassVoice.WobbleRate + 1) % 3);
            grpSynth.Controls.Add(btnWobbleRate);
            keyTips.SetToolTip(btnWobbleRate, Core.UiText.WobbleSpeedTip);
            SetWobbleRate(synthEngine.BassVoice.WobbleRate);
            pnlEnvMeter.Bounds = new Rectangle(239, 344, 72, 38);
            keyTips.SetToolTip(pnlEnvMeter, Core.UiText.LiveEnvelopes);

            // D84: vary the picked kit as a whole, in the two free slots of the row
            knobDrumTune = new KnobControl { Location = new Point(164, 316), Size = new Size(76, 80),
                Minimum = -12f, Maximum = 12f, Value = 0f, DefaultValue = 0f, Title = "TUNE", SnapToInteger = true,
                ValueFormat = "{0:+0;-0;0} st", ArcColor = UiColors.Drums,
                Description = Core.UiText.TuneWholeDrumKit };
            knobDrumDecay = new KnobControl { Location = new Point(242, 316), Size = new Size(76, 80),
                Minimum = 25f, Maximum = 175f, Value = 100f, DefaultValue = 100f, Title = "DECAY",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Drums,
                Description = Core.UiText.DecayWholeDrumKit };
            foreach (var knob in new[] { knobDrumTune, knobDrumDecay })
            {
                knob.ValueChanged += (_, _) => ApplyDrumVariation();
                grpBackingFx.Controls.Add(knob);
            }

            // D69: the mic tile is full width (picture + big + small word), the rest moves down
            // into the free room below; the window size does not change.
            knobMicFeedback.Location = new Point(88, 68);
            chkMicFollow.Location = new Point(8, 162);
            chkMicMonitor.Location = new Point(8, 185);
            chkKaraoke.Location = new Point(86, 185); // D74: next to Monitor
            grpMic.Size = new Size(170, 313);
            btnMicExport.Location = new Point(8, 260); // monitor picker 210, voice picker 235 (D74, D75)
            grpMic.Height = 313; // 210 … 523: the room ACID gave up (#63), free for more mic loops (#55)

            // --- 6. Key hints ---
            keyTips.SetToolTip(btnLoop, Core.UiText.NoteLoopKey1);
            keyTips.SetToolTip(btnLoopUndo, Core.UiText.UndoLastLoopPass);
            keyTips.SetToolTip(btnMic, Core.UiText.MicLoopKey5);
            keyTips.SetToolTip(btnDrumRecord, Core.UiText.DrumRecordKey3);
            foreach (var b in new[] { btnModeKick, btnModeSnare, btnModeHat, btnModeClap })
                keyTips.SetToolTip(b, Core.UiText.SelectDrumKey2);

            // --- 7. One color per sound source ---
            foreach (var k in new[]
            {
                knobCutoff, knobResonance, knobEnvMod, knobFilterDecay, knobSub1Mix, knobSub1Pitch, knobSub2Mix, knobSub2Pitch,
                knobFilterAttack, knobFilterSustain, knobAmpAttack, knobAmpDecay, knobAmpSustain, knobAmpRelease, knobSeqVol
            }) k.ArcColor = UiColors.Bass;
            foreach (var k in new[] { knobAccent, knobSlide, knobDrive, knobSwing }) k.ArcColor = UiColors.Acid;
            foreach (var k in new[] { knobDrumMasterVol, knobKickVol, knobSnareVol, knobHatVol, knobClapVol }) k.ArcColor = UiColors.Drums;
            knobChordVol.ArcColor = UiColors.Keys;
            knobChorusDepth.ArcColor = UiColors.Fx;
            foreach (var k in new[] { knobMicGain, knobMicVol, knobMicFeedback }) k.ArcColor = UiColors.Mic;
            knobBpm.ArcColor = UiColors.Global;
            knobMasterVol.ArcColor = UiColors.Global;
            EnsureDescriptionsAndTooltips(this);
        }

        private KnobControl knobRoom = null!;
        private KnobControl knobNatural = null!;
        private KnobControl knobNoise = null!;
        private Button btnNoiseType = null!;
        private Core.NoiseType noiseType = Core.NoiseType.Wind;
        private double noiseFilterHz = 1100;
        private double noiseMovement = 50;   // percent, recipe movement x100
        private double noiseVolumeDb = -26;

        /// <summary>ROOM knob to the engine; bypassed = no reverb.</summary>
        private KnobControl knobEcho = null!;
        private KnobControl knobMetal = null!;
        private KnobControl knobWobble = null!;
        private Button btnWobbleRate = null!;
        private KnobControl knobDrumTune = null!, knobDrumDecay = null!;
        /// <summary>TUNE and DECAY to the drums (D84).</summary>
        private void ApplyDrumVariation()
        {
            if (synthEngine.Drums.Tune != knobDrumTune.Value) synthEngine.Drums.Tune = knobDrumTune.Value;
            if (synthEngine.Drums.Decay != knobDrumDecay.Value) synthEngine.Drums.Decay = knobDrumDecay.Value;
        }
        private KnobControl knobDrumDrive = null!;
        /// <summary>DRUM DRIVE to the drums (D126); bypassed = 0 = the kit without crunch.</summary>
        private void ApplyDrumDrive() => synthEngine.Drums.Drive = knobDrumDrive.IsBypassed ? 0 : knobDrumDrive.Value;
        /// <summary>METAL knob to the bass voice (D36); bypassed = 0 = today's bass.</summary>
        private void ApplyMetal() => synthEngine.BassVoice.MetalAmount = knobMetal.IsBypassed ? 0f : knobMetal.Value / 100f;
        /// <summary>ECHO knob to the engine (D35); bypassed = 0 = no echo.</summary>
        private void ApplyWobble() => synthEngine.BassVoice.WobbleAmount = knobWobble.IsBypassed ? 0f : knobWobble.Value / 100f;

        private void SetWobbleRate(int rate)
        {
            rate = Math.Clamp(rate, 0, 2);
            synthEngine.BassVoice.WobbleRate = rate;
            if (btnWobbleRate == null) return;
            btnWobbleRate.Text = Core.UiText.WobbleSpeed(rate);
            LearnControlChanged(run => run.Moved(Core.DefaultParameters.BassWobbleRate, rate));
        }

        private void ApplyEcho() => synthEngine.EchoAmount = knobEcho.IsBypassed ? 0 : knobEcho.Value;

        private void ApplyRoom() => synthEngine.ReverbAmount = knobRoom.IsBypassed ? 0 : knobRoom.Value;

        /// <summary>NATURAL knob to the drums (D28); bypassed = 0 = today's sound.</summary>
        private void ApplyNatural() => synthEngine.Drums.NaturalAmount = knobNatural.IsBypassed ? 0 : knobNatural.Value;

        /// <summary>NOISE knob + type button to the engine (D29); bypassed = exact silence.</summary>
        private void ApplyNoise()
        {
            var noise = synthEngine.Noise;
            noise.AmountPercent = knobNoise.IsBypassed ? 0 : knobNoise.Value;
            noise.Type = noiseType;
            noise.FilterHz = noiseFilterHz;
            noise.Movement = noiseMovement / 100.0;
            noise.VolumeDb = noiseVolumeDb;
            if (btnNoiseType != null)
                btnNoiseType.Text = noiseType switch
                {
                    Core.NoiseType.Rain => "Rain",
                    Core.NoiseType.Air => "Air",
                    Core.NoiseType.Metal => "Metal",
                    _ => "Wind",
                };
        }

        private void SetNoiseType(Core.NoiseType type)
        {
            noiseType = type;
            ApplyNoise();
        }

        private void EnsureDescriptionsAndTooltips(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is KnobControl k && string.IsNullOrWhiteSpace(k.Description))
                    k.Description = k.Title + Core.UiText.DragOrWheelChange;
                if ((c is Button || c is ComboBox || c is CheckBox) && string.IsNullOrWhiteSpace(keyTips.GetToolTip(c)))
                    keyTips.SetToolTip(c, string.IsNullOrWhiteSpace(c.Text) ? c.Name : c.Text);
                EnsureDescriptionsAndTooltips(c);
            }
        }
        private void knobKeysVol_Changed(object? sender, EventArgs e)
        {
            synthEngine.BassVoice.KeysVolume = knobKeysVol.IsBypassed ? 0f : knobKeysVol.Value / 100f;
        }

        /// <summary>Lane row (BASS) or drum pad row (DRUMS) under the track switch.</summary>
        private void ShowTrackRow()
        {
            bool drums = isDrumStepMode;
            foreach (var b in laneButtons) if (b != null) b.Visible = !drums;
            foreach (var b in new[] { btnModeKick, btnModeSnare, btnModeHat, btnModeClap, btnDrumRecord }) b.Visible = drums;
            if (btnTrackDrums != null) btnTrackDrums.BackColor = drums ? UiColors.Drums : UiColors.ButtonOff;
            ShowHighTrackState();
        }
    }
}
