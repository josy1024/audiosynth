# Spec: Liquid Style "Rückenwind"

- **Status:** `shipped` (#219, PR #220); josy said yes to all five proposals on 2026-12-28 ("Ja, so bauen")
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** `v0.13.0`
- **Builds on:** the DnB pack D49, chords D87 – D88 and the Effect slider D113 in [sound-recipe.md](sound-recipe.md), [wobble.md](wobble.md), LOUD in [rock-pack.md](rock-pack.md)

## Goal
A bright, wide drum and bass style: the speed of Downhill, but with warm chords on top, a round bass and a lot of space.
Downhill feels like racing down a trail. This one feels like flying over it. And the player finds out why: the chords
change the mood, not the tempo.

The idea came from liquid drum and bass like Maduk's "Kings & Queens". That track is only a direction for the mood. Nobody
listened to it or measured it for this spec; what is said here about liquid is general knowledge of the genre.

## Non-Goals
- Copying the melody, chords, vocals or samples of any track. No artist or track name in the app, the recipe or the lesson.
- Changing Downhill or Fahrrad-Flitzer.
- New sound code: no new chord progression, no piano, no vocals, no arrangement with intro and drop.
- A bass that follows the chords (open in [the jazz idea](../ideas/jazz.md), it would help here too).

## Grill Log (Resolved Decisions)
- **D136. A liquid style of its own** (josy 2026-12-28). It gets its own chords and bass line; Downhill stays as it is.
  *(Replaces "Not taken: Liquid" from D49. Rejected: making Downhill brighter, it would lose its dark character.)*

## Accepted proposals (by Claude, josy 2026-12-28)
1. **Name:** "Rückenwind" (`rueckenwind`), third in the row of bike names after Downhill and Fahrrad-Flitzer.
   *(Other ideas: "Himmelwärts", "Sonnenaufgang".)*
2. **Audience:** beginner, like Downhill.
3. **Chords:** the held pad with `minorPad`. This progression is already in the app (i – VI – III – VII, one chord per bar)
   and turns from sad to bright. *(Other option: E-Piano with `deepSeventhPad`, more jazzy and calm.)*
4. **Card picture:** a cyclist on a mountain ridge at sunrise, clouds below, a scarf flying forward in the wind. Own drawing.
   **Background in SIMPLE:** `wave`, slow, in peach and light blue.
5. **Learning part (D129):** lesson 19 "Rückenwind: chords change the mood", with the question "What happens without the chords?".
   No new entry in ? Help. *(Other option: a small ADVANCED learning "Dark or bright mood?" on top.)*

## Behavior & Design
The values are measured next to Downhill, and josy listened on 2026-12-29 ("Passt").

### Music
174 BPM, no swing, root E (`rootMidi` 40), natural minor, scale lock on.

Drums, 16 steps (`x` hit, `g` quiet ghost hit, `h` softer hat):

| | Steps | |
|---|---|---|
| Kick | `x... .... ..x. ....` | on 1 and the and of 3, like DnB Two-Step |
| Snare | `.... x..g .g.. x...` | 2 and 4, two ghosts at about 25 % |
| Hat | `xhxh xhxh xhxh xhxh` | 16ths, 60 % and 30 % |
| Clap | empty | |

Kit: `standard`, softer than the Acid kit of Downhill.

Bass, in semitones above the root (`-` = rest, `~` = the note before is held on by a slide):

| | Steps |
|---|---|
| Pattern A | `0 ~ ~ -  - - 0 ~  - - 7 ~  ~ - 0 -` |
| Pattern B (D133) | `0 ~ ~ -  - - 7 ~  - - 5 ~  ~ ~ 7 -`, the 5 slides up into the last note |

One step lasts one 16th at most, so long notes are several steps with the same pitch, tied by slides. The chords move every bar
and the bass does not, so it uses only notes that fit all four chords: root, fourth and fifth. *(The draft had a 3 in Pattern B;
it rubs against the fourth chord.)*

### Sound
| Part | Value | Compared to Downhill |
|---|---|---|
| Bass | triangle, CUTOFF 900 Hz, RESONANCE 5 %, sub 30 %, no DRIVE | saw, 300 Hz, 15 %, 45 % |
| WOBBLE | 15 %, 1/4 | none |
| Chords | pad, held, -7 dB | off |
| ROOM | 30 %, size 70 % | 12 %, 45 % |
| ECHO | 33 % (recipe: mix 0.15), 3/16 | off |
| CHORUS WET | 25 % | off |
| Mixer | bass -6 dB, drums -6 dB, master -8 dB | bass -9 dB |

The draft had 500 Hz and -9 dB: there the bass was about 8 dB quieter than in Downhill. Now the whole style is about as loud as
Downhill (-20.7 and -21.3 LUFS), with peaks at -7 dB. The triangle has few high tones, so the WOBBLE of 15 % stays subtle.

### Effect slider (D113)
- **Left, dry and close:** ROOM 5 %, ECHO 0 %, DECAY 60 %.
- **Right, wide and far:** ROOM 55 %, size 90 %, ECHO 65 %, DECAY 140 %, more ENV DEPTH.
- LOUD (D139) opens the bass and the hats between the beats, so it works here without extra code.

### Lesson 19
Same form as the other lessons, simple English. Draft of the exercises:
1. Right-click **CHORDS**: off. The beat is as fast as before, but the feeling is gone. Right-click again: it opens up.
2. Listen to four bars and count the chords: sad, warm, bright, on the way home.
3. **Styles** → **Downhill**, then back: same tempo, other mood. Which parts are different?
4. **ROOM** and **ECHO** to 0 %: the big space becomes a small box.
5. Build a drop: **DRUMS** off, **CUTOFF** down, slowly up, **DRUMS** on.

**Why it works:** tempo gives energy, chords give the mood. The fast drums and the slow chords run side by side, so it feels
fast and calm at once.

## Implementation Plan
One issue, one PR: style, picture and lesson land together (D129).
- [x] Recipe `recipes/style/rueckenwind.json` with `explanation`, `effect`, `bassB` and `backdrop`; entry in `INDEX.md`
- [x] Card picture
- [x] Lesson 19, links from lesson 15 and the concept map, "19 styles" and "19 lessons" in the docs, CHANGELOG, ROADMAP

## Verification / Acceptance Criteria
- [x] Tests green, all style tests cover the new recipe too; the other 18 styles sound the same
- [x] Loudness close to Downhill and no clipping, also with the Effect slider at the right end
- [x] The same with LOUD (D139): about 1 dB louder, peaks at -7 dB
- [x] Bass notes against all four chords, Pattern A and B: a test finds no note that rubs
- [x] Coming from any other style nothing stays behind, and leaving Rückenwind sets WOBBLE, ECHO and chords back
- [x] Card and background looked at in dark and light, 100 % and 150 %
- [x] josy listened (2026-12-29, "Passt")
