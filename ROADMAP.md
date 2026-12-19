# Roadmap — AudioSynth (Bass Groovebox)

> **Connected Workflow:** [Ideas (`docs/ideas/`)](docs/ideas/README.md) → [Specs & Grilling (`docs/specs/`)](docs/specs/README.md) → **Roadmap** → [Changelog (`CHANGELOG.md`)](CHANGELOG.md) → [Releasing (`RELEASING.md`)](RELEASING.md)

**Direction:** a playable, user-friendly acid groovebox — click, play, understand why it grooves. A sound playground for kids and groovebox beginners on a solid, transparent, forgiving, robust base. Make it stable and fast first (latency, audio device, mix bus), then make it sound like acid (accent/slide), then make it easy to use (GUI refactor, style buttons) and grow it (drums, modulation, FX). Keep room for creativity; AI may not be necessary at all.

## Phases at a glance (for Claude + Muse)
* Phase 1 Sound Recipes: DONE in code (P1.0-P1.8), kids test open
* Phase 2 Sound enablers: reverb, noise, delay, HIGH pling, FM metal
* Phase 3 Loops+: more mic loops, save/load loop audio, mix WAV export (#55, #56)
* Phase 4 GUI finish: BPM to MASTER (#53), scope/spectrum normalize (#54), transport, dark, 150%
* Bug first: audio output headset (#52)
* Later only if needed: text AI, voice, MCP (D15)


## Phases in detail (grilled)
* Phase 1 DONE: Q1 note offsets, Q2 three sources own>downloaded>bundled, Q3 style popup D18 no scroll, Q4 German first, Q5 open JSON external, Q6 MCP later, D15 creativity/AI maybe unnecessary, D17 master preserved, D19 preview immediate/history, D20 number suffix/clipboard choice/smaller cards, D21 drum kits
* Phase 2: reverb 12/12, noise 6, delay 6, HIGH pling 4, FM metal 2; each removes fallback, resolver test
* Phase 3: more mic loops, save/load loop audio, mix WAV export #55 #56; HIGH Vox grilling Q2-Q4 open
* Phase 4: BPM to MASTER #53, scope/spectrum normalize #54, GUI split/transport/dark/150%
* Phase 5 optional: text AI, voice push-to-talk, MCP read/propose, only if playing alone not fun

## Now (Needs Fix / In Progress)
Bugs and active work for the next release (log completed changes under `## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md)):
- [x] **Fix:** Bypass to normal mode activates knob input shaping *(v0.1.1 branch: bypass only on knobs with a clear "effect off")*

## Release Plan
Each release gets a spec in `docs/specs/` before it is built. Releases without a spec yet need grilling (`/grill-me`) first.

### v0.1.1 — Stability & Latency
Spec: [docs/specs/stability-latency.md](docs/specs/stability-latency.md) *(shipped in v0.3.0)*
Goal: playable without a noticeable delay, never silent without a reason, no harsh clipping.
- [x] Bypass bug (see Now)
- [x] **Low-latency output:** WASAPI shared mode at about 20–40 ms instead of `WaveOutEvent` and its 300 ms default (`SynthEngine`)
- [x] **Audio device recovery:** handle `PlaybackStopped` (headset unplugged), restart on the default device, show a status (today: manual "Reset Audio")
- [x] **No UI work on the audio thread:** sequencer events only store the current step in a `volatile` field, the existing UI timer reads it; remove the empty `catch {}` blocks
- [x] **Remove the command busy loop** (`Thread.Sleep(1)` thread): the audio thread empties a lock-free command queue at the start of each block (sample-accurate notes)
- [x] **Mix bus:** -6 dB headroom, soft limiter (tanh) instead of hard `Math.Clamp`, anti-aliasing (PolyBLEP) on by default → first step for the "cleaner vs. grumpy 8-bit sound" item
- [x] **Clean up old FM code:** rename `UpdateAllVoicesFmMultiplier` / `ModulationIndex` / `FmMultiplier` in `SynthEngine` and `NoteCommand` (needed before MIDI)
- [x] **Test project** in CI (`dotnet.yml`): envelope, sequencer step timing, preset save/load round trip

### v0.2.0 — App Settings
Spec: [docs/specs/app-settings.md](docs/specs/app-settings.md) *(shipped in v0.3.0)*
- [x] `appsettings.json` next to the exe, user overrides in `%APPDATA%\AudioSynth\appsettings.local.json` (+ IT file and `Locked`), live reload
- [x] Startup preset, audio device, sample rate, latency
- [x] Computer keyboard map as MIDI note numbers (replaces the hardcoded frequency table; also used by MIDI)
- [x] `appsettings.editor.json` descriptor (labels, units, dropdowns) for [json-config-editor](https://github.com/josy1024/json-config-editor)
- [x] ⚙ button opens the editor with `--owner-pid`
- [x] Presets: `PresetVersion` field, clamp values on load, tolerate missing fields
- [x] Complete state: preset v2 holds everything (gates, sound shaping, all bypasses, octave); Save / Restore State buttons; session restored at start

### v0.3.0 — Acid Core
Spec: [docs/specs/acid-core.md](docs/specs/acid-core.md) *(shipped in v0.3.0)*
Goal: sound like an acid bass line.
- [x] **Per step: accent, slide (glide), gate length, octave up/down**, edited with a step-edit lane switch `NOTE | GATE | ACCENT | SLIDE | OCT`
- [x] Accent and slide in the voice: accent = louder + more filter envelope, stacking on runs; slide = glide without retrigger
- [x] Swing / shuffle
- [x] Replace BPM slider with a rotary knob
- [x] Drive / saturation knob before the filter
- [x] Preset v3: per-step accent/slide/octave, swing, drive, accent and slide amount

### v0.3.1 — Note Loop (BASS)
Spec: [docs/specs/loop-pedal.md](docs/specs/loop-pedal.md) phase 1 *(shipped in v0.3.0)*
- [x] Loop switch `R` + `● LOOP`: REC → PLAY → DUB, hold = clear, `Ctrl+Z` = undo; starts on the next bar
- [x] Records live playing into the 16 steps of the current Pattern A/B: nearest step, gate from key length, overlapping keys → slide; overdub replaces played steps
- [x] No new preset format: loops are the patterns (slots A–D and slot list come with the HIGH lane)

### v0.3.2 — Mic Loop
Spec: [docs/specs/loop-pedal.md](docs/specs/loop-pedal.md) phase 2 *(shipped in v0.3.0; still needs a test with a real microphone)*
- [x] Microphone loop per pattern A/B: key `L` + `● MIC`, 1/2/4 bars, REC → PLAY → DUB, undo, clear; starts on the next bar
- [x] Latency compensation, input gain + level meter, loop volume, mic errors in the status bar
- [x] **Export WAV** of the mic loop (WAV writer reused by v0.5.0)

### v0.4.0 — GUI Refactor
Goal: easy to understand at first sight, easier to extend.
*v0.4.0 GUI prerelease shipped: mixer row (incl. KEYS/MIDI), BASS/DRUMS track switch, one color per sound source, chain in the sequencer, `?` help. The items below stay open for the next v0.4.x.*
- [ ] Split `KeyPlayerForm` (about 2,600 lines with the designer) into `UserControl` panels plus a `GrooveboxState` model (presets, MIDI, settings and undo work against the model)
- [ ] **Transport bar** at the top: Play/Stop, BPM, swing, pattern A/B, arrangement, preset
- [ ] Knobs grouped in signal order: OSC → FILTER → ENV → AMP, colored section headers
- [ ] Visible bypass state per knob (on/off dot, dimmed knob)
- [ ] Readable units (`2 ms` instead of `0,002 s`, Hz/kHz for the cutoff)
- [ ] Clickable piano strip that lights up *(the key log is gone in v0.4.0)*; debug log behind F3
- [x] "?" help instead of the permanent help text *(v0.4.0: `? Keys and help` dialog)*
- [ ] Undo/redo, `*` for unsaved changes, recent presets
- [ ] Consistent dark theme, check at 150% display scaling
- [ ] GUI: link to project (version label → GitHub)

### Sound Recipe — Style Buttons and Open JSON Import
Spec: [docs/specs/sound-recipe.md](docs/specs/sound-recipe.md) *(ready for phases 1–2, Q1–Q6 decided 2026-12-17)* · Architecture: [docs/architecture-frame.md](docs/architecture-frame.md) · Work packages: [docs/phase1-work-packages.md](docs/phase1-work-packages.md) · Issues: [#6](https://github.com/josy1024/audiosynth/issues/6) (P1.0, done), [#7](https://github.com/josy1024/audiosynth/issues/7) (P1.0b, done)
Goal: click a style, hear a preview, understand what changed, keep playing. A recipe is an explained, editable patch — never finished audio, never a feed of results. Keep room for creativity; AI may not be necessary at all (D15).
- [x] **Foundation (P1.0, #6):** spec, open JSON schema and 12 style recipes in `recipes/style/` (kids first, then beginner) in the repo, CI validates every recipe against the schema
- [x] **Architecture frame (P1.0b, #7):** GrooveboxState as single truth, parameter registry with stable addresses, commands + snapshot/undo as the only change path, capability set, versioned formats with golden files; cutoff knob as proof slice
- [x] **Recipe model + library (P1.1, P1.2):** loading and validation (clamp/fold with warnings), library with three sources (bundled / AppData cache / own, own wins), bundled recipes ship next to the exe
- [x] **Resolver (P1.3):** capability resolver with fallbacks ([docs/sound-recipe-fallbacks.md](docs/sound-recipe-fallbacks.md)), substitution report with kids/beginner texts, all 12 style recipes resolve, none blocked
- [x] **Apply (P1.4):** apply path with preview A/B, next bar, preserve, safety, undo (core; engine/UI binding with the style bar in P1.5)
- [x] **Style bar + preview (P1.5, #13):** style bar at top, preview card A/B, apply/back, engine binding
- [x] **Open JSON import (P1.6, P1.7):** recipes generated externally (chat, script, agent) import through the same validation, preview and undo; own recipes in `%AppData%/AudioSynth/recipes/`, Git refresh into an AppData cache on explicit click, progress/cancel/30s timeout (D11, D14). Phase 1 done in code; kids test with a real child still open (P1.8)
- [ ] **Sound enablers by recipe impact:** one-knob reverb (12/12 recipes), noise lane (6), delay (6), HIGH pling voice before full Vox (4), FM metal (2)
- [ ] **Later, only if playing alone does not deliver the fun:** built-in text AI, voice push-to-talk and MCP as thin adapters producing the same recipe JSON (D14–D16)

### v0.4.1 — HIGH Vox Lane
Spec: [docs/specs/loop-pedal.md](docs/specs/loop-pedal.md) phase 3 *(grilling)*
- [ ] Slot model A/B (ready for A–D) with BASS + HIGH per slot; preset v4 with a slot list
- [ ] Second note lane HIGH with a vocal-background "Vox" voice (formant filter, vowel morph, vibrato, harmony)
- [ ] `BASS | HIGH` lane switch, HIGH loop recording

### v0.5.0 — Drums+ & Export
- [ ] All drum lanes visible at once (4 × 16 grid: KICK / SNARE / HAT / CLAP)
- [ ] Per-step velocity, probability, ratchets
- [x] Five drum kits (Standard, Boom, Acid, Sanft, Metall), suggested by recipes (D21)
- [ ] Tune and decay per drum voice
- [ ] **Export the whole loop (mix) as WAV**, reusing the WAV writer from v0.3.2

### v0.6.0 — Modulation & FX
Goal: modular feel without patch cables.
- [ ] Second LFO, small mod matrix (source → target → amount)
- [ ] Tempo-synced delay, reverb

### Later
- [ ] **USB MIDI keyboard input** *(moved from v0.2.1; spec ready: [docs/specs/midi-keyboard-input.md](docs/specs/midi-keyboard-input.md))*: MIDI input service, velocity (→ accent), sustain (CC 64), pitch bend, mono note stack, device in the settings; MIDI foot switch for the loop
- [ ] 8 pattern banks with copy/paste
- [ ] MIDI clock (sync in/out), MIDI learn for knobs
- [ ] Visual patch view (real modular routing)
- [ ] Multi-language UI (German + English)
- [ ] **Auto updater** *(idea, not built yet)*: check GitHub Releases at start (opt-in, offline stays fine), show what is new from the CHANGELOG, download the new zip with a pinned / verified hash, replace the exe after closing and keep settings and session; the bundled settings editor updates with it. IT can switch it off via `Locked`.

## Ideas (Brainstorming)
Rough concepts — promote complex items to `docs/ideas/<slug>.md` using [the idea template](docs/ideas/_template.md):
- Easier select and change for instruments / `VoiceProvider`
- New instruments
- Focus vs. Field of View
- Track / loop function (loop templates)? *(maybe out of scope — use LMMS?)*
- "Surprise me" randomizer with musical limits

## Shipped (Released)
See [CHANGELOG.md](CHANGELOG.md) for versioned release notes:
- [x] GUI prerelease: mixer row with KEYS/MIDI level, BASS/DRUMS track switch, color set, help button (v0.4.0)
- [x] Acid core (accent, slide, octave, gate, swing, drive), note loop, mic loop with WAV export (v0.3.0)
- [x] App settings and complete state save/restore (v0.3.0)
- [x] Stability and latency: WASAPI, mix bus limiter, device recovery (v0.3.0)
- [x] PO-32 drum step recorder and synthesized clap voice (v0.1.0)
- [x] Polyphonic chord / pad layer and arrangement chains (v0.1.0)
- [x] Factory and JSON presets, incl. ADSR (v0.1.0)
- [x] Full dual ADSR and LPF controls (v0.1.0)
- [x] Separate volumes for synth/sub, drums (master/kick/snare/hat), chords, chorus and master (v0.1.0)
- [x] Live spectrum cutoff marker (v0.1.0)
- [x] Shift / Ctrl fractional fine tuning (v0.1.0)
- [x] FFT frequency analysis
- [x] GUI overhaul
- [x] Rotary knobs
- [x] Cutoff LFO filter
