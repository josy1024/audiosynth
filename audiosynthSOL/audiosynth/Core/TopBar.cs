namespace audiosynth.Core
{
    /// <summary>
    /// Where the buttons of the top bar start, at 100 % (D119): everything for the file on the left,
    /// Styles on the right next to the view button. In SIMPLE the arrows stand on both sides of Styles.
    /// </summary>
    public static class TopBar
    {
        public const int Gap = 6;
        private const int Wide = 92, UndoPair = 92, Sign = 48;

        public const int Save = 8;
        public const int Open = Save + Wide + Gap;
        public const int Import = Open + Wide + Gap;
        public const int Export = Import + Wide + Gap;
        public const int Undo = Export + Wide + Gap;
        public const int Help = Undo + UndoPair + Gap;
        public const int Palette = Help + Wide + Gap;

        public const int SettingsWidth = 112;
        /// <summary>SIMPLE has no >_ button, so Settings moves up to Help.</summary>
        public static int Settings(bool simple) => simple ? Palette : Palette + Sign + Gap;

        public const int ArrowWidth = 44, StylesWidth = 110;
        public const int StylePrev = 768;
        public const int Styles = StylePrev + ArrowWidth + Gap;
        public const int StyleNext = Styles + StylesWidth + Gap;
    }
}
