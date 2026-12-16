# Changelog — AudioSynth

All notable changes to this project are documented in this file.
When cutting a release, the GitHub Release workflow automatically extracts the matching `## [vX.Y.Z]` section from this file. See [RELEASING.md](RELEASING.md) for the full release process.

## [Unreleased]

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
