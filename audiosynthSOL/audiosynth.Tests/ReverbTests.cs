using System;
using System.IO;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    /// <summary>Phase 2.1 ROOM reverb (D29).</summary>
    public class ReverbTests
    {
        [Fact]
        public void DryPassesAndWetTails()
        {
            var r = new Reverb();
            Assert.Equal(0.5f, r.Process(0.5f));
            r.Amount = 80;
            float peak = 0;
            for (int i = 0; i < 20000; i++) peak = Math.Max(peak, Math.Abs(r.Process(i == 0 ? 1f : 0f)));
            Assert.True(peak > 0.1f);
        }

        [Fact]
        public void CapabilityNative() => Assert.Contains("reverb", AppCapabilities.WireNames);

        private static float[] Ring(Reverb r, int samples)
        {
            var output = new float[samples];
            for (int i = 0; i < samples; i++) output[i] = r.Process(i < 2000 ? MathF.Sin(i * 0.05f) : 0f);
            return output;
        }

        [Fact]
        public void LeftAndRightRoomsDiffer()
        {
            var left = new Reverb(44100, channel: 0) { Amount = 60 };
            var right = new Reverb(44100, channel: 1) { Amount = 60 };
            var l = Ring(left, 8000);
            var r = Ring(right, 8000);
            float maxDiff = 0;
            for (int i = 2000; i < 8000; i++) maxDiff = Math.Max(maxDiff, Math.Abs(l[i] - r[i]));
            Assert.True(maxDiff > 0.01f, $"left and right tails are the same (max diff {maxDiff})");
        }

        [Fact]
        public void TurningOffFadesTheTailInsteadOfCuttingIt()
        {
            var r = new Reverb { Amount = 80 };
            Ring(r, 6000);
            r.Amount = 0;
            float tail = 0;
            for (int i = 0; i < 200; i++) tail = Math.Max(tail, Math.Abs(r.Process(0f)));
            Assert.True(tail > 0.001f, "the room stopped dead when the knob went to 0");
        }

        [Fact]
        public void AnOldTailDoesNotComeBack()
        {
            var r = new Reverb { Amount = 80 };
            Ring(r, 6000);
            r.Amount = 0;
            for (int i = 0; i < 10000; i++) r.Process(0f); // fade out, room emptied
            r.Amount = 80;
            float max = 0;
            for (int i = 0; i < 10000; i++) max = Math.Max(max, Math.Abs(r.Process(0f)));
            Assert.Equal(0f, max);
        }

        [Fact]
        public void SilenceEndsInExactZero()
        {
            var r = new Reverb { Amount = 100 };
            r.Process(1f);
            float last = 1;
            for (int i = 0; i < 1_500_000; i++) last = r.Process(0f);
            Assert.Equal(0f, last); // no endless tiny values (denormals cost CPU on the audio thread)
        }

        [Fact]
        public void RoomIsSavedWithTheSound()
        {
            string path = Path.Combine(Path.GetTempPath(), $"room-{Guid.NewGuid():N}.json");
            try
            {
                PresetManager.SaveToFile(path, new GrooveboxPreset { ReverbAmount = 40f, ReverbBypassed = true });
                var loaded = PresetManager.LoadFromFile(path)!;
                Assert.Equal(40f, loaded.ReverbAmount);
                Assert.True(loaded.ReverbBypassed);

                File.WriteAllText(path, "{\"ReverbAmount\": 250}");
                Assert.Equal(100f, PresetManager.LoadFromFile(path)!.ReverbAmount);
            }
            finally { File.Delete(path); }
        }
    }
}
