# Spec: Loop Pedal (Note Loops + Vox Lane + Mic Loop)

- **Status:** phase 1 + 2 `shipped` *(v0.3.0, built with the proposals below; keys changed to 1 / 5; manual checks incl. a real microphone still open)*; phase 3 `grilling`
- **Idea:** [../ideas/loop-pedal-record.md](../ideas/loop-pedal-record.md)
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **How to use / learn it:** [HIGH track guide](../guides/high-track.md) · lessons [3](../learning/LearningSynth.md#lesson-03), [4](../learning/LearningSynth.md#lesson-04), [7](../learning/LearningSynth.md#lesson-07), [Loop lab](../learning/LearningSynth.md#lesson-loops) in [docs/learning/LearningSynth.md](../learning/LearningSynth.md)
- **Target Release:** three phases — `v0.3.1` note loop (BASS), `v0.3.2` mic loop + WAV export, `v0.5.1` HIGH Vox lane: shipped (Vox voice in v0.5.0, HIGH track, knobs and loop in v0.5.1; slots A/B later; tracked in [CHANGELOG.md](../../CHANGELOG.md))

## Goal

Play a line on the keyboard and keep it, like a loop pedal: one switch records, plays back and overdubs. A low **BASS** loop and a high **HIGH** loop with a synthetic vocal-background ("Vox") sound play together, and a **microphone loop** records your real voice or an instrument over the groove. Everything stays in time with the sequencer and lives in slots A and B (later A–D).

## Phases

| Phase | Release | Delivers | Why this order |
|---|---|---|---|
| 1 | v0.3.1 | **Note loop on the BASS lane** into the existing Pattern A/B, switch, undo — no slot refactor, no new preset format (see "Phase 1 scope") | Smallest step, reuses patterns, presets and the v0.1.1 note queue; comes right after accent/slide (v0.3.0), which adds slide to `SequencerStep` |
| 2 | v0.3.2 | **Mic loop** per pattern (A/B), **WAV export** | Moved up right after the note loop (2026-12-16). Needs audio input, latency compensation, a loop buffer and a WAV writer; uses the same switch logic as phase 1 |
| 3 | v0.5.1 | **HIGH lane with the Vox voice**, lane switch, harmony | Needs a second voice and a lane switch + Vox knobs; the GUI refactor (v0.4.0) makes room for them |

Each phase is shippable on its own.

## Phase 1 Scope (decided 2026-12-16)

The first release is deliberately small: the loop-pedal feel on the bass, nothing else changes.

**In v0.3.1:**
1. Switch `R` + `● LOOP` button: REC → PLAY → DUB (D1), hold `R` = clear (D2), `Ctrl+Z` = undo last pass (D3).
2. Starts on step 1 of the next bar, blinking light while armed; starts the sequencer if stopped (D5).
3. Quantize to the nearest step (D10), gate from how long the key is held (D11), overlapping keys → slide (D11b), pitch incl. transposition (D12).
4. Overdub replaces only the steps you play (D4); live priority (D13).
5. **Slots A/B = the existing Pattern A / Pattern B.** The A/B buttons choose where you record. Loops are part of presets and the session automatically (preset v3 from v0.3.0). **No `LoopSlot` list, no preset v4.**

**Later (not in v0.3.1):** mic loop (v0.3.2, phase 2), growth to slots A–D and the slot list / preset v4 (comes with the HIGH lane, phase 3), HIGH Vox lane, MIDI foot switch.

## Non-Goals

- Free-timing note recording (notes off the 16-step grid) — later option B.
- Recording the synth mix as audio — later (option C from the idea).
- More than 4 slots, more than one mic loop per slot, more than two note lanes.
- Real chords per step on HIGH (one note + harmony in v1).
- Time-stretching a mic loop when the BPM changes.
- Saving mic audio inside presets (WAV export only).
- Foot switch / MIDI switch — comes with the MIDI input (Later) as a small follow-up.
- Recording velocity or accent from the keyboard — the computer keyboard has no velocity; MIDI velocity → accent can follow later.

## Grill Log (Resolved Decisions)

### Switch & recording (all phases)

- **D1:** One switch per loop type cycles **REC → PLAY → DUB → PLAY → DUB …**. *(Your answer.)*
  - **REC**: ~~clears the lane's pattern of the current slot, then records~~ records on top since D124. **DUB**: records on top. **PLAY**: plays, records nothing.
  - A **pass** runs from one press to the next; it can span several bars (each bar adds notes on the same 16 steps).
- **D2:** **Hold the switch 1 s → clear** the lane (pattern of the current slot emptied, state back to "empty"; next press = REC). The toggle happens on *release* if held < 1 s. *(Your answer: hold to clear.)*
- **D3:** **Undo** restores the lane to how it was before the last pass started (one level). Key `Ctrl+Z`. *(Your answer: one undo.)*
- **D4:** **Overdub**: a played note **replaces that step**; steps you don't play keep their notes. *(Your answer.)*
- **D124 — REC records on top** *(josy, 2026-12-27, changes D1)*: the first REC of a note loop (BASS and HIGH) keeps the pattern and replaces only the steps you play, like DUB (D4). Only holding the switch 1 s clears (D2); both can be undone. The mic loop is unchanged: REC starts on an empty loop, `New` replaces the take (D71).
- **D5:** **Start on step 1 of the next bar**, no click. While waiting, the REC/DUB light blinks. If the sequencer is stopped, pressing the switch starts it and recording begins on step 1 immediately. *(Your answer.)*
- **D6:** Loop length for note loops: **1 bar = the 16 steps** of the current slot. *(Your answer.)*

### Slots

- **D7:** **Slots A and B** in v1, growing to **up to 4 (A–D)** later. *(Your answer.)* In phase 1 the slots *are* Pattern A and B; the slot model below comes with phase 3.
- **D8 (assumed):** A slot holds **everything of that letter**: BASS pattern + HIGH pattern (phase 3) + mic loop (phase 2). The existing A/B buttons pick the slot for playing *and* recording; arrangement chains (A→B, AABB, 12-bar) switch the whole slot.
- **D9 (assumed):** Growth to A–D adds the slot buttons `A B C D` and chains over four slots; code and presets store a **list of slots**, so C/D need no format change.

### Note loop (phase 1)

- **D10 — Quantize:** a recorded note goes to the **nearest step** (position = current step + fraction of the step elapsed, rounded). Rounding to step 16 lands on step 1 (next pass).
- **D11 — Gate:** gate length = how long the key was held, in steps, clamped to the existing `SequencerStep.GateLength` range (0.1–0.95 of a step). Notes longer than one step are cut to one step.
- **D11b — Slide and octave (with [v0.3.0 Acid Core](acid-core.md)):** a key pressed while the previous one is still held (legato) sets **slide** on the previous step. The step's octave field stays 0; the full pitch goes into the note offset. Accent is not recorded (no velocity on the computer keyboard; MIDI velocity → accent comes with the MIDI input).
- **D12 — Pitch:** step offset = semitones from the sequencer root **including the current transposition at record time**, so the loop plays back exactly what you heard.
- **D13 — Live priority:** while a key is held on a lane, the sequencer does not trigger that lane's voice (the mono voice would otherwise fight between your live note and the loop).
- **D14 — Keys:** `R` = note-loop switch (tap = toggle, hold 1 s = clear), `Ctrl+Z` = undo. `R` is free (not a note key, not `X`).
- **D15 — Touches:** the drum `● REC` and the `Space` punch-in stay as they are; the note loop *is* the pattern, so editing steps by click, presets and the arrangement just work.

### HIGH Vox lane (phase 3)

- **D16:** Two note lanes play together: **BASS** (existing mono bass voice) and **HIGH**. *(Your answer.)*
- **D17:** HIGH sounds like a **vocal background**: a synthetic choir / "aah-ooh" pad. *(Your answer.)*
- **D18 — Vox voice:** saw oscillators (2 slightly detuned per note, like the chord pad) → **formant filter** (3 band-pass peaks per vowel) → amp envelope. Knobs: `VOWEL` (A → E → I → O → U, smooth morph), `ATTACK` (default 120 ms), `RELEASE` (default 300 ms), `VIBRATO` (depth, ~5 Hz), `BRIGHTNESS` (breath noise + upper formant level), `VOX VOL`. Built-in ensemble chorus on by default.
- **D19 — Lane switch** *(josy, 2026-12-19, answers Q2)*: the track switch above the steps becomes `BASS | HIGH | DRUMS`. Step clicks and **live playing** go to the selected track (DRUMS keeps today's behaviour). No keyboard split.
- **D25 — First slice is the voice only** *(josy, 2026-12-19, Phase 2 of the sound-recipe roadmap)*: the Vox voice (D18) plus a HIGH line that plays with the bass, filled only by styles (`lanes.high`, `voices.high`), saved with the sound and part of undo. No step editing, no live playing, no knobs, no HIGH loop recording in this slice; D19, D26 and the slot model come after.
- **D26 — Vox knobs** *(josy, 2026-12-19)*: with HIGH selected, box "1. Bass Sound" becomes "1. HIGH Vox" and shows `VOWEL`, `VIBRATO`, `BRIGHTNESS`, `ATTACK`, `RELEASE` and `HARMONY` instead of the bass knobs. `VOX VOL` joins the mixer row.
- **D38 — Harmony** *(josy, 2026-12-20, answers Q3)*: `HARMONY` offers `Unison` / `+3rd` / `+5th` /
  `Triad (1-3-5)`; major or minor third follows the style's key.
- **D39 — HIGH loop like the bass loop** *(josy, 2026-12-20)*: with HIGH selected, the same record
  keys record one HIGH loop over the bass, saved with the sound. Slots A/B come later (v0.5.1 slot model).
- **D91 — E-Piano on HIGH** *(josy, 2026-12-23, #141)*: the HIGH track gets a second sound, picked with
  `Vox | E-Piano` under the knobs in box 1. The live keys, the HIGH steps and the HIGH loop play it.
  Unlike Vox it is polyphonic: every held key sounds, so you can play chords; the HIGH line keeps
  playing under your keys. `VIBRATO` = tremolo, `BRIGHTNESS` = bite, `RELEASE` = ringing after you let
  go; `VOWEL` and `ATTACK` do nothing there and are hidden. Saved with the sound, also without a HIGH
  line. Recipe: `voices.high.waveform` = `epiano`; a style that does not name it sets Vox. A HIGH step
  holds one note (plus `HARMONY`), so the loop records one note per step.
- **D27 — Chords pad stays** *(josy, 2026-12-19, answers Q4)*: CHORDS stays a separate layer next to the HIGH Vox; decide again after hearing both.

### Mic loop (phase 2)

- **D24 — Release and slots:** ships in **v0.3.2**, before the slot model. One mic loop per pattern: Pattern A has mic loop A, Pattern B has mic loop B; switching the pattern (by hand or by arrangement) switches the mic loop. The `MicLoop` objects live next to `patternA`/`patternB` and move into `LoopSlot` with phase 3.
- **D20:** The audio loop records the **microphone** (Windows default recording device). *(Your answer.)*
- **D21 (assumed) — Control:** own switch, key **`L`**, same cycle as D1–D3 (REC → PLAY → DUB, hold = clear, undo).
- **D22 (assumed) — Length:** **1, 2 or 4 bars**, chosen before REC; starts on step 1 of the next bar (D5). Length in samples = bars × 16 × step length at record time.
- **D23 (assumed) — Export:** "Export WAV" button saves the current slot's mic loop (44.1 kHz, mono, 16-bit). Covers the "simple audio recorder" idea.

## Open Questions (answer before `ready`)

> Phases 1 and 2 were built with the proposals for Q1, Q5–Q9 (2026-12-16). Q2–Q4 belong to phase 3 and stay open.

1. **Pitch range (D12):** keep any recorded offset, or clamp to a range (proposal: −24 … +36 semitones, out-of-range notes folded by octaves)?
2. ~~**Lane selection (D19):**~~ answered: track switch `BASS | HIGH | DRUMS` (D19).
3. ~~**Harmony on HIGH:**~~ answered (D38). a `HARMONY` choice that adds voices on playback — `Unison` / `+3rd` / `+5th` / `Triad (1-3-5)`, minor key by default. OK, or different choices?
4. ~~**Chord pad vs. Vox:**~~ answered: keep both (D27).
5. **Mic latency:** the mic arrives ~30–60 ms late. Proposal: automatic offset from the known buffer sizes **plus** a `MIC OFFSET` setting (ms) in the v0.2.0 settings for fine-tuning. Or a one-time calibration (click → mic)?
6. **Mic overdub:** sum new takes on top, older layers fade by `FEEDBACK` (proposal default −1 dB per pass, 0 dB = no fade)?
7. **Follow slot:** can a mic loop keep playing when the slot switches (one vocal over A and B)? Proposal: per mic loop toggle `FOLLOW SLOT`, default on.
8. **BPM change with a mic loop:** proposal: allowed; the loop restarts at every loop-length boundary of the new tempo (cut or padded with silence) and the status bar says "Mic loop recorded at 125 BPM". Alternative: lock the BPM while a mic loop exists.
9. **Monitoring:** hear the mic through AudioSynth while recording? Proposal: off by default (avoids feedback), toggle `MONITOR` for headphones.

## Implementation Notes (phases 1–2)

- **Mic REC has a fixed length:** after the chosen 1/2/4 bars it switches to PLAY on its own (pressing earlier also goes to PLAY). DUB runs until pressed; every pass layers on top with `FEEDBACK`.
- Q1: offsets folded by octaves into −24 … +36. Q5: automatic offset = output latency + 20 ms capture buffer + `Audio:MicOffsetMs` (no calibration). Q6: `FEEDBACK` knob −12 … 0 dB, default −1 dB. Q7: one `Follow slot` checkbox for both mic loops (default on). Q8: BPM changes allowed; the loop restarts on its bar boundaries (cut or padded with silence). Q9: `Monitor` checkbox, off by default.
- Live key-up reaches the engine 50 ms late (key debounce); the note carries that delay so the recorded gate is the real key length.
- The microphone starts on first use of `● MIC` or `Monitor`, not at app start. Mic loops survive "Reset Audio" at the same sample rate.
- Export writes at the engine sample rate (44.1 or 48 kHz), mono, 16-bit.
- **Keys changed after the first try (2026-12-16):** note loop = `1`, mic loop = `5` (tap / hold 1 s = clear), `2` plays the selected drum. `R` and `L` are free again.
- Undo (`Ctrl+Z`, `↶`) undoes the loop you toggled last (note loop or the current slot's mic loop).

## Behavior & Design

### Data model (phase 3, when the HIGH lane needs it)

Phase 1 only needs `LoopLane`/`LoopState` and works on the existing `patternA`/`patternB` arrays.

```csharp
public enum LoopLane { Bass, High }
public enum LoopState { Empty, ArmedRec, Recording, Playing, ArmedDub, Dubbing }

public sealed class LoopSlot              // A, B (later C, D)
{
    public SequencerStep[] Bass = new SequencerStep[16];
    public SequencerStep[] High = new SequencerStep[16];   // phase 3
    public MicLoop? Mic;                                    // phase 2
}
```

- `StepSequencer` holds `List<LoopSlot> Slots` (2 now, max 4) and `int CurrentSlot` instead of `patternA/patternB` + `SequencerPatternChoice`. Existing calls (`ExportPattern`, `ImportPattern`, `ToggleStepActive` …) map onto `Slots[i].Bass`, so phase 1 does not break the UI.
- Arrangement modes switch `CurrentSlot` (A→B = 0→1 …).
- **Presets:** `PresetVersion` goes to `4` (v2 = complete state in v0.2.0, v3 = accent/slide/octave in v0.3.0); new field `Slots` (list of `{ Bass: steps, High: steps }`, each step with active, note, gate, accent, slide, octave). Loading a v1–v3 preset maps `PatternA*` → slot A and `PatternB*` → slot B; saving writes only `Slots`. Mic audio is not part of presets.

### Loop recorder (audio thread)

- New `LoopRecorder` per note lane, owned by `MasterGrooveboxProvider`, updated inside `Read()`.
- UI → engine: `LoopCommand { Kind = Toggle | Clear | Undo, Target = BassLoop | HighLoop | MicLoop }` through the same thread-safe queue as `NoteCommand` (v0.1.1, applied at block start).
- State machine per lane (D1, D2, D5):

| State | Switch tap | At next bar start | Hold 1 s |
|---|---|---|---|
| Empty | → ArmedRec | — | — |
| ArmedRec | → Empty (cancel) | → Recording (undo snapshot; pattern kept, D124) | Clear |
| Recording | → Playing | — | Clear |
| Playing | → ArmedDub | — | Clear |
| ArmedDub | → Playing (cancel) | → Dubbing (undo snapshot) | Clear |
| Dubbing | → Playing | — | Clear |

- While Recording/Dubbing, every `NoteOn` from the queue for that lane is placed with D10–D12 and its `NoteOff` sets the gate (D11). The pattern change is visible immediately (step buttons, playback on the next pass).
- State is published as a `volatile int` per lane; the 33 ms UI timer shows it (button text/colour, blinking while armed).

### HIGH Vox lane (phase 3)

- `StepSequencer` drives lanes through a small interface `ISequencerVoice { void NoteOn(double hz); void NoteOff(); }`, implemented by `MonoBassVoice` and the new `VoxVoice`.
- `VoxVoice`: up to 3 notes (harmony) × 2 detuned saws, shared formant filter bank (3 band-pass `StateVariableFilter`s per vowel, interpolated by `VOWEL`), per-note amp envelope, vibrato LFO, breath noise, own `StereoChorus`. Output goes into the mix bus next to bass, drums and chords.
- HIGH pitch uses the same root and offsets as BASS (D12), so a line played two octaves higher is stored as +24 … +36.

### Mic loop (phase 2)

- **Input:** `WasapiCapture` (shared mode, event-driven) on the default recording device, created on the UI thread like the output. Captured audio → mono → resampled to 44.1 kHz (NAudio `WdlResampler`) → lock-free ring buffer → read by the audio thread in `Read()`.
- **MicLoop:** float buffer of the loop length (D22) + one undo copy. REC writes, DUB adds `new + old × feedback` (Q6). Playback is read at the same position, aligned to the slot's bar start.
- **Latency compensation:** recorded samples are written `offset` samples earlier, `offset = output latency + capture latency (+ MIC OFFSET)` (Q5).
- **Robustness:** microphone blocked by Windows privacy settings or no device → mic switch disabled with a status bar message; device lost → same retry approach as the output (v0.1.1), loop content kept.
- **Memory:** 4 bars at 125 BPM ≈ 7.7 s ≈ 1.4 MB per buffer; 4 slots × (loop + undo) ≈ 11 MB worst case.

### UI / Controls

- **Phase 1:** a `● LOOP` button in the sequencer group (state colours: grey empty, blinking red armed, red REC, green PLAY, orange DUB) + key `R`; `↶` undo button + `Ctrl+Z`. Footer help text mentions `R`.
- **Phase 2:** `● MIC` button + key `L`, length `1 | 2 | 4` bars, `MIC GAIN` knob with level meter, `MIC VOL`, `FEEDBACK`, `FOLLOW SLOT`, `MONITOR`, `Export WAV…`.
- **Phase 3:** `BASS | HIGH` lane switch above the step grid; Vox knob row (`VOWEL`, `ATTACK`, `RELEASE`, `VIBRATO`, `BRIGHTNESS`, `VOX VOL`) and `HARMONY` dropdown (layout follows the v0.4.0 GUI refactor).
- Slot buttons keep their current place (`Pattern A` / `Pattern B`, renamed `Slot A` / `Slot B`).

## Implementation Plan

### Phase 1 — Note loop (v0.3.1)
- [x] Tests first: quantize (D10), gate (D11), pitch incl. transposition (D12), state machine table, undo, overdub replace (D4), next-bar start (D5)
- [x] `LoopCommand` in the provider queue; `LoopRecorder` for the BASS lane, writing into the current Pattern A/B
- [x] Live priority (D13)
- [x] `● LOOP` button, `R` tap/hold, undo button + `Ctrl+Z`, state display via the UI timer
- [x] Slide from legato (D11b) on top of the v0.3.0 step fields
- [x] CHANGELOG, help text

### Phase 2 — Mic loop (v0.3.2)
- [x] `WasapiCapture` input service with resampling, ring buffer, privacy/device errors, recovery
- [x] `MicLoop` per slot: REC/DUB/PLAY/clear/undo, feedback, follow slot, latency offset
- [x] Mic controls, level meter, monitoring toggle
- [x] WAV writer (44.1 kHz, 16-bit); v0.6.0 "export the whole loop as WAV" reuses it

### Phase 3 — HIGH Vox lane (v0.5.1)
- [ ] `LoopSlot` list in `StepSequencer` (A/B, ready for A–D), old pattern API mapped onto it; arrangement switches slots
- [ ] Preset format v4 with `Slots`, loading v1–v3 presets
- [ ] `ISequencerVoice`; sequencer drives BASS and HIGH lanes
- [ ] `VoxVoice` (formant bank, vowel morph, vibrato, breath, chorus) with tests for formant frequencies per vowel and no clipping with 3 harmony voices
- [x] `HARMONY` (Q3 → D38), lane switch, Vox knobs, HIGH `LoopRecorder` (D19, D26, D39)
- [ ] Presets save HIGH lane and Vox settings

## Verification / Acceptance Criteria

- [x] Builds cleanly (`dotnet build`), tests pass (`dotnet test`, also in CI)
- **Phase 1**
  - [ ] Press `R` while stopped → sequencer starts, play a 4-note line in one bar → press `R` → it loops exactly as played, on the right steps
  - [ ] `R` again → DUB: add two notes → only those steps change
  - [ ] `Ctrl+Z` → the two added notes are gone; hold `R` 1 s → lane empty
  - [ ] Record in slot A, switch to B, record something else; chain A→B plays both
  - [ ] Transpose to 4th while recording → playback matches what you heard
  - [ ] Save preset, restart, load → loops are back (they are the patterns)
- **Phase 2**
  - [ ] Record 2 bars of voice with `L` → playback is in time with the drums (no audible drag)
  - [ ] DUB a second voice → both audible, older layer slightly quieter with feedback < 0 dB
  - [ ] Microphone blocked in Windows privacy settings → clear message, rest of the app works
  - [ ] Export WAV → file plays in another player with the right length
- **Phase 3**
  - [ ] BASS loop + HIGH Vox loop play together; Vox clearly sounds vowel-like, `VOWEL` audibly morphs A → U
  - [ ] Harmony `Triad` on the loudest preset → no harsh clipping
