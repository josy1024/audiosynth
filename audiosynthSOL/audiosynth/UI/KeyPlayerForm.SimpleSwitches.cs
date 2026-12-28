using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// SIMPLE hand-test feedback (josy 2026-12-20): the Music and Drums switches (D60) and a style
    /// that turns its parts back on (D58). Both work through the knobs' on/off (right-click), so
    /// ADVANCED shows the same state.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private Button? btnSimpleMusic, btnSimpleDrums, btnSimpleKaraoke, btnSimpleVoice;

        /// <summary>The Chords on/off before Music went off, so Music on brings back what was there.</summary>
        private bool? chordsOnBeforeMusicOff;

        private void BuildSimpleSwitches()
        {
            btnSimpleMusic = SimpleSwitch(true, SimplePanel.MusicSlot, SimplePictures.Note(UiScaler.Px(40)), ToggleSimpleMusic);
            btnSimpleDrums = SimpleSwitch(false, SimplePanel.DrumsSlot, SimplePictures.Kit("drum", UiScaler.Px(40)), ToggleSimpleDrums);
            BuildSimpleKaraoke();
            BuildSimpleVoice();
            RefreshSimpleSwitches();
        }

        private Button SimpleSwitch(bool music, int slot, Image picture, Action click)
        {
            var rect = SimplePanel.TrackRowSlot(slot);
            var b = new Button
            {
                Text = SimplePanel.SwitchText(music), Image = picture,
                TextImageRelation = TextImageRelation.ImageAboveText,
                Location = rect.Location, Size = rect.Size,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold),
            };
            b.FlatAppearance.BorderColor = UiColors.Text;
            b.Click += (_, _) => { click(); RefreshSimpleSwitches(); };
            pnlSimple.Controls.Add(b);
            return b;
        }

        private bool MusicOn => !knobSeqVol.IsBypassed;
        private bool DrumsOn => !knobDrumMasterVol.IsBypassed;

        /// <summary>D60: Music switches Bass, Chords and HIGH Vox together.</summary>
        private void ToggleSimpleMusic()
        {
            if (MusicOn)
            {
                chordsOnBeforeMusicOff = !knobChordVol.IsBypassed;
                knobSeqVol.IsBypassed = knobChordVol.IsBypassed = knobVoxVol.IsBypassed = true;
            }
            else
            {
                knobSeqVol.IsBypassed = knobVoxVol.IsBypassed = false;
                knobChordVol.IsBypassed = !(chordsOnBeforeMusicOff
                    ?? (simpleStyleEntry == null || StyleBarPanel.StyleWantsChords(simpleStyleEntry.Recipe)));
                chordsOnBeforeMusicOff = null;
                // D63: on means full volume; inside a learning step the volume stays, a jump would spoil the comparison
                if (learnRun == null) knobSeqVol.Value = knobVoxVol.Value = SimplePanel.SwitchOnVolume;
                if (learnRun == null && !knobChordVol.IsBypassed) knobChordVol.Value = SimplePanel.SwitchOnVolume;
            }
            lblStatusBar.Text = MusicOn ? "Music on" : Core.UiText.MusicOffBassChords;
        }

        /// <summary>D60: Drums switches the drum machine, like right-click on DRUM VOL.</summary>
        private void ToggleSimpleDrums()
        {
            if (!DrumsOn)
            {
                // D63: on means full volume (not inside a learning step), and every drum plays
                if (learnRun == null) knobDrumMasterVol.Value = SimplePanel.SwitchOnVolume;
                knobKickVol.IsBypassed = knobSnareVol.IsBypassed = knobHatVol.IsBypassed = knobClapVol.IsBypassed = false;
            }
            knobDrumMasterVol.IsBypassed = DrumsOn;
            lblStatusBar.Text = DrumsOn ? "Drums on" : "Drums off";
        }

        /// <summary>Follows the knobs, so a right-click in ADVANCED shows here too (cheap, every tick).</summary>
        private void RefreshSimpleSwitches()
        {
            void Show(Button? b, bool music, bool on)
            {
                if (b == null) return;
                var back = SimplePanel.SwitchBack(on);
                if (b.BackColor == back) return;
                b.BackColor = back;
                keyTips.SetToolTip(b, SimplePanel.SwitchTip(music, on));
            }
            Show(btnSimpleMusic, true, MusicOn);
            Show(btnSimpleDrums, false, DrumsOn);
        }

        // ---------------- D74: KARAOKE top row right ----------------

        private void BuildSimpleKaraoke()
        {
            var bounds = SimplePanel.KaraokeBounds;
            btnSimpleKaraoke = new Button
            {
                Text = UiText.KaraokeText,
                TextImageRelation = TextImageRelation.ImageAboveText,
                Location = bounds.Location, Size = bounds.Size, FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = SimplePanel.SwitchBack(false), TabStop = false,
                Font = new Font("Segoe UI", UiFonts.Title, FontStyle.Bold),
            };
            UiTheme.Picture(btnSimpleKaraoke, () => SimplePictures.Karaoke(UiScaler.Px(44)));
            btnSimpleKaraoke.FlatAppearance.BorderColor = UiColors.Text;
            btnSimpleKaraoke.Click += (_, _) => SetKaraoke(!synthEngine.Groovebox.Karaoke);
            keyTips.SetToolTip(btnSimpleKaraoke, UiText.KaraokeTip);
            pnlSimple.Controls.Add(btnSimpleKaraoke);
        }

        /// <summary>Green = on, grey = off, like Music and Drums; follows the ADVANCED checkbox.</summary>
        private void RefreshSimpleKaraoke()
        {
            if (btnSimpleKaraoke == null) return;
            var back = SimplePanel.SwitchBack(synthEngine.Groovebox.Karaoke);
            if (btnSimpleKaraoke.BackColor != back) btnSimpleKaraoke.BackColor = back;
        }

        // ---------------- D75: voice picker, top row between the style card and KARAOKE ----------------

        private void BuildSimpleVoice()
        {
            var bounds = SimplePanel.VoiceBounds;
            btnSimpleVoice = new Button
            {
                Text = "Voice\nNormal ▾",
                Image = VoiceImage(VoiceEffect.Normal, UiScaler.Px(52)),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Location = bounds.Location, Size = bounds.Size, FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = SimplePanel.SwitchBack(false), TabStop = false,
                Font = new Font("Segoe UI", UiFonts.Title, FontStyle.Bold),
            };
            btnSimpleVoice.FlatAppearance.BorderColor = UiColors.Text;
            PickMenu.OpensOnClick(btnSimpleVoice, ShowVoiceMenu); // D118
            keyTips.SetToolTip(btnSimpleVoice, UiText.VoiceTip);
            pnlSimple.Controls.Add(btnSimpleVoice);
            RefreshSimpleVoice();
        }

        /// <summary>Picture + name of the picked voice; green while an effect is on,
        /// grey for Normal. Follows the ADVANCED button through SetVoiceEffect.</summary>
        private void RefreshSimpleVoice()
        {
            if (btnSimpleVoice == null) return;
            var effect = synthEngine.Groovebox.VoiceEffect;
            string text = $"Voice\n{VoiceEffects.Name(effect)} ▾";
            if (btnSimpleVoice.Text == text) return;
            btnSimpleVoice.Text = text;
            btnSimpleVoice.Image = VoiceImage(effect, UiScaler.Px(52));
            btnSimpleVoice.BackColor = SimplePanel.SwitchBack(effect != VoiceEffect.Normal);
        }

        // ---------------- D58: a style turns its parts back on ----------------

        private bool[]? bypassBeforePreview;
        private (float Value, bool Bypassed)? naturalBeforePreview;

        private KnobControl[] StylePartKnobs => new[]
        {
            knobSeqVol, knobDrumMasterVol, knobKickVol, knobSnareVol, knobHatVol, knobClapVol, knobChordVol, knobVoxVol,
        };

        /// <summary>Bass, Drums (and each drum), Chords (if the style wants them) and HIGH Vox on;
        /// Master stays as it is. The states before are kept for Back and A/B.</summary>
        private void SwitchStylePartsOn(SoundRecipe recipe)
        {
            var knobs = StylePartKnobs;
            bypassBeforePreview ??= knobs.Select(k => k.IsBypassed).ToArray();
            foreach (var k in knobs) k.IsBypassed = false;
            knobChordVol.IsBypassed = !StyleBarPanel.StyleWantsChords(recipe);
            chordsOnBeforeMusicOff = null;
            // D66: every style plays with NATURAL at 10 % (an own sound brings its own value after this)
            naturalBeforePreview ??= (knobNatural.Value, knobNatural.IsBypassed);
            knobNatural.IsBypassed = false;
            knobNatural.Value = StyleBarPanel.StyleNatural;
        }

        private void RestoreStylePartsBefore()
        {
            if (naturalBeforePreview is { } natural)
            {
                knobNatural.Value = natural.Value;
                knobNatural.IsBypassed = natural.Bypassed;
            }
            if (bypassBeforePreview is not { } before) return;
            var knobs = StylePartKnobs;
            for (int i = 0; i < knobs.Length; i++) knobs[i].IsBypassed = before[i];
        }

        /// <summary>#214: ROOM, ECHO, METAL, NOISE, WOBBLE, DRUM DRIVE … a style may have switched on.</summary>
        private void RestoreOffKnobsBefore()
        {
            if (presetBeforePreview == null) return;
            var before = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>(presetBeforePreview, PresetManager.JsonOptions);
            if (before != null)
                ParameterKnobs.RestoreOff(before, parameterRegistry, (knob, off) => KnobNamed(knob).IsBypassed = off, WriteParameterToUi);
        }

        // ---------------- D64: SIMPLE makes sure it sounds ----------------

        /// <summary>Every part on (chords unless the style turns them off), MASTER out of mute and
        /// at least 30 %. Part volumes stay.</summary>
        private void MakeSureKidsHearIt()
        {
            foreach (var k in StylePartKnobs) k.IsBypassed = false;
            if (simpleStyleEntry != null && !StyleBarPanel.StyleWantsChords(simpleStyleEntry.Recipe)) knobChordVol.IsBypassed = true;
            chordsOnBeforeMusicOff = null;
            knobMasterVol.IsBypassed = false;
            float master = SimplePanel.KidsMaster(knobMasterVol.Value);
            if (master != knobMasterVol.Value) knobMasterVol.Value = master;
            RefreshSimpleSwitches();
        }

        // ---------------- D62: the mic loop in SIMPLE, D68 – D71: clear states ----------------

        private Button? btnSimpleMic;
        private Button? btnSimpleMicOnTop;
        private Button? btnSimpleMicNew;
        private Button? btnSimpleMicClear;

        private void BuildSimpleMicLoop()
        {
            var bounds = SimplePanel.MicLoopBounds;
            btnSimpleMic = new Button
            {
                Text = Core.UiText.SingClickRecord,
                Image = SimplePictures.MicState(MicPicture.Microphone, UiScaler.Px(40)),
                TextImageRelation = TextImageRelation.ImageAboveText,
                Location = bounds.Location, Size = bounds.Size, FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Core.LoopPanel.MicEmptyColor, TabStop = false,
                Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold),
            };
            btnSimpleMic.FlatAppearance.BorderColor = UiColors.Text;
            btnSimpleMic.Paint += MicTile_Paint; // D69: progress bar + level dot while recording
            WireHoldSwitch(btnSimpleMic, micSwitch, LoopTarget.MicLoop); // the same loop as in ADVANCED
            keyTips.SetToolTip(btnSimpleMic, SimplePanel.MicLoopTip);
            pnlSimple.Controls.Add(btnSimpleMic);

            // D70: while playing, the tile splits. Green like Playing, because it is playing
            // and not recording; + On top keeps the take, New replaces it (↶ brings it back).
            btnSimpleMicOnTop = MicSplitButton(pnlSimple, SimplePanel.MicOnTopText, SimplePanel.MicOnTopBounds,
                MicPicture.MicrophonePlus, 32, UiFonts.Normal, SimplePanel.MicOnTopTip, LoopCommandKind.Toggle);
            btnSimpleMicNew = MicSplitButton(pnlSimple, SimplePanel.MicNewText, SimplePanel.MicNewBounds,
                MicPicture.Microphone, 32, UiFonts.Normal, SimplePanel.MicNewTip, LoopCommandKind.Replace);
            btnSimpleMicClear = MicClearButton(pnlSimple, SimplePanel.MicClearBounds, 32, UiFonts.Normal);
        }

        /// <summary>D121: one click clears the take. The same command as holding 5, so ↶ brings it back.</summary>
        private Button MicClearButton(Control parent, Rectangle bounds, int pictureSize, float fontSize)
        {
            var b = MicTilePart(parent, SimplePanel.MicClearText, bounds, MicPicture.MicrophoneCross, pictureSize, fontSize, SimplePanel.MicClearTip);
            b.BackColor = Core.LoopPanel.MicClearColor;
            b.Click += (_, _) => SendLoopCommand(LoopTarget.MicLoop, LoopCommandKind.Clear);
            return b;
        }

        private Button MicSplitButton(Control parent, string text, Rectangle bounds, MicPicture picture,
            int pictureSize, float fontSize, string tip, LoopCommandKind tap)
        {
            var b = MicTilePart(parent, text, bounds, picture, pictureSize, fontSize, tip);
            WireHoldSwitch(b, micSwitch, LoopTarget.MicLoop, tap); // hold 1 s = clear, like the tile
            return b;
        }

        private Button MicTilePart(Control parent, string text, Rectangle bounds, MicPicture picture,
            int pictureSize, float fontSize, string tip)
        {
            var b = new Button
            {
                Text = text,
                TextImageRelation = TextImageRelation.ImageAboveText,
                Location = bounds.Location, Size = bounds.Size, FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Core.LoopPanel.MicPlayingColor, TabStop = false,
                Font = new Font("Segoe UI", fontSize, FontStyle.Bold), Visible = false,
            };
            b.FlatAppearance.BorderColor = UiColors.Text;
            UiTheme.Picture(b, () => SimplePictures.MicState(picture, UiScaler.Px(pictureSize)));
            keyTips.SetToolTip(b, tip);
            parent.Controls.Add(b);
            return b;
        }

        // ---------------- D59: ADVANCED steps play when switched on ----------------

        /// <summary>The D44 rule in ADVANCED: a drum step plays its hit, a bass step its note while stopped.</summary>
        private void PlayAdvancedStepClick(int index)
        {
            bool running = synthEngine.Sequencer.IsRunning;
            if (isDrumStepMode)
            {
                if (synthEngine.Drums.GetStep(selectedDrumInst, index)) synthEngine.Drums.TriggerInstrument(selectedDrumInst);
            }
            else if (!isHighTrack && selectedLane == StepLane.Note
                     && SimplePanel.PlaysOnClick(synthEngine.Sequencer.IsStepActive(index), SimpleTrack.Bass, running))
            {
                PreviewBassNote(synthEngine.Sequencer.StepFrequency(synthEngine.Sequencer.GetStep(index)));
            }
        }
    }
}
