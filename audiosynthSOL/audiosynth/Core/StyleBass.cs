namespace audiosynth.Core
{
    /// <summary>
    /// A style fills both bass patterns (D133): its line goes to A, its answer to B. Fixed places, not "the selected
    /// pattern": a chain switches A and B while you listen. The selection stays, the mic loop hangs on it.
    /// </summary>
    public sealed record StyleBass(SequencerStep[] A, SequencerStep[] B)
    {
        /// <summary>A recipe without an answer plays its line in both, so nothing from the last style stays behind.</summary>
        public static StyleBass? From(RecipeStepLane? line, RecipeStepLane? answer) => line == null ? null
            : new StyleBass(StyleBarPanel.BassSteps(line), StyleBarPanel.BassSteps(answer ?? line));

        public static StyleBass Capture(StepSequencer sequencer) => new(
            sequencer.ExportPattern(SequencerPatternChoice.PatternA), sequencer.ExportPattern(SequencerPatternChoice.PatternB));

        public void ApplyTo(StepSequencer sequencer)
        {
            sequencer.ImportPattern(SequencerPatternChoice.PatternA, A);
            sequencer.ImportPattern(SequencerPatternChoice.PatternB, B);
        }
    }
}
