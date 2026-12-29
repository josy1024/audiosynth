using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Katzen-Jazzclub (kids) and Nachtcafe (beginner): D56, with E-Piano and jazz swing since D87 – D89.</summary>
public sealed class JazzStylesTests
{
    private static string StyleFile(string id)
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
        return Path.Combine(dir?.FullName ?? throw new DirectoryNotFoundException("recipes/style"), "recipes", "style", id + ".json");
    }

    private static SoundRecipe Load(string id)
    {
        var result = RecipeLoader.LoadFile(StyleFile(id));
        Assert.True(result.Success, string.Join("; ", result.Errors));
        Assert.Empty(result.Warnings); // nothing clamped or folded: the file says what plays
        return result.Recipe!;
    }

    private static string Lane(IReadOnlyList<double>? lane) =>
        new(lane!.Select(v => v >= 0.05 ? 'x' : '.').ToArray());

    private static string Bass(SoundRecipe r) =>
        new(r.Lanes!.Bass!.Steps!.Select(s => s.Note == null ? '.' : 'x').ToArray());

    [Theory]
    [InlineData("katzen-jazzclub")]
    [InlineData("nachtcafe")]
    public void Both_have_walking_bass_ride_pattern_and_seventh_chords(string id)
    {
        var r = Load(id);
        Assert.StartsWith("x...x...x...x", Bass(r));                    // a note on every beat: walking bass
        Assert.Equal("x...x.x.x...x.x.", Lane(r.Lanes!.Drums!.Hat));    // ride: ding, ding-ga-ding, "ga" on the swung 8th
        Assert.Equal("deepSeventhPad", r.Lanes.Chords!.Mode);
        Assert.True(r.Lanes.Chords.Enabled);
        Assert.Equal(2, RecipeApplier.ChordProgression(r.Lanes.Chords.Mode));
        Assert.InRange(r.Music!.SwingPercent!.Value, 64, 68);             // D89: near the triplet
        Assert.Equal("8th", r.Music.SwingGrid);
        Assert.Equal(("epiano", "charleston"), (r.Lanes.Chords.Sound, r.Lanes.Chords.Rhythm));
        Assert.False(RecipeResolver.Resolve(r).Blocked);
    }

    [Fact]
    public void Katzen_jazzclub_is_slow_and_safe_for_kids_with_scat_on_high()
    {
        var r = Load("katzen-jazzclub");
        Assert.Equal("kids", r.Intent.Audience);
        Assert.Equal(92, r.Music!.Bpm);
        Assert.True(r.Safety!.KidsMode);
        Assert.True(r.Safety.ScaleLock);
        Assert.True(r.Lanes!.High!.Enabled);
        Assert.Contains(r.Lanes.High.Steps!, s => s.Note != null);
        Assert.Equal("................", Lane(r.Lanes.Drums!.Snare)); // no backbeat for the kids
    }

    [Fact]
    public void Nachtcafe_is_for_beginners_with_a_quiet_backbeat_and_a_leading_note()
    {
        var r = Load("nachtcafe");
        Assert.Equal("beginner", r.Intent.Audience);
        Assert.Equal(118, r.Music!.Bpm);
        Assert.Equal("dorian", r.Music.Scale);
        Assert.Equal("....x.......x...", Lane(r.Lanes!.Drums!.Snare));
        Assert.Equal(-1, r.Lanes.Bass!.Steps![14].Note);                // pulls back to the root
    }

    [Fact]
    public void The_jazz_styles_follow_the_older_ones_of_their_group_in_the_style_popup()
    {
        var root = Path.GetDirectoryName(Path.GetDirectoryName(StyleFile("nachtcafe")))!;
        var temp = Path.Combine(Path.GetTempPath(), "audiosynth-jazz-" + Guid.NewGuid().ToString("N"));
        try
        {
            var library = RecipeLibrary.Load(new RecipeFolders(root, Path.Combine(temp, "dl"), Path.Combine(temp, "own")));
            var ids = library.Entries.Select(e => e.Id).ToList();
            int lastKids = ids.FindLastIndex(id => library.Entries.First(e => e.Id == id).Recipe.Intent.Audience == "kids");
            Assert.Equal(lastKids, ids.IndexOf("katzen-jazzclub"));
            var beginner = ids.Where(id => library.Entries.First(e => e.Id == id).Recipe.Intent.Audience == "beginner").ToList();
            Assert.Equal(new[] { "nachtcafe", "vollgas", "garagen-krach", "rueckenwind" }, beginner.TakeLast(4)); // only the newer ones (#204, #219) follow
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
}
