namespace audiosynth.Core
{
    /// <summary>
    /// App texts that were German before 0.4 (docs/specs/ui-cleanup.md D26: English UI, one place).
    /// Style and recipe texts (titles, explanations, kids notes) stay German: they are content.
    /// </summary>
    public static class UiText
    {
        // ── Crash (Program.OnCrash, app-settings 17) ──
        public const string CrashHeadline = "AudioSynth had an error and will close.";
        public const string CrashSaved = "Your session is saved and comes back at the next start.";
        public const string CrashNotSaved = "The session could not be saved.";
        public static string CrashReport(string log) => $"Report: {log}";

        // ── "? Keys and help" box (after the play line, which depends on the key layout) ──
        public const string KeysHelp =
            "Knobs and steps: mouse wheel, or drag up / down with the left or right button. Shift / Ctrl = fine. " +
            "Right-click a knob = off / bypass (e.g. DRUMS, CHORDS, CHORUS). Double-click = default.\r\n\r\n" +
            "Steps: pick the track BASS / HIGH / DRUMS above the steps. Lanes NOTE / GATE / ACCENT / SLIDE / OCT choose what the 16 buttons edit. " +
            "HIGH: the steps, your keys and loop 1 work on the Vox voice; box 1 shows VOWEL, VIBRATO, BRIGHTNESS, ATTACK, RELEASE and HARMONY. " +
            "NOTE: click = on / off, right-click = next note, wheel = ±1 semitone (SLIDE does nothing on HIGH). " +
            "DRUMS: pick KICK / SNARE / HAT / CLAP; 2 = play it, 3 = ● REC on / off, hold 3 (or ● REC) 1 s = clear that drum. HAT steps: click = closed ● → open O → off.\r\n\r\n" +
            "Loops: 1 = loop of the selected track, bass or HIGH (REC → PLAY → DUB, hold 1 s = clear), 5 = mic loop (tap = next state, hold 1 s = clear), Ctrl+Z / ↶ = undo (while a loop records: its last pass), Ctrl+Y / ↷ = redo, right-click ↶ = list of steps. " +
            "Loops start on the next bar; the bass loop belongs to Pattern A / B, the HIGH loop is one line for both. " +
            "Mic loop: red RECORDING means it records (also on top), amber Ready… counts down and does not record yet, green Playing does not record, grey Sing! is empty. " +
            "While it plays, SIMPLE shows + On top (sing over it, the old take stays, stops after one round) and New (record again, replaces the old take; ↶ brings it back); in ADVANCED, 5 sings on top until you press 5 again.\r\n\r\n" +
            "Mixer: BASS = sequencer bass line, KEYS/MIDI = notes you play live, then drums, chords, VOX VOL (HIGH), mic loop, BPM and master. " +
            "Right-click MASTER = mute everything (red OFF, volume stays), right-click again = sound back. " +
            "NOISE = rain/wind/air/metal bed (button under the knob picks the type); it plays with the transport and fades out on Stop. " +
            "Rest the mouse on ROOM for half a second: SIZE, DECAY, MIX, PRE-DLY.\r\n\r\n" +
            "F2 = SIMPLE ↔ ADVANCED. SIMPLE: the pictures pick what the big steps play (whale = bass, drums, bell = hat, hands = clap); a step you switch on plays once. " +
            "Reset Drums empties only the drums, Clear All empties bass, HIGH and drums (knobs, style and mic loops stay); ↶ brings them back.";

        // ── Recipes ──
        /// <summary>Marks the "renamed on import" warning, so the UI can find it.</summary>
        public const string AlreadyExistedMarker = "already existed";
        public static string AlreadyExisted(string oldTitle, string newTitle) =>
            $"\"{oldTitle}\" {AlreadyExistedMarker}: saved as \"{newTitle}\".";
        public const string FileTooBig = "File too big (max. 256 KB).";
        public const string SourceBundled = "Built-in";
        public const string SourceDownloaded = "Downloaded";
        public const string SourceOwn = "Own";
        public const string NotSafeForKids = "This recipe is not safe enough for kids and will not play.";

        // ── Style preview card and recipe download ──
        public const string Apply = "Apply";
        public const string Back = "Back";
        public const string Cancel = "Cancel";
        public static string CancelProgress(int done, int total) => $"Cancel {done} / {total}";
        public const string NewRecipes = "↻ New recipes";
        public const string NewRecipesTitle = "New recipes";
        public const string RecipesTitle = "Recipes";
        public static string DownloadFailed(string error) => $"Did not work: {error}\r\nThe built-in recipes still work.";
        public static string Downloaded(int count, string skipped) =>
            $"{count} recipes downloaded." + (skipped.Length > 0 ? $" Skipped: {skipped}" : "");
        public const string DownloadCancelled = "Cancelled. The built-in recipes still work.";

        // ── Simple view ──
        public const string Simple = "Simple";
        public const string Advanced = "Advanced";
        public const string Tempo = "Tempo";
        public const string Sound = "Sound";
        public const string Volume = "Volume";

        // ── Drum kit ──
        public const string NextKitHint = "Click = next kit.";

        // ── Audio output and monitor ──
        public const string WindowsDefaultOutput = "Windows default (follows)";
        public const string OutputTip = "Audio output. \"Windows default\" follows when Windows switches (e.g. headphones → speakers).";
        public static string MonitorNow(string device) => $"Now: {device}.";
        public const string MonitorOff = "Monitor off.";
        public static string MonitorTip(string now) =>
            $"Monitor output: only the mic, always to the headphones — never the speakers. \"Auto\" = first headset. {now}";
        public static string WindowsDefaultChanged(string status) => $"Windows default changed — {status}";
        /// <summary>Stability spec Decision 17 (josy 2026-12-20, #75).</summary>
        public static string NoSound(string device, string error) =>
            $"No sound: {device} fails in Windows ({error}). Pick another output or restart Windows audio. Retrying…";
        public const string MonitorNoHeadset = "Monitor: no headphones found — monitor stays off (no feedback through the speakers).";
        public static string MonitorOn(string device) => $"Monitor on {device}";
        public static string MonitorFailed(string device, string error) => $"Monitor does not work on {device}: {error}";

        // ── Status history and bypass (D27) ──
        public const string NoMessagesYet = "No messages yet.";
        public const string BypassNote = "OFF — turning still works, it applies when switched on";
    }
}
