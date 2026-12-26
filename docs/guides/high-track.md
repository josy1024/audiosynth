# HIGH track — how to use it

The HIGH track is a second melody line above the bass. A synthetic choir voice ("Vox") sings it:
two slightly detuned saws per note, three vowel formants (A → E → I → O → U), vibrato, a little
breath and an ensemble chorus. It runs on the same clock, key and transposition as the bass, so
it always fits. Instead of Vox, HIGH can also play an **E-Piano** (section 6).

> **Learn it step by step:** [docs/learning/LearningSynth.md](../learning/LearningSynth.md), lessons
> [3 Regen auf Blechdach](../learning/LearningSynth.md#lesson-03), [4 Wald am Morgen](../learning/LearningSynth.md#lesson-04),
> [7 Weltraum Schweben](../learning/LearningSynth.md#lesson-07) and [Loop lab](../learning/LearningSynth.md#lesson-loops).
> Decisions behind it: [loop-pedal spec](../specs/loop-pedal.md) D18, D19, D25, D26, D38, D39.
> Released in v0.5.0 (voice) and v0.5.1 (track, knobs, loop), see [CHANGELOG](https://github.com/josy1024/audiosynth/blob/main/CHANGELOG.md).

Everything on this page works in the **Advanced** view.

## Contents

1. [Where the HIGH line comes from](#1-where-the-high-line-comes-from)
2. [The track switch BASS | HIGH | DRUMS](#2-the-track-switch-bass--high--drums)
3. [Editing HIGH steps](#3-editing-high-steps)
4. [Playing HIGH live on the keys](#4-playing-high-live-on-the-keys)
5. [The HIGH loop](#5-the-high-loop)
6. [The Vox knobs in box 1](#6-the-vox-knobs-in-box-1)
7. [HARMONY](#7-harmony)
8. [VOX VOL in the mixer](#8-vox-vol-in-the-mixer)
9. [Effects on HIGH: ECHO, ROOM, chorus](#9-effects-on-high-echo-room-chorus)
10. [Key, transposition and Pattern A/B](#10-key-transposition-and-pattern-ab)
11. [Saving and undo](#11-saving-and-undo)
12. [Not there yet](#12-not-there-yet)
13. [No HIGH sound? Checklist](#13-no-high-sound-checklist)

---

## 1. Where the HIGH line comes from

Six styles bring a HIGH line:

| Style | What HIGH does there | Tone |
|---|---|---|
| Wald am Morgen | short bright chirps, birds | Vox |
| Kirschblätter im Wind | slow soft blossoms | Vox |
| Weltraum Schweben | stars: short high plings with echo | Vox |
| Regen auf Blechdach | drops in a puddle | plain sine (no vowel) |
| Fahrrad-Flitzer | a bicycle bell | plain sine |
| Katzen-Jazzclub | the cat sings scat | Vox |

Every other style starts with an **empty** HIGH line. You can still fill it yourself (steps,
live playing or the HIGH loop). A style without a HIGH line ends the one that was playing, so
switching from Wald am Morgen to Classic Acid stops the birds.

## 2. The track switch BASS | HIGH | DRUMS

Above the 16 step buttons in box 2 (Sequencer) are three buttons:

| Button | The 16 steps show | The keys play | Loop 1 records |
|---|---|---|---|
| **BASS** | the bass line | the bass | the bass (note loop) |
| **HIGH** (violet) | the HIGH line | the Vox voice | the HIGH loop |
| **DRUMS** | one drum lane (KICK / SNARE / HAT / CLAP) | the bass | drums use key 3 |

With HIGH selected:

* the steps turn **violet** and show note names (e.g. `A3`, `C4`);
* box 1 changes from "1. Bass Sound" to **"1. HIGH Vox"** with the Vox knobs (section 6);
* the lane buttons NOTE / GATE / ACCENT / SLIDE / OCT stay and edit the HIGH line;
* BASS switches everything back. Nothing is lost when you switch.

## 3. Editing HIGH steps

Pick a lane, then click the steps. Each step shows its number and the value of the chosen lane.

| Lane | Left click | Right click | Mouse wheel / drag up-down |
|---|---|---|---|
| **NOTE** | step on / off | next note of the scale (minor pentatonic: root, 3, 4, 5, 7) in the same octave, wraps around | ±1 semitone (any note) |
| **GATE** | +10 % longer | 10 % shorter | ±10 % |
| **ACCENT** | loud ↔ normal (`A` and a yellow frame = loud) | the same | up = loud, down = normal |
| **OCT** | one octave up | one octave down | ± one octave |
| **SLIDE** | nothing: the Vox voice does not slide | — | — |

Details:

* **A new step takes the note of the step before it**, so a melody grows from where you are. On an
  empty line the first note is the root two octaves above the bass (`A3` when the root is A).
* **While stopped**, switching a step on plays a short taste (¼ s) of that note.
* **GATE** is how long the note sings inside its step: 10 % = a short chirp, 95 % = almost legato.
  At the ends it wraps (95 % → 10 %).
* **ACCENT** is velocity: normal 80 %, accent 100 %.
* **Hold a lane button for 1 s** to reset that lane on all 16 steps (NOTE = remove all notes);
  hold **HIGH** to empty the whole line. **↶** brings it back.
* The **OCT** lane shows the octave relative to the root (`+2` = two octaves up).
* Range: two octaves below up to four octaves above the bass root.

## 4. Playing HIGH live on the keys

With HIGH selected, your computer keys (or the ⌨ piano row layout) play the Vox voice instead
of the bass:

* **Harmony included:** if HARMONY is +3rd, +5th or Triad, each key sings that chord.
* **Last key wins:** press a second key while holding the first and the voice moves to it;
  let go and it goes back to the key you still hold.
* **E-Piano plays chords:** with SOUND on E-Piano every key you hold sounds, and the HIGH steps keep
  playing under your keys.
* **Octave** `-` / `+` work as for the bass.
* A key you started on HIGH also ends on HIGH, even if you switch to BASS while holding it.
  No hanging notes.
* The live voice uses VOX VOL, not KEYS/MIDI.
* The sequencer does not need to run for live playing. The HIGH steps only play while it runs.

## 5. The HIGH loop

With HIGH selected, the loop switch **● LOOP 1** (button next to Play, or key **1**) records the
HIGH line, exactly like the bass note loop:

| You do | What happens | Button shows |
|---|---|---|
| tap (empty loop) | armed; recording starts at the next bar. While stopped, Play starts and recording begins on step 1 | `● LOOP 1` blinking red, then `● REC` |
| play keys while REC | each note lands on the **nearest 16th step**; how long you hold = its GATE (10–95 % of a step) | `● REC` |
| tap again | recording stops, the line **plays** | `▶ PLAY` |
| tap again | **DUB** armed: from the next bar your new notes are added (a note on a used step replaces it) | `● DUB` |
| tap again | back to PLAY | `▶ PLAY` |
| hold 1 s | the HIGH line is **cleared** | `● LOOP 1` |
| ↶ or Ctrl+Z while it records | the last pass is taken back | |

Good to know:

* REC keeps recording bar after bar until you tap; later bars write over the same 16 steps.
* **REC starts from an empty line.** On a style with a HIGH line (Wald am Morgen …) the first REC
  replaces the birds. ↶ brings them back. To add to a style's line, edit its steps directly.
* Notes are stored relative to the root and without the current transposition, so the loop
  follows Root / 4th / 5th like the steps do. Very high or low notes fold by octaves into the range.
* There is **one** HIGH loop per sound, not one per Pattern A/B (slots come later, D39).
* With BASS selected, LOOP 1 is the bass loop again. The button always shows the loop of the
  selected track.

## 6. The Vox knobs in box 1

Only visible with HIGH selected. Styles set them; turning a knob is one undo step.

| Knob | Range | What you hear |
|---|---|---|
| **VOWEL** | 0–100 % | the mouth shape: 0 = A, ~25 = E, ~50 = I, ~75 = O, 100 = U. Slowly turning it while a note sings makes "aah-ooh" |
| **VIBRATO** | 0–100 % | how much the pitch wobbles (5 times a second, up to ±40 cents) |
| **BRIGHTNESS** | 0–100 % | soft and round … bright, with a little breath on top |
| **ATTACK** | 1–1000 ms | how slowly each note swells in: short = chirp, long = choir |
| **RELEASE** | 5–2000 ms | how long a note fades after its gate ends |

Double-click a knob = default (VOWEL 20 %, VIBRATO 25 %, BRIGHTNESS 40 %, ATTACK 120 ms,
RELEASE 300 ms).

On **Regen auf Blechdach** the drops use a plain sine tone: VOWEL and BRIGHTNESS do not change it,
VIBRATO, ATTACK and RELEASE do.

### SOUND: Vox or E-Piano

The two buttons under the knobs pick who plays HIGH. On the **E-Piano**:

* VIBRATO is the tremolo (the loudness swings), BRIGHTNESS the bite of the strike, RELEASE how long a
  key rings after you let go. VOWEL and ATTACK are hidden, a struck note does not need them.
* A step still holds one note; HARMONY adds the others. The HIGH loop keeps one note per step, so a
  chord you play into it is not recorded as a whole.
* It is saved with the sound. Picking a style brings that style's own HIGH sound back.

## 7. HARMONY

The button under the HARMONY label in box 1 cycles:

| Setting | Notes per key or step |
|---|---|
| **Unison** | one note |
| **+3rd** | the note plus a third above |
| **+5th** | the note plus a fifth above |
| **Triad** | root, third and fifth (1-3-5) |

The third follows the key of the style: minor styles get a minor third, major styles a major
third (D38).

## 8. VOX VOL in the mixer

The fifth knob in the mixer row (BASS, KEYS/MIDI, DRUMS, CHORDS, **VOX VOL**, MIC LOOP, BPM, MASTER):

* 0–100 %, default 50 % (the level before the knob existed);
* right-click = mute (red OFF), right-click again = the same level back;
* it sets the steps, the HIGH loop and live playing together;
* saved with the sound and the session.

## 9. Effects on HIGH: ECHO, ROOM, chorus

* **ECHO** (FX box) repeats bass, HIGH and chords in time with the tempo. Weltraum Schweben lives
  from it. Right-click ECHO = off.
* **ROOM** puts the whole mix, HIGH included, into a room. Rest the mouse on ROOM for half a
  second to open SIZE, DECAY, MIX and PRE-DLY.
* The Vox voice has its own small ensemble chorus built in; CHORUS WET does not change HIGH.
* MASTER mute (right-click MASTER) silences HIGH too.

## 10. Key, transposition and Pattern A/B

* The HIGH line is written in semitones from the bass root. Change the root or press
  **Root / 4th / 5th** and HIGH moves with the bass, so it stays in key.
* Note names on the steps include the transposition.
* Pattern A and B share the same HIGH line; a chain plays it on every bar.

## 11. Saving and undo

The HIGH line, the Vox knobs, HARMONY and VOX VOL are part of the sound:

* **💾 Save** keeps them in your own recipe; **📂 Open** brings them back;
* the session keeps them across restarts;
* **↶ / Ctrl+Z** undoes a step edit, a knob turn, a HARMONY change or a loop pass.

## 12. Not there yet

* Slots A/B/C/D with their own BASS + HIGH (loop-pedal spec, later release).
* SLIDE between HIGH notes.
* HIGH editing in the Simple view.
* Recording the HIGH loop on top of a style's line (REC starts empty; use DUB after a first pass).

## 13. No HIGH sound? Checklist

1. Is **HIGH** selected (violet)? With BASS selected the keys play the bass.
2. Does the sequencer **run**? HIGH steps only play with Play.
3. Is the HIGH line **empty**? Most styles have none: set a step or record one.
4. Is **VOX VOL** muted (red OFF) or at 0? Is **MASTER** muted?
5. Very long ATTACK (1000 ms) with a short GATE can be almost silent: turn ATTACK down.

---

Back to the lessons: [docs/learning/LearningSynth.md](../learning/LearningSynth.md) · Overview: [README](https://github.com/josy1024/audiosynth/blob/main/README.md)
