# Spec: Acid Core (Accent, Slide, Swing, Drive)

- **Status:** `shipped` *(v0.3.0; Q2 built as the proposal; listening checks still open, see Verification)*
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Learn it:** [docs/learning/LearningSynth.md](../learning/LearningSynth.md) lessons [1](../learning/LearningSynth.md#lesson-01), [2](../learning/LearningSynth.md#lesson-02), [6](../learning/LearningSynth.md#lesson-06), [9](../learning/LearningSynth.md#lesson-09), [12](../learning/LearningSynth.md#lesson-12)
- **Target Release:** `v0.3.0` (tracked in [CHANGELOG.md](../../CHANGELOG.md)); the note loop follows in `v0.3.1` ([loop-pedal.md](loop-pedal.md), phase 1)

## Goal

Make the bass line sound like acid: steps that **accent** (louder, brighter, "squelch" building up on runs), steps that **slide** into the next note without retriggering, per-step **octave** jumps and **gate** length, **swing**, and a **drive** before the filter. Everything editable on the 16 step buttons and saved in presets.

## Current State

| # | Area | Today |
|---|---|---|
| 1 | `SequencerStep` | `Active`, `NoteOffset`, `GateLength` (gate exists but has no UI; preset v2 saves it) |
| 2 | Step buttons | left-click = on/off, right-click = cycle note (`CycleStepNote`) |
| 3 | Voice | `MonoBassVoice.NoteOn(freq, velocity)` always retriggers both envelopes; no glide |
| 4 | Timing | straight 16ths, step length from BPM (`RecalculateStepLength`) |
| 5 | BPM | trackbar 70–175 |
| 6 | Saturation | only the mix-bus `tanh` limiter (v0.1.1) |

## Non-Goals

- MIDI input / velocity → accent (moved to Later with the MIDI spec).
- Pattern lengths other than 16 steps, pattern banks (Later).
- A full 303 circuit model; this is "sounds right", not "measures right".
- Per-step accent/slide for drums (drum velocity/probability is v0.6.0).

## Decisions

### Per-step data

- **D1:** `SequencerStep` gets `Accent` (bool), `Slide` (bool) and `Octave` (−1, 0, +1). Played pitch = root + transposition + `NoteOffset` + 12 × `Octave`.
- **D2:** `GateLength` stays 0.1–0.95 of a step and finally gets a UI.

### Step editing

- **D3 — Step-edit lane switch** *(your answer)* above the step grid: `NOTE | GATE | ACCENT | SLIDE | OCT`, like the drum lanes. The 16 buttons edit the selected attribute:

| Lane | Left-click | Right-click | Button shows |
|---|---|---|---|
| NOTE | step on/off | next note (as today) | note name |
| GATE | longer (+0.1, wraps at 0.95 → 0.1) | shorter | bar height |
| ACCENT | toggle accent | — | "A" / bright border |
| SLIDE | toggle slide | — | "↗" / link to the next step |
| OCT | up (−1 → 0 → +1) | down | "▲" / "▼" |

  The NOTE lane is the default, so nothing changes for people who don't open the other lanes. Accent, slide and octave are always visible as small marks on the step buttons, whatever lane is selected.

### Accent

- **D4 — Accent in the voice:** an accented step plays with **amp +6 dB** (relative, still through the mix-bus limiter), **extra filter envelope** (`ACCENT` knob, 0–100 %, default 50 %) and a **shorter filter decay** (about 60 % of the knob value), like a 303.
- **D5 — Accent sweep:** consecutive accents stack: each accent adds to a slowly falling "sweep" value that lifts the cutoff, so runs of accents get brighter and squelchier. The sweep falls back over about 0.3 s without accents.
- **D6 — Velocity path:** accent is passed as `NoteOn(freq, velocity: 1.0 or accentLevel)` so the MIDI input (Later) can map velocity onto the same path.

### Slide

- **D7 — Slide = legato glide:** if step N has `Slide` and step N+1 is active, step N's gate is held to the end of the step (tie), and step N+1 **glides** its pitch from N to N+1 **without retriggering** the envelopes.
- **D8 — Glide time:** `SLIDE` knob, 10–200 ms, default 60 ms; exponential (constant time per glide, any interval). A slide into a rest just holds the note for the full step.
- **D9:** live playing on the computer keyboard gets the same glide when keys overlap (legato), so the keyboard and the loop recorder (v0.3.1) behave alike.

### Swing

- **D10:** `SWING` knob 50–75 % (50 = straight). Every second 16th is delayed: with swing `s`, the pair length stays 2 steps, the off-step starts at `2 × s` of a step. Drums **and chords** follow the same clock *(your answer)*.
- **D11 (assumed):** swing is part of the preset (it's part of the groove), not an app setting.

### BPM knob and drive

- **D12:** the BPM trackbar becomes a rotary `BPM` knob, **60–200 BPM** *(your answer)*, Shift/Ctrl fine tuning like the other knobs, double-click = 125.
- **D13:** `DRIVE` knob 0–100 % before the filter: gain 1 → 8 into `tanh`, with level compensation so turning it up changes the color more than the loudness. Default 0 (bypass = 0).

### Layout

- **D17 — Fourth column** *(your answer: extend in width)*: the window gets wider and a **new 4th knob column "ACID"** on the right holds `ACCENT`, `SLIDE`, `DRIVE`, `SWING` and `BPM`. The existing columns stay where they are, so nothing moves before the v0.4.0 GUI refactor. The step-edit lane switch sits above the step grid. Check that the wider window still fits a 1366 px screen at 100 % scaling (and 1920 px at 150 %).

### Presets

- **D14:** preset **v3**: `PatternAAccents`, `PatternASlides`, `PatternAOctaves` (same for B), `Swing`, `Drive`, `AccentAmount`, `SlideTimeMs`, `Bpm` range 60–200. v1/v2 presets load with no accents, no slides, octave 0, swing 50, drive 0. `PresetManager.Sanitize` clamps the new fields.
- **D15 (assumed):** factory preset "Classic 303 Acid" gets a real acid line (accents on 1/5/11, slides into 4/12, octave jump on 7) to show the feature.

### Loop (v0.3.1)

- **D16:** the note loop records into these fields: overlapping keys → `Slide` on the previous step; octave stays 0 (pitch in `NoteOffset`); accent not recorded (no velocity). See [loop-pedal.md](loop-pedal.md) D11b.

## Open Questions (answer before `ready`)

1. ~~Step editing~~ → **lane switch** (D3).
2. ~~Accent strength~~ → **built as the proposal** (fixed +6 dB, `ACCENT` sets the filter part; bypass = accents off). Change if it sounds wrong.
3. ~~Swing on chords~~ → **yes** (D10).
4. ~~BPM range~~ → **60–200** (D12).
5. ~~Knob placement~~ → **wider window, 4th column** (D17).

## Behavior & Design

- `StepSequencer` computes each step's start sample with swing (`stepStart = pairStart + (isOffStep ? 2 × swing × stepLength : 0)`), and its gate end with tie for slides.
- Slide: the sequencer calls `bassVoice.GlideTo(freq)` instead of `NoteOn` when the previous step slides into this one; `MonoBassVoice` gets a glide target and an exponential pitch smoother per sample.
- Accent: `MonoBassVoice.NoteOn(freq, velocity)` scales amp and adds `accentAmount × (1 + sweep)` to the filter envelope depth; `sweep += 0.5` per accent, `sweep *= exp(−dt / 0.3 s)`.
- Drive: `x = tanh(gain × osc) / tanh(gain)` before the `StateVariableFilter`.
- All new knobs follow the v0.1.1 rule: right-click bypass only where "off" makes sense (`ACCENT`, `DRIVE`, `SWING` → off = 0 / 50 %; `SLIDE` and `BPM` have no bypass).

## Implementation Notes

- Glide is linear in pitch (exponential in Hz) over exactly the `SLIDE` time, so every interval takes the same time.
- Accent extra filter envelope: up to 2 octaves × `ACCENT` × (1 + sweep); sweep +0.5 per accent, max 2, falls with 0.3 s.
- Drive: `tanh(g·x)/tanh(g)` with g = 1…8, plus `1/(1 + 0.5·drive)` so the level stays within ±3 dB.
- GATE lane steps by ±0.1 from the current value (0.65 → 0.75 → 0.85 → 0.95 → 0.1).
- Bypassing `ACCENT` turns accents off completely (amp and filter).

## Implementation Plan

- [x] Tests first: swing timing (step starts at 50 / 66 / 75 %), slide = no envelope retrigger + pitch reaches target in the glide time, accent louder and brighter, accent sweep grows on runs, octave pitch, preset v3 round trip and v2 load
- [x] `SequencerStep` fields, sequencer swing + tie + glide calls
- [x] `MonoBassVoice`: glide, accent velocity path + sweep, drive stage
- [x] Step-edit lane switch and step marks
- [x] Wider window + 4th column "ACID" with `ACCENT`, `SLIDE`, `DRIVE`, `SWING`, `BPM` (replaces the trackbar)
- [x] Preset v3 + Sanitize, appsettings `DefaultPreset` + editor descriptor fields
- [x] Factory preset acid line, CHANGELOG, help text

## Verification

- [x] Builds, all tests pass (also in CI)
- [ ] An accented run (4 accents in a row) gets audibly brighter toward the end
- [ ] A slide between two notes an octave apart glides smoothly, no click, no envelope restart
- [ ] Swing 66 % sounds like a shuffle; drums, bass and chords stay together
- [ ] Drive at 100 % sounds dirtier, not much louder
- [ ] Old presets load and sound the same as before
