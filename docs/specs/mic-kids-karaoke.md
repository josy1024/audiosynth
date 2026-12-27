# Spec: Clear MIC states + KARAOKE

- **Status:** `shipped` *(v0.7.0, package 4 in v0.7.1; manual checks still open, see Verification)*
- **Builds on:** [loop-pedal.md](loop-pedal.md) phase 2 (D20 – D24), [ui-cleanup.md](ui-cleanup.md) D62, [app-settings.md](app-settings.md) decision 15
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** v0.7.0, one release for all packages (see "Workflow")

## Goal

1. A child sees at a glance: **am I being recorded, yes or no?** And: does my old recording stay or go?
2. **KARAOKE:** sing into the microphone, hear yourself through the speakers, with fun voice effects.

josy, 2026-12-22: the "DUB A" / MIC switch must be clearer and more child-friendly (am I overwriting, is it
recording?), plus a karaoke mode where Monitor goes to the speakers and effects apply.

## What is unclear today

| State | Button today | Problem |
|---|---|---|
| Empty | grey `● MIC A` | "A" is the pattern slot; means nothing to a child |
| ArmedRec | blinking dark red `● MIC A` | waiting for the bar looks almost like recording |
| Recording | red `● REC 1/2` | fine |
| Playing | green `▶ PLAY A` | does not say what the next click does |
| ArmedDub | blinking orange `● DUB A` | waiting, not recording yet |
| Dubbing | orange `● DUB A` | **is recording, but not red**; "DUB" sounds like overwriting |

Facts from the code that matter here:

- **DUB never overwrites.** `MicLoop.Process` mixes the new take on top (`buffer * Feedback + micIn`).
  The only way to replace a take is to hold 1 s (clear) and record again. Nothing on screen says that.
- **DUB never ends by itself.** REC stops after its 1 / 2 / 4 bars, DUB runs until the next click. A child who
  forgets it keeps recording room noise, and older layers lose 1 dB per pass.
- **Monitor is headset only on purpose** (`MasterGrooveboxProvider.MicMonitor`): the live mic never enters the main
  mix, so speakers cannot feed back. KARAOKE breaks that rule deliberately and needs its own protection.

## Non-Goals

