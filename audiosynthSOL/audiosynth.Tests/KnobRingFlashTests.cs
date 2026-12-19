using System.Drawing;
using System.Windows.Forms;
using Xunit;

namespace audiosynth.Tests
{
    /// <summary>#76: a click on a knob lights up the knob's own ring (josy's drawn example).</summary>
    public class KnobRingFlashTests
    {
        private sealed class PressableKnob : KnobControl
        {
            public void Press() => OnMouseDown(new MouseEventArgs(MouseButtons.Left, 1, 30, 30, 0));
        }

        [Fact]
        public void AClickOnAKnobLightsItsRing()
        {
            using var form = new Form();
            var knob = new PressableKnob { Size = new Size(76, 80) };
            form.Controls.Add(knob);
            ClickFlash.Attach(form);
            Assert.Equal(0f, knob.FlashLevel);
            knob.Press();
            Assert.Equal(1f, knob.FlashLevel);
        }

        [Fact]
        public void TheRingFadesOut()
        {
            using var knob = new KnobControl();
            knob.FlashRing();
            knob.AdvanceFlash(KnobControl.FlashMs / 2);
            Assert.InRange(knob.FlashLevel, 0.4f, 0.6f);
            knob.AdvanceFlash(KnobControl.FlashMs);
            Assert.Equal(0f, knob.FlashLevel);
        }

        [Fact]
        public void TheRingSitsAroundTheDialInsideTheKnob()
        {
            // Same geometry as OnPaint for a mixer-size knob (76 x 80): dial 42 px, value arc 50 px.
            var arc = new RectangleF(13, 12, 50, 50);
            var ring = KnobControl.FlashRingBounds(arc);
            Assert.True(ring.Contains(arc));
            Assert.True(new RectangleF(0, 0, 76, 80).Contains(ring), $"ring {ring} leaves the knob");
        }
    }
}
