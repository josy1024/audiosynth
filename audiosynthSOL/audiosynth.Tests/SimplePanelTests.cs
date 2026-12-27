using System;
using System.Drawing;
using System.Linq;
using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#95 part 3: the SIMPLE view logic, moved out of KeyPlayerForm.Simple.cs.</summary>
public sealed class SimplePanelTests
{
    [Fact]
    public void Step_bits_hold_each_step_once()
    {
        int bits = SimplePanel.StepBits(i => i is 0 or 4 or 15);
        Assert.Equal((1 << 0) | (1 << 4) | (1 << 15), bits);
        Assert.True(SimplePanel.IsActive(bits, 4));
        Assert.False(SimplePanel.IsActive(bits, 5));
    }

    [Fact]
    public void The_playhead_shows_only_while_running()
    {
        Assert.Equal(7, SimplePanel.Playhead(true, 7));
        Assert.Equal(-1, SimplePanel.Playhead(false, 7));
    }

    [Theory]
    [InlineData(false, 5, 2, 5, 2, false)] // nothing changed
    [InlineData(true, 5, 2, 5, 2, true)]   // forced
    [InlineData(false, 6, 2, 5, 2, true)]  // a step changed
    [InlineData(false, 5, 3, 5, 2, true)]  // the playhead moved
    public void Redraw_only_on_change(bool force, int bits, int playhead, int drawnBits, int drawnPlayhead, bool expected) =>
        Assert.Equal(expected, SimplePanel.NeedsRedraw(force, bits, playhead, drawnBits, drawnPlayhead));

    [Fact]
    public void Step_look_playhead_wins_over_on_and_off()
    {
        var kick = SimplePanel.TrackColor(SimpleTrack.Kick);
        Assert.Equal((SimplePanel.PlayheadColor, Color.Black, "●"), SimplePanel.StepLook(true, true, SimpleTrack.Kick, 1));
        Assert.Equal((SimplePanel.PlayheadColor, Color.Black, "○"), SimplePanel.StepLook(false, true, SimpleTrack.Kick, 1));
        Assert.Equal((kick, Color.White, "●"), SimplePanel.StepLook(true, false, SimpleTrack.Kick, 1));
        Assert.Equal((SimplePanel.InactiveColor, Color.White, "○"), SimplePanel.StepLook(false, false, SimpleTrack.Kick, 1));
    }

    // ── D44: tracks and beats ───────────────────────────────────────────────

    [Fact]
    public void An_on_step_takes_the_picked_tracks_colour()
    {
        Assert.NotEqual(SimplePanel.StepLook(true, false, SimpleTrack.Bass, 2).back, SimplePanel.StepLook(true, false, SimpleTrack.Hat, 2).back);
        Assert.Equal(5, SimplePanel.Tracks.Select(SimplePanel.TrackColor).Distinct().Count());
    }

    [Fact]
    public void Beats_one_to_four_stand_out()
    {
        Assert.Equal(new[] { 0, 4, 8, 12 }, Enumerable.Range(0, 16).Where(SimplePanel.IsBeat));
        Assert.Equal(SimplePanel.InactiveBeatColor, SimplePanel.StepLook(false, false, SimpleTrack.Bass, 4).back);
        Assert.Equal(SimplePanel.InactiveColor, SimplePanel.StepLook(false, false, SimpleTrack.Bass, 5).back);
        Assert.Equal(new[] { 1, 1, 2, 4 }, new[] { 0, 3, 4, 15 }.Select(SimplePanel.BeatNumber));
    }

    [Fact]
    public void Big_steps_sit_in_two_rows_of_two_beats()
    {
        var first = SimplePanel.StepLocation(0);
        Assert.Equal(new Point(40, 198), first);
        Assert.Equal(SimplePanel.StepPitch, SimplePanel.StepLocation(1).X - first.X);
        // the gap between beat 1 and 2 is wider than between steps of one beat
        Assert.Equal(SimplePanel.StepPitch + SimplePanel.BeatGap, SimplePanel.StepLocation(4).X - SimplePanel.StepLocation(3).X);
        Assert.Equal(new Point(40, 330), SimplePanel.StepLocation(8));
        // the beat number sits right above the first step of its beat
        Assert.Equal(new Point(SimplePanel.StepLocation(12).X, 330 - SimplePanel.BeatLabelAbove), SimplePanel.BeatLabelLocation(4));
    }

    [Fact]
    public void The_grid_fits_in_the_simple_panel()
    {
        // SIMPLE panel: 1210 × 634 (window client 1210 × 692 minus the 58 px style bar, #26 / 1280 × 752).
        var last = SimplePanel.StepLocation(15);
        Assert.True(last.X + SimplePanel.StepSize <= 1210 - 40);
        Assert.True(last.Y + SimplePanel.StepSize < SimplePanel.SliderLayout("tempo").LeftPicture.Y); // above the sliders
    }

