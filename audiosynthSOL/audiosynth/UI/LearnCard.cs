using System;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>The card of a learning step (docs/specs/learn-path.md D99, D100). A panel of the main window:
    /// it lies in a hole of <see cref="LearnOverlay"/>, so its buttons and the keyboard work as usual.</summary>
    public sealed class LearnCard : Panel
    {
        private static Color NextIdle => UiColors.Adapt(Color.FromArgb(70, 78, 96));
        private static readonly Color NextLit = Color.FromArgb(38, 140, 70);

        private readonly Label title = Line(UiFonts.Normal, FontStyle.Bold, UiColors.Adapt(Color.FromArgb(255, 180, 80)));
        /// <summary>"Step 1 of 3" with its tick (D138). Shows what the progress says, a click only asks for the change.</summary>
        private readonly CheckBox done = new()
        {
            AutoCheck = false, AutoSize = false, TabStop = false, ForeColor = UiColors.TextQuiet, Font = new Font("Segoe UI", UiFonts.Normal),
        };
        private readonly Label question = Line(UiFonts.Big, FontStyle.Bold, UiColors.Text);
        private readonly Label todo = Line(UiFonts.Button, FontStyle.Regular, UiColors.Text);
        private readonly Label why = Line(UiFonts.Button, FontStyle.Regular, UiColors.Adapt(Color.FromArgb(150, 230, 170)));
        private readonly Button back = Action(UiText.LearnBack), next = Action(UiText.LearnNext), more = Action(UiText.LearnMore), close = Action("✕");

        public event Action? BackClicked, NextClicked, MoreClicked, CloseClicked;
        public event Action<bool>? DoneClicked;
        public Control DoneBox => done;

        public LearnCard()
        {
            BackColor = UiColors.Adapt(Color.FromArgb(32, 40, 56));
            BorderStyle = BorderStyle.FixedSingle;
            Visible = false;
            back.Click += (_, _) => BackClicked?.Invoke();
            next.Click += (_, _) => NextClicked?.Invoke();
            more.Click += (_, _) => MoreClicked?.Invoke();
            close.AccessibleName = UiText.LearnClose;
            close.Click += (_, _) => CloseClicked?.Invoke();
            done.Click += (_, _) => DoneClicked?.Invoke(!done.Checked);
            more.BackColor = BackColor;
            more.ForeColor = UiColors.Adapt(Color.FromArgb(140, 190, 255));
            Controls.AddRange(new Control[] { title, done, question, todo, why, back, next, more, close });
        }

        private static Label Line(float size, FontStyle style, Color color) =>
            new() { AutoSize = false, ForeColor = color, Font = new Font("Segoe UI", size, style) };

        private static Button Action(string text)
        {
            var b = new Button
            {
                Text = text, FlatStyle = FlatStyle.Flat, ForeColor = UiColors.TextOn(NextIdle), BackColor = NextIdle,
                Font = new Font("Segoe UI", UiFonts.Button, FontStyle.Bold), TabStop = false,
            };
            b.FlatAppearance.BorderSize = 0;
            return b;
        }

        public void ShowStep(LearnRun run, bool simple, bool isDone)
        {
            var view = run.Step.For(simple);
            bool tried = run.Tried(simple);
            title.Text = run.Learning.Title;
            done.Text = UiText.LearnStepOf(run.StepNumber, run.Learning.Steps.Length);
            done.Checked = isDone;
            question.Text = view.Question;
            todo.Text = view.Try;
            why.Text = tried ? view.Why : "";
            back.Enabled = run.CanGoBack;
            next.Text = run.IsLast(simple) ? UiText.LearnDone : UiText.LearnNext;
            next.BackColor = tried ? NextLit : NextIdle;
        }

        /// <summary>Lays the card out inside <paramref name="bounds"/> (real pixels): wide in SIMPLE, narrow in ADVANCED.</summary>
        public void Arrange(Rectangle bounds)
        {
            Bounds = bounds;
            int P(int px) => UiScaler.Px(px);
            int m = P(16), width = ClientSize.Width - 2 * m, bottom = ClientSize.Height - P(12) - P(38);
            bool narrow = ClientSize.Width < P(500);
            close.Bounds = new Rectangle(ClientSize.Width - P(38), P(6), P(32), P(30));
            title.Bounds = new Rectangle(m, P(10), width - P(148), P(22));
            done.Bounds = new Rectangle(ClientSize.Width - P(156), P(8), P(114), P(26));
            question.Bounds = new Rectangle(m, P(38), width, P(narrow ? 66 : 34));
            todo.Bounds = new Rectangle(m, question.Bottom + P(4), width, P(narrow ? 72 : 28));
            // Narrow: "Read more" gets its own line above Back and Next.
            int moreTop = narrow ? bottom - P(44) : bottom;
            why.Bounds = new Rectangle(m, todo.Bottom + P(4), width, Math.Max(0, moreTop - todo.Bottom - P(8)));
            back.Bounds = new Rectangle(m, bottom, P(100), P(38));
            next.Bounds = new Rectangle(ClientSize.Width - m - P(120), bottom, P(120), P(38));
            more.Bounds = narrow
                ? new Rectangle(m, moreTop, width, P(38))
                : new Rectangle(back.Right + P(12), bottom, next.Left - back.Right - P(24), P(38));
        }
    }
}
