using System;
using System.Drawing;
using System.Windows.Forms;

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

        private void BuildSimpleMode()
        {
            btnSimpleToggle = new Button
            {
                Text = "Einfach", Location = new Point(ClientSize.Width - 220, 8),
                Size = new Size(100, 38), FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White, BackColor = Color.FromArgb(52, 64, 96),
                Font = new Font("Segoe UI", 10F, FontStyle.Bold), TabStop = false,
                Anchor = AnchorStyles.Top | AnchorStyles.Right,
            };
            btnSimpleToggle.Click += (_, _) => SetSimpleMode(!simpleMode);
            pnlStyleBar.Controls.Add(btnSimpleToggle);
            var ext = new Button
            {
                Text = "Erweitert", Location = new Point(ClientSize.Width - 112, 8),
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
                    RefreshSimpleSteps();
                    UpdateAllStepButtons();
                };
                pnlSimple.Controls.Add(simpleSteps[i]);
            }

            trkSimpleTempo = SimpleSlider("Tempo", 430, 60, 200, (int)knobBpm.Value,
                v => { knobBpm.Value = v; });
            trkSimpleKlang = SimpleSlider("Klang", 510, 40, 5000, (int)knobCutoff.Value,
                v => { knobCutoff.Value = v; });
            trkSimpleVolume = SimpleSlider("Lautstärke", 590, 0, 100, (int)knobMasterVol.Value,
                v => { knobMasterVol.Value = v; });

            Controls.Add(pnlSimple);
            var refresh = new System.Windows.Forms.Timer { Interval = 250 };
            refresh.Tick += (_, _) =>
            {
                if (!simpleMode) return;
                RefreshSimpleSteps();
                trkSimpleTempo.Value = Math.Clamp((int)knobBpm.Value, 60, 200);
                trkSimpleVolume.Value = Math.Clamp((int)knobMasterVol.Value, 0, 100);
            };
            refresh.Start();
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
            trk.ValueChanged += (_, _) => apply(trk.Value);
            pnlSimple.Controls.Add(trk);
            return trk;
        }

        private void RefreshSimpleSteps()
        {
            for (var i = 0; i < 16; i++)
            {
                var active = synthEngine.Sequencer.IsStepActive(i);
                simpleSteps[i].BackColor = active
                    ? Color.FromArgb(46, 125, 82) : Color.FromArgb(42, 48, 60);
                simpleSteps[i].Text = active ? "●" : "○";
            }
        }

        private void SetSimpleMode(bool simple)
        {
            simpleMode = simple;
            if (simple)
            {
                trkSimpleTempo.Value = Math.Clamp((int)knobBpm.Value, 60, 200);
                trkSimpleKlang.Value = Math.Clamp((int)knobCutoff.Value, 40, 5000);
                trkSimpleVolume.Value = Math.Clamp((int)knobMasterVol.Value, 0, 100);
                RefreshSimpleSteps();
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
