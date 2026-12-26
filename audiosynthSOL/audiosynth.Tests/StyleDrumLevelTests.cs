using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>#171, D110: the drums of a shipped style must not be mixed below its bass; at -11 dB they drowned.</summary>
public sealed class StyleDrumLevelTests
{
    public static TheoryData<string> StyleFiles
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "recipes", "style"))) dir = dir.Parent;
            var data = new TheoryData<string>();
            foreach (var file in Directory.GetFiles(Path.Combine(dir!.FullName, "recipes", "style"), "*.json").Order()) data.Add(file);
            return data;
        }
    }

    [Theory]
    [MemberData(nameof(StyleFiles))]
    public void The_drums_are_at_least_as_loud_in_the_mixer_as_the_bass(string file)
    {
        var mixer = RecipeLoader.LoadFile(file).Recipe!.Mixer!;
        Assert.True(mixer.DrumsDb >= mixer.BassDb, $"{Path.GetFileName(file)}: drums {mixer.DrumsDb} dB, bass {mixer.BassDb} dB");
        Assert.True(mixer.DrumsDb <= 0, "above 0 dB the DRUMS knob is at its end and the value is cut");
    }
}
