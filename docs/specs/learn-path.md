# Spec: Learning path "What happens if …?" with Help

- **Status:** `shipped` (accepted by josy 2026-12-24; stage 1: #147, stage 2: #154, stage 3: #157)
- **Idea:** josy 2026-12-20, SIMPLE phase "Understand", V3 (experiments) and the first part of V5 (missions inside the app)
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Learn it:** [docs/learning/LearningSynth.md](../learning/LearningSynth.md)
- **Target Release:** `v0.10.0`

## Goal
You click **? Help**, pick a learning, and the app asks "What happens if …?". You try exactly the
controls the step is about, hear the difference, and then read in one or two sentences why.
Everything else is faded out. A link leads to the matching lesson in the repo, in your language.

**The problem today:** the only help in the app is one long text box in ADVANCED. SIMPLE has no help
at all. LearningSynth explains nearly everything, but outside the app and mostly for ADVANCED.

**For whom:** kids with a grown-up next to them, and groovebox beginners. **Not for** people who
already know synths: they close the card or never open it.

## Non-Goals (first version)
- Steps, notes, drum patterns, HIGH, loops, mic: later learnings on the same path.
- Points, badges, quizzes, a start-up tour that opens by itself. (Saved progress and a tip at the start came with D138.)
- A second UI language in the app (cards are English, D102).
- Learning on your own sound (D101).

## Grill Log (Resolved Decisions)
All from the interview with josy, 2026-12-24.

- **D97. Three learnings, in SIMPLE and ADVANCED.** 1 "Loud and fast", 2 "Who is playing?",
  3 "Dark and bright", one to three steps each. *(Why: every difference is heard at once and all
  three work in both views. Tempo + Volume alone was the smaller choice; steps and notes come next.)*
- **D98. One "? Help" button in the top bar, same place in both views.** It replaces the grey hint
  text ("Click a style = …"), which moves into the tooltip of **Styles**. A click opens a menu: the three
  learnings, **Keys and help**, **Online help**. **F1** does the same. The "? Keys and help" button
  in the mixer goes away. *(Rejected: a different place per view; a big picture button only in SIMPLE,
  which needs the most room.)*
- **D99. The card lies on the faded area, a bright frame marks the controls.** Every step says where its
  card goes, so it moves when needed. It never covers Play or a control of the step.
  *(Rejected: a bubble next to the knob, it jumps and hides neighbours; a strip at the edge, there is
  no room at 1280×752.)*
- **D100. A fixed path with `< Back` and `Next >`.** The card asks first; once the control has moved
  clearly, the explanation appears and `Next >` lights up. `Next >` also works without trying, so nobody
  gets stuck. The path runs across the learnings; the menu can start each one directly. Faded
  controls do not react. Play / Stop, ↶ and SIMPLE / ADVANCED stay active; switching the view keeps the
  step. `✕` or **Esc** closes. *(Rejected: faded controls that still work; jumping ahead by itself.)*
- **D101. A fixed learning sound, then yours comes back.** The path plays **Disco Funk** and every step
  starts from the same values, also with `< Back`. MASTER starts at your own volume. Closing brings your
  sound back exactly, also after a crash. *(Rejected: learning on the current sound, where the
  bass may already be off; asking "keep it?" at the end.)* "Make it wobble" has its own sound since D134.
- **D102. Cards in English, links through a translation service.** The app reads the Windows display
  language and passes it on. *(josy chose English, in line with D26, over German cards.)*
- **D122. "Keys and help" opens an online page** (josy 2026-12-27, #190, replaces the text window of D98):
  [docs/learning/keys.md](../learning/keys.md) with a picture for both note layouts and tables, translated like the
  lessons (D102). Without internet there are only the tooltips. A test compares the page with the default keys.
- **D108. A fourth learning, "Build a drop", in both views** (#165, after v0.10.0). Drums away, dark to bright, then both
  together, only with controls the path already has. *(josy picked it first out of four proposals. The others need more and
  are not decided: "Thick and rough" (SUB 1, DRIVE), "Near and far" (ROOM, ECHO, CHORUS), "Funny drums" (TUNE, DECAY, NATURAL).
  All three are only possible in ADVANCED; the last two also need another place for the card.)* They came with D135.
- **D135. Three more learnings, only in ADVANCED** (josy 2026-12-27: "Ja, die drei", #195): "Thick and rough", "Near and far",
  "Funny drums", after "Make it wobble" and with Disco Funk. In SIMPLE the rules of D131 apply.
  The card (josy 2026-12-28, yes to the proposal) moves over box 1 (Bass Sound) when a step needs a knob of box 3, otherwise
  it stays over box 3. The ROOM details do not open on hover while a card is open, they would hide the knobs of the step.
- **D138. The path is visible, with progress** (josy 2026-12-30, spoken, #227). What josy asked for: the path shown in the menu,
  a tip at the start that asks whether to go through it, parts that count as done and can be ticked by hand, progress per
  user in its own file in AppData. How it is built is Claude's proposal, josy looks at it in the PR:
  - **A part is a step.** Trying it ticks it; the tick on the card and in the overview can be set and taken back by hand.
    `Next >` without trying ticks nothing. A step done in SIMPLE is done in ADVANCED too.
  - **Overview:** first entry of `? Help`, "Learning path (3 of 24 done)…". A window with all steps of the view, two columns, no
    scrolling. **Start** on a learning, or **Continue** at the first open step. In SIMPLE it counts only its own 12 steps and says
    how many learnings are in ADVANCED. The learnings in the menu show "(1 of 3)" or ✓ and also begin at their first open step.
  - **Tip at the start:** a small card under `? Help` with **Start / Continue**, **Not now** and **Don't ask again**. No dialog, it
    blocks nothing. It comes at every start until all steps of the view are done; the overview switches it on and off.
  - **File:** `%APPDATA%\AudioSynth\learning.json`, saved with every tick, the version before stays as `learning.bak`. A step is named by its
    page (`first-loud-and-fast/2`), so **pages must not be renamed** and new steps go to the end of a learning.
    *(Rejected: a field in session.json, which "Restore last session = off" and a broken session would lose.)*

## The path
Names are the ones on the screen. Texts are drafts.

| Step | Question | SIMPLE | ADVANCED | Explanation after trying |
|---|---|---|---|---|
| 1.1 | What happens if it gets faster? | Tempo | BPM | More beats per minute. Same notes, more energy. Slow feels heavy, fast feels like running. |
| 1.2 | What happens if it gets quieter? | Volume | MASTER | Everything gets quieter together. The groove stays the same, only the loudness changes. |
| 1.3 | What happens if you change both? | Tempo + Volume | BPM + MASTER | Slow and quiet calms down, fast and loud is a party. Two controls, two moods. |
| 2.1 | What happens without the music? | Music | BASS | SIMPLE: only the drums are left; you hear the beat but no tune. ADVANCED: the low end is gone, the groove feels light. |
| 2.2 | What happens without the drums? | Drums | DRUMS | The notes play on, but nothing counts for you any more. |
| 2.3 | What happens if they take turns? | Music + Drums | BASS + DRUMS + CHORDS | Switching parts off and on again builds a song: a part that comes back feels bigger. |
| 3.1 | What happens if the sound goes dark? | Sound | CUTOFF | A filter takes the high tones away, like music through a wall. |
| 3.2 | What happens if it opens up? | Sound | CUTOFF | The high tones come back. It sounds closer and sharper. |
| 3.3 | SIMPLE: What fits together? ADVANCED: What happens with more RESONANCE? | Sound + Tempo | CUTOFF + RESONANCE | SIMPLE: dark and slow is night, bright and fast is day. ADVANCED: resonance lifts the tones right at the cutoff, so the filter starts to sing. |
| 4.1 | What happens if the drums wait? | Drums | DRUMS | Something is missing, so you wait for it. When the drums return, they feel bigger. |
| 4.2 | What happens if dark slowly turns bright? | Sound | CUTOFF | It sounds like something is coming closer. Musicians call this a build-up. |
| 4.3 | Can you build a drop? | Drums + Sound | DRUMS + CUTOFF | First less, then brighter, then everything at once: that is a drop. |
| 5.1 – 5.3 | "Make it wobble" | – | WOBBLE, speed, CUTOFF | Only in ADVANCED (D131), texts in [wobble.md](wobble.md). SIMPLE ends after 4.3; switching to SIMPLE closes the learning. |
| 6.1 | What happens with a deeper tone below? | – | SUB1 MIX | A second tone plays along, one octave lower. The bass gets thicker. |
| 6.2 | What happens if the bass gets rough? | – | DRIVE | Drive pushes the sound until it starts to scratch, like a small speaker turned up too far. |
| 6.3 | What happens with both? | – | SUB1 MIX + DRIVE | Thick gives weight, rough gives bite. Together the bass sounds big and wild. |
| 7.1 | What happens in a bigger room? | – | ROOM | Sound bounces off the walls. A lot of room sounds far away, little room sounds close. |
| 7.2 | What happens if the sound comes back? | – | ECHO | Echo repeats what you heard, a bit quieter each time, like a shout in the mountains. |
| 7.3 | What happens if the bass becomes a choir? | – | CHORUS WET | A copy that wobbles a little plays along. One bass sounds like several, and wider. |
| 8.1 | What happens if the drums shrink? | – | TUNE | High drums sound small, like toys. Low drums sound big, like a giant. |
| 8.2 | What happens if every hit is short? | – | DECAY | Decay is how long a hit rings. Short is dry and funny, long is big and boomy. |
| 8.3 | What happens if a machine plays? | – | NATURAL | At 0 it is a strict machine. Turned up, the hits differ a little, as if a person plays. |

Step 2.1 differs a little: **Music** in SIMPLE is bass, chords and HIGH together (D60), **BASS** in
ADVANCED is only the bass. Question and explanation are therefore written per view (ADVANCED asks "What happens without
the bass?").

**What LearningSynth covers today**

| Learning | Covered | Missing |
|---|---|---|
| 1 | Tempo on the side in lessons 1, 2, 13; MASTER mute in lesson 0 | loudness as an exercise; SIMPLE steps |
| 2 | right-click = off in the Drum lab and lesson 0 | the exercise itself |
| 3 | lesson 6 (cutoff, names **Sound** in SIMPLE), lesson 9 (resonance) | SIMPLE steps |

Each learning therefore gets its **own short page** in `docs/learning/`: `first-loud-and-fast.md`,
`first-who-is-playing.md` and `first-dark-and-bright.md`, with SIMPLE and ADVANCED steps and "Deeper"
links to the lessons above. LearningSynth links them before lesson 0. *(Why pages and not sections: the
translated page does not reliably jump to a section, see [Checked](#checked-and-not-checked).)*
LearningSynth also still promises a kids volume cap (introduction, lesson 8),
which D43 removed: that gets corrected.

## Behavior & Design

### UI / Controls
- **Card:** title of the learning, question, what to do ("Drag Tempo to the rabbit."), later the
  explanation, `Step 1 of 3`, `< Back`, `Next >`, `✕`, and `Read more ↗`. On the very first step `< Back` is
  off; on the last one `Next >` reads `Done`.
- **Place:** SIMPLE over the 16 big steps, ADVANCED over box 3 (Drums & FX), or over box 1 when the step needs a knob of box 3 (D135).
- **Tried** means: a slider or knob moved at least 10 % of its range away from the start value of the step
  (steps with two controls: both), or a switch changed.
- **Fading (built in stage 2):** one owned, half-transparent window over the client area with holes for the
  step's controls, Play, ↶, `? Help`, SIMPLE / ADVANCED and the card, in the background colour of the view. It
  fades everything evenly and catches the clicks. No faded state is needed in every control. It follows the pattern of
  `ClickFlash.cs`, but is *not* click-through. The mouse wheel already ignores other windows
  (`PreFilterMessage`). It follows moving, minimising and the D67 scale.
  The frame is orange, so it stands out on the dark SIMPLE and on the light ADVANCED view. The card itself is a
  panel of the main window under a hole, so buttons and keyboard work as usual.
- **Keyboard while a card is open:** F1, F2, F3, Esc, Ctrl+Z and the piano keys work (they change no
  setting). Everything else that would change something is off: loops, drum REC and hits, octave, waveform, Tab.
- **↶ inside a step** puts the step's controls back to their start values.

### Sound and state
- **Same sound for everybody:** Disco Funk is applied on top of the default settings, not on top of yours, so
  a muted drum or an echo of your own sound never slips into a step.
- **A learning may name its own sound (D134).** `< Back`, `Next >` and the menu load it when it differs. The start values
  come from the new sound, MASTER stays as it was, and your own sound stays kept until you close.
- **Start:** a running style preview goes back first. While a loop, the drums, the mic or a song export
  records, the path does not start; the status bar says "Stop the recording first." KARAOKE goes off and stays off, the mic
  loop is silent during the path and comes back after it.
- **Your sound is safe:** the app keeps the session from before the path. Autosave, the crash save and
  closing the window write *that* session, never the learning sound. The path adds no ↶ steps
  and no `•` in the title bar.
- **MASTER:** starts at your value, but out of mute and at least 30 % (the D64 rule), otherwise a step
  could be silent. Your value and mute come back at the end.
- **Switches in learning 2:** switching Music or Drums back on returns to the step's volume, not to 100 %
  as in D63. That would jump in loudness in the middle of a comparison.
- **Changing the view:** SIMPLE normally switches all parts on (D64). Inside the path the step's own
  state wins: Music, bass, drums and chords are on again after the switch, and so are values the other view
  cannot turn (RESONANCE in SIMPLE). Tempo, volume and Sound stay where they are if both views use them in the step.
- **End:** your sound, and playing or stopped as before. The view stays the one you are in.

### Links and language
- One place builds every link from a page name and the Windows display language
  (`CultureInfo.CurrentUICulture`).
- **English:** straight to `https://github.com/josy1024/audiosynth/blob/main/docs/learning/<page>.md`.
- **Other languages:** the same page from GitHub Pages through Google Translate,
  `https://josy1024-github-io.translate.goog/audiosynth/learning/<page>.html?_x_tr_sl=en&_x_tr_tl=<language>&_x_tr_hl=<language>`.
  Not from github.com, which sometimes blocks Google's servers (josy 2026-12-26, #176). GitHub Pages serves `docs/` of `main`,
  so links in the lessons and guides to files outside `docs/` are full GitHub addresses.
  Chinese needs the region (`zh-CN`, `zh-TW`), all others the two-letter code.
- **Online help** in the menu opens LearningSynth the same way. Its tooltip says that the page is
  translated by Google.
- **Privacy:** nothing is sent by itself. Only a click opens the browser; Google then sees the page address and
  the language, no sound and no user data.
- **When it fails:** no browser = the address in the status bar (`OpenUrl` does that today). The cards
  work offline. The address form of Google Translate is not a documented interface, so the menu also has
  **Online help (English)** as a direct way.

### Building blocks
| Block | Job |
|---|---|
| `Core/SoundHold.cs` | exists since #149: holds the own session while another sound is on trial; every save writes the held one and undo pauses. The path calls `Hold` at the start and `Release` at the end |
| `Core/LearnPath.cs` | the list of learnings and steps: texts, controls per view, page; `LearnRun` holds the position, start values, back / next / tried. Knows no window, fully testable |
| `Core/LearnProgress.cs` | what is done, counting, the file `learning.json` (D138). Knows no window |
| `UI/LearnPathWindow.cs`, `UI/LearnTip.cs` | the overview and the tip at the start (D138) |
| `Core/HelpLinks.cs` | page + language → address |
| `UI/KeyPlayerForm.Learn.cs` | menu, start and end, connects steps to knobs and sliders |
| `UI/LearnOverlay.cs` | fading and frame |
| `UI/LearnCard.cs` | the card |

A new learning later is one more entry in `LearnPath` plus a short page.

## Implementation Plan
One issue and one PR per stage; each is usable on its own.

- [x] **Stage 1, Help and links:** `? Help` + F1 + menu (without learnings), hint text into the tooltip,
      translated links, the three short pages, volume cap text corrected.
      *Done when:* both views show the button, a German Windows opens the German page, a test
      checks that every page the app links to exists in the repo.
- [x] **Stage 2, learning 1:** overlay, card, path, safe sound, with "Loud and fast" in both views.
      *Done when:* start → try → next → close brings back the exact same sound, also after killing the app in
      the middle; faded controls do not react.
- [x] **Stage 3, learnings 2 and 3:** the other six steps, switches without the 100 % jump. Built with #157, released on josy's word 2026-12-24.
      *Done when:* josy walks the whole path once in SIMPLE and once in ADVANCED.

## Verification / Acceptance Criteria
- [ ] Tests: path order across learnings, back resets the start values, tried rule, every step has controls in both
      views, session before = session after, autosave never writes the learning sound, links for `en`, `de`,
      `zh-TW`
- [ ] App starts, fits 1280×752; overlay and card looked at in 100 % and 150 %
- [ ] No control of a step and no Play button is covered by the card, in both views
- [x] By hand: josy tried the path and the translated links, 2026-12-24
- [x] By hand: josy tried "Build a drop" (D108), 2026-12-27
- [ ] By hand: overview, ticks and tip at the start (D138), dark and light, 100 % and 150 %
- [ ] By hand: with a real child, if possible

## Accepted with the spec
josy, 2026-12-24 ("Passt, bau Etappe 1"):
- **Release:** this path becomes v0.10.0, Modulation & FX moves to a later release (v0.14.0 since 2026-12-30).
- **Claude's proposals from outside the interview:** 10 % as "tried", which keys stay active, ↶ inside a step, the volume
  exceptions (30 %, no jump to 100 %), no start while recording, step 3.3 in SIMPLE (Sound + Tempo), the extra
  "Online help (English)" entry.

## Checked and not checked
- **Checked 2026-12-24:** the translated page opens without signing in; LearningSynth came out in German, headings included.
  Disco Funk has bass, drums and E-Piano chords, 116 BPM and a cutoff of 1600 Hz in a range from 40 to 5000 Hz, so
  there is room in both directions.
- **Jump to a section:** works on github.com. On freshly opened translated pages it failed in two of three tries
  (French, Spanish), so the design uses short pages without a jump.
- **Checked in the running app, stage 2:** the three steps in both views at 100 % and 150 %, faded controls do not
  get the click, session before = session after, and the file on disk during a step holds the own sound.
- **Checked in the running app, stage 3:** the six steps in both views; 100 % and 150 %, SIMPLE sliders of learning 3
  dragged at 100 % only. The path does not start while drum REC runs.
- **Not checked:** Disco Funk by ear in these nine steps, how well the short pages read after translation.
