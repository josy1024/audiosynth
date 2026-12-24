using System;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests
{
    /// <summary>HIGH Vox, first slice (loop-pedal spec D18, D25; issue #71).</summary>
    public class HighVoxTests
    {
        private const int Rate = 44100;

        private static SoundRecipe Recipe(string file)
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style")))
                dir = dir.Parent;
            return RecipeLoader.LoadFile(Path.Combine(dir!.FullName, "recipes", "style", file + ".json")).Recipe!;
        }

        private static HighStep[] OneNote(int offset = 12, float gate = 1f, float velocity = 1f)
        {
            var line = new HighStep[16];
            line[0] = new HighStep(true, offset, gate, velocity);
            return line;
        }

        /// <summary>Trigger step 0 and render mono samples (left + right) / 2.</summary>
        private static float[] Render(VoxSettings settings, int samples, HighStep[]? line = null, double rootHz = 110)
        {
            var v = new VoxVoice(Rate) { Settings = settings, Line = line ?? OneNote() };
            v.TriggerStep(0, rootHz, 0, samples);
            var output = new float[samples];
            for (int i = 0; i < samples; i++) { v.Process(out var l, out var r); output[i] = (l + r) * 0.5f; }
            return output;
        }

        private static double Energy(float[] x, double hz, int from)
        {
            // Goertzel power at one frequency over x[from..]
            double w = 2 * Math.PI * hz / Rate, c = 2 * Math.Cos(w), s1 = 0, s2 = 0;
            for (int i = from; i < x.Length; i++) { double s0 = x[i] + c * s1 - s2; s2 = s1; s1 = s0; }
            return s1 * s1 + s2 * s2 - c * s1 * s2;
        }

        [Fact]
        public void VowelsMorphFromAToU()
        {
            Assert.Equal((730f, 1090f, 2440f), VoxVoice.FormantsFor(0f));
            Assert.Equal((300f, 870f, 2240f), VoxVoice.FormantsFor(1f));
            Assert.Equal((270f, 2290f, 3010f), VoxVoice.FormantsFor(0.5f)); // I in the middle
        }

        [Fact]
        public void TheVowelChangesTheSound()
        {
            // Note at 110 Hz: the 1100 Hz harmonic sits on A's F2 (1090 Hz), the 330 Hz one near U's F1 (300 Hz).
            var set = VoxSettings.Default with { Vibrato = 0, Brightness = 0, AttackMs = 5, Sustain = 1 };
            var a = Render(set with { Vowel = 0f }, Rate / 2, rootHz: 55);
            var u = Render(set with { Vowel = 1f }, Rate / 2, rootHz: 55);
            double Ratio(float[] x) => Energy(x, 1100, 4000) / Energy(x, 330, 4000);
            Assert.True(Ratio(a) > 3 * Ratio(u), $"A {Ratio(a):F3} vs U {Ratio(u):F3}");
        }

        [Fact]
        public void SilentWithoutALine()
        {
            var v = new VoxVoice(Rate);
            v.TriggerStep(0, 110, 0, 5000);
            float peak = 0;
            for (int i = 0; i < 5000; i++) { v.Process(out var l, out var r); peak = Math.Max(peak, Math.Abs(l) + Math.Abs(r)); }
            Assert.Equal(0f, peak);
        }

        [Theory]
        [InlineData(VoxTone.Vox)]
        [InlineData(VoxTone.Sine)]
        [InlineData(VoxTone.Triangle)]
        public void ATriadAtFullVelocityDoesNotClip(VoxTone tone)
        {
            var set = VoxSettings.Default with { Tone = tone, Harmony = VoxHarmony.Triad, Brightness = 1, Vibrato = 1, AttackMs = 1, Sustain = 1 };
            foreach (var vowel in new[] { 0f, 0.25f, 0.5f, 0.75f, 1f })
            {
                var x = Render(set with { Vowel = vowel }, Rate / 2, rootHz: 55 * 4);
                float peak = x.Max(Math.Abs);
                Assert.True(peak < 0.9f, $"{tone} vowel {vowel}: peak {peak}");
                Assert.True(peak > 0.02f, $"{tone} vowel {vowel}: too quiet ({peak})");
            }
        }

        [Fact]
        public void TheNoteEndsAfterGateAndRelease()
        {
            var set = VoxSettings.Default with { AttackMs = 5, ReleaseMs = 50 };
            var x = Render(set, Rate, OneNote(gate: 0.1f), rootHz: 110);
            // step = 44100 samples here, gate 10 % = 4410; release 50 ms; chorus tail < 50 ms
            Assert.True(x.Take(4000).Max(Math.Abs) > 0.02f);
            Assert.True(x.Skip(4410 + 2 * 2205 + 2205).Max(Math.Abs) < 1e-4f);
        }

        [Fact]
        public void HarmonyIntervals()
        {
            Assert.Equal(new[] { 0 }, VoxVoice.Intervals(VoxHarmony.Unison, false));
            Assert.Equal(new[] { 0, 3 }, VoxVoice.Intervals(VoxHarmony.Third, false));
            Assert.Equal(new[] { 0, 7 }, VoxVoice.Intervals(VoxHarmony.Fifth, true));
            Assert.Equal(new[] { 0, 4, 7 }, VoxVoice.Intervals(VoxHarmony.Triad, true));
        }

        [Fact]
        public void CherryBlossomBringsItsHighLineAndVox()
        {
            var r = Recipe("cherry-blossom-wind");
            var line = HighVoxMapping.LineFromRecipe(r.Lanes!.High)!;
            Assert.Equal(new[] { 0, 4, 8, 12, 14 }, Enumerable.Range(0, 16).Where(i => line[i].Active));
            Assert.Equal(12, line[0].NoteOffset);
            Assert.Equal(0.55f, line[0].Velocity, 3);
            var s = HighVoxMapping.SettingsFromRecipe(r.Voices!.High, r.Music!.Scale);
            Assert.Equal(VoxTone.Vox, s.Tone);
            Assert.Equal(VoxHarmony.Fifth, s.Harmony);
            Assert.Equal(0.78f, s.Vowel, 3);
            Assert.True(s.MajorThird); // majorPentatonic
            Assert.Equal(240f, s.AttackMs);
            Assert.Equal(1400f, s.ReleaseMs);
        }

        [Fact]
        public void RainDropsArePlainSine()
        {
            var r = Recipe("regen-auf-blechdach");
            Assert.Equal(VoxTone.Sine, HighVoxMapping.SettingsFromRecipe(r.Voices!.High, r.Music?.Scale).Tone);
        }

        [Fact]
        public void AllFourHighStylesResolveWithoutAHighFallback()
        {
            foreach (var id in new[] { "cherry-blossom-wind", "wald-morgen", "weltraum-schweben", "regen-auf-blechdach" })
            {
                var resolved = RecipeResolver.Resolve(Recipe(id));
                Assert.DoesNotContain(resolved.Substitutions, s => s.Capability == "highVox");
                Assert.NotNull(HighVoxMapping.LineFromRecipe(resolved.Effective.Lanes!.High));
            }
        }

        [Fact]
        public void TheApplyPlanCarriesTheHighVoice()
        {
            var registry = DefaultParameters.CreateRegistry();
            var state = new GrooveboxState(registry);
            var applier = new RecipeApplier(state, new ParameterWriter(state, (_, _) => { }));
            var plan = applier.Plan(RecipeResolver.Resolve(Recipe("weltraum-schweben")));
            Assert.Equal("vox", plan.Patterns.HighVoice!.Waveform);
            Assert.Equal("fifth", plan.Patterns.HighVoice.Vox!.Harmony);
        }

        [Fact]
        public void DisabledOrEmptyLaneMeansNoHigh()
        {
            Assert.Null(HighVoxMapping.LineFromRecipe(null));
            Assert.Null(HighVoxMapping.LineFromRecipe(new RecipeStepLane(false, new[] { new RecipeStep(12, 0.5, false, false, 0.8) })));
            Assert.Null(HighVoxMapping.LineFromRecipe(new RecipeStepLane(true, new[] { new RecipeStep(null, null, false, false, null) })));
        }

        [Fact]
        public void HighIsSavedWithTheSound()
        {
            var r = Recipe("wald-morgen");
            var line = HighVoxMapping.LineFromRecipe(r.Lanes!.High);
            var settings = HighVoxMapping.SettingsFromRecipe(r.Voices!.High, r.Music?.Scale);
            string path = Path.Combine(Path.GetTempPath(), $"vox-{Guid.NewGuid():N}.json");
            try
            {
                PresetManager.SaveToFile(path, new GrooveboxPreset { HighVox = HighVoxMapping.ToPreset(line, settings) });
                var (loadedLine, loadedSettings) = HighVoxMapping.FromPreset(PresetManager.LoadFromFile(path)!.HighVox);
                Assert.Equal(line, loadedLine);
                Assert.Equal(settings, loadedSettings);

                File.WriteAllText(path, "{}"); // presets from before HIGH Vox
                Assert.Null(HighVoxMapping.FromPreset(PresetManager.LoadFromFile(path)!.HighVox).Line);
            }
            finally { File.Delete(path); }
        }

        [Fact]
        public void BrokenPresetValuesAreClamped()
        {
            var (line, s) = HighVoxMapping.FromPreset(new HighVoxPreset
            {
                Notes = new int?[] { 200 }, Gates = new[] { float.NaN }, Velocities = new[] { 9f },
                Vowel = 7, Harmony = "choir", Tone = "banjo", ReleaseMs = -1,
            });
            Assert.Equal(48, line![0].NoteOffset);
            Assert.Equal(0.5f, line[0].Gate);
            Assert.Equal(1f, line[0].Velocity);
            Assert.Equal(1f, s.Vowel);
            Assert.Equal(VoxHarmony.Unison, s.Harmony);
            Assert.Equal(VoxTone.Vox, s.Tone);
            Assert.Equal(5f, s.ReleaseMs);
        }

        [Fact]
        public void TheGrooveboxPlaysTheHighLineWithTheSequencer()
        {
            static float[] Play(bool withHigh)
            {
                var box = new MasterGrooveboxProvider(Rate);
                box.Sequencer.ImportPattern(box.Sequencer.CurrentPatternChoice, new SequencerStep[16]); // bass silent
                if (withHigh) box.High.Line = OneNote(24, 1f, 1f);
                box.Sequencer.IsRunning = true;
                var buffer = new float[Rate / 4 * 2];
                box.Read(buffer, 0, buffer.Length);
                return buffer;
            }
            Assert.True(Play(false).Max(Math.Abs) < 1e-3f, "test setup: nothing else should play");
            Assert.True(Play(true).Max(Math.Abs) > 0.01f, "HIGH line is not heard");
        }
    }
}
