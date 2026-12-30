using System;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// Simple / Extended GUI (Josef, 2026-12-19). Same state, same loop, only the view
    /// changes: Simple shows big steps plus Tempo, Klang (cutoff) and Lautstärke (master);
    /// Extended is the full groovebox. Switching never stops or loses anything.
    /// </summary>
    public partial class KeyPlayerForm
    {
        private DoubleBufferedPanel pnlSimple = null!;   // double-buffered: the D52 background is drawn on it
        private Button btnSimpleToggle = null!;
        private bool simpleMode;
        private readonly Button[] simpleSteps = new Button[16];
        private TrackBar trkSimpleTempo = null!;
        private TrackBar trkSimpleKlang = null!;
        private TrackBar trkSimpleVolume = null!;
        private TrackBar trkSimpleEffect = null!;
        private Label lblSimpleVolume = null!;
        private bool syncingSimple;          // true while the sliders follow the knobs (no echo back)
        private int simpleDrawnStep = int.MinValue;
        private int simpleDrawnBits = -1;
        private SimpleTrack simpleTrack = SimpleTrack.Bass;     // what the big grid edits (D44)
        private readonly System.Collections.Generic.Dictionary<SimpleTrack, Button> simpleTrackTabs = new();
        private Panel pnlSimpleStyle = null!;
        private PictureBox picSimpleStyle = null!;
        private Label lblSimpleStyleTitle = null!;
        private Label lblSimpleStyleLine = null!;
        private string? simpleShownStyleId = "\0";              // forces the first fill
        private RecipeLibraryEntry? simpleStyleEntry;             // the style on the card (D48), base for 🎲 and the background
        private readonly System.Diagnostics.Stopwatch simpleClock = System.Diagnostics.Stopwatch.StartNew();
        private readonly double[] simpleGlowFrom = Enumerable.Repeat(double.MinValue, 16).ToArray(); // D50
        private bool simpleGlowWasOn;
        private BackdropScene? backdropScene;                    // D52: null = no background for this style
        private bool animationOn = true;                         // D54
        private double backdropLastMs;
        private int backdropLastStep = -1;
        private readonly Random surpriseRandom = new();

        private void BuildSimpleMode()
        {
            // D45: one button switches the view and says where it goes; F2 too.
            btnSimpleToggle = new Button
            {
                Text = SimplePanel.ToggleText(false), Location = new Point(ClientSize.Width - 220, 8),
                Size = new Size(212, 38), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = UiColors.Go,
                Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold), TabStop = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            btnSimpleToggle.Click += (_, _) => SetSimpleMode(!simpleMode);
            keyTips.SetToolTip(btnSimpleToggle, Core.UiText.SwitchBetweenSimpleAdvanced);
            pnlStyleBar.Controls.Add(btnSimpleToggle);

            // D34: ◀ ▶ apply the previous / next style, only in SIMPLE, on both sides of Styles (D119).
            btnStylePrev = StyleArrow("◀", TopBar.StylePrev, -1);
            btnStyleNext = StyleArrow("▶", TopBar.StyleNext, +1);

            pnlSimple = new DoubleBufferedPanel
            {
                Location = new Point(0, 58),
                Size = new Size(ClientSize.Width, ClientSize.Height - 58),
                BackColor = UiColors.Window,
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            };
            btnSimplePlay = new Button
            {
                Text = UiText.Play, Location = new Point(40, 12), Size = new Size(130, 84),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = UiColors.Go,
                Font = new Font("Segoe UI", UiFonts.Big, FontStyle.Bold), TabStop = false,
            };
            btnSimplePlay.Click += (_, _) => btnSeqPlayStop.PerformClick();
            keyTips.SetToolTip(btnSimplePlay, Core.UiText.PlayStopLoop);
            pnlSimple.Controls.Add(btnSimplePlay);
            BuildSimpleStyleCard();
            BuildSimpleTrackTabs();
            BuildSimpleActions();

            // D44: beat numbers 1 · 2 · 3 · 4 above the groups of four steps.
            for (var beat = 1; beat <= 4; beat++)
                pnlSimple.Controls.Add(new Label
                {
                    Text = beat.ToString(), Location = SimplePanel.BeatLabelLocation(beat), AutoSize = true,
                    ForeColor = UiColors.TextQuiet, Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold),
                });

            for (var i = 0; i < 16; i++)
            {
                var idx = i;
                simpleSteps[i] = new Button
                {
                    Location = SimplePanel.StepLocation(i),
                    Size = new Size(SimplePanel.StepSize, SimplePanel.StepSize), FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White, TabStop = false,
                    Font = new Font("Segoe UI", UiFonts.Big, FontStyle.Bold),
                };
                simpleSteps[i].FlatAppearance.BorderColor = SimplePanel.IsBeat(i) ? BeatBorder : UiColors.Text;
                simpleSteps[i].FlatAppearance.BorderSize = SimplePanel.IsBeat(i) ? 3 : 1;
                simpleSteps[i].Click += (_, _) => ClickSimpleStep(idx);
                pnlSimple.Controls.Add(simpleSteps[i]);
            }

            trkSimpleTempo = SimpleSlider(UiText.Tempo, 60, 200, (int)knobBpm.Value,
                v => { knobBpm.Value = v; }, "tempo").Track;
            trkSimpleKlang = SimpleSlider(UiText.Sound, 0, Core.SimpleScale.Steps,
                Core.SimpleScale.ToPosition(knobCutoff.Value),
                v => { knobCutoff.Value = (float)Core.SimpleScale.ToHz(v); }, "sound").Track;
            (trkSimpleVolume, lblSimpleVolume) = SimpleSlider(UiText.Volume, 0, 100, (int)knobMasterVol.Value,
                v => { knobMasterVol.Value = v; }, "volume");
            // D113: changes the style's sound or drums, and the strength of a picked voice (D77)
            trkSimpleEffect = SimpleSlider(UiText.Effect, 0, StyleEffect.Max, StyleEffect.Middle, SetStyleEffect, "effect").Track;
            trkSimpleEffect.TickStyle = TickStyle.BottomRight;
            trkSimpleEffect.LargeChange = 1;
            LoadStyleEffect(null);
            // Right-click Volume (slider or label) = mute everything, same flag as MASTER (josy 2026-12-19)
            void ToggleMasterMute(object? s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right) knobMasterVol.IsBypassed = !knobMasterVol.IsBypassed;
            }
            trkSimpleVolume.MouseDown += ToggleMasterMute;
            lblSimpleVolume.MouseDown += ToggleMasterMute;
            RefreshSimpleMuteLabel();

            pnlSimple.Paint += PaintBackdrop;
            pnlSimple.Resize += (_, _) => backdropScene?.Resize((int)(pnlSimple.Width / UiScaler.Factor), (int)(pnlSimple.Height / UiScaler.Factor)); // D67: the scene lives at 100 %
            Controls.Add(pnlSimple);
            // Follow styles, knobs, undo and the playhead while SIMPLE is shown (#28); about 30 frames
            // a second for the glow (D50) and the background (D52), paused when hidden or minimised.
            var refresh = new System.Windows.Forms.Timer { Interval = 33 };
            refresh.Tick += (_, _) =>
            {
                if (!simpleMode || WindowState == FormWindowState.Minimized) return;
                RefreshSimpleSteps();
                SyncSimpleSliders();
                RefreshSimpleStyleCard();
                RefreshSimpleSwitches(); // D60: follows right-clicks in ADVANCED
                RefreshSimpleKaraoke(); // D74: follows the ADVANCED checkbox
                RefreshVoicePickers(); // D75: picture + name follow the picked voice
                AnimateBackdrop();
            };
            refresh.Start();
            FormClosed += (_, _) => { refresh.Stop(); refresh.Dispose(); };
        }

        private static Color BeatBorder => UiColors.TextQuiet;

        /// <summary>Reset Drums / Clear All (#113): right of the grid, away from Play, no
        /// confirm dialog — one ↶ step brings the patterns back (D24). The sequencer keeps
        /// running; ADVANCED shows the same cleared state.</summary>
        private void BuildSimpleActions()
        {
            pnlSimple.Controls.Add(SimpleActionButton(
                SimplePanel.ResetDrumsText, SimplePanel.ResetDrumsBounds, SimplePanel.ResetDrumsTip,
                Color.FromArgb(122, 52, 52), () =>
                {
                    undoHistory.SetNextLabel(SimplePanel.ResetDrumsLabel);
                    SimplePanel.ResetDrums(synthEngine.Drums);
                    MarkDrumPatternCustom();
                    RefreshSimpleSteps(force: true);
                    UpdateAllStepButtons();
                    lblStatusBar.Text = Core.UiText.DrumsClearedBringsThem;
                }));
            pnlSimple.Controls.Add(SimpleActionButton(
                SimplePanel.ClearAllText, SimplePanel.ClearAllBounds, SimplePanel.ClearAllTip,
                Color.FromArgb(84, 44, 66), () =>
                {
                    undoHistory.SetNextLabel(SimplePanel.ClearAllLabel);
                    SimplePanel.ClearAll(synthEngine.Sequencer, synthEngine.Drums, synthEngine.Groovebox.High);
                    MarkDrumPatternCustom();
                    RefreshSimpleSteps(force: true);
                    UpdateAllStepButtons();
                    lblStatusBar.Text = Core.UiText.BassHighDrumsCleared;
                }));
            btnSimpleLoud = MakeLoudButton(pnlSimple, SimplePanel.LoudBounds, UiFonts.Title);
        }

        private Button SimpleActionButton(string text, Rectangle bounds, string tip, Color back, Action click)
        {
            var b = new Button
            {
                Text = text, Bounds = bounds,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = back,
                Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold), TabStop = false,
            };
            b.Click += (_, _) => click();
            keyTips.SetToolTip(b, tip);
            return b;
        }

        private (TrackBar Track, Label Label) SimpleSlider(string label, int min, int max, int value, Action<int> apply, string pictures)
        {
            // D47: a picture at each end (snail ↔ rabbit, moon ↔ sun, small ↔ big speaker).
            var (left, right) = SimplePanel.SliderPictures(pictures);
            var layout = SimplePanel.SliderLayout(pictures); // D78
            const int size = SimplePanel.SliderPictureSize;
            foreach (var (picture, at) in new[] { (left, layout.LeftPicture), (right, layout.RightPicture) })
            {
                var box = new PictureBox { Location = at, Size = new Size(size, size), BackColor = pnlSimple.BackColor };
                UiTheme.Picture(box, () => SimplePictures.Slider(picture, UiScaler.Px(size)));
                pnlSimple.Controls.Add(box);
            }
            var lbl = new Label
            {
                Text = label, Location = layout.Label, AutoSize = true,
                ForeColor = UiColors.Text, Font = new Font("Segoe UI", UiFonts.Big, FontStyle.Bold),
            };
            pnlSimple.Controls.Add(lbl);
            var trk = new TrackBar
            {
                Location = layout.Track.Location, Size = layout.Track.Size,
                Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max), AccessibleName = label,
                TickStyle = TickStyle.None,
            };
            trk.ValueChanged += (_, _) => { if (!syncingSimple) apply(trk.Value); };
            pnlSimple.Controls.Add(trk);
            return (trk, lbl);
        }

        /// <summary>Sliders show the knob values without writing them back (no rounding of
        /// BPM, no extra undo entries).</summary>
        private void SyncSimpleSliders()
        {
            syncingSimple = true;
            try
            {
                SetIfDifferent(trkSimpleTempo, knobBpm.Value);
                SetIfDifferent(trkSimpleKlang, Core.SimpleScale.ToPosition(knobCutoff.Value));
                SetIfDifferent(trkSimpleVolume, knobMasterVol.Value);
                SetIfDifferent(trkSimpleEffect, styleEffect.Position(ReadParameterFromUi));
            }
            finally { syncingSimple = false; }
        }

        /// <summary>Einfach shows the MASTER mute: red MUTE next to Volume, slider stays usable
        /// (dragging while muted updates the value, sound returns on unmute).</summary>
        private void RefreshSimpleMuteLabel()
        {
            if (lblSimpleVolume == null) return;
            (lblSimpleVolume.Text, lblSimpleVolume.ForeColor) = SimplePanel.VolumeLabel(UiText.Volume, knobMasterVol.IsBypassed);
        }

        private static void SetIfDifferent(TrackBar trk, double knobValue)
        {
            int value = SimplePanel.SliderValue(knobValue, trk.Minimum, trk.Maximum);
            if (trk.Value != value) trk.Value = value;
        }

        /// <summary>Big steps: on/off plus the playhead while the loop runs.
        /// Redraws only when a step or the playhead changed.</summary>
        private void RefreshSimpleSteps(bool force = false)
        {
            var bits = SimplePanel.StepBits(IsSimpleStepOn);
            bool running = synthEngine.Sequencer.IsRunning;
            var playhead = SimplePanel.Playhead(running, synthEngine.Groovebox.ActiveStepIndex);
            double now = simpleClock.Elapsed.TotalMilliseconds;
            // D50: the step the playhead just left glows and fades back.
            if (SimplePanel.StartsGlow(running, playhead, simpleDrawnStep, bits)) simpleGlowFrom[simpleDrawnStep] = now;
            bool glowing = Enumerable.Range(0, SimplePanel.StepCount).Any(i => SimplePanel.Glow(now - simpleGlowFrom[i]) > 0);
            if (!SimplePanel.NeedsRedraw(force || glowing || simpleGlowWasOn, bits, playhead, simpleDrawnBits, simpleDrawnStep)) return;
            simpleGlowWasOn = glowing;
            simpleDrawnBits = bits;
            simpleDrawnStep = playhead;
            for (var i = 0; i < SimplePanel.StepCount; i++)
            {
                bool on = SimplePanel.IsActive(bits, i);
                var (back, fore, text) = SimplePanel.StepLook(on, i == playhead, simpleTrack, i);
                var border = SimplePanel.IsBeat(i) ? BeatBorder : UiColors.Text;
                int borderSize = SimplePanel.IsBeat(i) ? 3 : 1;
                double glow = on && i != playhead ? SimplePanel.Glow(now - simpleGlowFrom[i]) : 0;
                if (glow > 0)
                {
                    (back, border) = SimplePanel.GlowLook(back, border, glow);
                    borderSize = 3;
                }
                var step = simpleSteps[i];
                if (step.BackColor != back) step.BackColor = back;
                if (step.ForeColor != fore) step.ForeColor = fore;
                if (step.Text != text) step.Text = text;
                var said = UiText.StepName(i + 1, on);
                if (step.AccessibleName != said) step.AccessibleName = said;
                if (step.FlatAppearance.BorderColor != border) step.FlatAppearance.BorderColor = border;
                if (step.FlatAppearance.BorderSize != borderSize) step.FlatAppearance.BorderSize = borderSize;
            }
        }

        private Button btnSimplePlay = null!;
        private Button btnStylePrev = null!;
        private Button btnStyleNext = null!;
        private string? currentStyleId;

        private Button StyleArrow(string text, int x, int direction)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, 8), Size = new Size(44, 38), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = UiColors.Go,
                Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold), TabStop = false, Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => ApplyNeighbourStyle(direction);
            keyTips.SetToolTip(b, direction < 0 ? Core.UiText.PreviousStyleUndoes : Core.UiText.NextStyleUndoes);
            pnlStyleBar.Controls.Add(b);
            return b;
        }

        /// <summary>D34: apply the previous / next style straight away, through the normal preview → apply path (one ↶ step).</summary>
        private void ApplyNeighbourStyle(int direction)
        {
            RecipeLibrary library;
            try { library = RecipeLibrary.LoadDefault(); }
            catch (Exception ex)
            {
                lblStatusBar.Text = ex.Message;
                return;
            }
            var ids = library.Entries.Select(e => e.Id).ToList();
            int index = Core.StyleCycle.Next(ids, currentStyleId, direction);
            if (index < 0) return;
            var entry = library.Entries[index];
            StartPreview(entry);
            if (!recipeApplier.PreviewActive) { currentStyleId = entry.Id; return; } // blocked: skip it next time
            CommitPreviewUi();
            lblStatusBar.Text = $"Style {index + 1}/{ids.Count}: {entry.Recipe.Title}";
        }

        private void SetSimpleMode(bool simple)
        {
            if (simple && learnRun is { Learning.InSimple: false }) EndLearning(); // D131: SIMPLE has none of its knobs
            simpleMode = simple;
            btnStylePrev.Visible = btnStyleNext.Visible = simple;
            btnPalette.Visible = !simple; // D103
            btnSettings.Left = UiScaler.Px(TopBar.Settings(simple)); // D119: no gap where >_ was
            HideJumpFrame();
            keyTips.SetToolTip(btnStyles, UiText.StyleHint(simple));
            if (simple)
            {
                if (learnRun == null) MakeSureKidsHearIt(); // D64; inside the path the step decides
                SyncSimpleSliders();
                RefreshSimpleSteps(force: true);
            }
            pnlSimple.Visible = simple;
            if (simple) pnlSimple.BringToFront();
            pnlStyleBar.BringToFront();
            if (pnlPreviewCard.Visible) pnlPreviewCard.BringToFront();
            btnSimpleToggle.Text = SimplePanel.ToggleText(simple);
            btnSimpleToggle.BackColor = simple
                ? UiColors.ButtonOff : UiColors.Go;
            if (simple) RefreshSimpleStyleCard();
            UpdateLearnTip();
            LearnViewChanged(); // same step, card and holes for the other view
        }

        // ---------------- D44: track pictures, steps per track, click = listen ----------------

        private void BuildSimpleTrackTabs()
        {
            for (var t = 0; t < SimplePanel.Tracks.Length; t++)
            {
                var track = SimplePanel.Tracks[t];
                var tab = new Button
                {
                    Text = SimplePanel.TrackName(track),
                    TextImageRelation = TextImageRelation.ImageBeforeText,
                    Location = SimplePanel.TrackRowSlot(SimplePanel.TabSlot(track)).Location,
                    Size = SimplePanel.TrackRowSlot(SimplePanel.TabSlot(track)).Size,
                    FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                    Font = new Font("Segoe UI", UiFonts.Title, FontStyle.Bold),
                };
                UiTheme.Picture(tab, () => SimplePictures.Track(track, UiScaler.Px(52)));
                tab.Click += (_, _) => { SelectSimpleTrack(track); PlaySimpleTrackSound(track); };
                keyTips.SetToolTip(tab, $"The big steps play the {SimplePanel.TrackName(track).ToLowerInvariant()}.");
                simpleTrackTabs[track] = tab;
                pnlSimple.Controls.Add(tab);
            }
            SelectSimpleTrack(SimpleTrack.Bass);

            // D51: 🎲 Surprise, right of the track pictures.
            var dice = new Button
            {
                Text = "Surprise", Image = SimplePictures.Dice(UiScaler.Px(52)),
                TextImageRelation = TextImageRelation.ImageBeforeText,
                Location = SimplePanel.TrackRowSlot(SimplePanel.SurpriseSlot).Location,
                Size = SimplePanel.TrackRowSlot(SimplePanel.SurpriseSlot).Size,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                BackColor = Color.FromArgb(120, 70, 160), Font = new Font("Segoe UI", UiFonts.Title, FontStyle.Bold),
            };
            dice.FlatAppearance.BorderColor = UiColors.Text;
            dice.Click += (_, _) => SurpriseSimple();
            keyTips.SetToolTip(dice, Core.UiText.SurpriseTip);
            pnlSimple.Controls.Add(dice);
            BuildSimpleSwitches();
            BuildSimpleMicLoop();
        }

        /// <summary>D51: vary the style's own groove; one ↶ step.</summary>
        private void SurpriseSimple()
        {
            var choice = synthEngine.Sequencer.CurrentPatternChoice; // once: a chain switches it
            var input = SurpriseBase(choice);
            var scale = RecipeLoader.ScaleDegrees(simpleStyleEntry?.Recipe.Music?.Scale);
            var result = SurpriseGroove.Vary(input, scale, surpriseRandom);
            undoHistory.SetNextLabel("Surprise");
            synthEngine.Sequencer.ImportPattern(choice, result.Bass);
            var lanes = new[] { DrumInstrument.Kick, DrumInstrument.Snare, DrumInstrument.HiHat, DrumInstrument.Clap };
            var styleLevels = StyleBarPanel.DrumLevels(simpleStyleEntry?.Recipe.Lanes?.Drums);
            for (int l = 0; l < 4; l++)
                synthEngine.Drums.ImportLane(lanes[l], result.Drums[l], SurpriseGroove.LevelsFor(input.Drums[l],
                    styleLevels[l] is { Length: 16 } own ? own : synthEngine.Drums.ExportLaneLevels(lanes[l]))); // D111
            UpdateAllStepButtons();
            RefreshSimpleSteps(force: true);
            lblStatusBar.Text = Core.UiText.SurpriseNewVariationTakes;
        }

        /// <summary>The style's original groove (D51), so clicks never drift; without a style the current one.</summary>
        private SurpriseInput SurpriseBase(SequencerPatternChoice choice)
        {
            var lanes = new[] { DrumInstrument.Kick, DrumInstrument.Snare, DrumInstrument.HiHat, DrumInstrument.Clap };
            var current = new SurpriseInput(
                synthEngine.Sequencer.ExportPattern(choice),
                lanes.Select(l => synthEngine.Drums.ExportLane(l)).ToArray());
            var recipe = simpleStyleEntry?.Recipe;
            if (recipe?.Lanes is not { } recipeLanes) return current;
            var line = choice == SequencerPatternChoice.PatternA ? recipeLanes.Bass : recipeLanes.BassB; // D133: B stays B
            var bass = line != null ? StyleBarPanel.BassSteps(line) : current.Bass;
            var d = recipeLanes.Drums;
            System.Collections.Generic.IReadOnlyList<double>?[] recipeDrums = { d?.Kick, d?.Snare, d?.Hat, d?.Clap };
            var drums = Enumerable.Range(0, 4)
                .Select(i => recipeDrums[i] is { Count: 16 } lane ? StyleBarPanel.DrumSteps(lane) : current.Drums[i]).ToArray();
            return new SurpriseInput(bass.Length == 16 ? bass : current.Bass, drums);
        }

        // ---------------- D52 – D54: background ----------------

        private StyleEffect styleEffect = null!; // D113: what the Effect slider changes in the style on the card

        private void LoadStyleEffect(RecipeLibraryEntry? entry)
        {
            styleEffect = StyleEffectOf(entry);
            keyTips.SetToolTip(trkSimpleEffect, UiText.EffectTip(styleEffect.Describe()));
        }

        /// <summary>The middle of the slider is the style as saved: its complete sound (own sounds) or its plan.</summary>
        private StyleEffect StyleEffectOf(RecipeLibraryEntry? entry)
        {
            if (entry == null) return StyleEffect.For(null, a => parameterRegistry.Get(a).Default);
            var full = RecipeImport.FullState(entry.Recipe);
            var plan = recipeApplier.Plan(RecipeResolver.Resolve(entry.Recipe)).ParameterChanges;
            return StyleEffect.For(entry.Recipe.Raw, a => full != null ? PresetParameters.Read(full, parameterRegistry.Get(a))
                : plan.TryGetValue(a, out double value) ? value : parameterRegistry.Get(a).Default);
        }

        private void SetStyleEffect(int position)
        {
            EndLoud(); // the slider moved by hand
            undoHistory.SetNextLabel(UiText.Effect);
            parameterWriter.Apply(styleEffect.Values(position));
            if (synthEngine.Groovebox.VoiceEffect != VoiceEffect.Normal)
                synthEngine.Groovebox.VoiceLevel = StyleEffect.VoiceLevel(position);
            lblStatusBar.Text = UiText.EffectMoved(position - StyleEffect.Middle);
        }

        /// <summary>D113: 💾 Save and ⬆ Export keep what the Effect slider does.</summary>
        private System.Text.Json.Nodes.JsonNode? CurrentEffect() =>
            FindStyleEntry(currentStyleId) is { } entry ? StyleEffectOf(entry).ToJson() : null;

        /// <summary>D53: the applied style's backdrop block, kept by 💾 Save and ⬆ Export; null = none.</summary>
        private System.Text.Json.JsonElement? CurrentBackdrop()
        {
            var entry = simpleStyleEntry?.Id == currentStyleId ? simpleStyleEntry : FindStyleEntry(currentStyleId);
            return entry != null && entry.Recipe.Raw.ValueKind == System.Text.Json.JsonValueKind.Object
                && entry.Recipe.Raw.TryGetProperty("backdrop", out var b) ? b : null;
        }

        private static RecipeLibraryEntry? FindStyleEntry(string? id)
        {
            if (id == null) return null;
            try { return RecipeLibrary.LoadDefault().Entries.FirstOrDefault(e => e.Id == id); }
            catch (Exception) { return null; }
        }

        private void SetBackdropFor(RecipeLibraryEntry? entry)
        {
            var spec = entry == null ? null : BackdropSpec.Parse(entry.Recipe.Raw);
            backdropScene = spec == null ? null
                : new BackdropScene(spec, (int)(pnlSimple.Width / UiScaler.Factor), (int)(pnlSimple.Height / UiScaler.Factor), seed: entry!.Id.GetHashCode());
            backdropLastMs = simpleClock.Elapsed.TotalMilliseconds;
            pnlSimple.Invalidate();
        }

        private void AnimateBackdrop()
        {
            if (backdropScene == null || !animationOn) return;
            double now = simpleClock.Elapsed.TotalMilliseconds;
            bool running = synthEngine.Sequencer.IsRunning;
            int step = running ? synthEngine.Groovebox.ActiveStepIndex : -1;
            bool newStep = step >= 0 && step != backdropLastStep;
            bool kick = newStep && synthEngine.Drums.GetStep(DrumInstrument.Kick, step);
            bool beat = newStep && SimplePanel.IsBeat(step);
            backdropLastStep = step;
            double filter = (double)Core.SimpleScale.ToPosition(knobCutoff.Value) / Core.SimpleScale.Steps;
            backdropScene.Step((now - backdropLastMs) / 1000.0, knobBpm.Value, kick, beat, filter);
            backdropLastMs = now;
            pnlSimple.Invalidate(false); // the panel only: the steps on top are clipped out
        }

        private void PaintBackdrop(object? sender, PaintEventArgs e)
        {
            if (backdropScene == null || !animationOn) return;
            var g = e.Graphics;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            UiScaler.BeginPaint(g, pnlSimple.ClientSize); // D67
            foreach (var item in backdropScene.Items())
            {
                var color = Color.FromArgb(item.Alpha, UiColors.Drifting(item.Color));
                switch (item.Shape)
                {
                    case "ring":
                        using (var pen = new Pen(color, 2)) g.DrawEllipse(pen, item.X - item.Size, item.Y - item.Size, item.Size * 2, item.Size * 2);
                        break;
                    case "circle":
                    case "dot":
                        using (var brush = new SolidBrush(color)) g.FillEllipse(brush, item.X - item.Size, item.Y - item.Size, item.Size * 2, item.Size * 2);
                        break;
                    case "line":
                        double a = item.Angle * Math.PI / 180;
                        using (var pen = new Pen(color, item.Size) { StartCap = System.Drawing.Drawing2D.LineCap.Round, EndCap = System.Drawing.Drawing2D.LineCap.Round })
                            g.DrawLine(pen, item.X, item.Y, item.X - (float)Math.Cos(a) * item.Length, item.Y - (float)Math.Sin(a) * item.Length);
                        break;
                    case "band":
                        using (var brush = new SolidBrush(color)) g.FillRectangle(brush, item.X - item.Size / 2, item.Y - item.Length / 2, item.Size, item.Length);
                        break;
                    case "wave":
                        var points = new PointF[64];
                        for (int i = 0; i < points.Length; i++)
                        {
                            float x = item.Length * i / (points.Length - 1);
                            points[i] = new PointF(x, item.Y + item.Size * (float)Math.Sin(x / 90f + item.Angle));
                        }
                        using (var pen = new Pen(color, 3)) g.DrawLines(pen, points);
                        break;
                    case "petal": // D55 cherry blossom: a turning petal, Size = long half axis, Length = short one
                    {
                        var state = g.Save();
                        g.TranslateTransform(item.X, item.Y);
                        g.RotateTransform(item.Angle);
                        using (var brush = new SolidBrush(color)) g.FillEllipse(brush, -item.Size, -item.Length, item.Size * 2, item.Length * 2);
                        g.Restore(state);
                        break;
                    }
                    case "square": // D55 Roboter
                        using (var brush = new SolidBrush(color)) g.FillRectangle(brush, item.X - item.Size, item.Y - item.Size, item.Size * 2, item.Size * 2);
                        break;
                    case "grid": // D55 Roboter: Size = cell width, over the whole panel
                        using (var pen = new Pen(color, 1))
                        {
                            for (float x = item.Size; x < pnlSimple.Width; x += item.Size) g.DrawLine(pen, x, 0, x, pnlSimple.Height);
                            for (float y = item.Size; y < pnlSimple.Height; y += item.Size) g.DrawLine(pen, 0, y, pnlSimple.Width, y);
                        }
                        break;
                    case "wheel": // D55 Fahrrad-Flitzer: rim plus four spokes, Angle = how far it turned
                        using (var pen = new Pen(color, 3))
                        {
                            g.DrawEllipse(pen, item.X - item.Size, item.Y - item.Size, item.Size * 2, item.Size * 2);
                            for (int s = 0; s < 4; s++)
                            {
                                double sa = (item.Angle + s * 45) * Math.PI / 180;
                                float sx = (float)Math.Cos(sa) * item.Size, sy = (float)Math.Sin(sa) * item.Size;
                                g.DrawLine(pen, item.X - sx, item.Y - sy, item.X + sx, item.Y + sy);
                            }
                        }
                        break;
                }
            }
        }

        /// <summary>D54: right-click on the style card switches the background on or off for all styles.</summary>
        private void ToggleAnimation()
        {
            animationOn = !animationOn;
            backdropLastMs = simpleClock.Elapsed.TotalMilliseconds;
            pnlSimple.Invalidate();
            lblStatusBar.Text = animationOn ? "Animation on" : "Animation off";
        }

        private void SelectSimpleTrack(SimpleTrack track)
        {
            simpleTrack = track;
            foreach (var (t, tab) in simpleTrackTabs)
            {
                bool picked = t == track;
                tab.BackColor = picked ? SimplePanel.TrackColor(t) : UiColors.Adapt(Color.FromArgb(36, 42, 54));
                tab.FlatAppearance.BorderColor = picked ? UiColors.Text : UiColors.Adapt(Color.FromArgb(60, 68, 84));
                tab.FlatAppearance.BorderSize = picked ? 3 : 1;
            }
            if (simpleSteps[0] != null) RefreshSimpleSteps(force: true);
        }

        private bool IsSimpleStepOn(int step) => SimplePanel.Drum(simpleTrack) is { } drum
            ? synthEngine.Drums.GetStep(drum, step)
            : synthEngine.Sequencer.IsStepActive(step);

        private void ClickSimpleStep(int step)
        {
            if (SimplePanel.Drum(simpleTrack) is { } drum) synthEngine.Drums.ToggleStep(drum, step);
            else synthEngine.Sequencer.ToggleStepActive(step);
            bool on = IsSimpleStepOn(step);
            if (SimplePanel.PlaysOnClick(on, simpleTrack, synthEngine.Sequencer.IsRunning))
            {
                if (SimplePanel.Drum(simpleTrack) is { } hit) synthEngine.Drums.TriggerInstrument(hit);
                else PlaySimpleBassStep(step);
            }
            RefreshSimpleSteps(force: true);
            UpdateAllStepButtons();
        }

        /// <summary>The bass step's note, short, on the bass voice (only while stopped, see PlaysOnClick).</summary>
        private void PlaySimpleBassStep(int step) =>
            PreviewBassNote(synthEngine.Sequencer.StepFrequency(synthEngine.Sequencer.GetStep(step)));

        private System.Windows.Forms.Timer? previewNoteOff;

        /// <summary>
        /// D59: a short bass note for a click. Before, note on and note off went out together and met in
        /// the same audio block, so the note ended before it was heard; the off now follows a timer.
        /// </summary>
        private void PreviewBassNote(double frequency)
        {
            var wave = comboBoxWaveType.SelectedItem is WaveType w ? w : WaveType.Saw;
            previewNoteOff?.Stop();
            synthEngine.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Source = Keys.F24, Frequency = (float)frequency, WaveType = wave, Preview = true });
            previewNoteOff ??= CreatePreviewNoteOffTimer();
            previewNoteOff.Start();
        }

        private System.Windows.Forms.Timer CreatePreviewNoteOffTimer()
        {
            var timer = new System.Windows.Forms.Timer { Interval = SimplePanel.PreviewNoteMs };
            timer.Tick += (_, _) =>
            {
                timer.Stop();
                synthEngine.Enqueue(new NoteCommand { Action = NoteAction.NoteOff, Source = Keys.F24, Preview = true });
            };
            FormClosed += (_, _) => timer.Dispose();
            return timer;
        }

        /// <summary>D59: a track picture plays its sound (the whale its root note while stopped).</summary>
        private void PlaySimpleTrackSound(SimpleTrack track)
        {
            if (!SimplePanel.TabPlaysOnClick(track, synthEngine.Sequencer.IsRunning)) return;
            if (SimplePanel.Drum(track) is { } hit) synthEngine.Drums.TriggerInstrument(hit);
            else PreviewBassNote(synthEngine.Sequencer.BaseRootFrequency * Math.Pow(2.0, synthEngine.Sequencer.TranspositionSemitones / 12.0));
        }

        // ---------------- D48: style card ----------------

        private void BuildSimpleStyleCard()
        {
            pnlSimpleStyle = new Panel
            {
                // D74: narrower than before, KARAOKE sits top row right of the card.
                Location = SimplePanel.StyleCardBounds.Location, Size = SimplePanel.StyleCardBounds.Size,
                Cursor = Cursors.Hand,
                BackColor = UiColors.Adapt(Color.FromArgb(32, 40, 56)),
            };
            picSimpleStyle = new PictureBox
            {
                Location = new Point(0, 0), Size = new Size(156, 84), SizeMode = PictureBoxSizeMode.StretchImage,
            };
            lblSimpleStyleTitle = new Label
            {
                Location = new Point(168, 6), Size = new Size(224, 32), ForeColor = UiColors.Text,
                Font = new Font("Segoe UI", UiFonts.Big, FontStyle.Bold), AutoEllipsis = true,
            };
            lblSimpleStyleLine = new Label
            {
                Location = new Point(168, 40), Size = new Size(224, 42), ForeColor = UiColors.Adapt(Color.FromArgb(200, 215, 230)),
                Font = new Font("Segoe UI", UiFonts.Button), AutoEllipsis = true,
            };
            pnlSimpleStyle.Controls.AddRange(new Control[] { picSimpleStyle, lblSimpleStyleTitle, lblSimpleStyleLine });
            foreach (Control c in new Control[] { pnlSimpleStyle, picSimpleStyle, lblSimpleStyleTitle, lblSimpleStyleLine })
            {
                c.MouseUp += (_, e) =>
                {
                    if (e.Button == MouseButtons.Left) ShowStylePopup();
                    else if (e.Button == MouseButtons.Right) ToggleAnimation(); // D54
                };
                keyTips.SetToolTip(c, Core.UiText.ClickPickStyleRight);
            }
            pnlSimple.Controls.Add(pnlSimpleStyle);
        }

        /// <summary>Fills the card when the applied style changed (cheap compare on each tick).</summary>
        private void RefreshSimpleStyleCard()
        {
            if (pnlSimpleStyle == null || simpleShownStyleId == currentStyleId) return;
            simpleShownStyleId = currentStyleId;
            var entry = FindStyleEntry(currentStyleId);
            simpleStyleEntry = entry;
            SetBackdropFor(entry);
            LoadStyleEffect(entry);
            var old = picSimpleStyle.Image;
            picSimpleStyle.Image = StyleCardImage(entry?.Id ?? "");
            old?.Dispose(); // #28 GDI
            lblSimpleStyleTitle.Text = entry?.Recipe.Title ?? "Pick a style";
            lblSimpleStyleLine.Text = entry != null
                ? SimplePanel.StyleCardLine(entry.Recipe.Explanation.Summary)
                : Core.UiText.ClickHereChooseWhat;
        }
    }
}