    [Fact]
    public void Tracks_say_what_they_play()
    {
        Assert.Equal(new[] { "Bass", "Kick", "Snare", "Hat", "Clap" }, SimplePanel.Tracks.Select(SimplePanel.TrackName));
        Assert.Null(SimplePanel.Drum(SimpleTrack.Bass));
        Assert.Equal(DrumInstrument.HiHat, SimplePanel.Drum(SimpleTrack.Hat));
        Assert.Equal(DrumInstrument.Clap, SimplePanel.Drum(SimpleTrack.Clap));
    }

    [Theory]
    [InlineData(true, SimpleTrack.Kick, true, true)]    // drums: always, also while playing
    [InlineData(true, SimpleTrack.Bass, false, true)]   // bass while stopped
    [InlineData(true, SimpleTrack.Bass, true, false)]   // bass while playing: the loop plays it
    [InlineData(false, SimpleTrack.Kick, false, false)] // switching off is silent
    public void A_step_switched_on_plays_once(bool on, SimpleTrack track, bool running, bool expected) =>
        Assert.Equal(expected, SimplePanel.PlaysOnClick(on, track, running));

    // ── D45 – D48 ───────────────────────────────────────────────────────────

    [Fact]
    public void The_one_toggle_says_where_it_goes()
    {
        Assert.Equal("Advanced ▸", SimplePanel.ToggleText(true));
        Assert.Equal("◂ Simple", SimplePanel.ToggleText(false));
    }

    [Theory]
    [InlineData("standard", "drum")]
    [InlineData("boom", "elephant")]
    [InlineData("acid", "lemon")]
    [InlineData("sanft", "teddy")]
    [InlineData("metall", "robot")]
    [InlineData("jazz", "cat")]
    [InlineData("eightbit", "gamepad")]
    [InlineData("trap", "snake")]
    [InlineData("unknown", "drum")]
    public void Kits_have_pictures_kids_know(string kit, string picture) => Assert.Equal(picture, SimplePanel.KitPicture(kit));

    [Fact]
    public void Every_kit_has_its_own_picture()
    {
        var pictures = DrumKits.All.Select(k => SimplePanel.KitPicture(k.Id)).ToList();
        Assert.Equal(pictures.Count, pictures.Distinct().Count());
    }

    [Fact]
    public void Style_card_line_is_cut_at_a_word()
    {
        Assert.Equal("Kurz.", SimplePanel.StyleCardLine("Kurz."));
        Assert.Equal("", SimplePanel.StyleCardLine(null));
        var line = SimplePanel.StyleCardLine(string.Join(" ", Enumerable.Repeat("Blubber", 30)), 40);
        Assert.True(line.Length <= 40);
        Assert.EndsWith("Blubber…", line);
    }

    [Fact]
    public void Advanced_mic_tile_splits_into_two_halves_above_the_knobs()
    {
        var (tile, top, fresh) = (LoopPanel.MicTileBounds, LoopPanel.MicOnTopBounds, LoopPanel.MicNewBounds);
        Assert.False(top.IntersectsWith(fresh));
        Assert.Equal(tile, System.Drawing.Rectangle.Union(top, fresh));
        Assert.True(tile.Bottom < 68); // MIC GAIN
        using var bmp = new System.Drawing.Bitmap(1, 1); // 96 dpi, like the 100 % layout
        using var g = System.Drawing.Graphics.FromImage(bmp);
        using var font = new System.Drawing.Font("Segoe UI", 8.5f * 96 / 72, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Pixel);
        foreach (var text in new[] { SimplePanel.MicOnTopText, SimplePanel.MicNewText })
            Assert.True(g.MeasureString(text, font).Width < top.Width - 4, text);
    }

    [Fact]
    public void Knob_title_ends_above_the_ring()
    {
        using var font = new System.Drawing.Font("Segoe UI", 7f, System.Drawing.FontStyle.Bold);
        float em = 7f * 96 / 72;
        float baseline = KnobControl.TitleTop + em * font.FontFamily.GetCellAscent(font.Style) / font.FontFamily.GetEmHeight(font.Style);
        float ringTop = KnobControl.DialTop - KnobControl.RingGap - 1.6f; // half the pen
        Assert.True(baseline + 1 < ringTop, $"title ends at {baseline:0.0}, ring starts at {ringTop:0.0}");
    }

    [Fact]
    public void Sliders_have_pictures_at_both_ends()
    {
        Assert.Equal((SimplePicture.Snail, SimplePicture.Rabbit), SimplePanel.SliderPictures("tempo"));
        Assert.Equal((SimplePicture.Moon, SimplePicture.Sun), SimplePanel.SliderPictures("sound"));
        Assert.Equal((SimplePicture.SpeakerSmall, SimplePicture.SpeakerBig), SimplePanel.SliderPictures("volume"));
        Assert.Equal((SimplePicture.StarSmall, SimplePicture.StarsBig), SimplePanel.SliderPictures("effect"));
    }

