# Idea: Loop Pedal Record Switch

- **Status:** `promoted` *(note loop = option A; plus a microphone audio loop, both chosen 2026-12-16)*
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Promoted Spec:** [../specs/loop-pedal.md](../specs/loop-pedal.md)

## Problem / Spark

Play a bass line live on the keyboard and keep it, and loop your voice or an instrument from the microphone over the groove, like a loop pedal: one switch to **record**, press again to **play the loop**, press again to **overdub**, hold to **clear**. Today a live line is gone after you play it, and the step sequencer only takes notes by clicking steps.

## Rough Options / Approaches

- **Option A — Note looper (record into the step pattern):** the switch records the notes you play into pattern A or B, snapped to the 16 steps (note, gate length, later accent/slide). The result is a normal pattern: editable, saved in presets, works with transposition and arrangement. Small, fits the groovebox, no audio memory.
- **Option B — Note looper (free timing):** records note on/off with exact sample time over 1, 2 or 4 bars, synced to the BPM. Keeps your feel (no step grid), but not editable on the step buttons. Needs its own event list and a playback voice path.
- **Option C — Audio looper:** records the master output (or only the bass) into a buffer of 1–4 bars, plays it back underneath, overdub sums in. Real loop pedal feel and can layer anything, but fixed sound (no knob changes afterwards), memory (4 bars at 125 BPM ≈ 7.7 s ≈ 2.7 MB stereo float), and needs a clean click-free loop point.
- **Trigger:** a big button in the transport area plus a key (e.g. `Enter` or `F1`), later a MIDI CC / foot switch (sustain pedal input from the MIDI spec (Later), or a USB foot switch that sends a key).
- **Count-in:** recording starts on the next bar (quantized), with an optional 1-bar count-in click.

## Open Questions (to grill)

- [x] Which option for v1? **A: notes into the step pattern, plus an audio loop of the microphone** (C, but with the mic as source instead of the mix). B (free-timing notes) stays a later option.
- [x] Switch behavior? **One switch cycles REC → PLAY → DUB → PLAY → DUB …; hold 1 s clears the pattern.** The first REC pass replaces the whole pattern. One undo for the last pass (REC or DUB).
- [x] Overdub? **A played note replaces that step; untouched steps keep their notes.**
- [x] Loop length? **1 bar: the 16 steps of the currently selected pattern (A or B).** Arrangement chains keep working on top.
- [x] Start? **On step 1 of the next bar, no click.** The REC light blinks until then; the sequencer starts if it is stopped.

