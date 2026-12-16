# Roadmap — AudioSynth (Bass Groovebox)

> **Connected Workflow:** [Ideas (`docs/ideas/`)](docs/ideas/README.md) → [Specs & Grilling (`docs/specs/`)](docs/specs/README.md) → **Roadmap** → [Changelog (`CHANGELOG.md`)](CHANGELOG.md) → [Releasing (`RELEASING.md`)](RELEASING.md)

## Now (Needs Fix / In Progress)
Bugs and active work for the next release (log completed changes under `## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md)):
- [ ] **Fix:** Bypass to normal mode activates knob input shaping

## Next (Planned)
Items ready for grilling (`/grill-me`) and spec planning (`docs/specs/`):
- [ ] **USB MIDI keyboard input** *(Spec: [docs/specs/midi-keyboard-input.md](docs/specs/midi-keyboard-input.md), target v0.1.1)*
- [ ] Replace BPM slider with a rotary knob
- [x] Separate audio volumes for shape, sequencer, and drums *(Implemented: independent Synth/Sub, Drum Master/Kick/Snare/Hat, Chord, Chorus, and Master volumes)*
- [x] Better sequencer features and instruments *(Implemented: PO-32 4-instrument Drum Step Recorder + Clap, Polyphonic Chord Layer, Arrangement Chains)*
- [ ] Clearer, cleaner sound vs. "grumpy" 8-bit sound

## Ideas (Brainstorming)
Rough concepts — promote complex items to `docs/ideas/<slug>.md` using [the idea template](docs/ideas/_template.md):
- GUI: link to project
- Keyboard tone mapping config to JSON file (`key`, `desc`, `frequency`)
- Easier select and change for instruments / `VoiceProvider`
- [x] JSON configs for ADSR *(Implemented via `PresetManager` full JSON Save/Load)*
- Focus vs. Field of View
- Track / loop function (loop templates)? *(maybe out of scope — use LMMS?)*
- Multi-language config (German + English)
- Simple audio recorder
- New instruments

## Shipped (Released)
See [CHANGELOG.md](CHANGELOG.md) for versioned release notes:
- [x] PO-32 drum step recorder and synthesized clap voice (v0.1.0)
- [x] Polyphonic chord / pad layer and arrangement chains (v0.1.0)
- [x] Factory and JSON presets (v0.1.0)
- [x] Full dual ADSR and LPF controls (v0.1.0)
- [x] Live spectrum cutoff marker (v0.1.0)
- [x] Shift / Ctrl fractional fine tuning (v0.1.0)
- [x] FFT frequency analysis
- [x] GUI overhaul
- [x] Rotary knobs
- [x] Cutoff LFO filter
