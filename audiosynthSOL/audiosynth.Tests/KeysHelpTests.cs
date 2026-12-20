using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>The "? Keys and help" box describes every track, HIGH included (loop-pedal D19, D26, D39).</summary>
public class KeysHelpTests
{
    [Fact]
    public void HelpNamesAllThreeTracks() =>
        Assert.Contains("BASS / HIGH / DRUMS", UiText.KeysHelp);

    [Fact]
    public void HelpExplainsHighStepsLiveKeysAndTheHighLoop()
    {
        Assert.Contains("HIGH:", UiText.KeysHelp);
        Assert.Contains("Vox", UiText.KeysHelp);
        Assert.Contains("1 = loop of the selected track", UiText.KeysHelp);
    }

    [Fact]
    public void HelpNamesVoxVolInTheMixer() =>
        Assert.Contains("VOX VOL", UiText.KeysHelp);

    [Fact]
    public void HelpNoLongerSaysTheOnlyTracksAreBassAndDrums() =>
        Assert.DoesNotContain("pick the track BASS or DRUMS", UiText.KeysHelp);
}
