# Changelog — AudioSynth

All notable changes to this project are documented in this file.
When cutting a release, the GitHub Release workflow automatically extracts the matching `## [vX.Y.Z]` section from this file. See [RELEASING.md](RELEASING.md) for the full release process.

## [Unreleased]
### Added
- Connected planning & release structure (`docs/ideas/`, `docs/specs/`, `ROADMAP.md`, `RELEASING.md`, automated changelog extraction in `.github/workflows/release.yml`)

### Changed

### Fixed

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
