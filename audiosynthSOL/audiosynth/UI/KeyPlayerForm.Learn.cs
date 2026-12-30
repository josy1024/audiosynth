using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// The learning path in the window (docs/specs/learn-path.md, stage 2): start, end and the way from a step
    /// to its knobs and sliders. The steps are in <see cref="LearnPath"/>, the position in <see cref="LearnRun"/>.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private LearnRun? learnRun; // null = no path open
        private LearnCard learnCard = null!;
        private LearnOverlay? learnOverlay;
        private Action? restoreAfterLearning;
        private string? learnSoundId;  // the learning sound that plays now
        private bool learnChordsOff;   // it has no chords
        private readonly LearnProgress learnProgress = LearnProgress.Load(LearnProgress.DefaultPath); // D138
        private LearnTip learnTip = null!;

        private void BuildLearning()
        {
            learnCard = new LearnCard();
            learnCard.BackClicked += () => { if (learnRun?.Back() == true) StartLearnStep(); };
            learnCard.NextClicked += () => { if (learnRun?.Next(simpleMode) == true) StartLearnStep(); else EndLearning(); };
            learnCard.MoreClicked += () => { if (learnRun != null) OpenUrl(HelpLinks.For(learnRun.Learning.Page, CultureInfo.CurrentUICulture)); };
            learnCard.CloseClicked += EndLearning;
            learnCard.DoneClicked += done => { if (learnRun != null) { MarkLearnStep(done); ShowLearnCard(); } };
            keyTips.SetToolTip(learnCard.DoneBox, UiText.LearnDoneTip);
            Controls.Add(learnCard);
            BuildLearnTip();

            foreach (var address in LearnPath.Controls)
            {
                if (LearnControl(address) is not KnobControl knob) continue; // WOBBLE SPEED tells it in SetWobbleRate
                knob.ValueChanged += (_, _) => LearnControlChanged(run => run.Moved(address, knob.Value));
                knob.BypassChanged += (_, _) => { if (knob.IsBypassed) LearnControlChanged(run => run.SwitchedOff(address)); };
            }
            LocationChanged += (_, _) => PlaceLearning();
            SizeChanged += (_, _) => PlaceLearning();
            Scroll += (_, _) => PlaceLearning();
        }

        private IEnumerable<PickEntry?> LearnMenuEntries() => LearnPath.Learnings.Where(l => !simpleMode || l.InSimple).Select(l =>
            (PickEntry?)new PickEntry(UiText.LearnMenuEntry(l.Title, learnProgress.Count(l)), learnRun?.Learning == l,
                () => StartLearning(learnProgress.StartOf(l)), Tip: UiText.LearnTip));

        // ---------------- progress, overview and the tip at the start (D138) ----------------

        /// <summary>Changes the progress. A file that cannot be written costs a line in the status bar, not the learning.</summary>
        private void ChangeLearnProgress(Action change)
        {
            try { change(); }
            catch (Exception ex) when (ex is System.IO.IOException or UnauthorizedAccessException) { lblStatusBar.Text = UiText.LearnNotSaved(ex.Message); }
        }

        private void MarkLearnStep(bool done) => ChangeLearnProgress(() => learnProgress.Mark(learnRun!.Place, done));

        private void ShowLearnPath()
        {
            LetGoOfAllKeys(); // the key-up would go to the window
            learnTip.Visible = false;
            using var window = new LearnPathWindow(learnProgress, simpleMode, ChangeLearnProgress);
            window.ShowDialog(this);
            if (window.Chosen != null) StartLearning(window.Chosen);
            else if (learnRun != null) ShowLearnCard(); // its tick may have changed
        }

        private void BuildLearnTip()
        {
            learnTip = new LearnTip();
            learnTip.GoClicked += () =>
            {
                CloseLearnTip();
                if (learnProgress.NextOpen(simpleMode) is { } place) StartLearning(place);
            };
            learnTip.LaterClicked += CloseLearnTip;
            learnTip.NeverClicked += () =>
            {
                CloseLearnTip();
                lblStatusBar.Text = UiText.LearnTipOff;
                ChangeLearnProgress(() => learnProgress.SetTipAtStart(false));
            };
            Controls.Add(learnTip);
            if (!learnProgress.TipAtStart) return;
            learnTip.Visible = true;
            UpdateLearnTip();
        }

        private void CloseLearnTip()
        {
            learnTip.Visible = false;
            ActiveControl = null; // the button that was clicked is gone
        }

        /// <summary>Also after SIMPLE / ADVANCED: the other view counts other steps. Nothing left = no question.</summary>
        private void UpdateLearnTip()
        {
            if (learnProgress.NextOpen(simpleMode) == null) learnTip.Visible = false;
            learnTip.Ask(learnProgress.Count(simpleMode));
            learnTip.BringToFront();
        }

        /// <summary>Something records right now, or waits for the bar to start recording.</summary>
        private bool AnythingRecords()
        {
            var box = synthEngine.Groovebox;
            return isDrumRecording || runningSong != null
                || new LoopStateMachine[] { box.BassLoop, box.HighLoop, box.MicLoopA, box.MicLoopB }
                    .Any(l => l.State is not (LoopState.Empty or LoopState.Playing));
        }

        private void StartLearning(LearnPlace place)
        {
            var learning = place.Learning;
            if (learnRun != null) { learnRun.GoTo(learning, place.StepNumber); StartLearnStep(); return; }
            if (AnythingRecords()) { lblStatusBar.Text = UiText.LearnStopRecording; return; }
            var recipe = FindStyleEntry(learning.SoundId)?.Recipe;
            if (recipe == null) { lblStatusBar.Text = UiText.LearnNoSound; return; }
            learnTip.Visible = false;
            EndLoud();
            if (recipeApplier.PreviewActive) RevertPreviewUi();
            HideRoomDetails(); // it would lie over the knobs of a step
            if (synthEngine.Groovebox.Karaoke) SetKaraoke(false, announce: false);

            restoreAfterLearning = RememberOwnSound();
            float master = SimplePanel.KidsMaster(knobMasterVol.Value); // at least 30 %, else a step could be silent
            learnRun = new LearnRun(parameterRegistry, LoadLearnSound(learning.SoundId, recipe, master));
            learnRun.GoTo(learning, place.StepNumber);
            ApplyMicSettingsToEngine(); // the mic loop is silent while a path is open
            if (!synthEngine.Sequencer.IsRunning) btnSeqPlayStop_Click(this, EventArgs.Empty);
            lblStatusBar.Text = UiText.LearnRunning;
            StartLearnStep();
        }

        /// <summary>The learning sound on top of the defaults: the same for everybody, whatever played before.
        /// Returns the start values of the steps.</summary>
        private Dictionary<string, double> LoadLearnSound(string id, SoundRecipe recipe, float master)
        {
            ApplyPreset(new GrooveboxPreset { MasterVol = master });
            ApplyPlanToEngine(recipeApplier.Plan(RecipeResolver.Resolve(recipe)));
            SwitchStylePartsOn(recipe);
            bypassBeforePreview = null; // that way back belongs to a style preview
            naturalBeforePreview = null;
            currentStyleId = learnSoundId = id;
            learnChordsOff = !StyleBarPanel.StyleWantsChords(recipe);
            return LearnPath.Controls.ToDictionary(a => a, ReadParameterFromUi);
        }

        /// <summary>Next, Back or the menu reached a learning with another sound (D134). The own sound stays held,
        /// MASTER stays at the volume the path began with.</summary>
        private void ChangeLearnSound()
        {
            string id = learnRun!.Learning.SoundId;
            if (id == learnSoundId || FindStyleEntry(id)?.Recipe is not { } recipe) return;
            learnRun.UseSound(LoadLearnSound(id, recipe, (float)learnRun.Start[DefaultParameters.MasterVolume]));
        }

        /// <summary>Holds the own sound, so every save writes it (D101, #149), and returns the way back to it.</summary>
        private Action RememberOwnSound()
        {
            var session = CaptureSession();
            soundHold.Hold(session);
            // What a preset does not carry, or only rounded.
            bool playing = synthEngine.Sequencer.IsRunning, muted = knobMasterVol.IsBypassed;
            double root = synthEngine.Sequencer.BaseRootFrequency;
            float bpm = knobBpm.Value;
            var high = (synthEngine.Groovebox.High.Line, synthEngine.Groovebox.High.Settings);
            var chordsBefore = chordsOnBeforeMusicOff;
            return () =>
            {
                ApplyPreset(session.State);
                SetHighVox(high);
                synthEngine.Sequencer.BaseRootFrequency = root;
                knobBpm.Value = bpm;
                knobMasterVol.IsBypassed = muted;
                chordsOnBeforeMusicOff = chordsBefore;
                currentStyleId = session.StyleId;
                if (synthEngine.Sequencer.IsRunning != playing) btnSeqPlayStop_Click(this, EventArgs.Empty);
                UpdateAllStepButtons();
                soundHold.Release();
            };
        }

        /// <summary>✕, Esc or Done: the own sound comes back; the view stays.</summary>
        private void EndLearning()
        {
            if (learnRun == null) return;
            learnRun = null;
            learnCard.Visible = false;
            learnOverlay?.Hide();
            restoreAfterLearning?.Invoke();
            restoreAfterLearning = null;
            ApplyMicSettingsToEngine();
            UpdateUndoButtons();
            lblStatusBar.Text = $"{UiText.LearnEnded} {UiText.LearnStepsDone(learnProgress.Count(simpleMode))}.";
        }

        /// <summary>A step begins: its sound, its controls at the start values, then the card.</summary>
        private void StartLearnStep()
        {
            ChangeLearnSound();
            ResetLearnControls();
            ShowLearnStep();
        }

        /// <summary>Also ↶ inside a step.</summary>
        private void ResetLearnControls()
        {
            if (learnRun != null) ResetLearnControls(learnRun.Start.Keys);
        }

        private void ResetLearnControls(IEnumerable<string> addresses)
        {
            foreach (var address in addresses)
            {
                WriteParameterToUi(address, learnRun!.Start[address]);
                if (LearnControl(address) is KnobControl knob) knob.IsBypassed = false; // every step starts with everything on
            }
            knobChordVol.IsBypassed = learnChordsOff;
            knobMasterVol.IsBypassed = knobVoxVol.IsBypassed = false; // Music in SIMPLE switches HIGH too
            chordsOnBeforeMusicOff = null;
        }

        /// <summary>SIMPLE / ADVANCED was switched: the same step, card and holes for the other view.</summary>
        private void LearnViewChanged()
        {
            if (learnRun == null) return;
            ResetLearnControls(learnRun.ResetOnViewChange().ToArray());
            ShowLearnStep();
        }

        private void ShowLearnStep()
        {
            if (learnRun == null) return;
            ActiveControl = null; // no arrow key may move a control that is faded now
            ShowLearnCard();
            learnCard.Visible = true;
            learnCard.BringToFront();
            PlaceLearning();
            UpdateUndoButtons();
        }

        private void ShowLearnCard() => learnCard.ShowStep(learnRun!, simpleMode, learnProgress.IsDone(learnRun!.Place));

        private void LearnControlChanged(Action<LearnRun> tell)
        {
            if (learnRun == null || learnRun.Tried(simpleMode)) return;
            tell(learnRun);
            if (!learnRun.Tried(simpleMode)) return;
            MarkLearnStep(true); // tried = done; the tick on the card takes it back
            ShowLearnCard();
        }

        // ---------------- where things are ----------------

        private void PlaceLearning()
        {
            if (learnRun == null || WindowState == FormWindowState.Minimized) return;
            // ADVANCED: over box 3, or over box 1 when the step needs a knob of box 3 (D135).
            var box = !simpleMode && learnRun.Step.Advanced.Controls.Any(a => grpBackingFx.Contains(LearnControl(a))) ? grpSynth : grpBackingFx;
            learnCard.Arrange(RectangleToClient(simpleMode
                ? OnSimple(SimplePanel.LearnCardBounds)
                : box.RectangleToScreen(box.ClientRectangle)));

            Rectangle Around(Control c, int gap) =>
                Rectangle.Inflate(c.RectangleToScreen(c.ClientRectangle), UiScaler.Px(gap), UiScaler.Px(gap));
            var open = new Control[] { simpleMode ? btnSimplePlay : btnSeqPlayStop, btnUndo, btnHelp, btnSimpleToggle }
                .Select(c => Around(c, 2)).Append(Around(learnCard, 1));
            var framed = learnRun.Step.For(simpleMode).Controls.Select(a => simpleMode
                ? OnSimple(SimplePanel.LearnControlBounds(a))
                : Around(LearnControl(a), 2));
            learnOverlay ??= new LearnOverlay(this);
            learnOverlay.Cover(simpleMode ? pnlSimple.BackColor : BackColor, open, framed);
        }

        /// <summary>The control of a step in ADVANCED: a knob, or the speed button of WOBBLE.</summary>
        private Control LearnControl(string address) =>
            address == DefaultParameters.BassWobbleRate ? btnWobbleRate : KnobFor(address);

        /// <summary>A rectangle of the SIMPLE panel, laid out at 100 %, on the screen.</summary>
        private Rectangle OnSimple(Rectangle at100) => pnlSimple.RectangleToScreen(new Rectangle(
            UiScaler.Px(at100.X), UiScaler.Px(at100.Y), UiScaler.Px(at100.Width), UiScaler.Px(at100.Height)));

        /// <summary>The SIMPLE slider of a control; null for Music and Drums, they are buttons.</summary>
        private TrackBar? SimpleSliderFor(string address) => address switch
        {
            DefaultParameters.Bpm => trkSimpleTempo,
            DefaultParameters.MasterVolume => trkSimpleVolume,
            DefaultParameters.BassCutoff => trkSimpleKlang,
            _ => null,
        };

        // ---------------- keyboard ----------------

        internal enum LearnKey { Pass, Block, Reset, Close }

        /// <summary>While a card is open only these keys work: F1 F2 F3, Esc, Ctrl+Z, the piano keys, and the
        /// arrow keys on a slider of the step. Windows keys (Alt+F4) always do.</summary>
        internal static LearnKey LearnKeyFor(Keys keyData, bool pianoKey, bool onStepSlider)
        {
            var key = keyData & Keys.KeyCode;
            var modifiers = keyData & Keys.Modifiers;
            if ((modifiers & Keys.Alt) != 0 || key is Keys.ShiftKey or Keys.ControlKey or Keys.Menu) return LearnKey.Pass;
            if (keyData == Keys.Escape) return LearnKey.Close;
            if (keyData == (Keys.Control | Keys.Z)) return LearnKey.Reset;
            if (keyData is Keys.F1 or Keys.F2 or Keys.F3) return LearnKey.Pass;
            if ((modifiers & Keys.Control) == 0 && pianoKey) return LearnKey.Pass;
            if (onStepSlider && key is (Keys.Left or Keys.Right or Keys.Up or Keys.Down)) return LearnKey.Pass;
            return LearnKey.Block;
        }

        /// <summary>True = the key is used up here.</summary>
        private bool HandleLearnKey(Keys keyData)
        {
            if (learnRun == null) return false;
            bool onSlider = simpleMode && learnRun.Step.For(true).Controls.Any(a => SimpleSliderFor(a) is { } track && track == ActiveControl);
            switch (LearnKeyFor(keyData, keyMap.ContainsKey(keyData & Keys.KeyCode), onSlider))
            {
                case LearnKey.Pass: return false;
                case LearnKey.Reset: ResetLearnControls(); break;
                case LearnKey.Close: EndLearning(); break;
            }
            return true;
        }
    }
}
