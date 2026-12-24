using System;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    /// <summary>METAL (D36): FM metal layer on the bass.</summary>
    public class MetalTests
    {
        private const int Rate = 44100;

        private static float[] Play(float metal, double ratio = 3.5, int samples = 8192)
        {
            var v = new MonoBassVoice(Rate) { CutoffBypassed = true, AmpAttack = 0.001f, MetalAmount = metal, MetalRatio = ratio };
            v.NoteOn(110);
            var buf = new float[samples];
            v.Read(buf, 0, samples);
            return buf;
        }

        /// <summary>Magnitude of one frequency (single DFT bin, Hann window).</summary>
        private static double At(float[] x, double hz)
        {
            double re = 0, im = 0;
            for (int i = 0; i < x.Length; i++)
            {
                double w = 0.5 - 0.5 * Math.Cos(2 * Math.PI * i / (x.Length - 1));
                double a = 2 * Math.PI * hz * i / Rate;
                re += x[i] * w * Math.Cos(a); im -= x[i] * w * Math.Sin(a);
            }
            return Math.Sqrt(re * re + im * im) / x.Length;
        }

        [Fact]
        public void AtZeroTheBassIsExactlyTodays()
        {
            var before = new MonoBassVoice(Rate) { CutoffBypassed = true, AmpAttack = 0.001f };
            before.NoteOn(110);
            var a = new float[4096];
            before.Read(a, 0, a.Length);
            Assert.Equal(a, Play(0f, samples: 4096));
        }

        [Fact]
        public void MetalAddsPartialsThatAreNotHarmonics()
        {
            // 110 Hz with ratio 3.5: sidebands at 110 + 385 = 495 Hz, between the harmonics 440 and 550.
            double plain = At(Play(0f), 495), metal = At(Play(1f), 495);
            Assert.True(metal > 20 * Math.Max(plain, 1e-6), $"plain {plain}, metal {metal}");
        }

        [Fact]
        public void TheStrikeSettles()
        {
            var x = Play(1f, samples: Rate);
            static double Rough(float[] s, int from, int len) { double d = 0; for (int i = from + 1; i < from + len; i++) d += Math.Abs(s[i] - s[i - 1]); return d; }
            // Brighter (more movement per sample) right after the note than half a second later.
            Assert.True(Rough(x, 0, 2048) > 1.3 * Rough(x, Rate / 2, 2048));
        }

        [Fact]
        public void LevelStaysSafe()
        {
            float peak = 0;
            foreach (var s in Play(1f, 2.99, Rate / 2)) peak = Math.Max(peak, Math.Abs(s));
            Assert.InRange(peak, 0.05f, 1.2f);
        }

        [Fact]
        public void RobotStyleSetsMetalAndRatio()
        {
            var resolved = RecipeResolver.Resolve(RecipeLoader.LoadFile(System.IO.Path.Combine(RepoRecipes(), "robot-iron.json")).Recipe!);
            Assert.DoesNotContain(resolved.Substitutions, s => s.Capability == "fmMetal");
            var state = new GrooveboxState(DefaultParameters.CreateRegistry());
            var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(resolved);
            Assert.Equal(72, plan.ParameterChanges["bass.fm.amount"], 3);
            Assert.Equal(3.51, plan.ParameterChanges["bass.fm.ratio"], 3);
        }

        [Fact]
        public void AStyleWithoutFmTurnsMetalOff()
        {
            var resolved = RecipeResolver.Resolve(RecipeLoader.LoadFile(System.IO.Path.Combine(RepoRecipes(), "classic-acid.json")).Recipe!);
            var state = new GrooveboxState(DefaultParameters.CreateRegistry());
            var plan = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { })).Plan(resolved);
            Assert.Equal(0, plan.ParameterChanges["bass.fm.amount"]);
        }

        [Fact]
        public void SavedMetalSurvivesARoundTrip()
        {
            var p = new GrooveboxPreset { MetalAmount = 55, MetalBypassed = true, MetalRatio = 2.99 };
            var json = System.Text.Json.JsonSerializer.Serialize(p, PresetManager.JsonOptions);
            var back = System.Text.Json.JsonSerializer.Deserialize<GrooveboxPreset>(json, PresetManager.JsonOptions)!;
            Assert.Equal(55, back.MetalAmount);
            Assert.True(back.MetalBypassed);
            Assert.Equal(2.99, back.MetalRatio);
        }

        private static string RepoRecipes()
        {
            var dir = AppContext.BaseDirectory;
            while (dir != null && !System.IO.Directory.Exists(System.IO.Path.Combine(dir, "recipes", "style"))) dir = System.IO.Path.GetDirectoryName(dir);
            return System.IO.Path.Combine(dir!, "recipes", "style");
        }
    }
}
