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
        private Button? btnSimpleMusic, btnSimpleDrums;

        /// <summary>The Chords on/off before Music went off, so Music on brings back what was there.</summary>
        private bool? chordsOnBeforeMusicOff;

        private void BuildSimpleSwitches()
        {
            btnSimpleMusic = SimpleSwitch(true, SimplePanel.MusicSlot, SimplePictures.Note(40), ToggleSimpleMusic);
            btnSimpleDrums = SimpleSwitch(false, SimplePanel.DrumsSlot, SimplePictures.Kit("drum", 40), ToggleSimpleDrums);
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
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            };
            b.FlatAppearance.BorderColor = Color.White;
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
            }
            lblStatusBar.Text = MusicOn ? "Music on" : "Music off (bass, chords, HIGH)";
        }

        /// <summary>D60: Drums switches the drum machine, like right-click on DRUM VOL.</summary>
        private void ToggleSimpleDrums()
        {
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

        // ---------------- D58: a style turns its parts back on ----------------

        private bool[]? bypassBeforePreview;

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
        }

        private void RestoreStylePartsBefore()
        {
            if (bypassBeforePreview is not { } before) return;
            var knobs = StylePartKnobs;
            for (int i = 0; i < knobs.Length; i++) knobs[i].IsBypassed = before[i];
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
