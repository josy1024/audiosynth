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
        private bool syncingSimple;          // true while the sliders follow the knobs (no echo back)
        private int simpleDrawnStep = int.MinValue;
        private int simpleDrawnBits = -1;

        private void BuildSimpleMode()
        {
            btnSimpleToggle = new Button
            {
                Text = UiText.Simple, Location = new Point(ClientSize.Width - 220, 8),
                Size = new Size(100, 38), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Color.FromArgb(52, 64, 96),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold), TabStop = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            btnSimpleToggle.Click += (_, _) => SetSimpleMode(!simpleMode);
            pnlStyleBar.Controls.Add(btnSimpleToggle);
            var ext = new Button
            {
                Text = UiText.Advanced, Location = new Point(ClientSize.Width - 112, 8),
                Size = new Size(104, 38), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Color.FromArgb(38, 92, 64),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold), TabStop = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            ext.Click += (_, _) => SetSimpleMode(false);
            pnlStyleBar.Controls.Add(ext);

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
                Text = "▶ / ⏸", Location = new Point(40, 30), Size = new Size(140, 64),
                FlatStyle = FlatStyle.Flat, ForeColor = Color.White,
                BackColor = Color.FromArgb(38, 92, 64),
                Font = new Font("Segoe UI", 18F, FontStyle.Bold), TabStop = false,
            };
            play.Click += (_, _) => btnSeqPlayStop.PerformClick();
            pnlSimple.Controls.Add(play);

            for (var i = 0; i < 16; i++)
            {
                var idx = i;
                simpleSteps[i] = new Button
                {
                    Location = new Point(40 + (i % 8) * 138, 130 + (i / 8) * 138),
                    Size = new Size(126, 126), FlatStyle = FlatStyle.Flat,
                    ForeColor = Color.White, TabStop = false,
                    Font = new Font("Segoe UI", 16F, FontStyle.Bold),
                };
                simpleSteps[i].Click += (_, _) =>
                {
                    synthEngine.Sequencer.ToggleStepActive(idx);
                    RefreshSimpleSteps(force: true);
                    UpdateAllStepButtons();
                };
                pnlSimple.Controls.Add(simpleSteps[i]);
            }

            trkSimpleTempo = SimpleSlider(UiText.Tempo, 430, 60, 200, (int)knobBpm.Value,
                v => { knobBpm.Value = v; });
            trkSimpleKlang = SimpleSlider(UiText.Sound, 510, 0, Core.SimpleScale.Steps,
                Core.SimpleScale.ToPosition(knobCutoff.Value),
                v => { knobCutoff.Value = (float)Core.SimpleScale.ToHz(v); });
            trkSimpleVolume = SimpleSlider(UiText.Volume, 590, 0, 100, (int)knobMasterVol.Value,
                v => { knobMasterVol.Value = v; });

            Controls.Add(pnlSimple);
            // Follow styles, knobs, undo and the playhead while Einfach is shown (#28).
            var refresh = new System.Windows.Forms.Timer { Interval = 50 };
            refresh.Tick += (_, _) =>
            {
                if (!simpleMode) return;
                RefreshSimpleSteps();
                SyncSimpleSliders();
            };
            refresh.Start();
            FormClosed += (_, _) => { refresh.Stop(); refresh.Dispose(); };
        }

        private TrackBar SimpleSlider(string label, int top, int min, int max, int value, Action<int> apply)
        {
            var lbl = new Label
            {
                Text = label, Location = new Point(40, top), AutoSize = true,
                ForeColor = Color.White, Font = new Font("Segoe UI", 16F, FontStyle.Bold),
            };
            pnlSimple.Controls.Add(lbl);
            var trk = new TrackBar
            {
                Location = new Point(240, top), Size = new Size(860, 45),
                Minimum = min, Maximum = max, Value = Math.Clamp(value, min, max),
                TickStyle = TickStyle.None,
            };
            trk.ValueChanged += (_, _) => { if (!syncingSimple) apply(trk.Value); };
            pnlSimple.Controls.Add(trk);
            return trk;
        }

        /// <summary>Sliders show the knob values without writing them back (no rounding of
        /// BPM, no extra undo entries).</summary>
        private void SyncSimpleSliders()
        {
            syncingSimple = true;
            try
            {
                SetIfDifferent(trkSimpleTempo, (int)Math.Round(knobBpm.Value));
                SetIfDifferent(trkSimpleKlang, Core.SimpleScale.ToPosition(knobCutoff.Value));
                SetIfDifferent(trkSimpleVolume, (int)Math.Round(knobMasterVol.Value));
            }
            finally { syncingSimple = false; }
        }

        private static void SetIfDifferent(TrackBar trk, int value)
        {
            value = Math.Clamp(value, trk.Minimum, trk.Maximum);
            if (trk.Value != value) trk.Value = value;
        }

        /// <summary>Big steps: on/off plus the playhead while the loop runs.
        /// Redraws only when a step or the playhead changed.</summary>
        private void RefreshSimpleSteps(bool force = false)
        {
            var bits = 0;
            for (var i = 0; i < 16; i++)
                if (synthEngine.Sequencer.IsStepActive(i)) bits |= 1 << i;
            var playhead = synthEngine.Sequencer.IsRunning ? synthEngine.Groovebox.ActiveStepIndex : -1;
            if (!force && bits == simpleDrawnBits && playhead == simpleDrawnStep) return;
            simpleDrawnBits = bits;
            simpleDrawnStep = playhead;
            for (var i = 0; i < 16; i++)
            {
                var active = (bits & (1 << i)) != 0;
                var here = i == playhead;
                // Same playhead as the main step grid (lime, black text).
                simpleSteps[i].BackColor = here ? Color.FromArgb(80, 255, 120)
                    : active ? Color.FromArgb(46, 125, 82) : Color.FromArgb(42, 48, 60);
                simpleSteps[i].ForeColor = here ? Color.Black : Color.White;
                simpleSteps[i].Text = active ? "●" : "○";
            }
        }

        private void SetSimpleMode(bool simple)
        {
            simpleMode = simple;
            if (simple)
            {
                SyncSimpleSliders();
                RefreshSimpleSteps(force: true);
            }
            pnlSimple.Visible = simple;
            if (simple) pnlSimple.BringToFront();
            pnlStyleBar.BringToFront();
            if (pnlPreviewCard.Visible) pnlPreviewCard.BringToFront();
            btnSimpleToggle.BackColor = simple
                ? Color.FromArgb(38, 92, 64) : Color.FromArgb(52, 64, 96);
        }
    }
}
