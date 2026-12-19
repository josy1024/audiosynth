using System;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    // #54: oscilloscope + spectrum normalize. Display gain only: these tests
    // pin the gain tracker the two viewers draw with. The audio path never
    // sees this gain.
    public class DisplayGainTests
    {
        private const double Frame = 1024 / 44100.0; // one spectrum FFT frame

        private static float Settle(DisplayGain gain, float peak, double seconds)
        {
            float g = gain.Gain;
            for (double t = 0; t < seconds; t += Frame)
                g = gain.Update(peak, Frame);
            return g;
        }

        [Fact]
        public void QuietSignalIsScaledUpTowardFullHeight()
        {
            var gain = new DisplayGain(targetPeak: 0.85f, initialGain: 2.0f);
            float g = Settle(gain, peak: 0.05f, seconds: 3);
            Assert.True(g > 10f, $"quiet peak should get a big display gain, got {g}");
            Assert.Equal(0.85, 0.05 * g, 2); // peak lands near 85% height
        }

        [Fact]
        public void LoudSignalGainIsReducedAndDoesNotOverflow()
        {
            var gain = new DisplayGain(targetPeak: 0.85f, initialGain: 2.0f);
            float g = Settle(gain, peak: 1.5f, seconds: 1);
            Assert.True(g < 1f, $"loud peak should turn the display gain down, got {g}");
            Assert.True(1.5f * g <= 1.0f, "drawn peak must stay inside the display");
            Assert.Equal(0.85, 1.5 * g, 2);
        }

        [Fact]
        public void SilenceStaysFlatAndGainReturnsToRest()
        {
            var gain = new DisplayGain(targetPeak: 0.85f, initialGain: 2.0f);
            Settle(gain, peak: 0.05f, seconds: 3); // gain wound up by a quiet style
            Assert.True(gain.Gain > 10f);

            // Silence / dither below the floor: no noise blow-up, gain eases
            // back to rest instead of chasing the floor up to MaxGain.
            float g = Settle(gain, peak: 0.001f, seconds: 3);
            Assert.Equal(2.0, g, 1);
            Assert.True(0.001f * g < 0.01f, "silence must stay visually flat");
        }

        [Fact]
        public void ReleaseRecoversAfterALoudHit()
        {
            var gain = new DisplayGain(targetPeak: 0.85f, initialGain: 2.0f);
            Settle(gain, peak: 1.5f, seconds: 1); // loud hit pins gain low...
            float g = Settle(gain, peak: 0.1f, seconds: 3); // ...quiet passage after
            Assert.Equal(0.85, 0.1 * g, 2); // recovered: quiet fills height again
        }

        [Fact]
        public void AttackIsFasterThanRelease()
        {
            var down = new DisplayGain(targetPeak: 0.85f, initialGain: 2.0f);
            float afterLoud = down.Update(peak: 1.5f, elapsedSeconds: 0.1);
            var up = new DisplayGain(targetPeak: 0.85f, initialGain: 2.0f);
            float afterQuiet = up.Update(peak: 0.05f, elapsedSeconds: 0.1);

            double downMove = Math.Abs(afterLoud - 2.0f) / Math.Abs(0.85f / 1.5f - 2.0f);
            double upMove = Math.Abs(afterQuiet - 2.0f) / Math.Abs(0.85f / 0.05f - 2.0f);
            Assert.True(downMove > upMove * 3,
                $"gain should drop fast ({downMove:P0}) and rise slow ({upMove:P0})");
        }

        [Fact]
        public void GainIsClampedAtBothEnds()
        {
            var quiet = new DisplayGain(targetPeak: 0.85f, initialGain: 1.0f);
            float gQuiet = Settle(quiet, peak: 0.005f, seconds: 5); // just above floor
            Assert.True(gQuiet <= DisplayGain.MaxGain);
            Assert.Equal(DisplayGain.MaxGain, gQuiet, 1);

            var loud = new DisplayGain(targetPeak: 0.90f, initialGain: 1.0f);
            float gLoud = Settle(loud, peak: 10f, seconds: 2);
            Assert.True(gLoud >= DisplayGain.MinGain);
            Assert.Equal(DisplayGain.MinGain, gLoud, 2);
        }

        [Fact]
        public void SpectrumTargetPeakIsRespected()
        {
            var gain = new DisplayGain(targetPeak: 0.90f, initialGain: 1.0f);
            float g = Settle(gain, peak: 0.1f, seconds: 3);
            Assert.Equal(0.90, 0.1 * g, 2);
        }

        [Fact]
        public void BadInputKeepsTheGain()
        {
            var gain = new DisplayGain(targetPeak: 0.85f, initialGain: 2.0f);
            Assert.Equal(2.0f, gain.Update(float.NaN, Frame));
            Assert.Equal(2.0f, gain.Update(float.PositiveInfinity, Frame));
            Assert.Equal(2.0f, gain.Update(0.5f, 0));
            Assert.Equal(2.0f, gain.Update(0.5f, double.NaN));
        }

        [Fact]
        public void LongPauseDoesNotJumpTheGainInOneFrame()
        {
            var gain = new DisplayGain(targetPeak: 0.85f, initialGain: 2.0f);
            float g = gain.Update(peak: 0.05f, elapsedSeconds: 60);
            Assert.True(g < DisplayGain.MaxGain,
                "one frame after a pause must not snap straight to full gain");
        }
    }
}