- Lyrics, song playback, vocal removal, pitch correction, scoring.
- Saving mic audio (#55) or exporting the mix (#56).
- Echo cancellation. The feedback guard limits howling, it does not remove the speaker sound from the mic.
- Changing the note loop (`LOOP 1`) or its REC / DUB rules.

## Decisions (josy, 2026-12-22)

### Package 1: clear MIC states

- **D68: Red means recording, always and only.** REC and DUB are both solid red. Waiting for the bar is amber with
  a countdown, playing is green, empty is grey. Orange is gone from the MIC button.
- **D69: Words and pictures instead of REC / DUB / A.** English like the other SIMPLE buttons:

  | State | Colour | Big text | Small text | Picture |
  |---|---|---|---|---|
  | Empty | grey | `Sing!` | `click = record` | microphone |
  | ArmedRec, ArmedDub | amber | `Ready… 3` | `not recording yet` | microphone |
  | Recording | red | `RECORDING` | `1 / 2` | microphone + red dot |
  | Playing | green | `Playing` | `not recording` | speaker |
  | Dubbing | red | `RECORDING` | `on top` | microphone + plus |

  The countdown shows the beats left until step 1. While recording, a bar along the tile's lower edge fills up over
  the loop length and a small level dot moves with `MicPeak`, so a dead microphone is visible at once.
- **D70: "On top" and "New" are two separate buttons.** While a loop plays, the SIMPLE tile splits:
  **`+ On top`** (today's DUB) and **`New`** (record again, replaces the old take). Nobody has to know the 1 s hold;
  it stays as a shortcut for clear. `↶` brings the old take back after `New`.
- **D71: In SIMPLE, "On top" stops after one round** and plays, like REC. ADVANCED keeps the endless DUB.
- ADVANCED uses the same colours and words; the slot moves into the group title (`5. MIC LOOP · A`). Keys stay:
  `5` tap = next state, hold 1 s = clear.

### Package 2: KARAOKE

- **D72: A KARAOKE switch sends the live mic to the main output** (speakers or whatever plays the mix). It replaces
  the headset-only rule of 2026-12-19 **only while KARAOKE is on**. MONITOR stays headset-only. The two exclude each
  other: KARAOKE on switches MONITOR off, so nobody hears themselves twice.
- **D73: Safe by default.** Always off at app start and never saved. Live level = MIC VOL × 0.7. A feedback guard
  turns the live mic down when it starts to howl and says so in the status bar. MASTER mute silences it at once.
  The first click on built-in speakers shows one line: "Howling? Move the microphone away from the speaker."
- **D74: Place.** SIMPLE: a KARAOKE button with a picture, top row right; the style card gets narrower for it.
  ADVANCED: a checkbox next to `Monitor`.
- KARAOKE also works while the sequencer is stopped: singing without music is allowed. Mic loops still stop (D57).

### Package 3: voice effects

- **D75: One effect at a time, picked with a picture button:** `Normal` → `Hall` → `Echo` → `Robot` → `Monster`
  (deep) → `Mouse` (high). Default `Normal`.
- The effect sits **before** the loop recorder: what you hear is what is recorded. So every layer can have its own
  voice, for example a robot below and a mouse on top. Export WAV contains the effect.
- Built (#128): SIMPLE picture button top row left of KARAOKE (josy 2026-12-23; it first covered the
  drum kit button, the style card got narrower for it), ADVANCED button in the MIC LOOP
  box; click cycles the six voices. Runtime only, never saved, `Normal` at app start (like KARAOKE). Hall =
  `Core.Reverb` at 60, Echo = `Core.Echo` at 55 and 3/16 tempo-synced, Robot = 55 Hz ring modulator, Monster /
  Mouse = pitch shifter that jumps by whole periods of the voice, so every note stays on the octave (two fixed taps
  cancelled some, review of #131). Reported delay: Monster / Mouse 5.5 ms (middle of its range),
  the rest 0 (their dry path carries the onset; the tail / repeats are the effect, not latency).

### Package 4: effect levels and direct picking (josy, 2026-12-23, after v0.7.0, #133)

- **D76: Monster is milder.** josy: "much too deep, the effect is too strong". Full strength is now a fifth down
  (7 semitones) instead of an octave. *Depth proposed by Claude, josy agreed 2026-12-23; not yet heard with a real microphone.*
- **D77: Effect strength 1 to 5, default 5 (full).** It controls the picked voice, in KARAOKE, Monitor and the
  recording. Hall, Echo and Robot scale their amount; Monster = 2 / 3 / 4 / 5 / 7 semitones down, Mouse =
  3 / 5 / 7 / 9 / 12 up. Normal has no effect. Runtime only, like the voice. *Reading of "Effekt steuert die Stärke
  vom karaoke modus?!" by Claude (not the KARAOKE loudness, that is MIC VOL), josy agreed 2026-12-23.*
  *Since D113 (sound-recipe.md) the slider also changes the style's music, and touches the voice only while one is picked.*
- **D78: SIMPLE sliders in two rows:** Tempo | Volume, then Sound | Effect.
- **D79: Right-click opens a menu for direct selection** on the Voice button (voices, plus strength 1 to 5) and on
  the drum kit, both in SIMPLE and ADVANCED, with one shared menu (`PickMenu`). Left click still steps to the next one
  (since D118, ui-cleanup.md: left click opens the menu too).
- **D80: The ADVANCED mic tile splits too:** `+ On top` | `New` while the loop plays, like SIMPLE (D70). On top
  still runs until the next click there (D71). Key `5` stays `+ On top`.
- **D81: Knob titles sit above the ring,** they used to run into it. `Monitor` and `Follow slot` are no longer cut off.

### Package 5: clear with one click (josy, 2026-12-27)

- **D121: A visible Clear button.** josy: "add microfon clear/reset knopf (clear recorded)". Until now only holding the
  tile or key 5 for 1 s cleared the loop. SIMPLE: `Clear` with a waste bin under `+ On top` and `New`, only while the
  loop plays, inside the same tile. ADVANCED: `Clear` next to `Follow slot`, grey while there is nothing to clear.
  Grey and not red, because red means recording (D68). One click, no question: `↶` brings the take back. The hold stays.
  A clear on an empty loop keeps the older take for `↶`. *Place, name and picture are Claude's proposal, josy has not seen them yet.*

## Behavior & Design

### Audio / Engine

- **New take (D70):** add `LoopCommandKind.Replace`. From Playing it goes to `ArmedRec` **without clearing**: the
  old loop keeps playing until the bar starts, then `BeginPass(record: true)` saves it as undo. Do not build it as
  Clear + Toggle: `BeginPass` would then snapshot an empty buffer and `↶` could not bring the take back.
  Cancelling `ArmedRec` must return to Playing when content exists; today `Toggle` always goes to Empty.
- **One round (D71):** a flag on `MicLoop`, set from the UI like `RequestedBars`; at the end of the loop
  `BarStarted` sets Playing. The first bar of a DUB pass may start in the middle of the loop, so count bars since
  the pass started and stop after `bars`, not at position 0.
- **Signal path:** `micBlock` → effect → loop recorder, headset monitor and, with KARAOKE on, `micSample`.
  Add the live signal **outside** the `if (running)` block, and never feed it back into `MicLoop.Process`.
- **`Normal` is a true bypass:** with KARAOKE off and `Normal`, the output is bit-identical to today.
- **Feedback guard:** high-pass at about 120 Hz on the live path, then a level watch: loud without a break for about
  400 ms → ramp down by 12 dB within 50 ms, recover slowly. Tune the numbers by ear; the closed-loop test is the bar.
- **Delay:** 20 ms capture + 30 ms output are the floor with default settings. `PullMicBlock` allows up to
  **100 ms** of backlog (`MicRing.DropOldest(sampleRate / 10)`), which is too much for hearing yourself. Lower it
  while KARAOKE is on, without dropouts, and write the measured value into the PR. Bluetooth adds its own delay.
- **Effects:** Hall reuses `Core.Reverb`, Echo reuses `Core.Echo` (tempo-synced), Robot = ring modulator, Monster and
  Mouse = a small two-tap delay-line pitch shifter. No FFT shifter with thousands of samples of delay. Each effect
  reports its own delay, which is added to `MicLoop.LatencySamples`, otherwise the loop drags behind the beat.
- No allocation and no locks on the audio thread. Changing the effect or KARAOKE ramps for about 5 ms (no click).

### UI / Controls

- Texts, colours, countdown and progress go into `Core/LoopPanel.cs`, window-free and tested. SIMPLE and ADVANCED read
  the same function; no second state table in the form.
- `LoopPanel.Look` is shared with the note loop. Give the mic its own look, `LOOP 1` stays as it is.
- New SIMPLE rectangles go into `Core/SimplePanel.cs` next to `MicLoopBounds`; new pictures into `SimplePictures.cs`.
- Everything through `UiScaler` (D67). The window still fits 1280 × 752.
- Colour is never the only sign: every state also differs in text and picture.
- Microphone lost or blocked: KARAOKE switches itself off, the existing status message says why.

## Implementation Plan

- [x] **Package 1: clear MIC states** (D68 – D71): states, countdown, On top / New, one round in SIMPLE (#126)
- [x] **Package 2: KARAOKE** (D72 – D74): live path, guard, delay, switch in both views
- [x] **Package 3: voice effects** (D75): effect chain before the recorder, picker, latency per effect (#128)
- [ ] **Finish:** hand test by josy, README and guide, CHANGELOG, then the release

One issue, one branch and one PR per package, in this order. Package 1 can go to main without the others.

## Workflow (josy, 2026-12-22, only for this spec)

1. Claude writes the spec, josy decides, status goes to `ready`.
2. Muse builds one package per PR and logs it under `## [Unreleased]`.
3. Claude reviews every PR as a comment. Muse fixes what the review finds.
4. Green CI and no open blocking finding → **merge to main without waiting for josy**. This replaces "josy merges
   every PR" from `AGENTS.md` for these packages only. Everything else in `AGENTS.md` stays.
5. **No tag and no release in between.** One release, after all packages are on main and josy's hand test is done.

## Verification / Acceptance Criteria

### Tests (red on the old code)

- [x] Every `LoopState` has its own text and picture; `Recording` and `Dubbing` are red, no other state is
- [x] Countdown: 4 → 1 before the bar, never 0 or 5
- [x] `Replace` from Playing: old loop plays until the bar, new take replaces it, undo restores the old samples exactly
- [x] `↶` while waiting for the bar only cancels; after a cancelled `New` it changes nothing; the bars come back too
- [x] `Replace` cancelled while armed: old loop unchanged, state Playing
- [x] One round: DUB in SIMPLE stops after `bars` bars, also when it starts in bar 2; ADVANCED keeps running
- [x] KARAOKE off + `Normal`: output bit-identical to before
- [x] KARAOKE on, sequencer stopped: the mic is in the output; MASTER muted: silence
- [x] KARAOKE on: MONITOR gets nothing; after a restart KARAOKE is off
- [x] Closed loop: output fed back into the mic with 60 ms delay and gain above 1 stays bounded and gets quieter
- [x] Every effect: no NaN, bounded output, a click in the recording lands on its step (± 5 ms) after compensation

### By hand (josy, before the release)

- [ ] A child who cannot read says for each state whether it is recording
- [ ] `New` replaces, `On top` keeps both, `↶` brings the old take back
- [ ] Laptop speakers + built-in mic: KARAOKE howls at most briefly, then the guard catches it
- [ ] Wired headphones: singing along feels in time
- [ ] All six voices are fun and clearly different; the robot layer stays below the mouse layer
- [ ] 1920 × 1080 at 150 %: nothing overlaps
