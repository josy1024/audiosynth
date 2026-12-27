namespace audiosynth.Core
{
    /// <summary>
    /// App texts that were German before 0.4 (docs/specs/ui-cleanup.md D26: English UI, one place).
    /// Style and recipe texts (titles, explanations, kids notes) stay German: they are content.
    /// </summary>
    public static partial class UiText
    {
        // ── Crash (Program.OnCrash, app-settings 17) ──
        public const string CrashHeadline = "AudioSynth had an error and will close.";
        public const string CrashSaved = "Your session is saved and comes back at the next start.";
        public const string CrashNotSaved = "The session could not be saved.";
        public static string CrashReport(string log) => $"Report: {log}";

        // ── Play / Stop, the same in both views (D30, D116) ──
        public const string Play = "▶ Play";
        public const string Stop = "⏹ Stop";

        // ── Names only a screen reader says (D117) ──
        public static string StepName(int number, bool on) => $"Step {number}, {(on ? PaletteOn : PaletteOff)}";
        public const string KitPrevious = "Previous drum kit";
        public const string KitNext = "Next drum kit";
        public const string LearnClose = "Close the learning";

        // ── Style popup ──
        public const string StylesTitle = "What do you want to play?";
        public const string StylesHint = "Right-click or hold = listen in";

        // ── "? Help" menu (learn-path D98, D102) ──
        public const string Help = "? Help";
        public const string HelpTip = "What happens if …? Try it out, key list and online help (F1).";
        public const string KeysHelpTitle = "Keys and help";
        public const string KeysOnlineTip = "Opens the list of all keys in your browser.";
        public const string KeysOnlineTranslatedTip = "Opens the list of all keys in your browser, translated into your Windows language by Google.";
        public const string KeysOffline = "Keys and help (offline)";
        public const string KeysOfflineTip = "The same in short, here in the app. Works without internet.";
        public const string OnlineHelp = "Online help";
        public const string OnlineHelpEnglish = "Online help (English)";
        public const string OnlineHelpTip = "Opens the lessons on GitHub in your browser.";
        public const string OnlineHelpTranslatedTip = "Opens the lessons in your browser, translated into your Windows language by Google.";

        // ── Learning path "What happens if …?" (learn-path D97 – D101); the steps are in LearnPath ──
        public const string LearnTip = "Try it out, step by step. Your own sound comes back at the end.";
        public const string LearnBack = "< Back";
        public const string LearnNext = "Next >";
        public const string LearnDone = "Done";
        public const string LearnMore = "Read more ↗";
        public static string LearnStepOf(int step, int of) => $"Step {step} of {of}";
        public const string LearnRunning = "Learning: this is a practice sound, yours is safe. ✕ or Esc = back to your sound.";
        public const string LearnEnded = "Your sound is back.";
        public const string LearnStopRecording = "Stop the recording first.";
        public const string LearnNoSound = "The practice sound (Disco Funk) is missing.";
        public const string LearnUndoTip = "Back to the start of this step (Ctrl+Z).";

        // ── ">_" command palette (command-palette D103 – D106) ──
        public const string PaletteButton = ">_";
        public const string PaletteTip = "Find a control or a setting (Ctrl+K).";
        public const string PalettePlaceholder = "Search controls and settings…";
        public const string PaletteStart = "Type a word, for example echo, reso or drum.";
        public const string PaletteNothing = "Nothing found. Try another word.";
        public const string PaletteOnlyAdvanced = "Search is in Advanced (F2).";
        public const string PalettePlaceBass = "1. Bass Sound";
        public const string PalettePlaceHigh = "1. HIGH";
        public const string PalettePlaceRoom = "ROOM details";
        public const string PaletteOn = "on";
        public const string PaletteOff = "off";
        public const string PaletteAutomatic = "automatic";
        public static string PalettePlaceSettings(string section) => $"⚙ {section}";
        public static string PaletteSettingShown(string label) => $"Settings opened at {label}.";
        /// <summary>For an editor before 0.5.0, which only finds the section.</summary>
        public static string PaletteSettingOpened(string label, string section, bool advanced) =>
            $"Settings opened: look for {label} under {section}." + (advanced ? " It is an advanced field: tick \"Erweitert anzeigen\" there." : "");
        public static string PaletteJumped(string label, string where) =>
            where.Length > 0 ? $"{label} is here, in {where}." : $"{label} is here.";
        public static string PaletteNeedsVox(string label) => $"{label} works with Vox only. The E-Piano is on now.";

        // ── "Keys and help" box (after the play line, which depends on the key layout) ──
        public const string KeysHelp =
            "Knobs and steps: mouse wheel, or drag up / down with the left or right button. Shift / Ctrl = fine. " +
            "Right-click a knob = off / bypass (e.g. DRUMS, CHORDS, CHORUS). Double-click = default.\r\n\r\n" +
            "Steps: pick the track BASS / HIGH / DRUMS above the steps. Lanes NOTE / GATE / ACCENT / SLIDE / OCT choose what the 16 buttons edit. " +
            "HIGH: the steps, your keys and loop 1 work on the Vox voice or the E-Piano (SOUND in box 1, hold several keys for a chord); box 1 shows VOWEL, VIBRATO, BRIGHTNESS, ATTACK, RELEASE and HARMONY. " +
            "NOTE: click = on / off, right-click = next note, wheel = ±1 semitone (SLIDE does nothing on HIGH). " +
            "DRUMS: pick KICK / SNARE / HAT / CLAP; 2 = play it, 3 = ● REC on / off, hold 3 (or ● REC) 1 s = clear that drum. HAT steps: click = closed ● → open O → off. " +
            "Hold 1 s to reset: NOTE / GATE / ACCENT / SLIDE / OCT = that lane on all 16 steps, BASS / HIGH / DRUMS or one drum = the whole track. ↶ brings it back.\r\n\r\n" +
            "Loops: 1 = loop of the selected track, bass or HIGH (REC → PLAY → DUB, hold 1 s = clear), 5 = mic loop (tap = next state, hold 1 s = clear), Ctrl+Z / ↶ = undo (while a loop records: its last pass), Ctrl+Y / ↷ = redo, right-click ↶ = list of steps. " +
            "Loops start on the next bar; the bass loop belongs to Pattern A / B, the HIGH loop is one line for both. " +
            "Mic loop: red RECORDING means it records (also on top), amber Ready… counts down and does not record yet, green Playing does not record, grey Sing! is empty. " +
            "While it plays, SIMPLE shows + On top (sing over it, the old take stays, stops after one round) and New (record again, replaces the old take; ↶ brings it back); in ADVANCED, 5 sings on top until you press 5 again. " +
            "The Clear button (SIMPLE: while the loop plays, ADVANCED: under the level meter) throws the recording away, like holding 5; ↶ brings it back. " +
            "KARAOKE (big button in SIMPLE, checkbox next to Monitor in ADVANCED) sends your live voice to the speakers, also while stopped; it is always off at app start and never saved, MIC VOL sets its level, MASTER mute silences it, and a feedback guard turns it down when it starts to howl. Monitor stays headset-only and switches off when KARAOKE goes on. " +
            "Voice (picture button in SIMPLE, button in the MIC LOOP box in ADVANCED) opens a list with one click: Normal, Hall, Echo, Robot, Monster (deep), Mouse (high), and the strength 1 to 5 (the Effect slider in SIMPLE, 5 = full). The effect is recorded too, so every layer can have its own voice and Export voice contains it; Normal is your plain voice and the start value.\r\n\r\n" +
            "Mixer: BASS = sequencer bass line, KEYS/MIDI = notes you play live, then drums, chords, VOX VOL (HIGH), mic loop, BPM and master. " +
            "Right-click MASTER = mute everything (red OFF, volume stays), right-click again = sound back. " +
            "NOISE = rain/wind/air/metal bed (button under the knob picks the type); it plays with the transport and fades out on Stop. " +
            "Rest the mouse on ROOM for half a second: SIZE, DECAY, MIX, PRE-DLY.\r\n\r\n" +
            "⬆ Export: Sound (JSON) shares the settings; Song (WAV) records everything you hear, KARAOKE and knob turns too, until you click the red button again. Export voice… in the MIC LOOP box saves only the mic loop.\r\n\r\n" +
            "F1 = Help menu. F2 = SIMPLE ↔ ADVANCED. F3 = last messages. Ctrl+K or >_ (ADVANCED) = find a control or a setting. SIMPLE: the pictures pick what the big steps play (whale = bass, drums, bell = hat, hands = clap); a step you switch on plays once. " +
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
        /// <summary>Tooltip of Styles: ADVANCED previews a style first, SIMPLE takes it at once (D95).</summary>
        public static string StyleHint(bool simple) => simple
            ? "Click a style = it plays. ↶ = back to before."
            : "Click a style = preview. A/B, Apply or Back.";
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
        public const string Effect = "Effect";

        // ── Export (D85, D86, #56) ──
        public const string ExportTip = "Share the sound as a JSON file, or record the song as a WAV file: everything you hear, until you click again.";
        public const string ExportSoundEntry = "Sound (JSON)…";
        public const string ExportSongEntry = "Song (WAV): start recording";
        public const string ExportVoice = "Export voice…";
        public const string SongDialogTitle = "Save the song";
        public const string SongRecording = "Recording the song: everything you hear. Click the red button to stop and save.";
        public const string SongNotSavedYet = "Song not saved yet: Export still has it.";
        public static string SaveLastSongEntry(double seconds) => $"Save last song ({Clock(seconds)})…";
        public static string SongStop(double seconds) => $"■ {Clock(seconds)}";
        public static string SongCloseQuestion(double seconds) => $"Your recorded song ({Clock(seconds)}) is not saved yet. Save it?";
        public static string SongFailed(string error) => $"Song export failed: {error}";
        public static string SongSaved(string path, double seconds, bool gaps, string? error) =>
            $"Song saved: {path} ({Clock(seconds)})" + (error != null ? $". It ended early: {error}" : gaps ? ". The disk was slow, it has gaps." : "");
        /// <summary>75 seconds = "1:15".</summary>
        public static string Clock(double seconds) => $"{(int)seconds / 60}:{(int)seconds % 60:00}";

        // ── Chord sound, chord rhythm, jazz swing (D87 – D89, #139) ──
        public const string ChordSoundTip = "Chord sound: click = Pad or E-Piano, right-click = pick the sound and the rhythm (Held, Charleston, Offbeats, Quarters).";
        public const string SwingGridTip = "What SWING moves: 1/16 = every second 16th (shuffle), 1/8 = every second 8th (jazz, 67 % = ding, ding-ga-ding).";
        public const string HighVoxTip = "HIGH sings: the Vox voice, one note at a time.";
        public const string HighPianoTip = "HIGH plays the E-Piano: hold several keys for a chord. VIBRATO = tremolo, BRIGHTNESS = bite, RELEASE = how long a key rings after you let go.";
        public static string ChordSoundName(int sound) => sound == 1 ? "E-Piano" : "Pad";
        public static string ChordRhythmName(int rhythm) => rhythm switch
        {
            1 => "Charleston (long, short)",
            2 => "Offbeats",
            3 => "Quarters",
            _ => "Held (whole bar)",
        };

        // ── Drum kit ──
        public const string PickKitHint = "Click = pick one.";

        // ── Audio output and monitor ──
        public const string WindowsDefaultOutput = "Windows default (follows)";
        public const string OutputTip = "Audio output. \"Windows default\" follows when Windows switches (e.g. headphones → speakers).";
        public static string MonitorNow(string device) => $"Now: {device}.";
        public const string MonitorOff = "Monitor off.";
        public static string MonitorTip(string now) =>
            $"Monitor output: only the mic, always to the headphones — never the speakers (that is KARAOKE). \"Auto\" = first headset. {now}";

        // ── KARAOKE (D72 – D74, #127) ──
        public const string KaraokeText = "KARAOKE";
        public const string KaraokeTip =
            "KARAOKE: hear your live voice through the speakers, also while the music is stopped. " +
            "Always off at app start, never saved. MIC VOL sets the level, MASTER mute silences it, " +
            "and a feedback guard turns it down when it starts to howl. Monitor (headset) switches off.";
        public const string KaraokeOn = "Karaoke on — sing! Your voice comes out of the speakers.";
        public const string KaraokeOff = "Karaoke off.";
        /// <summary>D73: one line, first KARAOKE click on built-in speakers.</summary>
        public const string KaraokeHowlingHint = "Howling? Move the microphone away from the speaker.";
        public const string KaraokeGuardDucked =
            "Karaoke turned down: it was starting to howl. Move the microphone away from the speaker.";
        // ── Voice effects (D75, #128) ──
        public const string VoiceTip =
            "Voice: click and pick one — Normal, Hall, Echo, Robot, Monster (deep), Mouse (high) — and its strength 1 to 5. " +
            "You hear it with KARAOKE or Monitor, and it is recorded too: every layer can have its own voice, " +
            "and Export voice contains it. Normal is your plain voice.";
        public static string EffectTip(string changes) => $"Effect: middle = the style as it is, left = less, right = more. Here: {changes}. Also sets how strong a picked voice is.";
        public static string EffectMoved(int offset) => offset == 0 ? "Effect: the style as it is" : $"Effect {(offset > 0 ? "+" : "−")}{System.Math.Abs(offset)}";
        public static string EffectLevel(int level) => $"Effect {level}";
        public static string EffectStatus(string voice, int level) => $"Voice: {voice}, effect {level} of 5";
        public static string VoiceStatus(string name) =>
            $"Voice: {name} — click again for the next voice. Sing with KARAOKE, Monitor or Sing!; the effect is recorded too.";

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
