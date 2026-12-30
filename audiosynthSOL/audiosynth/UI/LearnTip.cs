using System;
using System.Drawing;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>
    /// The tip at the start (docs/specs/learn-path.md D138): asks once per start whether to go through the learning path.
    /// It hangs under "? Help", where the path lives, over the visualizers. It is no dialog: everything else works on.
    /// </summary>
    public sealed class LearnTip : Panel
    {
        /// <summary>At 100 %. In SIMPLE it lies on the style card only, never on Play, Kit or Voice.</summary>
        public static readonly Rectangle Place = new(TopBar.Help, 62, 340, 96);

        private readonly Label text = new();
        private readonly Button go;

        public event Action? GoClicked, LaterClicked, NeverClicked;

        public LearnTip()
        {
            Bounds = Place;
            BackColor = UiColors.Adapt(Color.FromArgb(32, 40, 56)); // like the card of a step
            BorderStyle = BorderStyle.FixedSingle;
            Visible = false;
            text.Bounds = new Rectangle(10, 6, 318, 44);
            text.ForeColor = UiColors.Text;
            text.Font = new Font("Segoe UI", UiFonts.Normal);
            go = Choice(UiText.LearnStart, 10, 90, Color.FromArgb(38, 140, 70), () => GoClicked?.Invoke());
            Controls.AddRange(new Control[]
            {
                text, go,
                Choice(UiText.LearnTipLater, 106, 80, UiColors.Adapt(Color.FromArgb(70, 78, 96)), () => LaterClicked?.Invoke()),
                Choice(UiText.LearnTipNever, 192, 136, UiColors.Adapt(Color.FromArgb(70, 78, 96)), () => NeverClicked?.Invoke()),
            });
        }

        public void Ask((int Done, int Of) count)
        {
            text.Text = UiText.LearnTipAsk(count);
            go.Text = count.Done == 0 ? UiText.LearnStart : UiText.LearnContinue;
        }

        private static Button Choice(string text, int x, int width, Color back, Action click)
        {
            var b = new Button
            {
                Text = text, Bounds = new Rectangle(x, 54, width, 32), FlatStyle = FlatStyle.Flat, TabStop = false,
                BackColor = back, ForeColor = UiColors.TextOn(back), Font = new Font("Segoe UI", UiFonts.Normal, FontStyle.Bold),
            };
            b.FlatAppearance.BorderSize = 0;
            b.Click += (_, _) => click();
            return b;
        }
    }
}
