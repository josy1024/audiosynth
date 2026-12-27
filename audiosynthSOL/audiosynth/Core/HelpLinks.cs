using System.Globalization;
using System.IO;

namespace audiosynth.Core
{
    /// <summary>
    /// Addresses of the online help (docs/specs/learn-path.md D102): pages of docs/learning,
    /// in the Windows display language through Google Translate. English goes straight to GitHub.
    /// Translated pages come from GitHub Pages (docs/ of main): github.com sometimes blocks Google's servers (#176).
    /// Whole pages only: a translated page does not reliably jump to a section.
    /// </summary>
    public static class HelpLinks
    {
        /// <summary>Overview of all lessons in docs/learning.</summary>
        public const string Overview = "LearningSynth.md";

        /// <summary>Every key and mouse trick on one page (D122).</summary>
        public const string Keys = "keys.md";

        private const string Folder = "/josy1024/audiosynth/blob/main/docs/learning/";

        private const string PagesFolder = "/audiosynth/learning/";

        public static string Original(string page) => "https://github.com" + Folder + page;

        public static string For(string page, CultureInfo culture)
        {
            if (!IsTranslated(culture)) return Original(page);
            string language = GoogleLanguage(culture);
            return $"https://josy1024-github-io.translate.goog{PagesFolder}{WebName(page)}?_x_tr_sl=en&_x_tr_tl={language}&_x_tr_hl={language}";
        }

        /// <summary>GitHub Pages turns x.md into x.html.</summary>
        private static string WebName(string page) => Path.ChangeExtension(page, ".html");

        /// <summary>False for English and for the invariant culture ("iv").</summary>
        public static bool IsTranslated(CultureInfo culture) => culture.TwoLetterISOLanguageName is not ("en" or "iv");

        private static string GoogleLanguage(CultureInfo culture) => culture.TwoLetterISOLanguageName switch
        {
            "zh" => IsTraditionalChinese(culture) ? "zh-TW" : "zh-CN",
            "nb" or "nn" => "no",
            var language => language,
        };

        private static bool IsTraditionalChinese(CultureInfo culture) =>
            culture.Name.Contains("Hant") || culture.Name.EndsWith("-TW") || culture.Name.EndsWith("-HK") || culture.Name.EndsWith("-MO");
    }
}