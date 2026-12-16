using System.Runtime.InteropServices;

namespace audiosynth
{
    /// <summary>
    /// Mouse usability: the wheel acts on the knob or step button under the pointer (not on whatever has the focus),
    /// and right button + drag up/down changes step values.
    /// </summary>
    public partial class KeyPlayerForm : IMessageFilter
    {
        private const int WM_MOUSEWHEEL = 0x020A;
        private const int WheelDelta = 120;
        private const int StepDragPixels = 12;

        private (int index, int startY, bool moved)? stepRightDrag;
        private int stepWheelAccumulator;

        [DllImport("user32.dll")]
        private static extern IntPtr WindowFromPoint(Point point);

        private void StartMouseWheelRouting() => Application.AddMessageFilter(this);
        private void StopMouseWheelRouting() => Application.RemoveMessageFilter(this);

        public bool PreFilterMessage(ref Message m)
        {
            if (m.Msg != WM_MOUSEWHEEL || IsDisposed) return false;

            long w = m.WParam.ToInt64();
            long l = m.LParam.ToInt64();
            int delta = (short)((w >> 16) & 0xFFFF);
            var screen = new Point((short)(l & 0xFFFF), (short)((l >> 16) & 0xFFFF));
            var target = Control.FromChildHandle(WindowFromPoint(screen));
            if (target == null || target.FindForm() != this) return false;

            if (target is KnobControl knob)
            {
                knob.Nudge(delta);
                return true;
            }

            if (target is Button b && b.Tag is int index && index is >= 0 and < 16 && ReferenceEquals(stepButtons[index], b))
            {
                // Collect fine (touchpad) deltas into whole notches so a step moves one value per notch
                stepWheelAccumulator += delta;
                while (Math.Abs(stepWheelAccumulator) >= WheelDelta)
                {
                    int dir = Math.Sign(stepWheelAccumulator);
                    stepWheelAccumulator -= dir * WheelDelta;
                    NudgeStep(index, dir);
                }
                return true;
            }
            return false;
        }

        /// <summary>One wheel notch / drag step on a step button: up (+1) or down (−1) for the selected lane.</summary>
        private void NudgeStep(int index, int dir)
        {
            if (isDrumStepMode)
            {
                synthEngine.Drums.SetStep(selectedDrumInst, index, dir > 0);
                MarkDrumPatternCustom();
            }
            else
            {
                var seq = synthEngine.Sequencer;
                switch (selectedLane)
                {
                    case StepLane.Note: seq.NudgeStepNote(index, dir); break;
                    case StepLane.Gate: seq.NudgeStepGate(index, dir); break;
                    case StepLane.Accent: seq.SetStepAccent(index, dir > 0); break;
                    case StepLane.Slide: seq.SetStepSlide(index, dir > 0); break;
                    case StepLane.Octave: seq.CycleStepOctave(index, dir); break;
                }
            }
            UpdateStepButtonAppearance(index, index == synthEngine.Groovebox.ActiveStepIndex);
        }

        private void MarkDrumPatternCustom()
        {
            isApplyingPreset = true;
            cboDrumPattern.SelectedIndex = (int)DrumPatternType.Custom;
            isApplyingPreset = false;
        }
    }
}
