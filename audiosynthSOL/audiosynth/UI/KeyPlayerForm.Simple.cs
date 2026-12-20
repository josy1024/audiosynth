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
        private Panel pnlSimple = null!;
        private Button btnSimpleToggle = null!;
        private bool simpleMode;
        private readonly Button[] simpleSteps = new Button[16];
        private TrackBar trkSimpleTempo = null!;
        private TrackBar trkSimpleKlang = null!;
        private TrackBar trkSimpleVolume = null!;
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

        private void BuildSimpleMode()
        {
            // D45: one button switches the view and says where it goes; F2 too.
            btnSimpleToggle = new Button
            {
                Text = SimplePanel.ToggleText(false), Location = new Point(ClientSize.Width - 220, 8),
                Size = new Size(212, 38), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Color.FromArgb(38, 92, 64),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold), TabStop = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            btnSimpleToggle.Click += (_, _) => SetSimpleMode(!simpleMode);
            keyTips.SetToolTip(btnSimpleToggle, "Switch between SIMPLE and ADVANCED (F2).");
            pnlStyleBar.Controls.Add(btnSimpleToggle);

            // D34: ◀ ▶ apply the previous / next style, only in SIMPLE, left of SIMPLE (the window edge is right of ADVANCED).
            btnStylePrev = StyleArrow("◀", ClientSize.Width - 316, -1);
            btnStyleNext = StyleArrow("▶", ClientSize.Width - 268, +1);

            pnlSimple = new Panel
            {
                Location = new Point(0, 58),
                Size = new Size(ClientSize.Width, ClientSize.Height - 58),
                BackColor = Color.FromArgb(20, 25, 34),
                Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right | AnchorStyles.Bottom,
            };
            var play = new Button
            {
                Text = "▶ / ⏸", Location = new Point(40, 12), Size = new Size(130, 84),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = Color.FromArgb(38, 92, 64),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold), TabStop = false,
            };
            play.Click += (_, _) => btnSeqPlayStop.PerformClick();
            keyTips.SetToolTip(play, "Play / stop the loop.");
            pnlSimple.Controls.Add(play);
            BuildSimpleStyleCard();
            BuildSimpleTrackTabs();
            BuildSimpleActions();

            // D44: beat numbers 1 · 2 · 3 · 4 above the groups of four steps.
            for (var beat = 1; beat <= 4; beat++)
                pnlSimple.Controls.Add(new Label
                {
                    Text = beat.ToString(), Location = SimplePanel.BeatLabelLocation(beat), AutoSize = true,
                    ForeColor = Color.FromArgb(159, 179, 200), Font = new Font("Segoe UI", 11F, FontStyle.Bold),
                });

            for (var i = 0; i < 16; i++)
            {
                var idx = i;
                simpleSteps[i] = new Button
                {
                    Location = SimplePanel.StepLocation(i),
                    Size = new Size(SimplePanel.StepSize, SimplePanel.StepSize), FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White, TabStop = false,
                    Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                };
                if (SimplePanel.IsBeat(i))
                {
                    simpleSteps[i].FlatAppearance.BorderColor = Color.FromArgb(159, 179, 200);
                    simpleSteps[i].FlatAppearance.BorderSize = 3;
                }
                simpleSteps[i].Click += (_, _) => ClickSimpleStep(idx);
                pnlSimple.Controls.Add(simpleSteps[i]);
            }

            trkSimpleTempo = SimpleSlider(UiText.Tempo, 448, 60, 200, (int)knobBpm.Value,
                v => { knobBpm.Value = v; }, "tempo").Track;
            trkSimpleKlang = SimpleSlider(UiText.Sound, 510, 0, Core.SimpleScale.Steps,
                Core.SimpleScale.ToPosition(knobCutoff.Value),
                v => { knobCutoff.Value = (float)Core.SimpleScale.ToHz(v); }, "sound").Track;
            (trkSimpleVolume, lblSimpleVolume) = SimpleSlider(UiText.Volume, 572, 0, 100, (int)knobMasterVol.Value,
                v => { knobMasterVol.Value = v; }, "volume");
            // Right-click Volume (slider or label) = mute everything, same flag as MASTER (josy 2026-12-19)
            void ToggleMasterMute(object? s, MouseEventArgs e)
            {
                if (e.Button == MouseButtons.Right) knobMasterVol.IsBypassed = !knobMasterVol.IsBypassed;
            }
            trkSimpleVolume.MouseDown += ToggleMasterMute;
            lblSimpleVolume.MouseDown += ToggleMasterMute;
            RefreshSimpleMuteLabel();

            Controls.Add(pnlSimple);
            // Follow styles, knobs, undo and the playhead while Einfach is shown (#28).
            var refresh = new System.Windows.Forms.Timer { Interval = 50 };
            refresh.Tick += (_, _) =>
            {
                if (!simpleMode) return;
                RefreshSimpleSteps();
                SyncSimpleSliders();
                RefreshSimpleStyleCard();
            };
            refresh.Start();
            FormClosed += (_, _) => { refresh.Stop(); refresh.Dispose(); };
        }

        /// <summary>Reset Drums / Clear All (#113): right of the grid, away from Play, no
        /// confirm dialog — one ↶ step brings the patterns back (D24). The sequencer keeps
        /// running; ADVANCED shows the same cleared state.</summary>
        private void BuildSimpleActions()
        {
            pnlSimple.Controls.Add(SimpleActionButton(
                SimplePanel.ResetDrumsText, SimplePanel.ResetDrumsLocation, SimplePanel.ResetDrumsTip,
                Color.FromArgb(122, 52, 52), () =>
                {
                    undoHistory.SetNextLabel(SimplePanel.ResetDrumsLabel);
                    SimplePanel.ResetDrums(synthEngine.Drums);
                    MarkDrumPatternCustom();
                    RefreshSimpleSteps(force: true);
                    UpdateAllStepButtons();
                    lblStatusBar.Text = "Drums cleared — ↶ brings them back.";
                }));
            pnlSimple.Controls.Add(SimpleActionButton(
                SimplePanel.ClearAllText, SimplePanel.ClearAllLocation, SimplePanel.ClearAllTip,
                Color.FromArgb(84, 44, 66), () =>
                {
                    undoHistory.SetNextLabel(SimplePanel.ClearAllLabel);
                    SimplePanel.ClearAll(synthEngine.Sequencer, synthEngine.Drums, synthEngine.Groovebox.High);
                    MarkDrumPatternCustom();
                    RefreshSimpleSteps(force: true);
                    UpdateAllStepButtons();
                    lblStatusBar.Text = "Bass, HIGH and drums cleared — ↶ brings them back.";
                }));
        }

        private Button SimpleActionButton(string text, Point location, string tip, Color back, Action click)
        {
            var b = new Button
            {
                Text = text, Location = location, Size = SimplePanel.ActionSize,
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White, BackColor = back,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold), TabStop = false,
            };
            b.Click += (_, _) => click();
            keyTips.SetToolTip(b, tip);
            return b;
        }

        private (TrackBar Track, Label Label) SimpleSlider(string label, int top, int min, int max, int value, Action<int> apply, string pictures)
        {
            // D47: a picture at each end (snail ↔ rabbit, moon ↔ sun, small ↔ big speaker).
            var (left, right) = SimplePanel.SliderPictures(pictures);
            foreach (var (picture, x) in new[] { (left, 196), (right, 1112) })
                pnlSimple.Controls.Add(new PictureBox
                {
                    Image = SimplePictures.Slider(picture, 44), Location = new Point(x, top - 6),
                    Size = new Size(44, 44), BackColor = pnlSimple.BackColor,
                });
            var lbl = new Label
            {
                Text = label, Location = new Point(40, top), AutoSize = true,
                ForeColor = Color.White, Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            };
            pnlSimple.Controls.Add(lbl);
            var trk = new TrackBar
            {
                Location = new Point(248, top), Size = new Size(856, 45),
                Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max),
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
            var playhead = SimplePanel.Playhead(synthEngine.Sequencer.IsRunning, synthEngine.Groovebox.ActiveStepIndex);
            if (!SimplePanel.NeedsRedraw(force, bits, playhead, simpleDrawnBits, simpleDrawnStep)) return;
            simpleDrawnBits = bits;
            simpleDrawnStep = playhead;
            for (var i = 0; i < SimplePanel.StepCount; i++)
            {
                var (back, fore, text) = SimplePanel.StepLook(SimplePanel.IsActive(bits, i), i == playhead, simpleTrack, i);
                simpleSteps[i].BackColor = back;
                simpleSteps[i].ForeColor = fore;
                simpleSteps[i].Text = text;
            }
        }

        private Button btnStylePrev = null!;
        private Button btnStyleNext = null!;
        private string? currentStyleId;

        private Button StyleArrow(string text, int x, int direction)
        {
            var b = new Button
            {
                Text = text, Location = new Point(x, 8), Size = new Size(44, 38), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Color.FromArgb(38, 92, 64),
                Font = new Font("Segoe UI", 12F, FontStyle.Bold), TabStop = false, Visible = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => ApplyNeighbourStyle(direction);
            keyTips.SetToolTip(b, direction < 0 ? "Previous style (↶ undoes it)" : "Next style (↶ undoes it)");
            pnlStyleBar.Controls.Add(b);
            return b;
        }

        /// <summary>D34: apply the previous / next style straight away, through the normal preview → apply path (one ↶ step).</summary>
        private void ApplyNeighbourStyle(int direction)
        {
            RecipeLibrary library;
            try { library = RecipeLibrary.Load(RecipeFolders.Default()); }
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
            simpleMode = simple;
            btnStylePrev.Visible = btnStyleNext.Visible = simple;
            if (simple)
            {
                SyncSimpleSliders();
                RefreshSimpleSteps(force: true);
            }
            pnlSimple.Visible = simple;
            if (simple) pnlSimple.BringToFront();
            pnlStyleBar.BringToFront();
            if (pnlPreviewCard.Visible) pnlPreviewCard.BringToFront();
            btnSimpleToggle.Text = SimplePanel.ToggleText(simple);
            btnSimpleToggle.BackColor = simple
                ? Color.FromArgb(52, 64, 96) : Color.FromArgb(38, 92, 64);
            if (simple) RefreshSimpleStyleCard();
        }

        // ---------------- D44: track pictures, steps per track, click = listen ----------------

        private void BuildSimpleTrackTabs()
        {
            for (var t = 0; t < SimplePanel.Tracks.Length; t++)
            {
                var track = SimplePanel.Tracks[t];
                var tab = new Button
                {
                    Text = SimplePanel.TrackName(track), Image = SimplePictures.Track(track, 52),
                    TextImageRelation = TextImageRelation.ImageBeforeText,
                    Location = new Point(40 + t * 176, 106), Size = new Size(164, 64),
                    FlatStyle = FlatStyle.Flat, ForeColor = Color.White, TabStop = false,
                    Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                };
                tab.Click += (_, _) => SelectSimpleTrack(track);
                keyTips.SetToolTip(tab, $"The big steps play the {SimplePanel.TrackName(track).ToLowerInvariant()}.");
                simpleTrackTabs[track] = tab;
                pnlSimple.Controls.Add(tab);
            }
            SelectSimpleTrack(SimpleTrack.Bass);
        }

        private void SelectSimpleTrack(SimpleTrack track)
        {
            simpleTrack = track;
            foreach (var (t, tab) in simpleTrackTabs)
            {
                bool picked = t == track;
                tab.BackColor = picked ? SimplePanel.TrackColor(t) : Color.FromArgb(36, 42, 54);
                tab.FlatAppearance.BorderColor = picked ? Color.White : Color.FromArgb(60, 68, 84);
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
        private void PlaySimpleBassStep(int step)
        {
            var frequency = (float)synthEngine.Sequencer.StepFrequency(synthEngine.Sequencer.GetStep(step));
            var wave = comboBoxWaveType.SelectedItem is WaveType w ? w : WaveType.Saw;
            synthEngine.Enqueue(new NoteCommand { Action = NoteAction.NoteOn, Source = Keys.F24, Frequency = frequency, WaveType = wave });
            synthEngine.Enqueue(new NoteCommand { Action = NoteAction.NoteOff, Source = Keys.F24, ReleaseDelayMs = 220 });
        }

        // ---------------- D48: style card ----------------

        private void BuildSimpleStyleCard()
        {
            pnlSimpleStyle = new Panel
            {
                Location = new Point(428, 12), Size = new Size(742, 84), Cursor = Cursors.Hand,
                BackColor = Color.FromArgb(32, 40, 56),
            };
            picSimpleStyle = new PictureBox
            {
                Location = new Point(0, 0), Size = new Size(156, 84), SizeMode = PictureBoxSizeMode.StretchImage,
            };
            lblSimpleStyleTitle = new Label
            {
                Location = new Point(168, 6), Size = new Size(566, 32), ForeColor = Color.White,
                Font = new Font("Segoe UI", 16F, FontStyle.Bold), AutoEllipsis = true,
            };
            lblSimpleStyleLine = new Label
            {
                Location = new Point(168, 40), Size = new Size(566, 42), ForeColor = Color.FromArgb(200, 215, 230),
                Font = new Font("Segoe UI", 10.5F), AutoEllipsis = true,
            };
            pnlSimpleStyle.Controls.AddRange(new Control[] { picSimpleStyle, lblSimpleStyleTitle, lblSimpleStyleLine });
            foreach (Control c in new Control[] { pnlSimpleStyle, picSimpleStyle, lblSimpleStyleTitle, lblSimpleStyleLine })
            {
                c.Click += (_, _) => ShowStylePopup();
                keyTips.SetToolTip(c, "Click = pick a style.");
            }
            pnlSimple.Controls.Add(pnlSimpleStyle);
        }

        /// <summary>Fills the card when the applied style changed (cheap compare on each tick).</summary>
        private void RefreshSimpleStyleCard()
        {
            if (pnlSimpleStyle == null || simpleShownStyleId == currentStyleId) return;
            simpleShownStyleId = currentStyleId;
            RecipeLibraryEntry? entry = null;
            if (currentStyleId != null)
            {
                try { entry = RecipeLibrary.Load(RecipeFolders.Default()).Entries.FirstOrDefault(e => e.Id == currentStyleId); }
                catch (Exception) { entry = null; }
            }
            var old = picSimpleStyle.Image;
            picSimpleStyle.Image = StyleCardImage(entry?.Id ?? "");
            old?.Dispose(); // #28 GDI
            lblSimpleStyleTitle.Text = entry?.Recipe.Title ?? "Pick a style";
            lblSimpleStyleLine.Text = entry != null
                ? SimplePanel.StyleCardLine(entry.Recipe.Explanation.Summary)
                : "Click here and choose what you want to play.";
        }
    }
}
