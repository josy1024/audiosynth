using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using audiosynth.Core;

namespace audiosynth
{
    /// <summary>"? Help" in the top bar and F1, the same in SIMPLE and ADVANCED (docs/specs/learn-path.md D98).</summary>
    public partial class KeyPlayerForm
    {
        private Button btnHelp = null!;

        private void BuildHelpButton(int x) => btnHelp = TopBarButton(UiText.Help, x, 92, ShowHelpMenu, UiText.HelpTip);

        private void ShowHelpMenu()
        {
            var language = CultureInfo.CurrentUICulture;
            bool translated = HelpLinks.IsTranslated(language);
            var entries = new List<PickEntry?>(LearnMenuEntries())
            {
                null,
                new(UiText.KeysHelpTitle, false, () => OpenUrl(HelpLinks.For(HelpLinks.Keys, language)), // D122
                    Tip: translated ? UiText.KeysOnlineTranslatedTip : UiText.KeysOnlineTip),
                new(UiText.KeysOffline, false, ShowKeysHelp, Tip: UiText.KeysOfflineTip),
                null,
                new(UiText.OnlineHelp, false, () => OpenUrl(HelpLinks.For(HelpLinks.Overview, language)),
                    Tip: translated ? UiText.OnlineHelpTranslatedTip : UiText.OnlineHelpTip),
            };
            if (translated)
                entries.Add(new(UiText.OnlineHelpEnglish, false, () => OpenUrl(HelpLinks.Original(HelpLinks.Overview)), Tip: UiText.OnlineHelpTip));
            PickMenu.Show(btnHelp, entries, UiScaler.Px(16));
        }

        private void ShowKeysHelp() =>
            MessageBox.Show(this, HelpText, UiText.KeysHelpTitle, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }
}