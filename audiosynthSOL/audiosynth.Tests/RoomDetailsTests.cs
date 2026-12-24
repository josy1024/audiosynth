using System;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    /// <summary>ROOM details (D37): size, decay, pre-delay; defaults = the room as before.</summary>
    public class RoomDetailsTests
    {
        private static float[] Ring(Reverb r, int samples)
        {
            var o = new float[samples];
            for (int i = 0; i < samples; i++) o[i] = r.Process(i < 400 ? MathF.Sin(i * 0.07f) : 0f);
            return o;
        }

        private static double Energy(float[] x, int from, int to)
        {
            double e = 0;
            for (int i = from; i < to; i++) e += x[i] * x[i];
            return e;
        }

        [Fact]
        public void DefaultsSoundExactlyLikeBefore()
        {
            var plain = new Reverb { Amount = 70 };
            var set = new Reverb { Amount = 70, Size = 50, Decay = 50, PredelayMs = 0 };
            Assert.Equal(Ring(plain, 30000), Ring(set, 30000));
        }

        [Fact]
        public void MoreDecayRingsLonger()
        {
            var shortRoom = Ring(new Reverb { Amount = 70, Decay = 0 }, 60000);
            var longRoom = Ring(new Reverb { Amount = 70, Decay = 100 }, 60000);
            Assert.True(Energy(longRoom, 30000, 60000) > 4 * Energy(shortRoom, 30000, 60000));
        }

        [Fact]
        public void PredelayHoldsTheRoomBack()
        {
            // The first echo of the smallest comb (1422 samples) comes ~50 ms (2205) later.
            var a = Ring(new Reverb { Amount = 100 }, 6000);
            var b = Ring(new Reverb { Amount = 100, PredelayMs = 50 }, 6000);
            static int FirstWet(float[] x) { for (int i = 1000; i < x.Length; i++) if (Math.Abs(x[i]) > 1e-3f) return i; return -1; }
            Assert.InRange(FirstWet(b) - FirstWet(a), 2150, 2260);
        }

        [Fact]
        public void SizeChangesTheRoomWithoutGaps()
        {
            var r = new Reverb { Amount = 70 };
            var small = Ring(new Reverb { Amount = 70, Size = 0 }, 20000);
            var big = Ring(new Reverb { Amount = 70, Size = 100 }, 20000);
            Assert.NotEqual(small, big);
            // Turning SIZE while it rings: no hard jumps.
            float last = 0, maxStep = 0;
            for (int i = 0; i < 40000; i++)
            {
                if (i % 2000 == 0) r.Size = i / 400.0;  // 0 … 100 in steps
                float y = r.Process(MathF.Sin(i * 0.05f) * 0.5f);
                if (i > 0) maxStep = Math.Max(maxStep, Math.Abs(y - last));
                last = y;
            }
            Assert.True(maxStep < 0.5f, $"jump {maxStep}");
        }

        [Fact]
        public void StyleSizeSetsTheSizeKnob()
        {
            var dir = new System.IO.DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
            var recipe = RecipeLoader.LoadFile(System.IO.Path.Combine(dir!.FullName, "recipes", "style", "robot-iron.json")).Recipe!;  // reverb size 0.35
            var state = new GrooveboxState(DefaultParameters.CreateRegistry());
            var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(RecipeResolver.Resolve(recipe));
            Assert.Equal(35, plan.ParameterChanges["fx.reverb.size"], 3);
        }

        [Fact]
        public void SavedDetailsSurviveARoundTripAndOldPresetsKeepTheOldRoom()
        {
            var p = new GrooveboxPreset { ReverbSize = 80, ReverbDecay = 20, ReverbPredelayMs = 35 };
            var json = System.Text.Json.JsonSerializer.Serialize(p, PresetManager.JsonOptions);
            var back = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>(json, PresetManager.JsonOptions)!;
            Assert.Equal((80f, 20f, 35f), (back.ReverbSize, back.ReverbDecay, back.ReverbPredelayMs));
            var old = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>("{}", PresetManager.JsonOptions)!;
            Assert.Equal((50f, 50f, 0f), (old.ReverbSize, old.ReverbDecay, old.ReverbPredelayMs));
        }
    }
}
