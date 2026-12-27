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

        /// <summary>The hold timer fired: true = clear now (the switch is still held).
        /// Once only: several buttons share one switch (mic tile, + On top, New), and a
        /// second clear would snapshot the empty loop over the undo.</summary>
        public bool HoldElapsed()
        {
            if (!IsDown || Cleared) return false;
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

        /// <summary>The button hid while held (the SIMPLE mic tile splits, D70): forget the press,
        /// so no clear fires and the next press counts again.</summary>
        public void Cancel()
        {
            IsDown = false;
            Cleared = false;
        }
    }

    /// <summary>Pictures for the mic states (D69): colour is never the only sign.</summary>
    public enum MicPicture { Microphone, MicrophoneDot, Speaker, MicrophonePlus, MicrophoneCross }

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
            _ => (UiColors.Adapt(Color.FromArgb(70, 75, 85)), $"● {name}")
        };

        /// <summary>D127: grey = off, amber blinking = waits for the bar, orange = loud (red would mean recording).</summary>
        public static (Color back, Color fore) LoudLook(LoudState state, bool blink) => state switch
        {
            LoudState.Off => (UiColors.ButtonOff, UiColors.Text),
            LoudState.On => (Color.DarkOrange, Color.Black),
            _ => (blink ? MicArmedColor : Color.FromArgb(90, 60, 20), blink ? Color.Black : Color.White),
        };

        // ---------------- D68 – D69: clear MIC states ----------------
        // Red means recording, always and only (REC and DUB). Waiting is amber with a
        // countdown, playing is green, empty is grey. Orange is gone from the MIC button.
        // SIMPLE and ADVANCED read this one function; LOOP 1 keeps Look above.

        public static Color MicEmptyColor => UiColors.Adapt(Color.FromArgb(70, 75, 85));
        public static readonly Color MicArmedColor = Color.FromArgb(210, 150, 0); // amber, not orange
        public static readonly Color MicRecordingColor = Color.Crimson;
        public static readonly Color MicPlayingColor = Color.ForestGreen;

        /// <summary>Colour, big word, small word and picture for a mic state (D69).
        /// <paramref name="countdown"/> is <see cref="MicCountdown"/>, barNow/bars the recording bar.</summary>
        public static (Color color, string big, string small, MicPicture picture) MicLook(
            LoopState state, int countdown, int barNow, int bars) => state switch
        {
            LoopState.ArmedRec or LoopState.ArmedDub =>
                (MicArmedColor, $"Ready… {Math.Clamp(countdown, 1, 4)}", "not recording yet", MicPicture.Microphone),
            LoopState.Recording =>
                (MicRecordingColor, "RECORDING", $"{Math.Clamp(barNow, 1, Math.Max(1, bars))} / {Math.Max(1, bars)}", MicPicture.MicrophoneDot),
            LoopState.Playing =>
                (MicPlayingColor, "Playing", "not recording", MicPicture.Speaker),
            LoopState.Dubbing =>
                (MicRecordingColor, "RECORDING", "on top", MicPicture.MicrophonePlus),
            _ =>
                (MicEmptyColor, "Sing!", "click = record", MicPicture.Microphone)
        };

        /// <summary>D80, D121: the ADVANCED mic tile and its parts while playing (+ On top | New | Clear),
        /// inside the MIC LOOP box, at 100 %.</summary>
        public static readonly System.Drawing.Rectangle MicTileBounds = new(8, 18, 154, 46);
        public static readonly System.Drawing.Rectangle MicOnTopBounds = new(8, 18, 62, 46);
        public static readonly System.Drawing.Rectangle MicNewBounds = new(72, 18, 44, 46);
        public static readonly System.Drawing.Rectangle MicClearBounds = new(118, 18, 44, 46);

        /// <summary>D121: dark red like Reset Drums, so it does not look like the two green recording buttons.</summary>
        public static readonly System.Drawing.Color MicClearColor = System.Drawing.Color.FromArgb(120, 50, 50);

        /// <summary>Beats left until step 1 of the next bar, for the armed countdown:
        /// 4 on beat 1 down to 1 on beat 4, never 0 or 5. Stopped (step −1) shows 4.</summary>
        public static int MicCountdown(int activeStep)
        {
            if (activeStep < 0 || activeStep > 15) return 4;
            return 4 - activeStep / 4;
        }

        /// <summary>How full the recording bar along the tile's lower edge is: 0 … 1 over the loop length.</summary>
        public static double MicProgress(int position, int lengthSamples) =>
            lengthSamples <= 0 ? 0 : Math.Clamp(position / (double)lengthSamples, 0, 1);

        /// <summary>Where the level dot sits while recording, from the mic peak (0 = dead mic, left).</summary>
        public static float MicLevelFraction(float micPeak) => MeterFraction(micPeak);

        /// <summary>The slot lives in the ADVANCED group title now, not on the button (D69).</summary>
        public static string MicGroupTitle(string slot) => $"5. MIC LOOP · {slot}";

        /// <summary>Which bar (1-based) the mic loop is in while recording.</summary>
        public static int MicBarNow(int position, int lengthSamples, int bars)
        {
            int barLength = Math.Max(1, lengthSamples / Math.Max(1, bars));
            return Math.Clamp(position / barLength + 1, 1, bars);
        }

        public static string? BassLoopMessage(LoopState state) => state switch
        {
            LoopState.ArmedRec => "Note loop armed — recording starts on step 1 of the next bar. Play on the note keys.",
            LoopState.Recording => "Note loop REC — play now; played steps are replaced, the rest stays. Press 1 to play it back.",
            LoopState.Playing => "Note loop plays (it is the pattern). Press 1 to overdub, hold 1 to clear, Ctrl+Z = undo.",
            LoopState.ArmedDub => "Note loop: overdub starts on the next bar…",
            LoopState.Dubbing => "Note loop DUB — played steps are replaced, the rest stays. Press 1 to stop.",
            LoopState.Empty => "Note loop empty — press 1 to record.",
            _ => null
        };

        public static string? MicLoopMessage(LoopState state, string slot, int bars, bool simple) => state switch
        {
            LoopState.ArmedRec => $"Mic loop {slot}: Ready — not recording yet, recording starts on step 1 of the next bar.",
            LoopState.Recording => $"Mic loop {slot} RECORDING — sing / play now. After {bars} bar{(bars == 1 ? "" : "s")} it plays back by itself.",
            LoopState.Playing when !simple => $"Mic loop {slot} Playing — not recording. Press 5 to sing on top, hold 5 to clear.",
            LoopState.Playing => $"Mic loop {slot} Playing — not recording. + On top sings over it, New records again and replaces it, hold 5 to clear.",
            LoopState.ArmedDub => $"Mic loop {slot}: Ready — not recording yet, singing on top starts on the next bar…",
            LoopState.Dubbing => $"Mic loop {slot} RECORDING on top — the old take stays under the new one. Press 5 to stop.",
            LoopState.Empty => $"Mic loop {slot} empty — Sing! Click (or press 5) to record.",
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
