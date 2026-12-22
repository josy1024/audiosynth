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

    [Fact]
    public void HelpExplainsTheClearMicStates()
    {
        // D68 – D71: red records, amber waits, + On top keeps, New replaces.
        Assert.Contains("red RECORDING", UiText.KeysHelp);
        Assert.Contains("amber Ready", UiText.KeysHelp);
        Assert.Contains("+ On top", UiText.KeysHelp);
        Assert.Contains("New (record again, replaces", UiText.KeysHelp);
        Assert.Contains("one round", UiText.KeysHelp);
    }
}
