using audiosynth;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>D49: the DnB pack, Downhill (beginner) and Fahrrad-Flitzer (kids).</summary>
public sealed class DnbPackTests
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

    [Fact]
    public void Downhill_is_fast_two_step_dnb_for_beginners()
    {
        var r = Load("downhill");
        Assert.Equal("beginner", r.Intent.Audience);
        Assert.InRange(r.Music!.Bpm!.Value, 170, 176);
        Assert.Equal("x.........x.....", Lane(r.Lanes!.Drums!.Kick));
        Assert.Equal("....x.......x...", Lane(r.Lanes.Drums.Snare));
        Assert.False(RecipeResolver.Resolve(r).Blocked);
    }

    [Fact]
    public void Fahrrad_flitzer_is_safe_for_kids_with_a_bell_on_high()
    {
        var r = Load("fahrrad-flitzer");
        Assert.Equal("kids", r.Intent.Audience);
        Assert.Equal(160, r.Music!.Bpm);
        Assert.True(r.Safety!.KidsMode);
        Assert.True(r.Safety.ScaleLock);
        Assert.Contains(r.Lanes!.High!.Steps, s => s.Note >= 24);   // the bell: high and short
        Assert.False(RecipeResolver.Resolve(r).Blocked);
    }

    [Fact]
    public void The_pack_shows_up_in_the_style_popup_kids_first()
    {
        var root = Path.GetDirectoryName(Path.GetDirectoryName(StyleFile("downhill")))!;
        var temp = Path.Combine(Path.GetTempPath(), "audiosynth-dnb-" + Guid.NewGuid().ToString("N"));
        try
        {
            var library = RecipeLibrary.Load(new RecipeFolders(root, Path.Combine(temp, "dl"), Path.Combine(temp, "own")));
            var ids = library.Entries.Select(e => e.Id).ToList();
            Assert.Contains("downhill", ids);
            Assert.Contains("fahrrad-flitzer", ids);
            int lastKids = ids.FindLastIndex(id => library.Entries.First(e => e.Id == id).Recipe.Intent.Audience == "kids");
            Assert.True(ids.IndexOf("fahrrad-flitzer") <= lastKids);
            Assert.True(ids.IndexOf("downhill") > lastKids);
        }
        finally { if (Directory.Exists(temp)) Directory.Delete(temp, true); }
    }
}
