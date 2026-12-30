using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// The whole learning path at a glance (docs/specs/learn-path.md D138): every step with a tick, which the player
    /// can set and take back. Laid out at 100 %, two learnings side by side, without scrolling.
    /// </summary>
    public sealed class LearnPathWindow : Form
    {
        private const int Edge = 16, BoxWidth = 400, BoxHeight = 122, HeadHeight = 60, FootHeight = 62;

        private readonly LearnProgress progress;
        private readonly bool simple;
        private readonly List<Action> refresh = new();

        /// <summary>The step to start after closing, null = only looked.</summary>
        public LearnPlace? Chosen { get; private set; }

        /// <param name="change">Runs a change of the progress; the window's owner reports it when saving fails.</param>
        public LearnPathWindow(LearnProgress progress, bool simple, Action<Action> change)
        {
            this.progress = progress;
            this.simple = simple;
            Text = UiText.LearnPathTitle;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            AutoScaleMode = AutoScaleMode.None;
            MaximizeBox = MinimizeBox = ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;

            var learnings = LearnPath.Learnings.Where(l => !simple || l.InSimple).ToList();
            int rows = (learnings.Count + 1) / 2;
            ClientSize = new Size(3 * Edge + 2 * BoxWidth, HeadHeight + rows * (BoxHeight + Edge) + FootHeight - Edge);

            var total = Line("", UiFonts.Big, FontStyle.Bold, UiColors.Text, new Rectangle(Edge, 14, BoxWidth, 34));
            refresh.Add(() => total.Text = UiText.LearnStepsDone(progress.Count(simple)));
            Controls.Add(total);
            int hidden = LearnPath.Learnings.Count - learnings.Count;
            if (hidden > 0)
                Controls.Add(Line(UiText.LearnMoreInAdvanced(hidden), UiFonts.Normal, FontStyle.Regular, UiColors.TextQuiet,
                    new Rectangle(2 * Edge + BoxWidth, 22, BoxWidth, 24)));

            // Down the left column first, so the path reads in its order.
            for (int i = 0; i < learnings.Count; i++)
                Controls.Add(LearningBox(learnings[i], change,
                    new Point(Edge + i / rows * (BoxWidth + Edge), HeadHeight + i % rows * (BoxHeight + Edge))));

            int foot = ClientSize.Height - FootHeight + 12;
            var tip = Tick(UiText.LearnTipAtStart, progress.TipAtStart, new Rectangle(Edge, foot + 6, BoxWidth, 26));
            tip.CheckedChanged += (_, _) => change(() => progress.SetTipAtStart(tip.Checked));
            Controls.Add(tip);
            var close = ActionButton(UiText.LearnPathClose, UiColors.ButtonOff, new Rectangle(ClientSize.Width - Edge - 100, foot, 100, 38));
            close.Click += (_, _) => Close();
            Controls.Add(close);
            CancelButton = close; // Esc
            var go = ActionButton("", UiColors.Go, new Rectangle(close.Left - 12 - 130, foot, 130, 38));
            go.Click += (_, _) => Choose(progress.NextOpen(simple));
            refresh.Add(() =>
            {
                go.Text = progress.Count(simple).Done == 0 ? UiText.LearnStart : UiText.LearnContinue;
                go.Visible = progress.NextOpen(simple) != null;
            });
            Controls.Add(go);

            RefreshTexts();
            UiTheme.Apply(this);
            UiScaler.Apply(this);
        }

        private Panel LearningBox(Learning learning, Action<Action> change, Point at)
        {
            var box = new Panel { Location = at, Size = new Size(BoxWidth, BoxHeight), BackColor = UiColors.Panel };
            box.Controls.Add(Line(learning.Title, UiFonts.Button, FontStyle.Bold, UiColors.Adapt(Color.FromArgb(255, 180, 80)), new Rectangle(12, 8, 200, 24)));
            var count = Line("", UiFonts.Normal, FontStyle.Regular, UiColors.TextQuiet, new Rectangle(214, 10, 86, 22));
            count.TextAlign = ContentAlignment.TopRight;
            refresh.Add(() => count.Text = UiText.LearnCount(progress.Count(learning)));
            box.Controls.Add(count);
            var start = ActionButton(UiText.LearnStart, UiColors.ButtonOff, new Rectangle(BoxWidth - 90, 6, 82, 28));
            start.Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold);
            start.AccessibleName = $"{UiText.LearnStart}: {learning.Title}";
            start.Click += (_, _) => Choose(progress.StartOf(learning));
            box.Controls.Add(start);

            int y = 38;
            foreach (var place in LearnProgress.Places(learning))
            {
                var tick = Tick(learning.Steps[place.StepNumber - 1].For(simple).Question, progress.IsDone(place), new Rectangle(14, y, BoxWidth - 26, 26));
                tick.CheckedChanged += (_, _) => { change(() => progress.Mark(place, tick.Checked)); RefreshTexts(); };
                box.Controls.Add(tick);
                y += 26;
            }
            return box;
        }

        private void Choose(LearnPlace? place)
        {
            Chosen = place;
            Close();
        }

        private void RefreshTexts()
        {
            foreach (var update in refresh) update();
        }

        private static Label Line(string text, float size, FontStyle style, Color color, Rectangle bounds) =>
            new() { Text = text, AutoSize = false, UseMnemonic = false, ForeColor = color, Font = new Font("Segoe UI", size, style), Bounds = bounds };

        private static CheckBox Tick(string text, bool on, Rectangle bounds) => new()
        {
            Text = text, Checked = on, AutoSize = false, UseMnemonic = false, ForeColor = UiColors.Text,
            Font = new Font("Segoe UI", UiFonts.Normal), Bounds = bounds,
        };

        private static Button ActionButton(string text, Color back, Rectangle bounds)
        {
            var b = new Button
            {
                Text = text, FlatStyle = FlatStyle.Flat, BackColor = back, ForeColor = UiColors.TextOn(back),
                Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold), Bounds = bounds,
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }
    }
}
