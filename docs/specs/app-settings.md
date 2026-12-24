# Spec: App Settings & Complete State

- **Status:** `shipped` *(v0.3.0; some manual checks still open, see Verification)*
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** `v0.2.0` (tracked in [CHANGELOG.md](../../CHANGELOG.md))

## Goal

Everything that should survive a restart does: app settings (audio device, latency, keyboard map, startup behavior) live in a layered `appsettings.json` that [json-config-editor](https://github.com/josy1024/json-config-editor) can edit, and the **complete sound and pattern state** can be saved and restored with one button and is kept automatically between sessions.

## Two kinds of saved data

| | App settings | State / preset |
|---|---|---|
| What | how the app behaves on this PC: audio device, sample rate, latency, keyboard map, startup | what you hear: every knob, bypass, toggle, pattern (notes + gates), drum grid, BPM, octave |
| File | `appsettings.json` next to the exe < `%ProgramData%\AudioSynth\appsettings.json` (IT) < `%APPDATA%\AudioSynth\appsettings.local.json` (user) < machine `Locked` | sounds: own recipes via 💾 Save / 📂 Open (ui-cleanup D22); session: `%APPDATA%\AudioSynth\session.json` |
| Edited with | ⚙ Settings → json-config-editor | the app itself |

## Decisions

1. **Layering** as json-config-editor expects: base < machine < user < machine `Locked` (last, so a lock can't be bypassed by hand). Objects merge key by key; arrays and values replace. `//` comments and trailing commas are allowed.
2. **Broken settings never stop the app**: a broken user or machine file is skipped, the status bar says which file and where (line/position), the rest still applies. Invalid values are clamped or ignored with a warning.
3. **Settings reload live**: a file watcher reloads when the editor saves. The keyboard map applies at once; audio changes (device, sample rate, latency) restart audio output with the current state kept (same path as "Reset Audio"). Startup settings apply at the next start.
4. **Audio settings**: `OutputDeviceName` (empty = Windows default; matched by name, case-insensitive, partial match allowed; not found → default + status message), `SampleRateHz` 44100 or 48000, `LatencyMs` 10–200 (default 30).
5. **Keyboard map** as MIDI note numbers (`"C": 48` = C3). Replaces the hardcoded frequency table; the octave buttons shift it. Keys with another job (`Tab`, `1`/`2`/`3`/`5`, `Space`, `+`/`-`) are ignored with a warning.
6. **Complete state = preset v2.** A preset now holds everything you hear: added step gate lengths, sound shaping on/off, bypass of DRUM VOL / KICK / SNARE / HI-HAT / CLAP / CHORUS WET, and the octave. `PresetVersion: 2`. v1 presets still load (missing fields keep defaults; gates fall back to 0.65/0.55 as before; octave unchanged).
7. **Presets are clamped on load** (`PresetManager.Sanitize`): every value into its knob range, enums and dropdown indexes into range, arrays with the wrong length ignored. A broken preset file shows a status bar message instead of crashing.
8. **Session**: *(Save State / Restore State buttons removed in ui-cleanup D22: autosave, 17, covers them.)* On close the state is saved automatically; on start it is restored when `Startup.RestoreLastSession` is on (default). Otherwise `Startup.LoadDefaultPreset` applies the `DefaultPreset` section.
9. **Window position** is saved in the session and restored when `UserInterface.RestoreWindowPosition` is on and the position is on a visible screen.
10. **⚙ Settings button** opens json-config-editor with `appsettings.editor.json --owner-pid <pid>`. Editor search order: `Tools.ConfigEditorPath`, next to `audiosynth.exe`, `%LOCALAPPDATA%\Programs\JsonConfigEditor\`, `PATH`. Not found → the user file is created (`{}`) and opened in the default JSON editor, with a status message.
12. **Two note layouts (2026-12-19, josy):** `NoteBindings` (note names: C D E F G A B, sharps Q W V T U) and `PianoBindings` (piano row on QWERTZ: A S D F G H J K = C3…C4, black keys W E T Z U), both editable in the json-config-editor. `ComputerKeyboard:Layout` (`NoteNames` default / `PianoRow`) is the start value; the **⌨ Keys** button in the mixer switches live, releases sounding notes, and the session remembers the choice. **D92 (josy 2026-12-23):** the piano row goes on to the right: L Ö Ä = D4 E4 F4, black keys O P Ü = C#4 D#4 F#4 (between Ö and Ä there is no black note, so Ü plays the next one up; `+` stays octave up). In the settings these keys are written as `Ö`, `Ä`, `Ü`; the Windows names `Oemtilde`, `OemQuotes`, `OemSemicolon` work too. A settings reload keeps the button choice unless `Layout` itself changed. An unknown `Layout` gives one warning and falls back to `NoteNames`.
13. **Waveform keys (2026-12-19, josy):** `Tab` = next waveform, `Shift+Tab` = previous (was `X`, right next to the note key `C`). `X` is free for note bindings now; `Tab` no longer moves the focus between controls.
11. Dropped from the draft config: `DraftOnly`, `UserInterface.Theme`, `UserInterface.Language`, `ComputerKeyboard.BaseMidiNote` (nothing used them). The `Midi` section stays for the MIDI input (Later).
14. **Settings editor download, like PraxisRecorder (2026-12-19, josy; replaces the search order in 10):** ⚙ starts json-config-editor from, in order: `Tools:ConfigEditorPath` (explicit), `<exe folder>\tools\JsonConfigEditor\`, next to `audiosynth.exe`, then downloaded copies in `%ProgramData%\JsonConfigEditor\<version>\` and `%LOCALAPPDATA%\AudioSynth\tools\JsonConfigEditor\<version>\`. If none is there, ⚙ asks and downloads the pinned release (`Tools:ConfigEditorVersion` 0.4.6, `Tools:ConfigEditorSha256`) from GitHub; a wrong hash is discarded. Downloaded copies are checked before every start (release zip hash + exactly its files), the ProgramData folder gets its own rights (write only installer / admins / SYSTEM). A blocked place (AppLocker, WDAC) falls through to the next one. Missing .NET 10 Desktop Runtime → hint with the Microsoft download page. `Tools:AllowDownload` = false (IT, via `Locked`) → only a bundled editor. Every fallback opens `appsettings.local.json` in the text editor with the reason in the status bar. `%LOCALAPPDATA%\Programs\JsonConfigEditor` and `PATH` are no longer searched (unchecked places).
15. **Audio outputs (2026-12-19, josy):** the main mix **follows the Windows default output live** (about 1 s after Windows switches, only the output is rebuilt: loop, patterns and knobs keep running). A **picker under Reset Audio** chooses "Windows-Standard (folgt)" or a fixed device; the session remembers the pick, which wins over the start value `Audio:OutputDeviceName`. **The mic monitor has its own output and plays only on a headset** (device name contains headset / headphone / Kopfhörer / earphone / buds / AirPods): picker next to *Monitor* in MIC LOOP, "Auto" = the first headset, `Audio:MonitorDeviceName` is the start value. The monitor carries only the mic, never the mix, and is never mixed into the main output any more, so speakers cannot feed back. Without a headset the Monitor box stays off and the status bar says why. Unplugging a headset moves the monitor to another headset or switches it off.
16. **Knob direction (2026-12-19, josy):** `Mouse:InvertKnobs` (default **on**): dragging down and turning the wheel down turn a knob up; off = up turns it up (the old behaviour). One switch for drag and wheel on every knob, live on settings reload.
17. **Crash-safe saving (2026-12-19, josy, #43):** the session also saves itself **3 s after the last change**, plus a safety save every 60 s while something changed (close still saves). Every write goes to a unique temp file, is flushed to disk and then replaces `session.json`; the previous good file stays as **`session.bak`**. A broken `session.json` at start is renamed to `session.broken-<time>.json` (never overwritten) and `session.bak` is loaded instead; the status bar says so. **On a crash** (unhandled error) the app saves the session and writes `%APPDATA%\AudioSynth\logs\crash-<time>.txt` (last 10 kept), then a short German message box says the app closes and whether the session was saved (josy: keep it), and the app ends; the next start restores as usual and the status bar says "Nach Absturz wiederhergestellt". **An open style preview is not saved (#149):** until Apply, every save writes the own sound (`Core/SoundHold.cs`). **Only one AudioSynth runs:** a second start brings the open window to the front and exits.

## Not in this release

- Several named session slots, undo history for Restore.
- Theme / language.
- MIDI device settings take effect with the MIDI input (moved to Later).

## Verification

- [x] Tests: layering incl. `Locked`, broken user file, clamping, key map parsing, preset sanitize, v1 preset load, complete-state round trip
- [x] `JsonConfigEditor.exe appsettings.editor.json --validate` → OK
- [ ] Manual: change a knob, close, start → same sound
- [ ] Manual: ⚙ opens the editor; change `LatencyMs` → status bar shows the new latency without restart
- [ ] Manual: set `OutputDeviceName` to a second device → sound moves there
