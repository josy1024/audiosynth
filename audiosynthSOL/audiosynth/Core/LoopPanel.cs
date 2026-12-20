using System;
using System.Drawing;

namespace audiosynth.Core
{
    /// <summary>
    /// One hold-to-clear switch (● LOOP, ● MIC, ● REC, keys 1 / 5 / 3): tap = toggle on release,
    /// hold 1 s = clear (#95, moved out of the window). The window owns the timer and calls
    /// <see cref="HoldElapsed"/> when it fires.
    /// </summary>
    public sealed class HoldSwitch
    {
        public const int HoldToClearMs = 1000;

        public bool IsDown { get; private set; }
        public bool Cleared { get; private set; }

        /// <summary>Press. False for a repeat (key auto-repeat): the hold timer must not restart.</summary>
        public bool Down()
        {
            if (IsDown) return false;
            IsDown = true;
            Cleared = false;
            return true;
        }

        /// <summary>The hold timer fired: true = clear now (the switch is still held).</summary>
        public bool HoldElapsed()
        {
            if (!IsDown) return false;
            Cleared = true;
            return true;
        }

        /// <summary>Release: true = toggle (a tap, not a hold that already cleared).</summary>
        public bool Up()
        {
            if (!IsDown) return false;
            IsDown = false;
            return !Cleared;
        }
    }

    /// <summary>Texts, colours and small sums of the loop pedal panel (#95): window-free, so tested.</summary>
    public static class LoopPanel
    {
        /// <summary>Bars of the mic loop for the bar dropdown index (1 bar / 2 bars / 4 bars; default 2).</summary>
        public static int MicBars(int selectedIndex) => selectedIndex switch { 0 => 1, 2 => 4, _ => 2 };

        /// <summary>Loop 1 follows the selected track (D39): on the HIGH track it records the HIGH loop.</summary>
        public static LoopTarget Retarget(LoopTarget target, bool isHighTrack) =>
            target == LoopTarget.BassLoop && isHighTrack ? LoopTarget.HighLoop : target;

        /// <summary>Button colour and text for a loop state; <paramref name="blink"/> flashes the armed states.</summary>
        public static (Color color, string text) Look(LoopState state, string name, bool blink) => state switch
        {
            LoopState.ArmedRec => (blink ? Color.Crimson : Color.FromArgb(90, 40, 40), $"● {name}"),
            LoopState.Recording => (Color.Crimson, "● REC"),
            LoopState.Playing => (Color.ForestGreen, "▶ PLAY"),
            LoopState.ArmedDub => (blink ? Color.DarkOrange : Color.FromArgb(90, 60, 20), "● DUB"),
            LoopState.Dubbing => (Color.DarkOrange, "● DUB"),
            _ => (Color.FromArgb(70, 75, 85), $"● {name}")
        };

        /// <summary>The ● MIC button text: slot when empty, bar count while recording.</summary>
        public static string MicButtonText(LoopState state, string lookText, string slot, int barNow, int bars) => state switch
        {
            LoopState.Empty => $"● MIC {slot}",
            LoopState.Recording => $"● REC {barNow}/{bars}",
            _ => $"{lookText} {slot}"
        };

        /// <summary>Which bar (1-based) the mic loop is in while recording.</summary>
        public static int MicBarNow(int position, int lengthSamples, int bars)
        {
            int barLength = Math.Max(1, lengthSamples / Math.Max(1, bars));
            return Math.Clamp(position / barLength + 1, 1, bars);
        }

        public static string? BassLoopMessage(LoopState state) => state switch
        {
            LoopState.ArmedRec => "Note loop armed — recording starts on step 1 of the next bar. Play on the note keys.",
            LoopState.Recording => "Note loop REC — play now; notes land on the steps of this pattern. Press 1 to play it back.",
            LoopState.Playing => "Note loop plays (it is the pattern). Press 1 to overdub, hold 1 to clear, Ctrl+Z = undo.",
            LoopState.ArmedDub => "Note loop: overdub starts on the next bar…",
            LoopState.Dubbing => "Note loop DUB — played steps are replaced, the rest stays. Press 1 to stop.",
            LoopState.Empty => "Note loop empty — press 1 to record.",
            _ => null
        };

        public static string? MicLoopMessage(LoopState state, string slot, int bars) => state switch
        {
            LoopState.ArmedRec => $"Mic loop {slot} armed — recording starts on step 1 of the next bar.",
            LoopState.Recording => $"Mic loop {slot} REC — sing / play now. After {bars} bar{(bars == 1 ? "" : "s")} it plays back by itself.",
            LoopState.Playing => $"Mic loop {slot} plays with the sequencer while Pattern {slot} runs (MIC VOL sets the level). Press 5 to overdub, hold 5 to clear.",
            LoopState.ArmedDub => $"Mic loop {slot}: overdub starts on the next bar…",
            LoopState.Dubbing => $"Mic loop {slot} DUB — your new take is layered on top. Press 5 to stop.",
            LoopState.Empty => $"Mic loop {slot} empty — press 5 (or ● MIC) to record.",
            _ => null
        };

        public static string ClearedMessage(LoopTarget target) => target switch
        {
            LoopTarget.HighLoop => "HIGH loop cleared — Ctrl+Z / ↶ brings it back.",
            LoopTarget.BassLoop => "Note loop cleared (pattern emptied) — Ctrl+Z / ↶ brings it back.",
            _ => "Mic loop cleared — Ctrl+Z / ↶ brings it back.",
        };

        public static string UndoMessage(LoopTarget target) =>
            target == LoopTarget.BassLoop ? "Undo: note loop back to before the last pass." : "Undo: mic loop back to before the last pass.";

        /// <summary>dB to a linear gain factor (MIC GAIN, FEEDBACK).</summary>
        public static float DbToGain(float db) => MathF.Pow(10f, db / 20f);

        /// <summary>Mic latency compensation in samples: output latency + capture buffer + the user's offset.</summary>
        public static int LatencySamples(int outputLatencyMs, int captureBufferMs, int offsetMs, int sampleRate) =>
            Math.Max(0, (outputLatencyMs + captureBufferMs + offsetMs) * sampleRate / 1000);

        public const float MeterFloorDb = -60f;
        public const float MeterTargetDb = -12f;

        /// <summary>Meter position 0…1 on a dB scale (−60 … 0 dBFS), so quiet signals still show.</summary>
        public static float MeterFraction(float peak)
        {
            if (peak <= 0f) return 0f;
            float db = 20f * MathF.Log10(peak);
            return Math.Clamp((db - MeterFloorDb) / -MeterFloorDb, 0f, 1f);
        }

        /// <summary>Meter colour: red near clipping, gold in the good range, green below.</summary>
        public static Color MeterColor(float peak) => peak >= 0.95f ? Color.Red : peak >= 0.25f ? Color.Gold : Color.SpringGreen;
    }
}
