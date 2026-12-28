using System.Drawing;
using System.Text.Json;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>ui-cleanup D50 – D54: bouncing steps, 🎲 Surprise, a subtle background per style.</summary>
public sealed class SimplePlayfulnessTests : IDisposable
{
    private readonly string own = Path.Combine(Path.GetTempPath(), "audiosynth-v4-" + Guid.NewGuid().ToString("N"));
    public void Dispose() { if (Directory.Exists(own)) Directory.Delete(own, true); }

    private static string StyleFile(string id)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new DirectoryNotFoundException("recipes/style"), "recipes", "style", id + ".json");
    }

    private static JsonElement Root(string json) => JsonDocument.Parse(json).RootElement.Clone();

    // ---------------- D50 bouncing steps ----------------

    [Fact]
    public void A_played_step_glows_and_fades_within_150_ms()
    {
        Assert.Equal(1, SimplePanel.Glow(0));
        Assert.InRange(SimplePanel.Glow(75), 0.49, 0.51);
        Assert.Equal(0, SimplePanel.Glow(150));
        Assert.Equal(0, SimplePanel.Glow(double.MaxValue));
    }

    [Fact]
    public void The_step_the_playhead_just_left_starts_to_glow_only_when_it_is_on()
    {
        int bits = 1 << 3; // only step 3 is on
        Assert.True(SimplePanel.StartsGlow(running: true, playhead: 4, previousPlayhead: 3, bits));
        Assert.False(SimplePanel.StartsGlow(running: true, playhead: 5, previousPlayhead: 4, bits)); // step 4 is off
        Assert.False(SimplePanel.StartsGlow(running: true, playhead: 3, previousPlayhead: 3, bits)); // did not move
        Assert.False(SimplePanel.StartsGlow(running: false, playhead: -1, previousPlayhead: 3, bits)); // stopped
    }

    [Fact]
    public void Glow_lightens_the_colour_and_ends_on_the_plain_colour()
    {
        var back = Color.FromArgb(200, 62, 62);
        var (lit, border) = SimplePanel.GlowLook(back, Color.Gray, 1);
        Assert.True(lit.R >= back.R && lit.G > back.G && lit.B > back.B);
        Assert.Equal(Color.White.ToArgb(), border.ToArgb());
        var (plain, plainBorder) = SimplePanel.GlowLook(back, Color.Gray, 0);
        Assert.Equal(back.ToArgb(), plain.ToArgb());
        Assert.Equal(Color.Gray.ToArgb(), plainBorder.ToArgb());
    }

    // ---------------- D51 🎲 Surprise ----------------

    private static SurpriseInput Groove()
    {
        var bass = new SequencerStep[16];
        for (int i = 0; i < 16; i++) bass[i] = i % 4 == 0 ? new SequencerStep(true, i % 8 == 0 ? 0 : 7) : SequencerStep.Empty;
        bool[] L(string s) => s.Select(c => c == 'x').ToArray();
        return new SurpriseInput(bass, new[]
        {
            L("x...x...x...x..."), // kick
            L("....x.......x..."), // snare
            L("..x...x...x...x."), // hat
            L("....x.......x..."), // clap
        });
    }

    private static int Diff(bool[] a, bool[] b) => a.Zip(b).Count(p => p.First != p.Second);

    [Fact]
    public void Surprise_changes_two_to_four_bass_steps_and_one_to_three_per_drum()
    {
        var style = Groove();
        var minor = RecipeLoader.ScaleDegrees("minor");
        for (int seed = 0; seed < 200; seed++)
        {
            var v = SurpriseGroove.Vary(style, minor, new Random(seed));
            int bass = Enumerable.Range(0, 16).Count(i => !v.Bass[i].Equals(style.Bass[i]));
            Assert.InRange(bass, 2, 4);
            for (int lane = 0; lane < 4; lane++) Assert.InRange(Diff(v.Drums[lane], style.Drums[lane]), 1, 3);
        }
    }

    [Fact]
    public void Surprise_keeps_kick_on_one_and_snare_and_clap_on_two_and_four()
    {
        var style = Groove();
        for (int seed = 0; seed < 200; seed++)
        {
            var v = SurpriseGroove.Vary(style, RecipeLoader.ScaleDegrees("minor"), new Random(seed));
            Assert.True(v.Drums[SurpriseGroove.Kick][0]);
            foreach (var lane in new[] { SurpriseGroove.Snare, SurpriseGroove.Clap })
            {
                Assert.True(v.Drums[lane][4]);
                Assert.True(v.Drums[lane][12]);
            }
            Assert.Equal(style.Bass[0], v.Bass[0]); // the root on 1 stays
        }
    }

    [Fact]
    public void Surprise_bass_notes_stay_in_the_scale()
    {
        var style = Groove();
        var pentatonic = RecipeLoader.ScaleDegrees("majorPentatonic");
        for (int seed = 0; seed < 200; seed++)
        {
            var v = SurpriseGroove.Vary(style, pentatonic, new Random(seed));
            foreach (var step in v.Bass.Where(s => s.Active))
                Assert.Contains(((step.NoteOffset % 12) + 12) % 12, pentatonic);
        }
    }

    [Fact]
    public void Surprise_starts_from_the_style_every_time_and_does_not_drift()
    {
        var style = Groove();
        var minor = RecipeLoader.ScaleDegrees("minor");
        var random = new Random(7);
        for (int click = 0; click < 50; click++)
        {
            var v = SurpriseGroove.Vary(style, minor, random); // always the same base
            Assert.InRange(Enumerable.Range(0, 16).Count(i => !v.Bass[i].Equals(style.Bass[i])), 2, 4);
        }
        Assert.True(style.Drums[2][2]); // the input itself is never changed
        Assert.Equal(16, style.Bass.Length);
    }

    [Fact]
    public void Surprise_never_makes_a_lane_too_full_or_the_bass_too_empty()
    {
        var style = Groove();
        for (int seed = 0; seed < 300; seed++)
        {
            var v = SurpriseGroove.Vary(style, RecipeLoader.ScaleDegrees("minor"), new Random(seed));
            for (int lane = 0; lane < 4; lane++)
                Assert.True(v.Drums[lane].Count(x => x) <= Math.Max(SurpriseGroove.MaxHits[lane], style.Drums[lane].Count(x => x)));
            Assert.True(v.Bass.Count(s => s.Active) >= SurpriseGroove.MinBassNotes);
        }
    }

    [Fact]
    public void A_style_without_snare_on_two_may_change_step_five()
    {
        var style = Groove();
        style.Drums[SurpriseGroove.Snare] = new bool[16]; // no snare at all: nothing to protect
        Assert.False(SurpriseGroove.IsProtected(SurpriseGroove.Snare, 4, style.Drums[SurpriseGroove.Snare]));
        Assert.True(SurpriseGroove.IsProtected(SurpriseGroove.Kick, 0, style.Drums[SurpriseGroove.Kick]));
        Assert.False(SurpriseGroove.IsProtected(SurpriseGroove.Hat, 2, style.Drums[SurpriseGroove.Hat]));
    }

    // ---------------- D52 / D53 backdrop ----------------

    [Theory]
    [InlineData("unterwasser", "bubbles", "none")]
    [InlineData("dino-stampfen", "circles", "kick")]
    [InlineData("downhill", "lines", "bpm")]
    // D55: every other style after josy's list
    [InlineData("regen-auf-blechdach", "lines", "none")]
    [InlineData("cherry-blossom-wind", "petals", "none")]
    [InlineData("wald-morgen", "dots", "none")]
    [InlineData("weltraum-schweben", "stars", "none")]
    [InlineData("feuerwerk", "sparks", "kick")]
    [InlineData("robot-iron", "squares", "beat")]
    [InlineData("nachtzug", "lines", "beat")]
    [InlineData("regenbogen-huepfen", "bands", "none")]
    [InlineData("disco-funk", "dots", "beat")]
    [InlineData("classic-acid", "wave", "filter")]
    [InlineData("fahrrad-flitzer", "wheels", "bpm")]
    [InlineData("vollgas", "lines", "bpm")]
    [InlineData("garagen-krach", "squares", "kick")]
    [InlineData("rueckenwind", "wave", "none")]
    public void Every_style_has_its_background(string id, string kind, string reacts)
    {
        var result = RecipeLoader.LoadFile(StyleFile(id));
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Empty(result.Warnings);
        var spec = BackdropSpec.Parse(result.Recipe!.Raw);
        Assert.NotNull(spec);
        Assert.Equal(kind, spec!.Kind);
        Assert.Equal(reacts, spec.ReactsTo);
        Assert.InRange(spec.Count, 1, BackdropSpec.MaxCount);
    }

    [Fact]
    public void A_style_without_a_backdrop_block_has_no_background()
    {
        Assert.Null(BackdropSpec.Parse(Root("""{"id":"x","title":"Ohne"}""")));
    }

    [Fact]
    public void No_built_in_style_is_left_without_a_background()
    {
        var folder = Path.GetDirectoryName(StyleFile("unterwasser"))!;
        var missing = Directory.GetFiles(folder, "*.json")
            .Where(f => BackdropSpec.Parse(JsonDocument.Parse(File.ReadAllText(f)).RootElement) == null)
            .Select(Path.GetFileName).ToList();
        Assert.Empty(missing);
    }

    [Fact]
    public void Backgrounds_are_about_twice_as_clear_as_before()
    {
        // D55: D52 capped at 64 of 255; now about 45 %, still below half so steps stay readable
        Assert.InRange(BackdropScene.MaxAlpha, 110, 127);
        var spec = BackdropSpec.Parse(JsonDocument.Parse(File.ReadAllText(StyleFile("unterwasser"))).RootElement)!;
        var scene = new BackdropScene(spec, 1210, 634);
        scene.Step(1 / 30.0, 120);
        Assert.True(scene.Items().Average(i => i.Alpha) > 64);
    }

    [Fact]
    public void Feuerwerk_is_dark_until_a_kick_then_a_burst_fades()
    {
        var spec = BackdropSpec.Parse(JsonDocument.Parse(File.ReadAllText(StyleFile("feuerwerk"))).RootElement)!;
        var scene = new BackdropScene(spec, 1210, 634);
        scene.Step(1 / 30.0, 120);
        Assert.Empty(scene.Items());
        scene.Step(1 / 30.0, 120, kick: true);
        Assert.True(scene.Bursting);
        Assert.Equal(spec.Count, scene.Items().Count());
        for (int i = 0; i < 40; i++) scene.Step(1 / 30.0, 120); // 1.33 s, longer than a burst
        Assert.False(scene.Bursting);
        Assert.Empty(scene.Items());
    }

    [Fact]
    public void Feuerwerk_skips_kicks_that_come_too_soon()
    {
        var spec = BackdropSpec.Parse(Root("""{"backdrop":{"kind":"sparks","count":10,"reactsTo":"kick"}}"""))!;
        var scene = new BackdropScene(spec, 1210, 634, seed: 2);
        scene.Step(1 / 30.0, 120, kick: true);
        var first = scene.Items().First();
        scene.Step(0.1, 120, kick: true); // 0.1 s later: same burst, not a new one at another place
        scene.Step(0.0, 120);
        Assert.True(scene.Bursting);
        var later = new BackdropScene(spec, 1210, 634, seed: 2);
        later.Step(1 / 30.0, 120, kick: true);
        later.Step(0.1, 120);
        Assert.Equal(later.Items().First(), scene.Items().First());
    }

    [Fact]
    public void Flitzer_wheels_turn_faster_with_more_bpm()
    {
        var spec = BackdropSpec.Parse(JsonDocument.Parse(File.ReadAllText(StyleFile("fahrrad-flitzer"))).RootElement)!;
        var slow = new BackdropScene(spec, 1210, 634);
        var fast = new BackdropScene(spec, 1210, 634);
        slow.Step(0.05, 80);
        fast.Step(0.05, 160);
        Assert.True(fast.WheelAngle > slow.WheelAngle);
        Assert.Equal(2, fast.Items().Count(i => i.Shape == "wheel"));
    }

    [Fact]
    public void Roboter_grid_lights_up_on_the_beat()
    {
        var spec = BackdropSpec.Parse(JsonDocument.Parse(File.ReadAllText(StyleFile("robot-iron"))).RootElement)!;
        var scene = new BackdropScene(spec, 1210, 634);
        scene.Step(1 / 30.0, 112);
        int calm = scene.Items().First(i => i.Shape == "grid").Alpha;
        scene.Step(1 / 30.0, 112, beat: true);
        Assert.True(scene.Items().First(i => i.Shape == "grid").Alpha > calm);
    }

    [Fact]
    public void Weltraum_stars_drift_out_from_the_middle()
    {
        var spec = BackdropSpec.Parse(Root("""{"backdrop":{"kind":"stars","count":1,"speed":1}}"""))!;
        var scene = new BackdropScene(spec, 1000, 600, seed: 5);
        var p0 = scene.Items().First();
        float d0 = Math.Abs(p0.X - 500) + Math.Abs(p0.Y - 300);
        scene.Step(0.1, 120);
        var p1 = scene.Items().First();
        float d1 = Math.Abs(p1.X - 500) + Math.Abs(p1.Y - 300);
        Assert.True(d1 > d0 || d1 < 300 * 0.5f); // further out, or came back near the middle
        for (int i = 0; i < 2000; i++) scene.Step(0.1, 120);
        Assert.InRange(scene.Items().First().X, 0, 1000);
    }

    [Theory]
    [InlineData("""{"backdrop":{"kind":"fireworks"}}""", "kind")]
    [InlineData("""{"backdrop":{"kind":"bubbles","reactsTo":"moon"}}""", "reactsTo")]
    [InlineData("""{"backdrop":{"kind":"bubbles","colors":["blue"]}}""", "colors")]
    [InlineData("""{"backdrop":"bubbles"}""", "not an object")]
    public void An_unknown_value_warns_and_gives_no_background(string json, string warning)
    {
        var warnings = new List<string>();
        Assert.Null(BackdropSpec.Parse(Root(json), warnings));
        Assert.Contains(warnings, w => w.Contains(warning));
    }

    [Fact]
    public void A_recipe_with_a_wrong_backdrop_still_loads_with_a_warning()
    {
        var json = File.ReadAllText(StyleFile("unterwasser")).Replace("\"bubbles\"", "\"fireworks\"");
        var result = RecipeLoader.Load(json, "test.json");
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Contains(result.Warnings, w => w.StartsWith("backdrop.kind"));
    }

    [Fact]
    public void Too_many_things_are_clamped_to_40()
    {
        var spec = BackdropSpec.Parse(Root("""{"backdrop":{"kind":"dots","count":500}}"""));
        Assert.Equal(BackdropSpec.MaxCount, spec!.Count);
    }

    [Theory]
    [InlineData("bubbles")]
    [InlineData("lines")]
    [InlineData("circles")]
    [InlineData("dots")]
    [InlineData("stars")]
    [InlineData("wave")]
    [InlineData("bands")]
    [InlineData("petals")]
    [InlineData("squares")]
    [InlineData("sparks")]
    [InlineData("wheels")]
    public void Every_kind_stays_subtle(string kind)
    {
        var spec = BackdropSpec.Parse(Root("{\"backdrop\":{\"kind\":\"" + kind + "\",\"count\":40,\"size\":1,\"speed\":1,\"reactsTo\":\"kick\"}}"))!;
        var scene = new BackdropScene(spec, 1210, 634);
        for (int frame = 0; frame < 60; frame++)
        {
            scene.Step(1 / 30.0, 174, kick: frame % 8 == 0);
            var items = scene.Items().ToList();
            Assert.NotEmpty(items);
            Assert.InRange(items.Count, 1, BackdropSpec.MaxCount + 1); // + the ground band
            Assert.All(items, i => Assert.InRange(i.Alpha, 0, BackdropScene.MaxAlpha));
        }
    }

    [Fact]
    public void Downhill_lines_move_faster_with_more_bpm()
    {
        var spec = BackdropSpec.Parse(JsonDocument.Parse(File.ReadAllText(StyleFile("downhill"))).RootElement)!;
        var scene = new BackdropScene(spec, 1210, 634);
        Assert.True(scene.PixelsPerSecond(174) > scene.PixelsPerSecond(120));
        var bubbles = new BackdropScene(BackdropSpec.Parse(Root("""{"backdrop":{"kind":"bubbles","speed":0.3}}"""))!, 1210, 634);
        Assert.Equal(bubbles.PixelsPerSecond(120), bubbles.PixelsPerSecond(174)); // not tied to the tempo
    }

    [Fact]
    public void Dino_ground_pulses_on_the_kick_and_settles()
    {
        var spec = BackdropSpec.Parse(JsonDocument.Parse(File.ReadAllText(StyleFile("dino-stampfen"))).RootElement)!;
        var scene = new BackdropScene(spec, 1210, 634);
        scene.Step(1 / 30.0, 90);
        Assert.Equal(0, scene.Pulse);
        scene.Step(1 / 30.0, 90, kick: true);
        Assert.Equal(1, scene.Pulse);
        for (int i = 0; i < 30; i++) scene.Step(1 / 30.0, 90);
        Assert.Equal(0, scene.Pulse);
    }

    [Fact]
    public void Bubbles_rise_and_wrap_around()
    {
        var spec = BackdropSpec.Parse(Root("""{"backdrop":{"kind":"bubbles","count":1,"speed":1,"direction":270}}"""))!;
        var scene = new BackdropScene(spec, 400, 300, seed: 3);
        float y0 = scene.Items().First().Y;
        scene.Step(0.1, 120);
        float y1 = scene.Items().First().Y;
        Assert.True(y1 < y0 || y1 > 300); // up, or wrapped to the bottom
        for (int i = 0; i < 500; i++) scene.Step(0.1, 120);
        Assert.InRange(scene.Items().First().Y, -60, 360);
    }

    [Fact]
    public void A_long_pause_does_not_make_a_jump()
    {
        var spec = BackdropSpec.Parse(Root("""{"backdrop":{"kind":"dots","count":1,"speed":1,"direction":0}}"""))!;
        var a = new BackdropScene(spec, 4000, 300, seed: 1);
        var b = new BackdropScene(spec, 4000, 300, seed: 1);
        a.Step(0.2, 120);
        b.Step(60, 120); // the window was minimised for a minute
        Assert.Equal(a.Items().First().X, b.Items().First().X);
    }

    [Fact]
    public void Save_keeps_the_styles_background_in_the_own_recipe()
    {
        var style = JsonDocument.Parse(File.ReadAllText(StyleFile("downhill"))).RootElement.Clone();
        var state = new GrooveboxState(DefaultParameters.CreateRegistry());
        var saved = RecipeImport.SaveOwn("Mein Downhill", "Schnell.", state, own, backdrop: style.GetProperty("backdrop"));
        Assert.True(saved.Success, string.Join("; ", saved.Errors));
        var spec = BackdropSpec.Parse(saved.Recipe!.Raw);
        Assert.Equal("lines", spec!.Kind);
        Assert.Equal("bpm", spec.ReactsTo);

        var plain = RecipeImport.SaveOwn("Ohne", "x", state, own);
        Assert.Null(BackdropSpec.Parse(plain.Recipe!.Raw));
    }

    // ---------------- D54 the switch is saved ----------------

    [Fact]
    public void The_session_remembers_the_style_and_the_animation_switch()
    {
        var session = new SessionState { StyleId = "downhill", AnimationOff = true };
        var json = JsonSerializer.Serialize(session, PresetManager.JsonOptions);
        var back = JsonSerializer.Deserialize<SessionState>(json, PresetManager.JsonOptions)!;
        Assert.Equal("downhill", back.StyleId);
        Assert.True(back.AnimationOff);
        Assert.False(new SessionState().AnimationOff); // on by default
    }

    [Fact]
    public void The_dice_picture_is_drawn()
    {
        using var dice = SimplePictures.Dice(52);
        Assert.Equal(52, dice.Width);
        Assert.NotEqual(0, dice.GetPixel(26, 26).A);
    }
}
