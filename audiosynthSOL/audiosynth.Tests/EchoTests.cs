using System;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    /// <summary>ECHO (D35): tempo-synced echo behind one knob.</summary>
    public class EchoTests
    {
        private const int Rate = 44100;

        /// <summary>Feeds one click and returns the left/right output.</summary>
        private static (float[] L, float[] R) Click(Echo e, int samples)
        {
            var l = new float[samples]; var r = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float a = i == 0 ? 1f : 0f, b = a;
                e.Process(ref a, ref b);
                l[i] = a; r[i] = b;
            }
            return (l, r);
        }

        private static int Loudest(float[] x, int from, int to)
        {
            int best = from;
            for (int i = from; i < to; i++) if (Math.Abs(x[i]) > Math.Abs(x[best])) best = i;
            return best;
        }

        [Fact]
        public void AtZeroTheSignalPassesUntouched()
        {
            var e = new Echo(Rate);
            float l = 0.3f, r = -0.2f;
            e.Process(ref l, ref r);
            Assert.Equal(0.3f, l);
            Assert.Equal(-0.2f, r);
        }

        [Fact]
        public void TheFirstRepeatLandsOnTheBeatGrid()
        {
            // 120 BPM, 3/16 = 3 x 125 ms = 375 ms = 16537.5 samples.
            var e = new Echo(Rate) { Amount = 80, Bpm = 120, Sixteenths = 3 };
            var (l, _) = Click(e, 30000);
            int at = Loudest(l, 1000, 30000);
            Assert.InRange(at, 16530, 16545);
        }

        [Fact]
        public void TheTimeFollowsTheTempo()
        {
            var slow = new Echo(Rate) { Amount = 80, Bpm = 100, Sixteenths = 2 };   // 300 ms
            var fast = new Echo(Rate) { Amount = 80, Bpm = 150, Sixteenths = 2 };   // 200 ms
            Assert.Equal(0.3 * Rate, slow.TargetSamples(), 1);
            Assert.Equal(0.2 * Rate, fast.TargetSamples(), 1);
        }

        [Fact]
        public void RepeatsBounceLeftRightAndDieOut()
        {
            var e = new Echo(Rate) { Amount = 100, Bpm = 120, Sixteenths = 2 };      // 250 ms = 11025
            var (l, r) = Click(e, Rate * 8);
            Assert.True(Math.Abs(l[11025]) > 0.05f, "first repeat on the left");
            Assert.True(Math.Abs(r[22050]) > Math.Abs(l[22050]), "second repeat on the right");
            float tail = 0;
            for (int i = Rate * 7; i < Rate * 8; i++) tail = Math.Max(tail, Math.Max(Math.Abs(l[i]), Math.Abs(r[i])));
            Assert.True(tail < 0.001f, $"still {tail} after 7 s");
        }

        [Fact]
        public void MoreKnobMeansMoreRepeats()
        {
            Assert.True(Echo.FeedbackFor(100) > Echo.FeedbackFor(20));
            Assert.True(Echo.FeedbackFor(100) < 1f);
        }

        [Fact]
        public void TurningItOffEmptiesTheEchoSoNoOldRepeatReturns()
        {
            var e = new Echo(Rate) { Amount = 80, Bpm = 120, Sixteenths = 4 };
            Click(e, 3000);                      // click is in the line, first repeat not out yet
            e.Amount = 0;
            Click(e, 12000);                     // fades out (~0.17 s) and clears
            e.Amount = 80;
            var (l, r) = Click(e, Rate);         // this run's own click repeats at 22050
            for (int i = 1; i < 20000; i++) { Assert.True(Math.Abs(l[i]) < 1e-6f, $"old repeat at {i}"); Assert.True(Math.Abs(r[i]) < 1e-6f); }
        }

        [Theory]
        [InlineData("3/16", 3)]
        [InlineData("1/8", 2)]
        [InlineData("1/4", 4)]
        [InlineData("1/2", 8)]
        [InlineData("dotted", 3)]
        [InlineData(null, 3)]
        public void RecipeTimesBecomeSixteenths(string? time, double sixteenths) =>
            Assert.Equal(sixteenths, Echo.ParseTime(time));

        [Fact]
        public void ATempoChangeGlidesWithoutJumps()
        {
            var e = new Echo(Rate) { Amount = 80, Bpm = 120, Sixteenths = 3 };
            float last = 0, maxStep = 0;
            for (int i = 0; i < Rate * 2; i++)
            {
                if (i == Rate) e.Bpm = 90;
                float a = MathF.Sin(i * 2 * MathF.PI * 220 / Rate) * 0.5f, b = a;
                e.Process(ref a, ref b);
                if (i > 0) maxStep = Math.Max(maxStep, Math.Abs(a - last));
                last = a;
            }
            Assert.True(maxStep < 0.2f, $"jump {maxStep}");
        }

        [Fact]
        public void SavedEchoSurvivesARoundTrip()
        {
            var p = new GrooveboxPreset { EchoAmount = 42, EchoBypassed = true, EchoSixteenths = 2 };
            var json = System.Text.Json.JsonSerializer.Serialize(p, PresetManager.JsonOptions);
            var back = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>(json, PresetManager.JsonOptions)!;
            Assert.Equal(42, back.EchoAmount);
            Assert.True(back.EchoBypassed);
            Assert.Equal(2, back.EchoSixteenths);
        }
    }
}
