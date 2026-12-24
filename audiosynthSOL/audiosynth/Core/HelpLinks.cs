using System.Globalization;

namespace audiosynth.Core
{
    /// <summary>
    /// Addresses of the online help (docs/specs/learn-path.md D102): pages of docs/learning on GitHub,
    /// in the Windows display language through Google Translate. English goes straight to GitHub.
    /// Whole pages only: a translated page does not reliably jump to a section.
    /// </summary>
    public static class HelpLinks
    {
        /// <summary>Overview of all lessons in docs/learning.</summary>
        public const string Overview = "LearningSynth.md";

        private const string Folder = "/josy1024/audiosynth/blob/main/docs/learning/";

        public static string Original(string page) => "https://github.com" + Folder + page;

        public static string For(string page, CultureInfo culture)
        {
            if (!IsTranslated(culture)) return Original(page);
            string language = GoogleLanguage(culture);
            return $"https://github-com.translate.goog{Folder}{page}?_x_tr_sl=en&_x_tr_tl={language}&_x_tr_hl={language}";
        }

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