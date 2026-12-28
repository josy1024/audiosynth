# Spec: WOBBLE (LFO on CUTOFF) with its Learning

- **Status:** `in-progress` (#201); josy said yes to the proposals on 2026-12-27
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** `v0.13.0`
- **Builds on:** the learning path in [learn-path.md](learn-path.md), swing and slides in [acid-core.md](acid-core.md)

## Goal
The bass filter opens and closes by itself, in time with the music. You choose how strong and how fast. The app explains it
right away with a learning of its own.

Today only the envelope moves CUTOFF, once per note. The app has slow waves (LFOs) in the chorus, the noise and VIBRATO, but
none that a player can put on the filter.

## Non-Goals
- Any control or learning in SIMPLE (D131).
- A second LFO, other targets than CUTOFF, a mod matrix. They wait until this one is fun.
- More wave shapes, a free speed in Hz, triplets.
- Changing how the 16 styles sound today.

## Grill Log (Resolved Decisions)
All from josy, 2026-12-27.

- **D129. New features come with their learning.** A feature and the part that helps to understand it are planned in one spec
  and built together, not as a later follow-up. *(First goal of the strategy, D109.)*
- **D130. Start with one LFO on CUTOFF.** Speed in time with the music: 1/4, 1/8 or 1/16, plus a strength.
  *(Why: you hear it at once, and it fits DnB and Acid.)*
- **D131. ADVANCED only.** SIMPLE gets nothing new.
- **D134. "Make it wobble" plays Downhill** (josy 2026-12-28). The other learnings keep Disco Funk (D101). *(Why: Disco Funk's
  short notes all start on the open filter, so the wobble is weak there.)* Downhill starts dark, so step 5.3 opens CUTOFF
  instead of closing it.

## Accepted proposals (by Claude, josy 2026-12-27: "Ja, so bauen")
1. **Name:** the knob is called `WOBBLE`, because you hear what it means. The tooltip names the technical word LFO, and `>_` finds both.
2. **Place:** box 1, right of AMP REL, close to CUTOFF. The LIVE ENVELOPES picture shrinks to make room (see UI).
3. **Start of the wave:** open on the beat, then closing. It goes both ways around CUTOFF, at 100 % two octaves up and down.
4. **Default:** 0 % and 1/8. Right-click on the knob = off, like DRIVE and METAL.
5. **Learning title:** "Make it wobble", three steps.
6. **Learning and SIMPLE:** the `? Help` menu in SIMPLE does not list it, and the path ends there after "Build a drop". Switching
   to SIMPLE in the middle closes the card and brings your own sound back.

## Behavior & Design
### Audio / Engine
- Two new values in the registry: `bass.wobble.amount` (0 – 100 %, default 0) and `bass.wobble.rate` (0 = 1/4, 1 = 1/8, 2 = 1/16,
  default 1), each with its preset field. Old sounds load unchanged.
- One full wave (open, closed, open) lasts 1/4, 1/8 or 1/16 note. The wave multiplies the cutoff in octaves, next to the
  envelope and the accent in `MonoBassVoice`; the existing limits of the filter stay.
- **While playing** the wave follows the position of the sequencer, so it always starts on the beat and swings with SWING.
  It does not start again with every note, so long notes and slides wobble on.
- **While stopped** it runs on at the BPM, so live keys wobble too. Play sets it back to the beat.
- Changes of strength are smoothed, no clicks. At 0 % the calculation is skipped: the golden tests stay bit-identical.
- CUTOFF switched off (right-click) means no filter, so WOBBLE does nothing then. The tooltip says so.
- It moves the bass voice only: the bass line and the live keys, not chords, HIGH or drums.

### UI / Controls
| Control | Place in box 1 (100 %) | Size |
|---|---|---|
| `WOBBLE` knob | 164, 308 | 70 × 80 |
| Speed button `1/4`, `1/8`, `1/16`, a click goes on to the next | 239, 314 | 72 × 24 |
| FLT and AMP bars from LIVE ENVELOPES, smaller | 239, 344 | 72 × 38 |

- The text "LPF … Hz" in LIVE ENVELOPES goes away; the line in the spectrum shows the same value, and it moves with the wobble.
- Bass colour like the rest of box 1. No new key.
- Knob and speed are part of undo, session, save file and shared recipes.
- A style without a wobble value sets it to 0, so nothing stays behind from the sound before. The Effect slider does not
  use it yet.

### Learning "Make it wobble"
ADVANCED only, after "Build a drop", with Downhill as its sound (D134). The card stays over box 3 and covers no control of the
steps. Texts are drafts.

| Step | Question | What to do | Explanation after trying | Controls |
|---|---|---|---|---|
| 5.1 | What happens if the filter moves by itself? | Turn WOBBLE up slowly. | Something turns CUTOFF for you: open, closed, open, closed. Synth people call this helper an LFO. | WOBBLE |
| 5.2 | What happens if it moves faster? | Turn WOBBLE up, then click the speed: 1/4, 1/8, 1/16. | 1/4 is one wave per beat, 1/16 is four. It stays in time, so it feels like a rhythm of its own. | WOBBLE, speed |
| 5.3 | What happens if you open it up? | Turn WOBBLE up, then turn CUTOFF slowly up and down again. | CUTOFF is the middle, WOBBLE swings around it. Dark and slow growls, bright and fast chirps. | WOBBLE, CUTOFF |

Every step starts at WOBBLE 0 % and 1/8, as D101 asks, so each one begins with turning the knob up. One click on the
speed counts as tried.

- **Own page:** `docs/learning/first-make-it-wobble.md`, built like the other four, with "Deeper" links to lesson 6 (filter),
  lesson 12 (Classic Acid) and lesson 15 (Downhill).
- **Lessons:** lesson 12 and lesson 15 each get one short exercise with WOBBLE.
- **The path needs learnings without a SIMPLE side.** Issue #195 needs the same, so whichever is built first adds it.

## Implementation Plan
One issue, one PR: sound, controls and learning land together (D129).
- [x] Registry, preset fields, recipe format, `MonoBassVoice`
- [x] Knob, speed button, smaller LIVE ENVELOPES, tooltips, `>_` search
- [x] Learning path without a SIMPLE side, then the three steps
- [x] Learning page, lessons 12 and 15, CHANGELOG, ROADMAP

## Verification / Acceptance Criteria
- [x] Tests green, golden tests unchanged at WOBBLE 0 %
- [x] Tests: wave length for all three speeds at 60, 125 and 200 BPM, open on beat 1 after Play, no jump at the bar line, also with SWING
- [x] Tests: saved, opened, shared and undone with the same values; a style sets it back to 0
- [x] Tests: SIMPLE never reaches the learning, also with Next and when switching views
- [x] The wobble is clearly audible with the learning sound; its bass notes may be too short for 1/4. If so, josy decides on another sound.
      *Measured with the bass alone at WOBBLE 60 %, how much the tones above 2 kHz go up and down: Disco Funk from 2 to 4 dB (weak,
      its notes are short and all start on the open filter), Downhill from 8 to 17 dB (clear). So it is Downhill now (D134)*
- [x] Loudness at WOBBLE 100 % stays close to 0 %, also with high RESONANCE
- [ ] Box 1 and the card looked at in 100 % and 150 %, dark and light; window fits 1280×752
- [ ] josy listens: Downhill and Classic Acid with all three speeds, and walks through the learning
