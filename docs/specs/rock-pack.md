# Spec: Rock Pack (Garage Kit, Drum DRIVE, Two Styles, LOUD)

- **Status:** `shipped`, hand-tests open; decided: D125 – D128; the details under "Proposals" apply unless josy changes them
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** `v0.13.0`
- **Builds on:** kits D21, D82 – D84 and Effect slider D113 in [sound-recipe.md](sound-recipe.md)

## Goal
Make AudioSynth sound like a 90s garage rock band: a dry kit in a small room, pushed until it crunches, with a quiet verse and a loud chorus. Everything stays synthesized.

## Non-Goals
- Loading WAV samples per drum. Never samples or note-for-note copies of existing songs.
- Crash cymbal or toms (the drum grid keeps its four rows).
- A second pattern per style for the chorus.
- An electric guitar sound.

## Grill Log (Resolved Decisions)
- **D125. Garage kit** (josy 2026-12-27). Id `garage`, name "Garage": dry kick, ringing snare, washy hats. Picture in SIMPLE: a raccoon drumming on bins. Ninth kit, after Trap.
- **D126. Drum DRIVE** (josy 2026-12-27). One knob for the whole kit, 0 – 100 %, 0 = exactly the sound as today. ADVANCED only, in the mixer row right of the Keys button, red, titled `DRUM DRIVE`.
- **D127. LOUD** (josy 2026-12-27). A press moves the Effect slider to the right end and opens the hats, from the next bar. The next press goes back to where the slider was. Works in every style; the volume stays the same. *(What it changes: see D139.)*
- **D128. Key `4` and a button in both views** (josy 2026-12-27). SIMPLE: Reset Drums and Clear All share one row, LOUD takes the free spot. ADVANCED: mixer row, right of DRUM DRIVE. The number block `4` works too.
- **D139. LOUD is a chorus lift** (josy 2026-12-30, picked by ear out of three versions; before: "LOUD ist zu distorted"). It no longer goes to the right end of the Effect slider and no longer opens every hat. Instead:
  - only the hats between the beats (steps 3, 7, 11, 15) open
  - CUTOFF × 1.4: the bass opens up
  - DRIVE of bass and drums at most 12 points above the style
  - ROOM, ECHO and drum DECAY go 40 % of the way to the right end, the rest of the effect goes all the way
  - nothing gets less than it is now, so LOUD also lifts with the slider at the right end

## Proposals (by Claude, josy may change them)
1. **Style titles:** "Vollgas" (`vollgas`) and "Garagen-Krach" (`garagen-krach`).
2. **DRUM DRIVE starts at 0 %**, right-click = off, like METAL. A style brings its own value, otherwise 0.
3. **LOUD is not saved.** Saving or closing while it is on keeps the quiet version. It ends by itself when you move the Effect slider, pick a style, open a sound or press ↶.
4. **While stopped**, LOUD switches at once.
5. **Look:** grey `LOUD` = off, amber blinking = waits for the bar, red would mean recording (D68), so on = orange.

## Behavior & Design
### Garage kit
- New `DrumKit` entry with its own filters and trims (D82), about as loud as the others at NATURAL 20 %.
- First values, measured but not yet heard by josy: kick 190 → 58 Hz, 220 ms, drive 2.2; snare tone 210 Hz with ring 0.25, 300 ms; hats closed 90 ms, open 600 ms with much noise; short clap.
- Older apps warn about the unknown kit and keep theirs (D21).

### Drum DRIVE
- Registry `drums.drive` with preset field `DrumDrive`, default 0, so old sounds load unchanged.
- `tanh` stage on the summed kit (gain 1 to 6, blended in over the first 25 %), after TUNE / DECAY and before the drum volume. Loudness is evened out, so the knob changes the character and not the level.
- 0 skips the stage: the golden tests stay bit-identical.
- The kick must still duck the bass and one drum must not swallow the others: check with kick and snare on the same step.

### Styles
Original patterns and bass lines. Drums, 16 steps (`x` hit, `o` open hat):

| | Vollgas, 143 BPM | Garagen-Krach, 130 BPM |
|---|---|---|
| Kick | `x... ..x. x.x. ....` | `x... ..x. ..x. ....` |
| Snare | `.... x... .... x...` | `.... x... .... x..x` |
| Hat | `x.x. x.x. x.x. x.x.` | `x.x. x.x. x.x. x.x.`, open with LOUD |
| Bass | driving 8ths, saw, light DRIVE | few notes, clean; heavy DRIVE with LOUD |
| Drum DRIVE | 35 % | 15 %, 70 % with LOUD |
| `effect.more` | drum DRIVE, bass DRIVE, room, longer drums | drum DRIVE, bass DRIVE, longer drums |

The recipe says so with two optional fields: `lanes.drums.drive` (0 – 1, missing = clean) and
`lanes.drums.openHat` (16 steps, missing = the normal off-beats, all 0 = closed). Older apps ignore both.

Each gets a card picture, a backdrop and a lesson ([17 and 18](../learning/LearningSynth.md#lesson-17)). Master stays capped like in the other styles.

### LOUD
- Uses `StyleEffect.LoudValues` (D113, D139): remember the values, set the lift at the bar line, set the old values on the way back. `drums.drive` joins `StyleEffect.Allowed`; every style therefore sets it back to its own value or 0.
- Open off-beat hats are an override in the drum engine while LOUD is on. The step grid is not touched.
- The default effect (own sounds without a block) works too: room, echo and longer drums.
- One LOUD press is not an undo step.
- A knob turned by hand while LOUD is on keeps its new value when LOUD ends (Claude's pick).
- LOUD is off while a learning runs. It also ends with Apply, Back and A/B of a style preview and with Reset Audio.
- The hats switch exactly on the bar line; the knobs follow about one sound buffer later.
- Why not all hats: measured, all of them open gave four to six times as much treble in Vollgas and Garagen-Krach.
- Measured in all 19 styles (D139): LOUD changes the loudness by -0.4 to +2.0 dB, no clipping.

### Keys
- `4` and number block `4` join the reserved keys in `AppSettings`. A user's own keyboard map that uses `4` for a note gets the same warning as for `1`, `2`, `3`, `5`.

## Implementation Plan
One issue and one PR per step:
- [x] 1. Garage kit with raccoon picture (#197)
- [x] 2. (#198) `drums.drive`: registry, engine, knob, save / undo, `StyleEffect.Allowed`
- [x] 3. (#204) The two styles with card, backdrop and lesson-style texts (needs 1 and 2)
- [x] 4. (#212) LOUD: engine override, bar timing, key, both buttons (needs 2)
- [x] Docs with each step: CHANGELOG, `docs/learning/keys.md`, kit count in the guides

## Verification / Acceptance Criteria
- [ ] `dotnet test -c Release -m:1` green, golden tests unchanged at drum DRIVE 0
- [x] Drum DRIVE 0 → 100 %: loudness stays within 1.5 dB for every kit at the NATURAL start value (20 %). At NATURAL 0 the Soft kit, very quiet there, gets up to about 3 dB louder
- [x] LOUD on and off returns exactly the values from before, in every shipped style
- [x] LOUD twice within one bar = nothing changed
- [x] Saved while LOUD is on: the file holds the quiet version
- [x] Window fits 1280×752, checked at 100 % and 150 %, dark and light
- [ ] josy listens: kit next to Standard and Acid, both styles with and without LOUD
