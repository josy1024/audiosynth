using System;
using System.IO;
using System.Linq;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>The online page behind "Keys and help" (learn-path D122) says what the app does.</summary>
public class KeysHelpTests
{
    internal static string Page => File.ReadAllText(Path.Combine(HelpLinksTests.LearningFolder(), HelpLinks.Keys));

    /// <summary>A changed default key must change the page and its picture too.</summary>
    [Theory]
    [InlineData(KeyboardLayout.NoteNames, "### Note names", "### Piano row", "keys-note-names.svg")]
    [InlineData(KeyboardLayout.PianoRow, "### Piano row", "## Mouse", "keys-piano-row.svg")]
    public void Every_note_key_is_on_the_page_and_in_the_picture(KeyboardLayout layout, string from, string to, string picture)
    {
        var notes = layout == KeyboardLayout.PianoRow ? AppSettings.DefaultPianoBindings() : AppSettings.DefaultNoteBindings();
        string page = Page, part = page[page.IndexOf(from, StringComparison.Ordinal)..page.IndexOf(to, StringComparison.Ordinal)];
        string svg = File.ReadAllText(Path.Combine(HelpLinksTests.LearningFolder(), "..", "images", picture));
        Assert.Contains(picture, part);
        Assert.NotEmpty(notes);
        foreach (var (key, note) in notes)
        {
            string name = new[] { "C", "C#", "D", "D#", "E", "F", "F#", "G", "G#", "A", "A#", "B" }[note % 12] + (note / 12 - 1);
            Assert.Contains($">{key}</kbd> | <span class=\"notranslate\">{name}</span>", part);
            Assert.Matches($">{key}</text>\\s*<text[^>]*>{name}</text>", svg);
        }
        Assert.Equal(notes.Count, part.Split("</kbd> | <span").Length - 1);
    }

    [Theory]
    [InlineData("BASS / HIGH / DRUMS")]
    [InlineData("VOX VOL")]
    [InlineData("red, RECORDING")]
    [InlineData("amber, Ready…")]
    [InlineData("**+ On top** keeps")]
    [InlineData("**New** records again and replaces")]
    [InlineData("one round")]
    public void The_page_explains_tracks_and_mic_states(string text) => Assert.Contains(text, Page);
}