    [Fact]
    public void Sliders_sit_in_two_rows_tempo_volume_and_sound_effect()
    {
        var (tempo, volume, sound, effect) = (SimplePanel.SliderLayout("tempo"), SimplePanel.SliderLayout("volume"), SimplePanel.SliderLayout("sound"), SimplePanel.SliderLayout("effect"));
        Assert.Equal(tempo.Track.Y, volume.Track.Y);
        Assert.Equal(sound.Track.Y, effect.Track.Y);
        Assert.True(sound.LeftPicture.Y >= tempo.Track.Bottom);
        Assert.Equal(tempo.Track.X, sound.Track.X);
        Assert.Equal(volume.Track.X, effect.Track.X);
        Assert.True(tempo.RightPicture.X + SimplePanel.SliderPictureSize < volume.Label.X);
        foreach (var s in new[] { tempo, volume, sound, effect })
        {
            Assert.True(s.LeftPicture.X + SimplePanel.SliderPictureSize <= s.Track.X && s.Track.Right <= s.RightPicture.X);
            Assert.True(s.RightPicture.X + SimplePanel.SliderPictureSize <= SimplePanel.KaraokeBounds.Right);
        }
    }

    [Fact]
    public void Every_picture_draws_something()
    {
        static void HasColour(System.Drawing.Bitmap bmp)
        {
            using (bmp)
            {
                int painted = 0;
                for (int y = 0; y < bmp.Height; y += 2)
                    for (int x = 0; x < bmp.Width; x += 2)
                        if (bmp.GetPixel(x, y).A > 0) painted++;
                Assert.True(painted > 20, "picture is empty");
            }
        }
        foreach (var t in SimplePanel.Tracks) HasColour(SimplePictures.Track(t, 52));
        foreach (var k in new[] { "drum", "elephant", "lemon", "teddy", "robot" }) HasColour(SimplePictures.Kit(k, 72));
        foreach (var p in Enum.GetValues<SimplePicture>()) HasColour(SimplePictures.Slider(p, 44));
        foreach (var p in Enum.GetValues<MicPicture>()) HasColour(SimplePictures.MicState(p, 40));
        HasColour(SimplePictures.Bin(24));
    }

    // ── D70: the mic tile splits while playing ─────────────────────────────

    [Fact]
    public void On_top_and_new_split_the_mic_tile_without_growing_it()
    {
        var tile = SimplePanel.MicLoopBounds;
        var onTop = SimplePanel.MicOnTopBounds;
        var @new = SimplePanel.MicNewBounds;
        Assert.True(tile.Contains(onTop) && tile.Contains(@new), "split leaves the tile (window would grow)");
        Assert.False(onTop.IntersectsWith(@new), "the two buttons overlap");
        Assert.Equal(tile.Left, onTop.Left);
        Assert.Equal(tile.Right, @new.Right);
        Assert.Equal(tile.Top, onTop.Top);
        Assert.Equal(onTop.Size, @new.Size);
        Assert.Equal("+ On top", SimplePanel.MicOnTopText);
        Assert.Equal("New", SimplePanel.MicNewText);
    }

    /// <summary>D121: Clear sits under + On top and New, inside the tile, over its full width.</summary>
    [Fact]
    public void Clear_sits_under_on_top_and_new_inside_the_tile()
    {
        var (tile, clear) = (SimplePanel.MicLoopBounds, SimplePanel.MicClearBounds);
        Assert.True(tile.Contains(clear), "Clear leaves the tile (window would grow)");
        Assert.True(clear.Top > SimplePanel.MicOnTopBounds.Bottom && clear.Top > SimplePanel.MicNewBounds.Bottom);
        Assert.Equal((tile.Left, tile.Right, tile.Bottom), (clear.Left, clear.Right, clear.Bottom));
        Assert.True(clear.Height >= 24);
        Assert.Contains("↶", SimplePanel.MicClearTip);
    }

    [Fact]
    public void Advanced_clear_is_inside_the_mic_box_and_big_enough()
    {
        var clear = LoopPanel.MicClearBounds;
        Assert.True(clear.Height >= 24);
        Assert.Equal(LoopPanel.MicTileBounds.Right, clear.Right);
        Assert.False(clear.IntersectsWith(LoopPanel.MicFollowBounds));
    }

    [Fact]
    public void The_tile_splits_only_while_playing()
    {
        foreach (LoopState state in Enum.GetValues<LoopState>())
            Assert.Equal(state == LoopState.Playing, SimplePanel.MicTileSplit(state));
    }

    [Theory]
    [InlineData(124.6, 60, 200, 125)]
    [InlineData(250, 60, 200, 200)]
    [InlineData(10, 60, 200, 60)]
    public void Sliders_round_and_clamp_the_knob_value(double knob, int min, int max, int expected) =>
        Assert.Equal(expected, SimplePanel.SliderValue(knob, min, max));

    [Fact]
    public void Volume_label_says_mute_in_red()
    {
        Assert.Equal(("Volume\nMUTE", SimplePanel.MutedColor), SimplePanel.VolumeLabel("Volume", true));
        Assert.Equal(("Volume", Color.White), SimplePanel.VolumeLabel("Volume", false));
    }
}
