# Roadmap — AudioSynth (Bass Groovebox)

> **Connected Workflow:** [Ideas (`docs/ideas/`)](docs/ideas/README.md) → [Specs & Grilling (`docs/specs/`)](docs/specs/README.md) → **Roadmap** → [Changelog (`CHANGELOG.md`)](CHANGELOG.md) → [Releasing (`RELEASING.md`)](RELEASING.md)

## Now (Needs Fix / In Progress)
Bugs and active work for the next release (log completed changes under `## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md)):
- [ ] **Fix:** Bypass to normal mode activates knob input shaping

## Next (Planned)
Items ready for grilling (`/grill-me`) and spec planning (`docs/specs/`):
- [ ] Replace BPM slider with a rotary knob
- [ ] Separate audio volumes for shape, sequencer, and drums
- [ ] Better sequencer features and instruments
- [ ] Clearer, cleaner sound vs. "grumpy" 8-bit sound

## Ideas (Brainstorming)
Rough concepts — promote complex items to `docs/ideas/<slug>.md` using [the idea template](docs/ideas/_template.md):
- GUI: link to project
- Keyboard tone mapping config to JSON file (`key`, `desc`, `frequency`)
- Easier select and change for instruments / `VoiceProvider`
- JSON configs for ADSR
- Focus vs. Field of View
- Track / loop function (loop templates)? *(maybe out of scope — use LMMS?)*
- Multi-language config (German + English)
- Simple audio recorder
- New instruments

## Shipped (Released)
See [CHANGELOG.md](CHANGELOG.md) for versioned release notes:
- [x] FFT frequency analysis
- [x] GUI overhaul
- [x] Rotary knobs
- [x] Cutoff LFO filter
