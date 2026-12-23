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
        private Button btnHelp = null!;
        private readonly ToolTip keyTips = new() { InitialDelay = 300 };

        /// <summary>Help after the play line; the play line depends on the key layout (KeyPlayerForm.Keys.cs).</summary>
        private const string HelpTextRest = Core.UiText.KeysHelp;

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
            lblArrange.Font = new Font("Segoe UI", 8F, FontStyle.Bold);
            lblArrange.Location = new Point(14, 140);
            cboArrangement.Location = new Point(64, 136);
            cboArrangement.Size = new Size(257, 21);
            grpSequencer.Controls.Add(lblArrange);
            grpSequencer.Controls.Add(cboArrangement);
            // The rest of that bar was the preset row: Save / Open live in the top bar now (D22).
            Controls.Remove(pnlArrangePresets);
            pnlArrangePresets.Dispose();

            // --- 3. Track switch BASS | DRUMS; the row below shows the lanes or the drum pads ---
            btnModeBass.Location = new Point(14, 174);
            btnModeBass.Size = new Size(74, 22);
            btnModeBass.Text = "BASS";
            btnTrackDrums = new Button
            {
                Text = "DRUMS",
                Location = new Point(90, 174),
                Size = new Size(74, 22),
                FlatStyle = FlatStyle.Flat,
                Font = btnModeBass.Font,
                ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
                TabStop = false
            };
            btnTrackDrums.FlatAppearance.BorderSize = 0;
            btnTrackDrums.Click += (_, _) =>
            {
                isDrumStepMode = true;
                UpdateStepModeButtonColors();
                UpdateLaneButtonColors();
                UpdateAllStepButtons();
            };
            grpSequencer.Controls.Add(btnTrackDrums);
            var trackHint = new Label
            {
                Text = "track",
                AutoSize = true,
                Font = new Font("Segoe UI", 7.5F),
                ForeColor = Color.FromArgb(110, 120, 135),
                Location = new Point(170, 178)
            };
            grpSequencer.Controls.Add(trackHint);

            int x = 14;
            foreach (var (b, w) in new[] { (btnModeKick, 58), (btnModeSnare, 58), (btnModeHat, 58), (btnModeClap, 58), (btnDrumRecord, 63) })
            {
                b.Location = new Point(x, 200);
                b.Size = new Size(w, 22);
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
            grpAcid.Location = new Point(1026, 10);   // 10 … 202: BPM moved to the mixer (#63)
            grpAcid.Height = 192;
            // Closer rows leave room for the 1/16 | 1/8 button under the SWING value (D89).
            knobAccent.Top = knobSlide.Top = 16;
            knobDrive.Top = knobSwing.Top = 95;
            grpMic.Location = new Point(1026, 204);   // 204 … 520 (height set below)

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
                "Keys / MIDI volume: level of the notes you play live. The sequencer bass line (BASS) is not affected. Right-click = mute.",
                Point.Empty, canBypass: true);
            knobKeysVol.ValueChanged += knobKeysVol_Changed;
            knobKeysVol.BypassChanged += knobKeysVol_Changed;

            knobSeqVol.Title = "BASS";
            knobSeqVol.Description = "Bass line volume (sequencer and note loop). Right-click = mute.";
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

            btnHelp = new Button
            {
                Text = "? Keys and help",
                Location = new Point(760, 60),
                Size = new Size(140, 28),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = Color.FromArgb(70, 75, 85),
                TabStop = false
            };
            btnHelp.FlatAppearance.BorderSize = 0;
            btnHelp.Click += (_, _) => MessageBox.Show(this, HelpText, "Keys and help", MessageBoxButtons.OK, MessageBoxIcon.Information);
            grpMixer.Controls.Add(btnHelp);
            BuildKeyLayoutButton(grpMixer, new Point(760, 24), new Size(140, 28)); // above "? Keys and help", right of the knobs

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
                Description = "Room (reverb): more = a bigger space around the whole mix. Right-click: off." };
            knobRoom.ValueChanged += (_, _) => ApplyRoom();
            knobRoom.BypassChanged += (_, _) => ApplyRoom();
            grpBackingFx.Controls.Add(knobRoom);
            // D28 Natural drums: one amount knob next to ROOM (free FX-row slot).
            // 0 = today's sound; more = Feel, filters, 808 hat, stereo + room,
            // drum bus + kick sidechain. Right-click = off (back to today).
            knobNatural = new KnobControl { Location = new Point(164, 206), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = Core.StyleBarPanel.StyleNatural, DefaultValue = Core.StyleBarPanel.StyleNatural, Title = "NATURAL", // D66
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Drums, CanBypass = true,
                Description = "Natural drums: 0 = today's sound. More = human Feel timing, real filters, 808 hat, stereo + room, kick ducks the bass. Right-click: off." };
            knobNatural.ValueChanged += (_, _) => ApplyNatural();
            knobNatural.BypassChanged += (_, _) => ApplyNatural();
            grpBackingFx.Controls.Add(knobNatural);
            // Phase 2.2 noise lane (D29 type + amount): fourth FX knob, type
            // button under it. The FX row is now 4 knobs at 78 px pitch inside
            // the 325 px group; chord progression combo narrows to fit.
            knobNoise = new KnobControl { Location = new Point(242, 206), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = 0f, DefaultValue = 0f, Title = "NOISE",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Fx, CanBypass = true,
                Description = "Noise bed: rain, wind, air or metal under the loop. Plays with the transport, fades out on Stop. Right-click: off." };
            knobNoise.ValueChanged += (_, _) => ApplyNoise();
            knobNoise.BypassChanged += (_, _) => ApplyNoise();
            grpBackingFx.Controls.Add(knobNoise);
            btnNoiseType = new Button
            {
                Text = "Wind",
                Location = new Point(242, 288),
                Size = new Size(76, 20),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8F, FontStyle.Bold),
                ForeColor = Color.White,
                BackColor = UiColors.ButtonOff,
                TabStop = false
            };
            btnNoiseType.FlatAppearance.BorderSize = 0;
            btnNoiseType.Click += (_, _) => SetNoiseType((Core.NoiseType)(((int)noiseType + 1) % 4));
            grpBackingFx.Controls.Add(btnNoiseType);
            keyTips.SetToolTip(btnNoiseType, "Noise type: click cycles Rain / Wind / Air / Metal");
            foreach (Control c in grpBackingFx.Controls)
            {
                if (c is Label l && l.Text == "Chord progression:") { l.Text = "Chords:"; l.Location = new Point(10, 296); }
            }
            // D35: "Chords:" and the list share one line (left of the NOISE type button),
            // so the ECHO / METAL row fits below them under CHORUS WET and ROOM.
            cboChordProg.Location = new Point(64, 293);
            BuildJazzControls(); // narrows the list for the Pad / E-Piano button (D87)
            knobEcho = new KnobControl { Location = new Point(8, 316), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = 0f, DefaultValue = 0f, Title = "ECHO",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Fx, CanBypass = true,
                Description = "Echo: repeats in time with the tempo (the style sets the length, e.g. 3/16). More = louder and more repeats. Right-click: off." };
            knobEcho.ValueChanged += (_, _) => ApplyEcho();
            knobEcho.BypassChanged += (_, _) => ApplyEcho();
            grpBackingFx.Controls.Add(knobEcho);
            knobMetal = new KnobControl { Location = new Point(86, 316), Size = new Size(76, 80),
                Minimum = 0f, Maximum = 100f, Value = 0f, DefaultValue = 0f, Title = "METAL",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Fx, CanBypass = true,
                Description = "Metal: turns the bass into a ringing, bell-like metal tone (FM). 0 = normal bass. Right-click: off." };
            knobMetal.ValueChanged += (_, _) => ApplyMetal();
            knobMetal.BypassChanged += (_, _) => ApplyMetal();
            grpBackingFx.Controls.Add(knobMetal);
            // D84: vary the picked kit as a whole, in the two free slots of the row
            knobDrumTune = new KnobControl { Location = new Point(164, 316), Size = new Size(76, 80),
                Minimum = -12f, Maximum = 12f, Value = 0f, DefaultValue = 0f, Title = "TUNE", SnapToInteger = true,
                ValueFormat = "{0:+0;-0;0} st", ArcColor = UiColors.Drums,
                Description = "Tune: the whole drum kit deeper or higher, in semitones. 0 = the kit itself." };
            knobDrumDecay = new KnobControl { Location = new Point(242, 316), Size = new Size(76, 80),
                Minimum = 25f, Maximum = 175f, Value = 100f, DefaultValue = 100f, Title = "DECAY",
                ValueFormat = "{0:F0}%", ArcColor = UiColors.Drums,
                Description = "Decay: the whole drum kit short and dry, or long and ringing. 100 % = the kit itself." };
            foreach (var knob in new[] { knobDrumTune, knobDrumDecay })
            {
                knob.ValueChanged += (_, _) => ApplyDrumVariation();
                grpBackingFx.Controls.Add(knob);
            }

            // D69: the mic tile is full width (picture + big + small word), the rest moves down
            // into the free room below; the window size does not change.
            knobMicFeedback.Location = new Point(88, 68);
            chkMicFollow.Location = new Point(8, 166);
            chkMicMonitor.Location = new Point(8, 188);
            chkKaraoke.Location = new Point(86, 188); // D74: next to Monitor
            grpMic.Size = new Size(170, 316);
            btnMicExport.Location = new Point(8, 258); // monitor picker 210, voice picker 234 (D74, D75)
            grpMic.Height = 316; // 204 … 520: the room ACID gave up (#63), free for more mic loops (#55)

            // --- 6. Key hints ---
            keyTips.SetToolTip(btnLoop, "Note loop — key 1 (hold 1 s = clear)");
            keyTips.SetToolTip(btnLoopUndo, "Undo the last loop pass — Ctrl+Z");
            keyTips.SetToolTip(btnMic, "Mic loop — key 5, hold 1 s = clear. Red RECORDING = it records (also on top, until you press 5 again), amber Ready… = not recording yet, green Playing = not recording, grey Sing! = empty.");
            keyTips.SetToolTip(btnDrumRecord, "Drum record — key 3 (hold 1 s = clear the selected drum)");
            foreach (var b in new[] { btnModeKick, btnModeSnare, btnModeHat, btnModeClap })
                keyTips.SetToolTip(b, "Select this drum — key 2 plays it");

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
        private KnobControl knobDrumTune = null!, knobDrumDecay = null!;
        /// <summary>TUNE and DECAY to the drums (D84).</summary>
        private void ApplyDrumVariation()
        {
            if (synthEngine.Drums.Tune != knobDrumTune.Value) synthEngine.Drums.Tune = knobDrumTune.Value;
            if (synthEngine.Drums.Decay != knobDrumDecay.Value) synthEngine.Drums.Decay = knobDrumDecay.Value;
        }
        /// <summary>METAL knob to the bass voice (D36); bypassed = 0 = today's bass.</summary>
        private void ApplyMetal() => synthEngine.BassVoice.MetalAmount = knobMetal.IsBypassed ? 0f : knobMetal.Value / 100f;
        /// <summary>ECHO knob to the engine (D35); bypassed = 0 = no echo.</summary>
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
                    k.Description = k.Title + ": drag or wheel to change. Right-click: off/on.";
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
