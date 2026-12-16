# Changelog — AudioSynth

All notable changes to this project are documented in this file.
When cutting a release, the GitHub Release workflow automatically extracts the matching `## [vX.Y.Z]` section from this file. See [RELEASING.md](RELEASING.md) for the full release process.

## [Unreleased]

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
