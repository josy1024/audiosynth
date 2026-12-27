using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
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

    [Fact]
    public void HelpNamesTheClearButton() => Assert.Contains("Clear button", UiText.KeysHelp);

    // ── The online page docs/learning/keys.md (D122) follows the code ──

    /// <summary>Every key with a fixed job is on the page. A new reserved key without a line here goes red.</summary>
    [Fact]
    public void ThePageNamesEveryReservedKey()
    {
        var names = new Dictionary<Keys, string>
        {
            [Keys.Tab] = "**Tab**", [Keys.Space] = "**Space**",
            [Keys.D1] = "**1**", [Keys.D2] = "**2**", [Keys.D3] = "**3**", [Keys.D5] = "**5**",
            [Keys.NumPad1] = "number pad", [Keys.NumPad2] = "number pad", [Keys.NumPad3] = "number pad", [Keys.NumPad5] = "number pad",
            [Keys.Oemplus] = "**+**", [Keys.Add] = "**+**", [Keys.OemMinus] = "**-**", [Keys.Subtract] = "**-**",
            [Keys.MediaNextTrack] = "media keys", [Keys.MediaPreviousTrack] = "media keys",
        };
        string page = Page();
        Assert.All(AppSettings.ReservedKeys, key => Assert.Contains(names[key], page));
        foreach (var key in new[] { "F1", "F2", "F3", "Ctrl+Z", "Ctrl+Y", "Ctrl+Shift+Z", "Ctrl+K", "Shift+Tab", "Esc" })
            Assert.Contains($"**{key}**", page);
    }

    /// <summary>The note tables are the default bindings, in order of pitch.</summary>
    [Fact]
    public void ThePageShowsTheNotesOfBothLayouts()
    {
        string page = Page();
        foreach (var bindings in new[] { AppSettings.DefaultNoteBindings(), AppSettings.DefaultPianoBindings() })
        {
            var sorted = bindings.OrderBy(b => b.Value).ToList();
            Assert.Contains("| Key | " + string.Join(" | ", sorted.Select(b => b.Key)) + " |", page);
            Assert.Contains("| Note | " + string.Join(" | ", sorted.Select(b => NoteName(b.Value))) + " |", page);
        }
    }

    private static string NoteName(int midi) =>
        new[] { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" }[midi % 12] + (midi / 12 - 1);

    private static string Page()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "docs", "learning"))) dir = dir.Parent;
        return File.ReadAllText(Path.Combine(dir!.FullName, "docs", "learning", HelpLinks.Keys));
    }
}
