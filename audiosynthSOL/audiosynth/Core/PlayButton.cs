using System.Drawing;

namespace audiosynth.Core
{
    /// <summary>The one Play / Stop look for SIMPLE and ADVANCED (D30, D116): it says what a click does.</summary>
    public static class PlayButton
    {
        public static (string text, Color back) Look(bool running) =>
            running ? (UiText.Stop, UiColors.Stop) : (UiText.Play, UiColors.Go);
    }
}
