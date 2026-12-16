# Changelog — AudioSynth

All notable changes to this project are documented in this file.
When cutting a release, the GitHub Release workflow automatically extracts the matching `## [vX.Y.Z]` section from this file. See [RELEASING.md](RELEASING.md) for the full release process.

## [Unreleased]
### Added
- **App settings** (`appsettings.json` next to the exe): startup behavior, audio output device, sample rate (44.1/48 kHz), latency, computer keyboard map as MIDI notes, window position. Layers: factory file < `%ProgramData%\AudioSynth\appsettings.json` (IT) < `%APPDATA%\AudioSynth\appsettings.local.json` (user) < IT `Locked`. Broken or invalid settings never stop the app; the status bar says what was skipped.
- **⚙ Settings** button opens [json-config-editor](https://github.com/josy1024/json-config-editor) (descriptor `appsettings.editor.json`); changes apply live, audio changes restart the output with the current state kept.
- **Save State / Restore State** buttons: the complete state goes to `%APPDATA%\AudioSynth\session.json`. The state is also saved on close and restored at start (`Startup:RestoreLastSession`).
- **Presets v2 hold the complete state**: step gate lengths, sound shaping on/off, bypass of DRUM VOL / KICK / SNARE / HI-HAT / CLAP / CHORUS WET, and the octave. v1 presets still load.
- Spec [docs/specs/app-settings.md](docs/specs/app-settings.md).
- **Low-latency audio**: output via WASAPI shared mode at 30 ms (was `WaveOutEvent` with about 300 ms). Falls back to WaveOut at 100 ms if WASAPI cannot start.
- **Audio device recovery**: if the device fails during playback (e.g. headset unplugged), AudioSynth retries after 1 s, 2 s, 5 s and then every 5 s on the current default device. Pattern and knob settings survive. The status bar shows the audio state.
- **Test project** `audiosynth.Tests` (xUnit) with engine tests for the envelope, sequencer timing, presets, note queue and mix bus; CI now builds and tests the whole solution.
- Spec [docs/specs/stability-latency.md](docs/specs/stability-latency.md).

### Changed
- Presets are clamped on load (every value into its knob range); a broken preset file shows a message instead of crashing. Presets and the session are written atomically.
- The draft `config/appdata.example.json` became the shipped `appsettings.json`; unused keys (`DraftOnly`, `Theme`, `Language`, `BaseMidiNote`) removed.
- **Mix bus**: -6 dB headroom and a tanh soft limiter instead of a hard clamp, so bass + drums + chords no longer clip harshly.
- **Anti-aliasing (PolyBLEP) on by default**, also for new and factory presets.
- **Master volume defaults to 100 %** (was 85 %) to make up for the headroom.
- Note events go into a queue in the audio engine and are applied at the start of each audio block; the extra polling thread (`Thread.Sleep(1)`) is gone.
- Step lights and arrangement display are updated by the UI timer; the audio thread no longer calls into the UI.
- Right-click bypass only on knobs with a clear "effect off" meaning (cutoff, resonance, env depth, sub mixes, drum volumes, chorus wet). Envelope times, sub pitches and master volume have no bypass anymore.
- `NoteCommand` cleaned up: old FM fields and unused `SynthEngine` methods removed.

- **CLAP knob** in the drum section, next to KICK / SNARE / HI-HAT (default 85 %, right-click mutes, saved in presets as `ClapVol`; older presets load with 85 %). The five drum knobs are now slightly narrower to fit in one row.

### Fixed
- Un-bypassing SUB1 MIX / SUB2 MIX (or switching sound shaping back on) did not bring the sub back: the bypass overwrote the stored mix level with 0, and the sub came back out of phase with the main oscillator. The mix level is now kept separately and the sub phases keep running while silent.
- Bypassing envelope, pitch or master knobs showed `[OFF]` and locked the knob without changing the sound.
- "Reset Audio" lost the patterns, the drum grid, envelope values, drum master volume, chord settings and bypass states, and overwrote the snare and hi-hat volumes from a hidden, unused knob.
- "Reset Audio" read the sound-shaping state from the button text.

---

## [v0.1.0]
### Added
- **PO-32 Inspired Drum Step Recorder & Clap Voice**: Added synthesized 3-burst `Clap` voice and a `4 × 16` editable drum step grid (`KICK`, `SNARE`, `HAT`, `CLAP`, `● REC`) with live `Space` / click punch-in recording in `DrumMachine` and `KeyPlayerForm`.
- **Polyphonic Chord / Pad Layer (`PolyChordSynth`)**: 4-voice detuned Saw pad with 12 dB LPF, Pad ADSR, `Chord Vol`, and 4 progression modes (`Minor Pad`, `Acid Fifths`, `Deep 7th Pad`, `Octave Unison`) synced to bar boundaries and transposition.
- **Arrangement Chains (`ArrangementMode`)**: Automatic bar-level switching (`Manual`, `Chain: A -> B`, `Chain: A -> A -> B -> B`, `12-Bar (Root -> 4th -> 5th)`).
- **Factory & JSON Presets (`PresetManager`)**: 4 factory presets plus `Save JSON...` / `Load JSON...` for full Groovebox state persistence.
- **Full Dual ADSR & Filter Controls**: Exposed `FLT ATK`, `FLT SUS`, `AMP ATK`, `AMP DEC`, `AMP SUS`, bipolar `ENV DEPTH` (`-6.5..+6.5 oct`), `24dB / 12dB LPF` slope toggle, and a live dual-envelope meter (`pnlEnvMeter`).
- **Spectrum Cutoff Marker**: Live dashed `LPF <Hz>` cutoff frequency line rendered on `SpectrumViewer`.
- **Shift / Ctrl ("Between-Step") Fine Tuning**: `KnobControl.SnapToInteger` snaps pitch knobs (`-24..+24 st`) to whole semitones normally and enables fine micro-pitch / fractional tuning when holding `Shift` or `Ctrl`.

### Changed
- Replaced overlapping WinForms `ToolTip` popups and spectrum overlay with the dedicated `lblStatusBar` below `WaveformViewer` and `SpectrumViewer`.
- Fixed Group 2 (`grpSequencer`) vertical spacing (`trackBarBpm.AutoSize = false`) and shortened sub-wave dropdown labels to prevent clipping.
- Upgraded `DrumMachine` Kick synthesis (`220 Hz → 52 Hz` sweep + `Math.Tanh` saturation + attack click) for clear audibility.

### Fixed
- Fixed `NullReferenceException` on startup when `cboFactoryPreset` triggered `ApplyPreset` before `BuildInteractiveStepButtons()` initialized `stepButtons[]`.
- Filtered modifier keys (`Shift`, `Ctrl`, `Alt`, `Win`) from `KeyUp` history logging.

---

## [v0.0.7]
### Added
- 5 selectable drum groove patterns (`House (4-on-Floor)`, `Acid / Electro`, `Breakbeat`, `Half-Time`, `Minimal`) with closed & open hi-hat synthesis
- Independent drum master, kick, snare, and hi-hat volume knobs with right-click bypass support
- Free-running drum clock in `MasterGrooveboxProvider` so drums play even when the bass sequencer is stopped
- Dedicated status bar (`lblStatusBar`) displaying live knob values and parameter descriptions
- Connected planning & release structure (`docs/ideas/`, `docs/specs/`, `ROADMAP.md`, `RELEASING.md`) and automated `CHANGELOG.md` release-note extraction in `.github/workflows/release.yml`

### Changed
- Updated `KnobControl` status formatting and light-theme label contrast
- Re-apply current UI knob and toggle settings on `Reset` (`ApplyEngineSettings`)

### Fixed
- Respect knob bypass state on drum and chorus volume controls

---

## [v0.0.6]
- Release tagged `v0.0.6` (GUI fixes and knob/bypass updates)

## [v0.0.5]
- Release tagged `v0.0.5`

## [v0.0.4]
- Maintenance / incremental release

## [v0.0.3] — Acid Bass Groovebox & Subtractive Sound Shaping
### Added
- Subtractive Synth Engine with PolyBLEP anti-aliased Sawtooth & Sub-Oscillator (-12st)
- 24 dB/oct Resonant State Variable Low-Pass Filter (SVF) with soft saturation
- Dual independent ADSR envelopes (Filter Envelope modulating cutoff frequency & Amp Envelope)
- Sample-accurate 16-Step Sequencer with Pattern A/B switching and real-time +5 semitones (4th) pitch transposition
- Clock-synced 808-style rhythm drum engine (synthesized Kick, Snare, Hi-Hats)
- Stereo Modulated Delay Chorus (10–30ms, dual quadrature LFOs) for stereo widening
- Relaunched 3-panel UI: Sound Shaping, Sequencer & Performance, Backing Drums & Master FX

## [v0.0.2]
- Added `VisualizationSampleProvider`

## [v0.0.1]
- Initial Release