Proposed (not yet confirmed):
- [ ] **Threading:** notes are stamped with the step position on the audio thread when the v0.1.1 note queue applies them; the pattern is written there, at the bar end of a pass. The UI shows REC / PLAY / DUB and the blinking light via the 33 ms timer.
- [ ] **Quantize:** a note goes to the nearest step; its gate length is how long the key was held, rounded to the step grid (min one step's default gate). Notes landing past step 16 wrap to the start of the next pass and are dropped at the end of REC.
- [ ] **Pitch:** step offset = semitones from the sequencer root (incl. current transposition), so the loop plays back what you heard. Open: fold into a range (e.g. -12…+24) or keep any value?
- [ ] **Key:** `R` toggles the switch (free: not a note key, not `X`); hold `R` 1 s = clear. `Ctrl+Z` = undo last pass.
- [ ] **Touches:** works next to the drum `● REC` (separate); `Space` punch-in unchanged; the loop is the pattern, so presets save it automatically.
- [ ] **Foot switch:** later, with MIDI input (moved to Later) — sustain pedal or a CC as the switch.
- [ ] **Out of scope for v1:** multiple loop tracks, free timing (option B), audio looping (option C), recording velocity/accent (comes with v0.3.0).

## Loop Slots

- [x] **Slots A and B in v1, built to grow to 4 (A–D) later.**
- [ ] *(Assumed)* A slot is a pair: **the note pattern and the mic loop of that letter**. Slot A = pattern A + mic loop A, slot B = pattern B + mic loop B. The existing A/B buttons pick the slot for playing and recording, and arrangement chains (A→B, AABB) switch the mic loop together with the pattern. That gives a verse/chorus feel without extra controls.
- [ ] *(Assumed)* Growth to 4: adds patterns C and D (and mic loops C and D) together, with buttons `A B C D` and arrangement chains over all four. Code and preset format use a list of slots instead of fixed A/B fields, so C and D need no format change.
- [ ] Open: should a slot's mic loop be able to stay on while the pattern switches (e.g. one vocal loop over A and B)? Proposal: a "follow slot" toggle per mic loop, default on.

## Loop Tracks: Bass + High

- [x] **Two note loops that play at the same time: a low BASS loop and a HIGH loop.**
- [x] **HIGH sounds like a vocal background:** a synthetic choir / "aah-ooh" pad behind the bass, not a sharp lead.
- Today the sequencer drives exactly one voice (`StepSequencer` → `MonoBassVoice`). A HIGH loop therefore needs **a second step lane and a second voice**; that is the main new building block.
- [ ] *(Assumed)* Each slot (A, B, later C, D) holds both lanes: slot A = bass pattern A + high pattern A (+ mic loop A). The step grid gets a `BASS | HIGH` lane switch, like the drum lanes `KICK | SNARE | HAT | CLAP`.
- [ ] *(Assumed)* Recording goes into the selected lane: pick `BASS` or `HIGH`, press `R`. The REC → PLAY → DUB cycle works per lane, so you can loop the bass first and then record the high line over it.

Open questions:
- [ ] **Which lane records?** (a) lane switch `BASS | HIGH` before recording *(proposal)*; (b) keyboard split: notes below a split point go to BASS, above to HIGH, so both can be recorded in one pass; (c) octave: Octave ≤ 3 → BASS, ≥ 4 → HIGH.
- [x] **What does HIGH sound like?** A vocal background ("Vox" voice). Proposed sound design:
  - Start from the existing `PolyChordSynth` (4 detuned saw voices, soft attack) and add a **formant filter**: 2–3 band-pass peaks at the vowel frequencies of "aah", "ooh", "eeh". That is what makes a saw sound like a voice.
  - **Vowel knob** (A → E → I → O → U), morphing smoothly between formants.
  - Slow **attack/release** (about 80–300 ms), gentle **vibrato** (about 5 Hz), a little breath noise.
  - **Chorus on by default** for an ensemble ("several singers") feel; reverb came with v0.5.0 (ROOM, #65).
  - Small sound section: `VOWEL`, `ATTACK`, `RELEASE`, `VIBRATO`, `BRIGHTNESS`, `VOX VOL`.
- [ ] **Harmony:** background vocals sing in harmony. Proposal for v1: the HIGH step stores **one note**; a `HARMONY` choice adds voices on playback: `Unison` / `+3rd` / `+5th` / `Triad (1-3-5)`, in the key of the pattern (minor by default, like the chord pad). Real chords per step come later.
- [ ] **Overlap with the chord pad:** HIGH Vox and the existing CHORDS layer are both pads. Options: (a) keep both; (b) the chord pad becomes the Vox voice with a "Pad / Vox" switch. Proposal: (a) for v1, decide after hearing it.
- [ ] **Overlap with the mic loop:** the mic loop records *real* vocals; HIGH Vox is the *synthetic* choir. Both can play together.
- [ ] **Live playing:** while not recording, does the keyboard play BASS or HIGH? Proposal: the selected lane.
- [ ] Mix: own volume for HIGH, both through the mix bus/limiter; chorus on HIGH only or on both?

## Mic Audio Loop

The second loop records the **microphone** (voice, guitar, beatbox …) and plays it back in time with the groove.

Decided:
- [x] Source? **The microphone** (Windows default recording device), not the synth mix.

Assumed (you skipped these questions; change them if they don't fit):
- [ ] **Control:** its own switch, key `L`, with the same cycle as the note loop: REC → PLAY → DUB → PLAY …, hold 1 s = clear, `Ctrl+Z` undoes the last pass. Note loop and mic loop work independently.
- [ ] **Length:** 1, 2 or 4 bars, chosen before recording; synced to the BPM, starts on step 1 of the next bar (like the note loop). The loop is tied to the tempo it was recorded at: changing BPM later does not stretch it (v1 shows a hint instead).
- [ ] **Save:** "Export WAV" button for the mic loop. Covers the "simple audio recorder" idea.

Mic-specific questions to grill:
- [ ] **Input latency:** the mic arrives late (input + output buffers, roughly 30–60 ms). The recording must be shifted back by the measured round-trip latency, otherwise the loop drags behind the beat. Fixed offset from the WASAPI buffer sizes, or a one-time calibration (click into the mic)?
- [ ] **Monitoring:** hear yourself through AudioSynth while recording? Default off (avoids feedback through speakers, and Windows/headset monitoring has less delay); option to turn it on with headphones.
- [ ] **Overdub:** new take is added on top of the old one (sum), with optional feedback/decay (e.g. old layers -1 dB per pass) so it doesn't build up forever?
- [ ] **Levels:** input gain knob + level meter, loop playback volume knob, mic loop goes through the mix bus/limiter from v0.1.1.
- [ ] **Device and format:** default recording device in v1, device choice in the v0.2.0 settings. Mics usually run at 48 kHz → resample to the engine's 44.1 kHz. Mono mic → centered in the stereo mix.
- [ ] **Permissions/robustness:** Windows microphone privacy setting can block access → clear status bar message; mic unplugged → same recovery idea as the output in v0.1.1.
- [ ] **Memory:** 4 bars at 125 BPM ≈ 7.7 s; mono float at 44.1 kHz ≈ 1.4 MB per layer, fine. Keep one undo copy.
- [ ] **Later:** record the synth mix too (option C as first described), several mic tracks, loop presets.

## First Take

Build it in two steps:
1. **Note loop** (option A): small, reuses patterns, presets and the v0.1.1 note queue. Pairs with v0.3.0 "Acid Core" (accent/slide from velocity and legato later).
2. **Mic audio loop:** needs new building blocks (audio input, latency compensation, a loop buffer in the mix, WAV export), so it is its own release: **v0.3.2, right after the note loop** (moved up 2026-12-16), with its own WAV export.
