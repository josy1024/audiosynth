# LearningSynth — learn sound by playing

*Draufklicken. Spielen. Verstehen, warum es groovt.*

This is a step-by-step course through AudioSynth. Every lesson starts from one of the 19 styles,
lets you **listen** first, then gives you small things to **try**, explains **why** it sounds that
way, and ends with a way to **make it yours**. The order follows the style popup: kids styles first
(lessons 1–8), then the beginner styles (9–12), then the newer fast, jazz and rock styles (13–19, two for
kids and five for beginners), then three labs.

* **Kids:** play with a grown-up nearby for the first lessons. Kids styles lock
  the scale, so no note sounds wrong. They do not limit the volume: set **MASTER** (**Volume** in Simple)
  yourself, above all with headphones.
* **Beginners:** you can start at lesson 9, but lessons 1–8 are quick and teach one idea each.
* **Nothing breaks:** ↶ (Ctrl+Z) undoes every change, **Back** leaves a style preview, and a
  double-click puts a knob back to its default. Messed up a lane or a track? Hold its button above
  the steps for a second to empty it and start again.

> Feature guides: [HIGH track](../guides/high-track.md) · Style list: [recipes/style/INDEX.md](https://github.com/josy1024/audiosynth/blob/main/recipes/style/INDEX.md) ·
> Overview: [README](https://github.com/josy1024/audiosynth/blob/main/README.md) · What changed: [CHANGELOG](https://github.com/josy1024/audiosynth/blob/main/CHANGELOG.md)

---

All keys and mouse actions: [Keys and help](keys.md).

## The learning tree

```mermaid
graph TD
    L0["0 Start: styles, play, undo"] --> L1["1 Regenbogen Hüpfen: steps, notes, octaves"]
    L1 --> L2["2 Dino Stampfen: root, rests, accent"]
    L2 --> L3["3 Regen auf Blechdach: noise, first HIGH steps"]
    L3 --> L4["4 Wald am Morgen: two voices, Vox knobs"]
    L4 --> L5["5 Kirschblätter im Wind: attack, release, room"]
    L2 --> L6["6 Unterwasser: filter, chorus, slide"]
    L5 --> L7["7 Weltraum Schweben: echo, long notes"]
    L6 --> L8["8 Feuerwerk: accents as events, METAL"]
    L7 --> L8
    L8 --> L9["9 Roboter aus Eisen: timbre, resonance, drive"]
    L9 --> L10["10 Nachtzug: drum patterns, NATURAL"]
    L10 --> L11["11 Disco Funk: swing, offbeat, chords"]
    L11 --> L12["12 Classic Acid: accent, slide, cutoff"]
    L1 --> L13["13 Fahrrad-Flitzer: fast but easy to count"]
    L4 --> L14["14 Katzen-Jazzclub: swing, walking bass, E-Piano"]
    L10 --> L15["15 Downhill: drum and bass, half-time"]
    L11 --> L16["16 Nachtcafé: seventh chords, leading note"]
    L14 --> L16
    L10 --> L17["17 Vollgas: driving eighths, drum DRIVE"]
    L17 --> L18["18 Garagen-Krach: quiet verse, loud chorus"]
    L15 --> L19["19 Rückenwind: chords change the mood"]
    L4 --> LL["Loop lab: note loop, HIGH loop, mic loop"]
    L12 --> LL
    L10 --> LD["Drum lab: grooves, kits, REC"]
    L12 --> LS["Save and share lab: your own recipe"]
```

### Concept map

| Concept | Where you learn it | Read more |
|---|---|---|
| Steps, notes, octaves | [1](#lesson-01), [2](#lesson-02) | [acid-core spec](../specs/acid-core.md) |
| Tempo and swing | [1](#lesson-01), [11](#lesson-11), [13](#lesson-13), [14](#lesson-14) | [acid-core spec](../specs/acid-core.md), [sound-recipe spec](../specs/sound-recipe.md) D89 |
| Rests and accents | [2](#lesson-02), [8](#lesson-08), [12](#lesson-12) | [acid-core spec](../specs/acid-core.md) |
| Noise as nature | [3](#lesson-03), [10](#lesson-10) | [sound-recipe spec](../specs/sound-recipe.md) D29 |
| Second voice HIGH | [3](#lesson-03), [4](#lesson-04), [7](#lesson-07), [Loop lab](#lesson-loops) | [HIGH track guide](../guides/high-track.md), [loop-pedal spec](../specs/loop-pedal.md) |
| Envelopes (attack, release) | [5](#lesson-05) | [HIGH guide §6](../guides/high-track.md#6-the-vox-knobs-in-box-1) |
| Filter (cutoff, resonance, WOBBLE) | [6](#lesson-06), [9](#lesson-09), [12](#lesson-12), [15](#lesson-15), [Make it wobble](first-make-it-wobble.md) | [acid-core spec](../specs/acid-core.md) |
| Space (ROOM, ECHO, chorus) | [5](#lesson-05), [6](#lesson-06), [7](#lesson-07), [19](#lesson-19) | [sound-recipe spec](../specs/sound-recipe.md) D35, D37 |
| Timbre (waveform, METAL, drive) | [8](#lesson-08), [9](#lesson-09), [17](#lesson-17), [18](#lesson-18) | [sound-recipe spec](../specs/sound-recipe.md) D36 |
| Drums and feel | [10](#lesson-10), [15](#lesson-15), [17](#lesson-17), [Drum lab](#lesson-drums) | [ui-cleanup spec](../specs/ui-cleanup.md) D25, D40 |
| Chords and harmony | [4](#lesson-04), [11](#lesson-11), [14](#lesson-14), [16](#lesson-16), [19](#lesson-19) | [HIGH guide §7](../guides/high-track.md#7-harmony), [sound-recipe spec](../specs/sound-recipe.md) D87, D88 |
| Loops | [Loop lab](#lesson-loops) | [loop-pedal spec](../specs/loop-pedal.md) |
| Recipes, saving, sharing | [Save and share lab](#lesson-share) | [sound-recipe spec](../specs/sound-recipe.md), [schema](https://github.com/josy1024/audiosynth/blob/main/recipes/sound-recipe.schema.json) |

---

<a id="first-steps"></a>
## First steps — what happens if …?

Four short experiments, about 3 minutes each, for Simple and Advanced:

1. [Loud and fast](first-loud-and-fast.md): tempo and volume
2. [Who is playing?](first-who-is-playing.md): music and drums on and off
3. [Dark and bright](first-dark-and-bright.md): the filter
4. [Build a drop](first-build-a-drop.md): tension, then everything at once

Four more, only for Advanced:

5. [Make it wobble](first-make-it-wobble.md): the filter moves by itself
6. [Thick and rough](first-thick-and-rough.md): a deeper tone and drive
7. [Near and far](first-near-and-far.md): room, echo and chorus
8. [Funny drums](first-funny-drums.md): tune, decay and natural

---

<a id="lesson-00"></a>
## Lesson 0 — Start: styles, play, undo

**You learn:** how to pick a sound, start and stop it, and undo anything. **Time:** 5 minutes.

1. Click **Styles** (top right). The popup "What do you want to play?" shows 19 picture cards on two
   pages.
2. **Listen in:** right-click a card, or hold it for half a second. It plays right away and the
   popup stays open. Try three cards.
3. **Click** a card: in **Simple** it plays at once, ↶ takes it back. In **Advanced** it is a
   preview first: **A/B** compares it with what you had, **Apply** keeps
   it, **Back** returns exactly to before.
4. **Play / Stop** is the big green button. It is red and says Stop while the loop plays. It starts bass, drums, HIGH and
   chords together.
5. Switch between **Simple** (big steps, Tempo, Sound, Volume) and **Advanced** (everything).
   In Simple, **◀ ▶** next to the Simple button jump to the previous / next style.
6. Change anything, then press **↶** or **Ctrl+Z**. Right-click ↶ shows a list of your last steps.
7. **Right-click MASTER** (or Volume in Simple) = silence everything; right-click again = back.

**Why:** a style is a *recipe*: tempo, notes, drums and knobs written down as a small file. Your
changes are never lost: undo keeps 100 steps.

**Next:** [Lesson 1](#lesson-01).

---

<a id="lesson-01"></a>
## Lesson 1 — Regenbogen Hüpfen: steps, notes, octaves

**Style:** Regenbogen Hüpfen · kids · 118 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/regenbogen-huepfen.json)
**You learn:** a loop is 16 steps; each step can hold a note; notes can jump an octave.

**Listen:** the bass hops between low and high, claps on the even beats, lots of air between short
notes. Every note fits: the scale has no wrong notes.

**Try:**
1. Switch to **Advanced**. In box 2 the 16 buttons are the steps; the moving light shows where the
   loop is.
2. Make sure **BASS** and the lane **NOTE** are selected. Left-click an empty step: a note appears.
   Click it again: gone.
3. Right-click a note step: the next note of the scale. Mouse wheel on it: one semitone up/down.
4. Pick the lane **OCT** and click a step: it jumps one octave up (▲). Right-click: down (▼).
5. Turn **SWING** (box 4, ACID) up: hopping becomes rocking. The button below it switches from
   shuffle (1/16) to jazz swing (1/8).
6. Turn **BPM** (mixer) up: a race.

**Why it works:** 16 steps = one bar of four beats, four steps per beat. The beat steps (1, 5, 9, 13)
feel strong; notes in between feel like hops. An octave is the same note, just higher, so octave
jumps always fit.

**Make it yours:** set your own hops on free steps (the recipe's first tip).

**Next:** [Lesson 2](#lesson-02).

---

<a id="lesson-02"></a>
## Lesson 2 — Dino Stampfen: root, rests, accent

**Style:** Dino Stampfen · kids · 82 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/dino-stampfen.json)
**You learn:** the root note, why rests matter, what an accent does.

**Listen:** deep, slow, heavy. Kick and bass stomp together; short dark notes; pauses between.

**Try:**
1. Press **Root (0st)**, **4th (+5st)**, **5th (+7st)** in box 2: the whole line moves, still
   fitting. That is transposition.
2. Octave **−** (top right, or the `-` key): even deeper. Turn **SUB1 MIX** (box 1) up for more
   rumble.
3. Lane **NOTE**: switch off two steps. Hear how the stomp gets *more* power with more air.
4. Lane **ACCENT**: click one step (`A`). The dino jumps on that step.
5. Lane **GATE**: make one note long, another very short. Long = drag, short = stomp.
6. **BPM** up: a faster dino.

**Why it works:** the root is "home"; everything else is heard relative to it. Rests make the
notes around them stand out. An accent makes a step louder and opens the filter a bit (ACCENT knob
in box 4 sets how much).

**Next:** [Lesson 3](#lesson-03), or jump to [Lesson 6](#lesson-06) for the filter.

---

<a id="lesson-03"></a>
## Lesson 3 — Regen auf Blechdach: noise and your first HIGH steps

**Style:** Regen auf Blechdach · kids · 96 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/regen-auf-blechdach.json)
**You learn:** noise can be nature; a second voice can play drops.

**Listen:** rain noise like a roof, single hats as drops, high short "plings" like drops in a
puddle, a warm bass underneath.

**Try:**
1. **NOISE** knob (FX box) up: more rain. Click the button under it: Rain → Wind → Air → Metal.
2. **CUTOFF** (box 1) down: the rain gets duller.
3. Click **HIGH** above the steps. The steps turn violet and show the drops with their note names.
4. Lane **NOTE**: click empty steps to add your own drops; right-click to change a drop's note.
5. Lane **GATE**: short drops (10–30 %) sound like plinks, long ones like a tone.
6. **VOX VOL** (mixer): drops louder or softer.
7. Click **BASS** to get back to the bass line.

**Why it works:** noise has all frequencies at once, like real rain; filtering it changes "where"
it sounds. The drops here use a plain sine tone, the purest sound there is.

**Make it yours:** "Eigene Tropfen auf der HIGH-Spur setzen" (the recipe's own tip).

**Deeper:** [HIGH track guide §2–3](../guides/high-track.md#2-the-track-switch-bass--high--drums).
**Next:** [Lesson 4](#lesson-04).

---

<a id="lesson-04"></a>
## Lesson 4 — Wald am Morgen: two voices and the Vox knobs

**Style:** Wald am Morgen · kids · 92 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/wald-morgen.json)
**You learn:** two melodies at once; a voice has a vowel; harmony.

**Listen:** short bird chirps over a calm, warm bass; quiet wind; E-Piano chords like sunlight.

**Try:**
1. Click **HIGH**. Box 1 now reads **1. HIGH Vox**.
2. Turn **VOWEL** slowly from 0 to 100: A → E → I → O → U. Another bird.
3. **VIBRATO** up: a wobbly bird. **BRIGHTNESS** up: a brighter, breathier one.
4. Click **HARMONY**: Unison → +3rd → +5th → Triad. One bird becomes a little choir.
5. Play keys on your keyboard while HIGH is selected: *you* are the bird. Press two keys one after
   the other: the voice follows the last one.
6. **NOISE** (Wind) up: leaves rustle. **CHORDS** (mixer) down and up: the sunlight.

**Why it works:** your ear follows two lines when they live in different heights (bass low, HIGH
high). Vowels are filters in your mouth; the Vox voice copies them with three formant filters.
A third and a fifth on top of a note make a chord.

**Deeper:** [HIGH guide §4 live, §6 knobs, §7 harmony](../guides/high-track.md#6-the-vox-knobs-in-box-1).
**Next:** [Lesson 5](#lesson-05).

---

<a id="lesson-05"></a>
## Lesson 5 — Kirschblätter im Wind: attack, release, room

**Style:** Kirschblätter im Wind · kids · 72 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/cherry-blossom-wind.json)
**You learn:** how a note starts and ends (envelope); room.

**Listen:** slow, soft and airy, much space between the notes; filtered noise as wind.

**Try:**
1. HIGH selected: **ATTACK** to 1 ms, then to 800 ms. Plucked vs. swelling.
2. **RELEASE** to 2000 ms: each blossom floats long after the note.
3. Back on **BASS**: box 1 shows **AMP ATK** and **AMP REL**, the same idea for the bass.
4. **ROOM** up and down. Then rest the mouse on ROOM for half a second: **SIZE**, **DECAY**, **MIX**,
   **PRE-DLY**. Big SIZE + long DECAY = a church.
5. **BPM** up (the recipe's tip): faster blossoms.

**Why it works:** every sound has a start (attack) and an end (release). Soft starts and long ends
feel calm; hard starts feel like drums. A room adds thousands of tiny reflections; pre-delay is
the gap before the first one, which makes the room feel bigger.

**Next:** [Lesson 7](#lesson-07) (echo) or [Lesson 6](#lesson-06) (filter).

---

<a id="lesson-06"></a>
## Lesson 6 — Unterwasser: filter, chorus, slide

**Style:** Unterwasser · kids · 76 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/unterwasser.json)
**You learn:** the filter makes a sound dull or bright; chorus makes it swim; slides glide.

**Listen:** everything round and far away, as heard through water; few drums like a distant heart.

**Try:**
1. **CUTOFF** (box 1, or **Sound** in Simple) slowly up: you surface. Down: you dive.
2. **CHORUS WET** (FX box) up: the bass swims.
3. Lane **SLIDE**: click two neighbouring note steps (↗). The bass glides between them.
   **SLIDE** knob (box 4) sets how long the glide takes.
4. **ENV DEPTH** (box 1) up: each note opens the filter a little ("wah").

**Why it works:** a low-pass filter takes the high frequencies away, like water or a wall does. The
chorus plays the sound twice, slightly detuned, which makes it wide and wobbly.

**Next:** [Lesson 8](#lesson-08).

---

<a id="lesson-07"></a>
## Lesson 7 — Weltraum Schweben: echo and long notes

**Style:** Weltraum Schweben · kids · 84 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/weltraum-schweben.json)
**You learn:** echo in time with the music; long notes; recording a HIGH loop.

**Listen:** slow notes, lots of echo, stars as short high plings, quiet E-Piano chords, a single heartbeat drum.

**Try:**
1. **ECHO** (FX box) up: more and louder repeats. Right-click: echo off. Right-click again: back.
2. **BPM** up: the echo stays in time, because it follows the tempo.
3. HIGH selected: turn **VOWEL** slowly while the stars play (the recipe's tip).
4. **HIGH loop:** with **HIGH** selected, press **1**: REC (the stars stay: REC records on top).
   Play a few high keys. Press **1** again: your stars play with the old ones. **↶** takes yours
   back. Only your own stars? Hold **1** for a second first.
5. Lane **GATE** on BASS: make notes long and let them ring.

**Why it works:** an echo repeats the sound after a fixed time. When that time is a fraction of a
beat (here 3/8, a dotted quarter note), the repeats land on the grid and become part of the rhythm.

**Deeper:** [HIGH guide §5 HIGH loop](../guides/high-track.md#5-the-high-loop), [§9 effects](../guides/high-track.md#9-effects-on-high-echo-room-chorus).
**Next:** [Lesson 8](#lesson-08).

---

<a id="lesson-08"></a>
## Lesson 8 — Feuerwerk: accents as events, METAL

**Style:** Feuerwerk · kids · 124 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/feuerwerk.json)
**You learn:** accents tell a story; a metallic tone.

**Listen:** bright notes rise like rockets, accents bang, metal crackle as sparks.

**Try:**
1. Lane **ACCENT**: put an accent on a high step: your own rocket (the recipe's tip).
2. **ACCENT** knob (box 4) up: every bang gets bigger.
3. **METAL** (FX box) up: each note strikes like a bell, then settles. Down to 0: plain bass.
4. **NOISE** with the type **Metal**: more sparks.
5. **BPM** down a lot: slow motion fireworks.

**Why it works:** surprise is louder than loudness: one accent among quiet notes feels like an
event. METAL uses FM: one wave wobbles the pitch of another very fast, which creates bell-like,
"inharmonic" overtones.

**Next:** [Lesson 9](#lesson-09). The kids path is done!

---

<a id="lesson-09"></a>
## Lesson 9 — Roboter aus Eisen: timbre, resonance, drive

**Style:** Roboter aus Eisen · beginner · 112 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/robot-iron.json)
**You learn:** the colour of a sound (timbre): waveform, resonance, drive, FM.

**Listen:** angular, hard and metallic, but danceable; almost no swing.

**Try:**
1. **Tab** / **Shift+Tab**: next / previous waveform (shown under "Waveform"). Each has its own colour.
2. **RESONANCE** (box 1) down: less tin. Up: a whistle at the cutoff.
3. **DRIVE** (box 4) up: more iron (soft distortion).
4. **METAL** down to 0 and back: hear what FM adds.
5. **SWING** up: the robot dances (the recipe's tip).

**Why it works:** resonance boosts the frequencies right at the cutoff, so the filter "sings".
Drive pushes the wave into saturation and adds harmonics. Waveforms differ in their overtones:
square = hollow, saw = bright and buzzy.

**Next:** [Lesson 10](#lesson-10).

---

<a id="lesson-10"></a>
## Lesson 10 — Nachtzug: drum patterns and NATURAL

**Style:** Nachtzug · beginner · 108 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/nachtzug.json)
**You learn:** rhythm from patterns; editing drums; making drums human.

**Listen:** a jazz cymbal rattles like wheels on rails, a dark steady bass, an E-Piano between the
beats, wind from the ride, a snare on every sleeper.

**Try:**
1. Click **DRUMS** above the steps, then **HAT**. Click steps: closed ● → open O → off.
2. Pick **SNARE**, move a snare to a different step. The train stumbles; move it back.
3. **NATURAL** (FX box) from 0 to 100: the drums breathe: tiny timing shifts, beats a little
   louder, quiet ghost notes in between, every hit a little different. 0 = machine.
4. **NOISE** with the type **Air**: the wind of the ride.
5. **CUTOFF** up: the train leaves the tunnel (the recipe's tip).

**Why it works:** repetition makes a groove; small differences make it feel alive. Real drummers
never hit exactly on the grid or with the same strength; NATURAL copies that, but the same way
every time.

**Deeper:** [Drum lab](#lesson-drums), [ui-cleanup spec D25, D40](../specs/ui-cleanup.md).
**Next:** [Lesson 11](#lesson-11).

---

<a id="lesson-11"></a>
## Lesson 11 — Disco Funk: swing, offbeat, chords

**Style:** Disco Funk · beginner · 116 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/disco-funk.json)
**You learn:** groove from swing and offbeats; chords under a bass.

**Listen:** octave bass, offbeat hats, claps, an E-Piano on the offbeats and chorus for the disco shine.

**Try:**
1. **SWING** from 0 to high: marching → grooving → limping. Find your sweet spot.
2. Lane **OCT**: set your own octave hops on the bass.
3. **Chords:** pick another progression in the dropdown (FX box); **CHORDS** (mixer) louder.
   Right-click the button next to the list: Offbeats → Held. Hear how the groove goes away.
4. **CHORUS WET** up: more shine.
5. **Drum Groove** dropdown: try Disco, Hip-Hop, Techno with the same bass.

**Why it works:** swing delays every second sixteenth a little, so pairs of notes go long-short.
Offbeat hats sit between the kicks and pull you forward. A chord progression gives the bass a
changing background.

**Next:** [Lesson 12](#lesson-12).

---

<a id="lesson-12"></a>
## Lesson 12 — Classic Acid: accent, slide, cutoff

**Style:** Classic Acid · beginner · 132 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/classic-acid.json)
**You learn:** the sound this groovebox is built for.

**Listen:** minor key, a saw with high resonance, accents open the filter, slides glide, drive
makes it dirty, four kicks carry everything.

**Try:**
1. **CUTOFF** slowly from closed to open while it plays. Listen for a whole minute.
2. **RESONANCE** up: more squelch.
3. Move the **ACCENT** steps (lane ACCENT): the line tells a different story.
4. Add and remove **SLIDE** steps; **SLIDE** knob for the glide time.
5. **ENV DEPTH**, **FLT DECAY** (box 1): how far and how long each note opens the filter.
6. **Pattern B** answers Pattern A: every style has its own. Click A and B in turn, then set the
   **Chain** dropdown so they take turns. What stays the same, what changes? The rhythm and the scale
   stay, the melody goes another way. That is question and answer.
7. What happens if you press **Surprise** next to Pattern B? Two to four bass steps change, Pattern A
   stays. Press it again until you like the answer, with **Chain** on. **↶** takes a
   surprise back. Compare: which steps changed, and why does it still fit? The new notes come from the
   same scale, and step 1 stays.
8. What happens if the answer starts with the same words? Press **A → B** (next to **Chain**): now both patterns are the same,
   and with **Chain** on nothing changes any more. Click **Pattern B** and change only the last two notes. Hear it? The start
   is known, the end is new. Many songs do that.
9. **ENV DEPTH** to 0, **CUTOFF** to the middle, then **WOBBLE** (box 1) up: now the beat moves the filter, not each note. Try 1/4, 1/8 and 1/16.

**Why it works:** acid = one resonant filter moving all the time: by your hand (cutoff), by each
note (envelope) and by accents. Slides tie notes so the filter keeps singing between them.

**Next:** [Lesson 15](#lesson-15), [16](#lesson-16) and [17](#lesson-17), [Loop lab](#lesson-loops), [Save and share lab](#lesson-share).

---

<a id="lesson-13"></a>
## Lesson 13 — Fahrrad-Flitzer: fast, but easy to count

**Style:** Fahrrad-Flitzer · kids · 160 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/fahrrad-flitzer.json)
**You learn:** a fast beat can feel calm when the snare counts for you.

**Listen:** boom on the 1, tak on 2 and 4, hats like spinning spokes, a short bicycle bell on top.

**Try:**
1. Clap along with the snare only: 2 and 4. You are not in a hurry, although the song is.
2. **BPM** (Tempo in SIMPLE) down to about 90: the race becomes a slow ride.
3. **DRUMS**, then **KICK**: add a kick on step 9, the 3. Now it goes uphill.
4. **HIGH**: hold the **HIGH** button for a second, the bell is gone. Set your own on the empty steps. **↶** brings the old one back.

**Why it works:** your body follows the snare, not the fastest sound. Hats every half beat give speed, the snare gives calm.

**Make it yours:** a new bell melody on HIGH; try the E-Piano sound under the knobs in box 1.

**Next:** [Lesson 14](#lesson-14), or [Lesson 15](#lesson-15) for the fast grown-up version.

---

<a id="lesson-14"></a>
## Lesson 14 — Katzen-Jazzclub: swing and a walking bass

**Style:** Katzen-Jazzclub · kids · 92 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/katzen-jazzclub.json)
**You learn:** swing is long-short; a bass can go for a walk; E-Piano chords.

**Listen:** the bass takes one step per beat, the cymbal goes ding, ding-ga-ding, a cat sings doo-bee on top.

**Try:**
1. **SWING** (box 4) to 50: everything marches. Back to about 66: it sways.
2. The small **1/16 | 1/8** button under SWING: with 1/8 every second *eighth* comes late. That is jazz swing.
3. The button next to the **Chords** list: **E-Piano** or **Pad**. Right-click it for the rhythm: Held, Charleston, Offbeats, Quarters.
4. **KIT** ◀ ▶: the same pattern with Jazz, then with Trap.

**Why it works:** three equal parts fit into each beat; the first note takes two of them, the second only one: long-short. The bass walks through the scale and shows your ear where the chord goes.

**Make it yours:** **HIGH**, **E-Piano** in box 1, and play keys along: hold three keys at once for a chord.

**Next:** [Lesson 16](#lesson-16) (the grown-up jazz club) or [Lesson 9](#lesson-09).

---

<a id="lesson-15"></a>
## Lesson 15 — Downhill: Drum and Bass

**Style:** Downhill · beginner · 174 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/downhill.json)
**You learn:** the two-step beat; half-time feeling; a rolling bass.

**Listen:** very fast hats, the kick on the 1 and just after the 3, the snare calm on 2 and 4, a deep bass that slides.

**Try:**
1. Nod your head: most people nod at half the tempo. Both are right.
2. **BPM** down to 140: suddenly it feels half as fast.
3. **DRUMS**, **KICK**: move the second kick (step 11) one step left or right. The beat stumbles.
4. **BASS**, then hold the lane button **SLIDE** for a second: all slides are gone, the bass hops. **↶**: it rolls again.
5. **CUTOFF** down: only a dark hum is left.
6. **CUTOFF** back up a little, then **WOBBLE** (box 1) up: the hum starts to talk. 1/4 rolls, 1/16 growls.

**Why it works:** the kick after the 3 leaves a hole where you expect a beat; the hole pulls you forward. Slides tie the bass notes together, so the bass flows under the fast drums.

**Make it yours:** choose the grooves **DnB Two-Step** and **DnB Rolling** in the Drum Groove list and compare.

**Next:** [Lesson 16](#lesson-16), the [Drum lab](#lesson-drums), or the bright sister of this style: [Lesson 19](#lesson-19).

---

<a id="lesson-16"></a>
## Lesson 16 — Nachtcafé: jazz chords and the leading note

**Style:** Nachtcafé · beginner · 118 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/nachtcafe.json)
**You learn:** seventh chords; chord rhythm; one note that wants to go home.

**Listen:** walking bass, ride cymbal, a soft snare on 2 and 4, an E-Piano that plays long-short.

**Try:**
1. **BASS**, lane **NOTE**: look at the last note, step 15. It sits one semitone below the first one. Turn it off: the loop closes less nicely.
2. Right-click the button next to **Chords**: Charleston → Quarters → Held. Same chords, another band.
3. Another progression in the **Chords** list.
4. **HIGH**, sound **E-Piano**, keys in the piano row (⌨ button): F Z K P together is F minor seventh, the home chord of this café. Play it between the chords of the band.

**Why it works:** a chord of four notes (root, third, fifth, seventh) sounds open, as if the story goes on. A note one semitone below the root pulls to the root: musicians call it the leading note.

**Make it yours:** record a HIGH loop with the E-Piano (key **1**) and save it as your own café.

**Deeper:** [HIGH guide §4 and §6](../guides/high-track.md#4-playing-high-live-on-the-keys), [jazz idea](../ideas/jazz.md). **Next:** [Lesson 17](#lesson-17) or the [Loop lab](#lesson-loops).

---

<a id="lesson-17"></a>
## Lesson 17 — Vollgas: a rock band that pushes

**Style:** Vollgas · beginner · 143 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/vollgas.json)
**You learn:** driving eighth notes; kicks next to the beat; what distortion does to drums.

**Listen:** the bass never stops, the drums are dry and rough, the hats are short and tight.

**Try:**
1. **BASS**: remove every second note. The band stops pushing. **↶** brings the notes back.
2. **DRUMS**, **KICK**: the kick plays on steps 1, 7, 9 and 11. Move the one on 7 to 5: now it sits on the beat, tidy and a bit boring.
3. **DRUM DRIVE** (ADVANCED, bottom right) at 0, 35, 70 and 100: the drums get rougher, but hardly louder. Right-click = off.
4. **KIT**: Garage → Standard → Garage. Same beat, another room.
5. In SIMPLE, **Effect** to the right: drums and bass distort together.

**Why it works:** eighth notes without a gap leave no time to rest, so you feel speed. DRIVE squashes the loudest peaks and lifts the quiet rest: you hear more of the ringing after each hit, and your ear takes that for "played hard".

**Make it yours:** write your own bass line, but keep all eight notes. Change only their pitch.

**Next:** [Lesson 18](#lesson-18).

---

<a id="lesson-18"></a>
## Lesson 18 — Garagen-Krach: quiet verse, loud chorus

**Style:** Garagen-Krach · beginner · 130 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/garagen-krach.json)
**You learn:** contrast; empty space; the pick-up into the next bar.

**Listen:** four bass notes per bar and a lot of air. A soft extra snare on the very last step.

**Try:**
1. Press **LOUD** (key `4`) while it plays, and again after four bars: verse and chorus. What changed? The bass gets brighter, the hi-hats ring between the beats and the drums get a little rougher. The notes stay the same.
2. **DRUMS**, **SNARE**: switch off the last step (16). The bar ends, but nothing pulls you into the next one.
3. **BASS**: fill the empty steps, then do step 1 again. The chorus surprises you less.
4. Leave **LOUD** on for a whole minute. Loud all the time is not loud any more.
5. What happens if you press **LOUD** in the middle of a bar? It waits for the next one. Your ear expects something new on beat 1, so there it feels right.
6. Pick a calm style, for example Nachtcafé, and press **LOUD**. Each style has its own idea of loud: more room, more echo, longer drums.
7. What happens if everything is loud? In SIMPLE, turn **Effect** all the way to the right: now drums and bass distort a lot. Compare it with **LOUD**: which one sounds bigger, which one only rougher?

**Why it works:** your ear compares. A chorus sounds big because the verse before it was small. The brighter bass and the ringing hats do the work, not the volume. If you open everything at once, it turns into noise and nothing stands out.

**Make it yours:** set **Effect** (SIMPLE) to the left for an even quieter verse. **LOUD** always goes back to where you left it.

**Next:** [Lesson 19](#lesson-19), [Drum lab](#lesson-drums) or [Save and share lab](#lesson-share).

---

<a id="lesson-19"></a>
## Lesson 19 — Rückenwind: chords change the mood

**Style:** Rückenwind · beginner · 174 BPM · [recipe](https://github.com/josy1024/audiosynth/blob/main/recipes/style/rueckenwind.json)
**You learn:** what chords do to a fast beat; long bass notes; near and far.

**Listen:** the drums race, but the chords change only once per bar. After four chords it starts again.

**Try:**
1. What happens without the chords? In ADVANCED, right-click **CHORDS**: off. The beat is as fast as before, but the feeling is gone. Right-click again: it opens up.
2. Count along with the four chords: sad, warm, bright, on the way home.
3. **Styles** → **Downhill**, then back. The tempo is the same, the mood is not. Which parts are different?
4. **BASS**: hold the lane button **SLIDE** for a second. The long notes fall apart into short ones. **↶** ties them together again.
5. **ROOM** and **ECHO** to 0 %: the wide space becomes a small box.
6. Build a drop: **DRUMS** off, **CUTOFF** down, then slowly up, **DRUMS** on.

**Why it works:** the tempo gives energy, the chords give the mood. Fast drums and slow chords run side by side, so it feels fast and calm at once. The bass stays on notes that fit all four chords, that is why it never sounds wrong.

**Make it yours:** write your own bass line, but start it on the root note. Then set **Chain** to A/B, so your line and Pattern B take turns.

**Next:** [Drum lab](#lesson-drums) or [Save and share lab](#lesson-share).

---

<a id="lesson-loops"></a>
## Loop lab — note loop, HIGH loop, mic loop

**You learn:** to play a part live and keep it, like a loop pedal. Start from any style.

1. **Note loop (bass):** BASS selected, press **1**: REC from the next bar (or from step 1 if
   stopped). Play keys. Press **1**: it plays. Press **1**: DUB, add more. Hold **1** for a
   second: cleared.
2. **HIGH loop:** select **HIGH**, then the same with **1**: your melody goes into the HIGH line
   over the bass. With the **piano row** (⌨ button) you have 19 keys from C to F#: A S D F G H J K L Ö Ä and
   W E T Z U O P Ü. Notes snap to the nearest step; how long you hold is the note length.
3. **Mic loop:** press **5** (needs a microphone). Sing, clap or knock for the chosen bars
   (**2 bars** dropdown). **MIC GAIN** for the level, **FEEDBACK** for how much quieter older layers get on every DUB (0 dB = no fade).
   **Export voice…** saves it. The whole song: `⬆ Export` in the top bar → Song (WAV).
4. While a loop records, **↶** takes back the last pass.

**Deeper:** [loop-pedal spec](../specs/loop-pedal.md), [HIGH guide §5](../guides/high-track.md#5-the-high-loop).

---

<a id="lesson-drums"></a>
## Drum lab — grooves, kits, live REC

1. **Drum Groove** dropdown: 6+ grooves. **💾 Save** next to it keeps your own (★ in the list).
2. **KIT ◀ Name ▶**: Standard, Boom, Acid, Soft, Metal, Jazz, 8-Bit, Trap, Garage. Same pattern, nine drum sets.
3. Drums track, pick **KICK**: key **2** plays it, key **3** = REC on/off: your hits land on the
   steps. Hold **3** (or the drum's button) for a second: that drum is
   cleared; hold **DRUMS** and all four are.
4. **KICK**, **SNARE**, **HI-HAT**, **CLAP** knobs (box 3) for the balance; **DRUMS** in the mixer
   for all of them; right-click = drums off.
5. **NATURAL** at 0, 50 and 100 with the same groove: from machine to drummer.

**Deeper:** [ui-cleanup spec D25 (open hats), D40 (accents and ghosts)](../specs/ui-cleanup.md).

---

<a id="lesson-share"></a>
## Save and share lab — your own recipe

1. **💾 Save**: your whole sound (both patterns, HIGH, drums, knobs) becomes your own recipe.
   It is never overwritten: saving a used name gives "Mein Loop 2".
2. **📂 Open → Own**: your sounds next to the built-in ones; "Empty — start fresh" for a blank one.
3. **⬆ Export**: a JSON file you can give to a friend. **⬇ Import**: take theirs (file or
   clipboard).
4. Open an exported file in a text editor: you will find your tempo, notes and an explanation, in
   the same format as the [style recipes](https://github.com/josy1024/audiosynth/tree/main/recipes/style). Change a number, import it again.
5. **↻ New recipes** in the style popup downloads new styles when you ask for it.

**Deeper:** [sound-recipe spec](../specs/sound-recipe.md), [recipe schema](https://github.com/josy1024/audiosynth/blob/main/recipes/sound-recipe.schema.json),
[how missing features fall back](../sound-recipe-fallbacks.md).

---

## I can … (checklist)

- [ ] pick, preview, apply and undo a style (0)
- [ ] set notes, octaves and rests on the steps (1, 2)
- [ ] use noise and HIGH steps (3)
- [ ] shape the Vox voice and play it live (4)
- [ ] hear attack, release and room (5)
- [ ] open and close a filter, add chorus and slides (6)
- [ ] use a tempo echo and record a HIGH loop (7)
- [ ] make accents tell a story, add METAL (8)
- [ ] change timbre with waveform, resonance and drive (9)
- [ ] edit drums and make them natural (10)
- [ ] find the groove with swing and chords (11)
- [ ] play acid: cutoff, accent, slide (12)
- [ ] count a fast beat by its snare (13)
- [ ] hear and set jazz swing, play E-Piano chords (14)
- [ ] move a kick in a drum and bass beat (15)
- [ ] hear a leading note and change the chord rhythm (16)
- [ ] push with eighth notes and rough up the drums (17)
- [ ] build a quiet verse and a loud chorus (18)
- [ ] change the mood with chords, at the same tempo (19)
- [ ] loop bass, HIGH and my voice; save and share my own recipe (labs)
