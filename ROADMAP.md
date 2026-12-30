# Roadmap — AudioSynth (Bass Groovebox)

> **Connected Workflow:** [Ideas (`docs/ideas/`)](docs/ideas/README.md) → [Specs & Grilling (`docs/specs/`)](docs/specs/README.md) → **Roadmap** → [Changelog (`CHANGELOG.md`)](CHANGELOG.md) → [Releasing (`RELEASING.md`)](RELEASING.md) → [Guides (`docs/guides/`)](docs/guides/high-track.md) and [LearningSynth (`docs/learning/LearningSynth.md`)](docs/learning/LearningSynth.md)

**Direction:** a playable, user-friendly acid groovebox — click, play, understand why it grooves. A sound playground for kids and groovebox beginners on a solid, transparent, forgiving, robust base. Make it stable and fast first (latency, audio device, mix bus), then make it sound like acid (accent/slide), then make it easy to use (GUI refactor, style buttons) and grow it (drums, modulation, FX). Keep room for creativity; AI may not be necessary at all.

## Phases at a glance (for Claude + Muse)
* Phase 1 Sound Recipes: DONE in code (P1.0-P1.8), kids test open
* Phase 2 Sound enablers: ~~reverb~~ ROOM done (#65), ~~noise~~ NOISE lane done (6 recipes), ~~delay~~ ECHO done (D35), ~~HIGH Vox~~ voice + HIGH track done (#71, D19/D26/D38/D39), ~~FM metal~~ METAL done (D36), ~~natural drums~~ done (one "Natural" knob, 0 = today's sound, D28/D40) — Phase 2 complete in v0.5.1
* Phase 3 Loops+: more mic loops, save/load loop audio, mix WAV export (#55, #56)
* Phase 4 GUI finish: ~~BPM to MASTER~~ done (#63), ~~scope/spectrum normalize~~ done (#54), transport, dark, 150%, UI leftovers (recent sounds, shorter footer help, debug log file)
* ~~Bug first: audio output headset (#52)~~ fixed in #59
* Later only if needed: text AI, voice, MCP (D15)


## Phases in detail (grilled)
* Phase 1 DONE: Q1 note offsets, Q2 three sources own>downloaded>bundled, Q3 style popup D18 no scroll, Q4 German first, Q5 open JSON external, Q6 MCP later, D15 creativity/AI maybe unnecessary, D17 master preserved, D19 preview immediate/history, D20 number suffix/clipboard choice/smaller cards, D21 drum kits
* Phase 2: reverb 12/12 done (#65: ROOM knob, stereo, saved, undo; hover details size/decay/mix/predelay done, D37), noise 6 done (NOISE knob + Rain/Wind/Air/Metal type button, deterministic, transport-gated), delay 6, HIGH Vox 4, FM metal 2; each removes fallback, resolver test. Natural drums (D28): per-hit velocity variation (#68), Feel, real filters, 808 hat, stereo + room, drum bus + sidechain done behind one "Natural" amount, 0 = today's sound (D21 golden tests stay); accents/ghosts (D40), pitch/decay variation, click-free re-trigger, snare/kick/clap detail done
* Phase 3: more mic loops, save/load loop audio, mix WAV export #55 #56
* Phase 4: BPM to MASTER done (#63, next to MASTER in the mixer row), scope/spectrum normalize done (#54), MASTER right-click mute done, GUI split/transport/dark/150%; UI cleanup D22-D27 done (#45-#48), left: recent sounds, shorter footer help (the `?` dialog has it), debug log file
* Phase 5 optional: text AI, voice push-to-talk, MCP read/propose, only if playing alone not fun

## Now (Needs Fix / In Progress)
Bugs and active work for the next release (log completed changes under `## [Unreleased]` in [CHANGELOG.md](CHANGELOG.md)):
- [x] Hand-test v0.7.1 done by josy 2026-12-23, functionally ok, polish later — with a real microphone: MIC states, KARAOKE on laptop speakers, all six voices and their levels 1 to 5, the milder Monster ([spec](docs/specs/mic-kids-karaoke.md), "By hand")
- [ ] Hand-test v0.8.0: listen to all eight kits (Jazz and Trap first), TUNE / DECAY, record and save a song with sound, close the app with an unsaved song
- [ ] Hand-test v0.9.0: E-Piano on HIGH and as chords, the four styles that got it (Nachtzug first), piano keys L Ö Ä O P Ü, hold to reset, quieter noise, styles picked in SIMPLE (D87 – D96)
- [x] Hand-test v0.10.0, learning path and translated help links: tried by josy 2026-12-24, works (D97 – D102)
- [ ] Hand-test v0.10.0, search: Ctrl+K and the jump into settings editor 0.5.0 (D103 – D107)
- [x] Hand-test v0.11.0, the new look: Play / Stop, Kit and Voice lists, lists in ADVANCED: tried by josy 2026-12-26, works (D114 – D118)
- [x] Hand-test v0.11.0, learning "Build a drop": tried by josy 2026-12-27, done (D108)
- [x] Hand-test v0.12.0, light look, top bar, mic Clear, keys page: tried by josy 2026-12-27, works (D119 – D122)
- [ ] Hand-test v0.12.0: change the look in the settings while a loop plays (D123)
- [ ] Hand-test the three new ADVANCED learnings by ear, also in the dark look (D135)
- [ ] Hand-test the learning path overview, the ticks and the tip at the start (D138)
- [ ] Kids test with a real child (Phase 1, P1.8)
- [ ] Hand-tests: HIGH Vox styles (NATURAL knob placement/feel 0/50/100, MASTER mute in Simple and scope/spectrum normalize hand-tested by josy 2026-12-20 — scope "WAY better")

### Phase "Understand" (SIMPLE, josy 2026-12-20: click, play, understand why it grooves)
- [x] V1: beats 1 · 2 · 3 · 4, track pictures above the steps, click = listen, one SIMPLE / ADVANCED button + F2 (D44, D45)
- [x] DnB pack D49: Downhill, Fahrrad-Flitzer, DnB Two-Step/Rolling grooves
- [x] V2: style card in SIMPLE, kit and slider pictures kids know (D46 – D48)
- [x] Reset Drums + Clear All in SIMPLE (#113): drums only, or bass + HIGH + drums; knobs/style/mic loops stay, one ↶ step back
- [x] V3: "What happens if …?" learning path with Help, SIMPLE and ADVANCED: loud and fast, who is playing, dark and bright ([spec](docs/specs/learn-path.md), D97 – D102), released as v0.10.0
- [x] V4: glowing steps, 🎲 Surprise, a background for every style (D50–D55, plan: [docs/ideas/simple-playfulness.md](docs/ideas/simple-playfulness.md))
- [x] Jazz step 1: Katzen-Jazzclub and Nachtcafé (D56); jazz kit (D83), E-Piano, chord rhythms and real swing (D87 – D89) done; II-V-I with a following bass and free chord steps open ([docs/ideas/jazz.md](docs/ideas/jazz.md))
- [x] Hand-test feedback D57–D60: Stop stops everything, clicks make a sound, a style turns its parts back on, Music and Drums switches
- [x] Fourth learning "Build a drop" (D108, #165)
- [x] Three more learnings, only in ADVANCED: "Thick and rough", "Near and far", "Funny drums" (D135, #195)
- [x] Learning path with overview, ticks, saved progress and a tip at the start (D138, #227)
- [ ] V5: missions from LearningSynth inside the app

### Rock pack (decided 2026-12-27, released in v0.13.0, hand-tests open)
Spec: [docs/specs/rock-pack.md](docs/specs/rock-pack.md)
- [x] Garage kit (D125, #197)
- [x] Drum DRIVE (D126, #198)
- [ ] Hand-test: listen to the Garage kit next to Standard and Acid, DRUM DRIVE at 0 / 35 / 70 / 100 %
- [x] Two rock styles, Vollgas and Garagen-Krach (#204)
- [ ] Hand-test: listen to both rock styles, Effect slider left, middle and right
- [x] LOUD: quiet verse, loud chorus with one press (D127, D128, #212)
- [x] LOUD as a chorus lift: less distortion, open bass, hats only between the beats (D139, #229)
- [ ] Hand-test: the new LOUD while it plays, in both rock styles and two others

### Liquid style (decided 2026-12-28, released in v0.13.0)
Spec: [docs/specs/liquid-style.md](docs/specs/liquid-style.md)
- [x] "Rückenwind": bright drum and bass with warm chords, plus lesson 19 (D136, #219)
- [x] Hand-test: josy listened to Rückenwind (2026-12-29, "Passt")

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
- [x] Complete state: preset v2 holds everything (gates, sound shaping, all bypasses, octave); session restored at start *(Save / Restore State buttons replaced by autosave in D22, #45)*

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
- [x] **Export WAV** of the mic loop (WAV writer reused by the mix export, v0.6.0)

### v0.4.0 — GUI Refactor
Goal: easy to understand at first sight, easier to extend.
*v0.4.0 GUI prerelease shipped: mixer row (incl. KEYS/MIDI), BASS/DRUMS track switch, one color per sound source, chain in the sequencer, `?` help. Many items below shipped in v0.5.0; the open ones follow in v0.5.x.*
- [ ] Split `KeyPlayerForm` (about 2,600 lines with the designer) into `UserControl` panels plus a `GrooveboxState` model (presets, MIDI, settings and undo work against the model) *(v0.5.2: one parameter list #92/#94, loop/HIGH/SIMPLE/style bar logic in `Core/*Panel` #95, folders `Audio/` `UI/` `Core/` #96; the `UserControl` split is still open)*
- [ ] **Transport bar** at the top: Play/Stop, swing, pattern A/B, arrangement, preset *(BPM stays in the mixer next to MASTER, #63)*
- [ ] Knobs grouped in signal order: OSC → FILTER → ENV → AMP, colored section headers
- [x] Visible bypass state per knob (on/off dot, dimmed knob), still turnable *(D27, #48)*
- [x] Readable units (`2 ms` instead of `0,002 s`, Hz/kHz for the cutoff) *(D27, #48)*
- [x] Piano strip *(josy: covered by the piano-row key layout, #15)*
- [x] Status history behind F3 / click on the status bar *(D27, #48)*; a debug log file is still open
- [x] "?" help instead of the permanent help text *(v0.4.0: `? Keys and help` dialog)*
- [x] Undo/redo for every change, ↶ ↷ in the top bar *(D24, #46)*
- [x] Unsaved changes: `•` and the sound name in the title bar *(D27, #48)*
- [ ] Recent sounds in 📂 Open
- [ ] Shorter footer help: the three-line help text repeats the `?` dialog
- [x] One save system: Save · Open · Import · Export in the top bar, own sounds keep the full sound *(D22/D23, #45)*
- [x] English UI, texts in one place (`Core/UiText.cs`) *(D26, #48)*
- [x] Crash-safe saving: autosave, `session.bak`, crash log, single instance *(app-settings 17, #43)*
- [ ] Consistent dark theme, check at 150% display scaling
- [ ] GUI: link to project (version label → GitHub)

### Sound Recipe — Style Buttons and Open JSON Import
Spec: [docs/specs/sound-recipe.md](docs/specs/sound-recipe.md) *(ready for phases 1–2, Q1–Q6 decided 2026-12-17)* · Architecture: [docs/architecture-frame.md](docs/architecture-frame.md) · Work packages: [docs/archive/phase1-work-packages.md](docs/archive/phase1-work-packages.md) · Issues: [#6](https://github.com/josy1024/audiosynth/issues/6) (P1.0, done), [#7](https://github.com/josy1024/audiosynth/issues/7) (P1.0b, done)
Goal: click a style, hear a preview, understand what changed, keep playing. A recipe is an explained, editable patch — never finished audio, never a feed of results. Keep room for creativity; AI may not be necessary at all (D15).
- [x] **Foundation (P1.0, #6):** spec, open JSON schema and 12 style recipes in `recipes/style/` (kids first, then beginner) in the repo, CI validates every recipe against the schema
- [x] **Architecture frame (P1.0b, #7):** GrooveboxState as single truth, parameter registry with stable addresses, commands + snapshot/undo as the only change path, capability set, versioned formats with golden files; cutoff knob as proof slice
- [x] **Recipe model + library (P1.1, P1.2):** loading and validation (clamp/fold with warnings), library with three sources (bundled / AppData cache / own, own wins), bundled recipes ship next to the exe
- [x] **Resolver (P1.3):** capability resolver with fallbacks ([docs/sound-recipe-fallbacks.md](docs/sound-recipe-fallbacks.md)), substitution report with kids/beginner texts, all 12 style recipes resolve, none blocked
- [x] **Apply (P1.4):** apply path with preview A/B, next bar, preserve, safety, undo (core; engine/UI binding with the style bar in P1.5)
- [x] **Style bar + preview (P1.5, #13):** style bar at top, preview card A/B, apply/back, engine binding
- [x] **Open JSON import (P1.6, P1.7):** recipes generated externally (chat, script, agent) import through the same validation, preview and undo; own recipes in `%AppData%/AudioSynth/recipes/`, Git refresh into an AppData cache on explicit click, progress/cancel/30s timeout (D11, D14). Phase 1 done in code; kids test with a real child still open (P1.8)
- [ ] **Sound enablers by recipe impact** (each removes a fallback, with a resolver test):
  - [x] One-knob reverb, 12/12 recipes: **ROOM** next to CHORUS WET, stereo, saved with the sound, part of undo *(D29, #65)*
  - [x] ROOM hover details in Advanced: size, decay, mix, pre-delay *(D29, D37)*
  - [x] Noise lane, 6 recipes: NOISE knob + type button Rain/Wind/Air/Metal, recipe filter/movement/volume honoured, deterministic, transport-gated, saved/undo *(D29)*
  - [x] Delay, 6 recipes: ECHO knob, tempo-synced *(D29, D35)*
  - [x] HIGH Vox voice, 4 recipes: the four styles play their HIGH line with the Vox voice (formants, vibrato, harmony), saved and undoable *(loop-pedal D25, #71)*
  - [x] HIGH next slices: `BASS | HIGH | DRUMS` track switch with step editing and live playing (D19), box 1 shows the Vox knobs + VOX VOL in the mixer (D26), harmony choices (D38), HIGH loop like the bass loop (D39); slots A/B later
  - [x] FM metal, 2 recipes: METAL knob next to ECHO *(D29, D36)*
  - Natural form decided: the D28 "Natural" knob on every kit, not a sixth kit (josy, 2026-12-19)
- [x] **Natural drums (D28):** one "Natural" amount knob, 0 = today's sound (the D21 golden tests guard it), more = more of the list below. Ordered by effect for the effort:
  - [x] Velocity, accent and ghost notes *(automatic from Natural, D40: beats up to +15 %, others −10 %, quiet snare/hat ghosts between the eighths; per-hit ±12 % from #68)*
  - [x] Small variation per hit: ±1.5 % pitch, ±5 % decay
  - [x] Humanize timing ("Feel", part of the Natural amount): deterministic per instrument/step, kick downbeat ≤1.2 ms, hat ≤5 ms, late-only (no lookahead, never into the previous step)
  - [x] No clicks on re-trigger: the jump into a new hit fades over 2.5 ms; the closed hat cuts the open hat
  - [x] Real filters (`StateVariableFilter`): hat band-pass 8 kHz, snare noise high-pass 1.5 kHz, clap band-pass 1.2 kHz, blended in with Natural, gain-matched
  - [x] 808-style hat: six square oscillators (205, 304, 370, 523, 540, 800 Hz) + a little noise into the 8 kHz band-pass, open decay ~1.6× longer at Natural 100
  - [x] Snare: two tones with their own decays, a noise envelope apart from the tone, a small pitch drop
  - [x] Kick: a short pitched blip (1–3 kHz) as the click, a short hold before the decay
  - [x] Clap: uneven, slightly random burst gaps and a tiny room tail
  - [x] Stereo and space: hat a bit right, clap a bit left, kick and snare centred, short room send into the ROOM reverb (wet-only), amount follows Natural
  - [x] Drum bus: gentle saturation glue, kick ducks the bass (sidechain, max 40 % at Natural 100, ~3 ms attack / ~140 ms release)
  - [x] Open hat per step *(D25, #47)*
- [ ] **Later, only if playing alone does not deliver the fun:** built-in text AI, voice push-to-talk and MCP as thin adapters producing the same recipe JSON (D14–D16)

### v0.5.1 — HIGH track, ECHO, METAL (released 2026-12-20)
Spec: [docs/specs/loop-pedal.md](docs/specs/loop-pedal.md) phase 3 *(grilling)*
- [ ] Slot model A/B (ready for A–D) with BASS + HIGH per slot; preset v4 with a slot list *(moved to a later release; one HIGH loop per sound for now, D39)*
- [x] HIGH Vox voice (formant filter, vowel morph, vibrato, harmony), played by four styles *(#71, v0.5.0)*
- [x] Second note lane HIGH: step editing and live playing with the Vox voice *(D19)*
- [x] `BASS | HIGH | DRUMS` track switch, HIGH loop recording *(D19, D39)*
- [x] Vox knobs in box 1, VOX VOL in the mixer, harmony Unison / +3rd / +5th / Triad *(D26, D38)*
- [x] ECHO tempo-synced delay *(D35)*, METAL FM tone *(D36)*, ROOM hover details *(D37)*
- [x] Natural drums complete: accents/ghosts, per-hit pitch/decay, click-free re-trigger, snare/kick/clap detail *(D28, D40)*

### v0.6.0 — SIMPLE: click, play, understand (released 2026-12-20)
Spec: [docs/specs/ui-cleanup.md](docs/specs/ui-cleanup.md) D44–D60
- [x] Track pictures, beats 1 · 2 · 3 · 4, one SIMPLE / ADVANCED button + F2 (D44, D45)
- [x] Style card with ◀ ▶, kit and slider pictures (D46 – D48)
- [x] DnB pack (D49), jazz styles (D56): 16 styles
- [x] Glowing steps, 🎲 Surprise, a background for every style (D50 – D55)
- [x] Reset Drums + Clear All (#113)
- [x] Stop stops everything, click sounds, style turns parts back on, Music / Drums switches (D57 – D60)

### v0.6.1 — Kids always hear something (released 2026-12-20)
- [x] Newer app beats an older download (D61)
- [x] Mic loop in SIMPLE, switches bring 100 %, SIMPLE turns everything on (D62 – D64)
- [x] Quieter rain, NATURAL starts at 10 % (D65, D66)

### v0.6.2 — Fits 150 % screens (released 2026-12-21)
- [x] The whole window scales to fit the screen, e.g. 150 % laptops (D67)

### v0.7.0 — Sing along (released 2026-12-23)
- [x] Clear MIC states: red = recording only, amber countdown, `+ On top` / `New` (D68 – D71, #126)
- [x] KARAOKE: live mic to the speakers with a feedback guard (D72 – D74, #127)
- [x] Voice effects: Hall, Echo, Robot, Monster, Mouse, recorded per layer (D75, #128)

### v0.7.1 — Voice levels (released 2026-12-23)
- [x] Effect strength 1 to 5, milder Monster, SIMPLE sliders in two rows (D76 – D78, #133)
- [x] Right-click menus for Voice and drum kit, `+ On top` / `New` in ADVANCED, knob titles above the ring (D79 – D81, #133)

### v0.8.0 — Drums & Export (released 2026-12-23)
*Was planned as v0.6.0, then v0.7.0; those became the SIMPLE and the Sing along release.*
- [x] Five drum kits (Standard, Boom, Acid, Soft, Metal), suggested by recipes (D21)
- [x] Six more grooves (Disco, Hip-Hop, Reggaeton, Techno, Rock, Shuffle), open hat per step, save own grooves *(D25, #47)*
- [x] Natural drums: see Sound enablers (D28, done in v0.5.1)
- [x] TUNE and DECAY for the whole kit, own filters and equal loudness per kit, kits Jazz, 8-Bit and Trap (D82 – D84, #135)
- [x] **Export the song (mix) as WAV**, recorded live, in both views (D85, D86, #56)

### v0.9.0 — Jazz & E-Piano (released 2026-12-23)
- [x] E-Piano as chord sound and on HIGH, chord rhythms, jazz swing 1/16 | 1/8 (D87 – D89, D91, #139, #141)
- [x] Piano keys L Ö Ä O P Ü, hold to reset lanes and tracks, noise 35 % quieter (D92 – D94, #143)
- [x] Styles picked in SIMPLE stay in SIMPLE, E-Piano in four more styles (D95, D96, #144)

### v0.10.0 — What happens if …? (released 2026-12-24)
Spec: [docs/specs/learn-path.md](docs/specs/learn-path.md)
- [x] Stage 1: `? Help` in both views, F1, online help in the Windows language, three short pages (D98, D102, #147)
- [x] Stage 2: card, fading, safe sound, learning "Loud and fast" (D97, D99 – D101)
- [x] Stage 3: learnings "Who is playing?" and "Dark and bright"
- [x] `>_` command palette: find controls and settings with Ctrl+K ([spec](docs/specs/command-palette.md), D103, D104, D107, #159, #161, #163)

### v0.11.0 — One look, better sound (released 2026-12-26)
- [x] One dark look for SIMPLE and ADVANCED, readable text, one Play / Stop, a click opens the Kit and Voice lists, 24 px buttons (D114 – D118, #181, #183, [DESIGN.md](docs/DESIGN.md))
- [x] Styles tuned after listening, louder drums that keep their strength, the Effect slider works in every style (D110 – D113, #171, #173, #175, #179)
- [x] Learning "Build a drop" (D108, #165), translated help from GitHub Pages (#176)

### v0.12.0 — Light look (released 2026-12-27)
- [x] Dark, Light or like Windows, changes at once while the music plays (D120, D123, #186)
- [x] Settings in the top bar of both views, Styles on the right (D119, #185)
- [x] Clear button for the mic loop (D121, #189), keys and help as an online page (D122, #190)

### v0.13.0 — Rock & Wobble (released 2026-12-30)
- [x] Rock pack: Garage kit, DRUM DRIVE, Vollgas and Garagen-Krach, LOUD (D125 – D128, [spec](docs/specs/rock-pack.md))
- [x] WOBBLE with its learning, three more learnings in ADVANCED (D129 – D131, D134, D135, [spec](docs/specs/wobble.md))
- [x] Rückenwind, a Pattern B for every style, Surprise in ADVANCED (D132, D133, D136, [spec](docs/specs/liquid-style.md))
- [x] REC records on top (D124); Back, CHORUS WET and green dots fixed (#214, #221, #208)

### v0.13.1 — Copy a pattern (released 2026-12-30)
- [x] Copy Pattern A to B and back (D137, #225)
- [x] Saving a sound leaves knobs that are off alone (#223)

### v0.14.0 — Modulation & FX
*Was planned as v0.9.0, v0.10.0, v0.11.0, v0.12.0, then v0.13.0; it waits until it helps the strategy (D109, [PRODUCT.md](docs/PRODUCT.md)).*
Goal: modular feel without patch cables.
- [x] **WOBBLE** *(v0.13.0)*: one LFO on CUTOFF in time with the music, together with its learning, ADVANCED only (D129 – D131, #201, [spec](docs/specs/wobble.md))
- [ ] Later, if WOBBLE is fun: second LFO, small mod matrix (source → target → amount)
- [x] Tempo-synced delay: ECHO *(v0.5.1, D35; reverb: ROOM, #65)*

### Later
- [ ] All drum lanes visible at once (4 × 16 grid: KICK / SNARE / HAT / CLAP) *(open from v0.8.0)*
- [ ] Per-step probability and ratchets *(open from v0.8.0; velocity, accent and ghosts: Natural drums, D28)*
- [ ] Tune and decay per single drum voice *(open from v0.8.0)*
- [ ] **USB MIDI keyboard input** *(moved from v0.2.1; spec ready: [docs/specs/midi-keyboard-input.md](docs/specs/midi-keyboard-input.md))*: MIDI input service, velocity (→ accent), sustain (CC 64), pitch bend, mono note stack, device in the settings; MIDI foot switch for the loop
- [ ] 8 pattern banks with copy/paste *(copy A ↔ B is there: D137, #225)*
- [ ] MIDI clock (sync in/out), MIDI learn for knobs
- [ ] Visual patch view (real modular routing)
- [ ] Multi-language UI (German + English) *(the UI is English since D26; a German set would be a second `UiText`)*
- [ ] **Auto updater** *(idea, not built yet)*: check GitHub Releases at start (opt-in, offline stays fine), show what is new from the CHANGELOG, download the new zip with a pinned / verified hash, replace the exe after closing and keep settings and session; the bundled settings editor updates with it. IT can switch it off via `Locked`.

## Ideas (Brainstorming)
Rough concepts — promote complex items to `docs/ideas/<slug>.md` using [the idea template](docs/ideas/_template.md):
- Easier select and change for instruments / `VoiceProvider`
- New instruments
- Focus vs. Field of View
- Track / loop function (loop templates)? *(maybe out of scope — use LMMS?)*
- "Surprise me" randomizer with musical limits
- Jazz scene, what is left: II-V-I with a following bass, free chord steps, Lo-Fi / Bossa Nova / Boogie (josy 2026-12-20, draft: [docs/ideas/jazz.md](docs/ideas/jazz.md))
- `>_` command palette in ADVANCED: type to jump to a control and search the docs, like on GitHub (josy 2026-12-24; controls and settings: v0.10.0, search in the lessons is next: [docs/specs/command-palette.md](docs/specs/command-palette.md), D103 – D106)
- App template: the reusable parts (settings, search, crash log, CI, way of working) as their own repository for new apps (josy 2026-12-24, draft with open questions: [docs/specs/app-template.md](docs/specs/app-template.md))

## Shipped (Released)
See [CHANGELOG.md](CHANGELOG.md) for versioned release notes:
- [x] Copy a pattern: A → B and A ← B, saving leaves knobs that are off alone (v0.13.1, 2026-12-30)
- [x] Rock & Wobble: Garage kit, DRUM DRIVE, LOUD, WOBBLE, three new styles, a Pattern B for every style, four more learnings, REC on top (v0.13.0, 2026-12-30)
- [x] Light look: dark, light or like Windows, Settings in both views, Clear for the mic loop, keys page online (v0.12.0, 2026-12-27)
- [x] One look, better sound: dark ADVANCED, readable text, lists on click, tuned styles, Effect slider in every style, fourth learning (v0.11.0, 2026-12-26)
- [x] What happens if …?: learning path with three learnings, Help in both views and in your language, `>_` search for controls and settings (v0.10.0, 2026-12-24)
- [x] Jazz & E-Piano: E-Piano chords and HIGH, chord rhythms, jazz swing, 19 piano keys, hold to reset, quieter noise (v0.9.0, 2026-12-23)
- [x] Drums & Export: eight kits with their own character, TUNE and DECAY, song recorded live as WAV (v0.8.0, 2026-12-23)
- [x] Voice levels: effect strength 1 to 5, milder Monster, right-click menus, split mic tile in ADVANCED (v0.7.1, 2026-12-23)
- [x] Sing along: clear MIC states, `+ On top` / `New`, KARAOKE, six voices (v0.7.0, 2026-12-23)
- [x] Fits 150 % screens: the whole window scales to fit, long labels keep their size (v0.6.2, 2026-12-21)
- [x] Kids always hear something: mic loop in SIMPLE, switches and SIMPLE bring the sound back, quieter rain, NATURAL 10 %, a newer app beats an older download (v0.6.1, 2026-12-20)
- [x] SIMPLE for kids: track pictures with sound, style card, kit and slider pictures, Surprise, backgrounds for every style, Reset Drums / Clear All, Music and Drums switches, Stop stops everything; DnB and jazz styles, 16 in all (v0.6.0, 2026-12-20)
- [x] No volume cap from styles (D43), styles set their bass and chords (D42), Back restores CHORUS WET, one parameter list, window logic in `Core/`, source folders, docs tidy, startup check on PRs (v0.5.2)
- [x] HIGH track with Vox knobs and HIGH loop, ECHO, METAL, ROOM details, Natural drums complete (v0.5.1, 2026-12-20)
- [x] Sound recipes and style popup, one save system, one undo, ROOM reverb, HIGH Vox, Natural drums, MASTER mute, audio output picker and monitor (v0.5.0, 2026-12-20)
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
- [x] Cutoff filter with its own envelope *(was listed as "Cutoff LFO filter"; an LFO on CUTOFF comes with WOBBLE)*

Quality: descriptions/tooltips for all controls.

Windows scaling: the whole window grows to fit the screen, e.g. 150 % laptops (D67).
