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
