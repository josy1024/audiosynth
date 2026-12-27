using System;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using audiosynth.Core;
using Xunit;

namespace audiosynth.Tests;

/// <summary>Online help links and the pages behind them (learn-path D98, D102, #147).</summary>
public sealed class HelpLinksTests
{
    private const string Page = "/josy1024/audiosynth/blob/main/docs/learning/LearningSynth.md";

    [Theory]
    [InlineData("en-US")]
    [InlineData("en-GB")]
    [InlineData("")] // invariant: no language known
    public void English_opens_the_original(string culture) =>
        Assert.Equal("https://github.com" + Page, HelpLinks.For(HelpLinks.Overview, CultureInfo.GetCultureInfo(culture)));

    [Theory]
    [InlineData("de-AT", "de")]
    [InlineData("fr-FR", "fr")]
    [InlineData("zh-TW", "zh-TW")]
    [InlineData("zh-HK", "zh-TW")]
    [InlineData("zh-CN", "zh-CN")]
    [InlineData("nb-NO", "no")]
    public void Other_languages_open_the_translated_page(string culture, string language) =>
        Assert.Equal($"https://josy1024-github-io.translate.goog/audiosynth/learning/LearningSynth.html?_x_tr_sl=en&_x_tr_tl={language}&_x_tr_hl={language}",
            HelpLinks.For(HelpLinks.Overview, CultureInfo.GetCultureInfo(culture)));

    [Theory]
    [InlineData(HelpLinks.Overview)]
    [InlineData(HelpLinks.Keys)]
    public void The_linked_page_exists(string page) => Assert.True(File.Exists(Path.Combine(LearningFolder(), page)));

    [Fact]
    public void The_key_page_opens_in_the_windows_language_too()
    {
        Assert.Equal("https://github.com/josy1024/audiosynth/blob/main/docs/learning/keys.md", HelpLinks.For(HelpLinks.Keys, CultureInfo.GetCultureInfo("en-US")));
        Assert.StartsWith("https://josy1024-github-io.translate.goog/audiosynth/learning/keys.html?", HelpLinks.For(HelpLinks.Keys, CultureInfo.GetCultureInfo("de-AT")));
    }

    /// <summary>Every link between the learning pages leads to a file, and to a section that is there.</summary>
    [Fact]
    public void Links_in_the_learning_pages_are_not_broken()
    {
        var broken = Directory.GetFiles(LearningFolder(), "*.md").SelectMany(file =>
            Regex.Matches(File.ReadAllText(file), @"\]\(([^)#\s]*)(?:#([^)\s]+))?\)")
                .Where(m => !m.Groups[1].Value.Contains("://"))
                .Where(m => !Exists(file, m.Groups[1].Value, m.Groups[2].Value))
                .Select(m => $"{Path.GetFileName(file)}: {m.Value}"));
        Assert.Empty(broken);
    }

    /// <summary>The web page only holds docs/ (#176): links to other files of the repo need the full GitHub address.</summary>
    [Fact]
    public void Links_out_of_docs_are_full_addresses_to_existing_files()
    {
        string docs = Path.GetDirectoryName(LearningFolder())!, root = Path.GetDirectoryName(docs)!;
        var files = new[] { "learning", "guides" }.SelectMany(d => Directory.GetFiles(Path.Combine(docs, d), "*.md"));
        var wrong = files.SelectMany(file => Regex.Matches(File.ReadAllText(file), @"\]\(([^)#\s]+)(?:#[^)\s]+)?\)")
            .Select(m => m.Groups[1].Value)
            .Where(link => !WorksOnTheWeb(file, link))
            .Select(link => $"{Path.GetFileName(file)}: {link}"));
        Assert.Empty(wrong);

        bool WorksOnTheWeb(string file, string link)
        {
            var own = Regex.Match(link, "^https://github.com/josy1024/audiosynth/(?:blob|tree)/main/(.+)$");
            if (own.Success) return Path.Exists(Path.Combine(root, own.Groups[1].Value));
            return link.Contains("://") || Path.GetFullPath(Path.Combine(Path.GetDirectoryName(file)!, link)).StartsWith(docs + Path.DirectorySeparatorChar);
        }
    }

    private static bool Exists(string from, string target, string anchor)
    {
        string path = target.Length == 0 ? from : Path.GetFullPath(Path.Combine(Path.GetDirectoryName(from)!, target));
        if (!File.Exists(path)) return anchor.Length == 0 && Directory.Exists(path);
        bool ownAnchor = Path.GetDirectoryName(path) == LearningFolder(); // other files use GitHub's heading anchors
        return anchor.Length == 0 || !ownAnchor || File.ReadAllText(path).Contains($"<a id=\"{anchor}\"></a>");
    }

    [Fact]
    public void The_key_list_names_the_help_key() => Assert.Contains("F1 = Help", UiText.KeysHelp);

    private static string LearningFolder()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !Directory.Exists(Path.Combine(dir.FullName, "docs", "learning"))) dir = dir.Parent;
        return Path.Combine(dir!.FullName, "docs", "learning");
    }
}