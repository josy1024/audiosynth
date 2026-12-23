# Idea: Jazz scene and E-Piano chords

- **Status:** `draft`
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Promoted Spec:** *(none yet)*

## Problem / Spark

josy 2026-12-20: "Statt Bass Instrument Klavier oder Szene Jazz?" Everything so far is
synth music (acid, techno, DnB, kids pads). A jazz scene would bring swing, walking bass,
seventh chords and a piano sound. The piano should **accompany with chords** (the Chords
track), and jazz comes as **both** a kids and a beginner style (josy 2026-12-20).

A real grand piano is hard without samples. An **E-Piano** (Rhodes / Wurlitzer) is easy with
FM, which the engine already has since METAL, and it is the more typical jazz sound anyway.

## What exists today (checked 2026-12-20)

| Jazz part | Today | Gap |
|---|---|---|
| Swing | `music.swingPercent` 50–75 | none |
| Walking bass | bass lane: a note on every quarter (steps 0, 4, 8, 12), soft waveform, no resonance, short pluck decay | recipe only |
| Seventh chords | Chords mode `deepSeventhPad` | sound is a saw pad that holds the whole bar; no II-V-I |
| Ride cymbal | hats can play the ride rhythm (1, 2, 2+, 3, 4, 4+) | no own ride sound |
| Brushes on the snare | kit `sanft` is softest | no brush sound |
| Piano comping | — | new chord voice and a rhythm |
| Style card picture, backdrop | drawn per style in code, `backdrop` block (D55) | new picture each |

## Rough Options / Approaches

### Step 1, easy: jazz styles from what exists (recipe + picture)
- **Katzen-Jazzclub** (kids): slow swing ~92 BPM, walking bass in the scale, `deepSeventhPad`,
  hats as ride, soft kit. Card: a cat with sunglasses at a piano. Backdrop: spotlight dots.
- **Nachtcafé** (beginner): ~118 BPM, more swing, walking bass with passing notes, quiet
  snare on 2 and 4. Card: a café window at night. Backdrop: slow smoke rings or rain on glass.
- Honest limit: it sounds *jazzy synth*, not like a jazz trio, because the chords are a pad.

### Step 2, medium: E-Piano for the Chords track
- New chord sound **E-Piano** (FM, carrier:modulator 1:1 plus a short bell partial, decay
  instead of a held pad), chosen per recipe (`voices.chords.sound: "pad" | "epiano"`) and
  in the Chords section.
- **Comping rhythm:** chords hit short on chosen steps instead of once per bar
  (`lanes.chords.steps` or a few named patterns like `charleston`, `offbeats`).
- New progression **II-V-I** (`jazzTwoFive`) next to the four modes.
- Registry first (AGENTS.md): new addresses with `PresetField:`.

### Step 3, bigger: jazz drums
- Kit **Jazz**: ride cymbal (metallic, long tail, "ding"), brush snare (soft noise swirl),
  feathered kick. Kit picture: a saxophone or a ride cymbal.

### Later
- **Lo-Fi** (vinyl crackle on the noise track, E-Piano, slow), **Bossa Nova** (straight
  rhythm, rimshot), **Boogie** (piano left-hand bass pattern).

## Open Questions (to grill)
- [x] Step 1 now, even though it sounds synthy (josy 2026-12-20: built as D56, normal 16th grid
      with a light shuffle).
- [x] Real 8th-note swing: button 1/16 | 1/8 under SWING (D89, josy 2026-12-23).
      1/8 gives the long-short 8ths (triplet feel) that jazz needs.
- [x] E-Piano also as a HIGH sound, playable on the keys (D91, josy 2026-12-23).
- [x] Comping: named patterns first (D88, josy 2026-12-23); free chord steps later.
- [ ] II-V-I with a bass that follows the chords (D90).
- [ ] In SIMPLE: does the Chords track get its own picture tab (piano) so kids can switch
      chords on and off?
- [x] Jazz kit: a new kit `jazz` with ride and brush (D83, josy 2026-12-23).
- [ ] Names and pictures for the two styles (Katzen-Jazzclub, Nachtcafé are proposals).
