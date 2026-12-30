# Spec: One Save System, One Undo, Drum Grooves, English UI

- **Status:** `in-progress` (D44 – D60 shipped in `v0.6.0`, D114 – D118 in `v0.11.0`, D119, D120, D123 in `v0.12.0`)
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md) (v0.4.x GUI items, v0.6.0 SIMPLE)
- **Learn it:** [docs/learning/LearningSynth.md](../learning/LearningSynth.md) lessons [0](../learning/LearningSynth.md#lesson-00), [10](../learning/LearningSynth.md#lesson-10), [Drum lab](../learning/LearningSynth.md#lesson-drums), [Save and share lab](../learning/LearningSynth.md#lesson-share)
- **Decided:** josy, 2026-12-19, in chat with Claude (guided decisions)
- **Issues:** save/open, undo, drum grooves, UI polish (one PR each, linked below when opened)

## Goal
One way to save and open a sound, one undo for every change, more drum grooves you can
also save, and a consistent English UI that shows what is off and what happened.

## Non-Goals
- Undo history across restarts (autosave restores the state, not the history).
- Redo of a mic loop pass (the audio is not kept twice).
- Switchable UI language (English now, texts in one place so another language can follow).

## Decisions

- **D22. One save system in the top bar.** The top bar reads
  `🎵 Styles · 💾 Save · 📂 Open · ⬇ Import · ⬆ Export · ↶ ↷`. Everything you save is an
  **own recipe** (D11/D20: never overwrites, `<id>-2`). The bottom preset row
  (Preset ▾, Save JSON…, Load JSON…, Save State, Restore State) goes away: autosave
  (app-settings 17) replaces Save/Restore State. ⬆ Export writes the current sound as a recipe
  JSON file anywhere, to share it. **An own recipe keeps the complete sound** (josy: "recipe +
  full state block"): it gets an optional `state` section with the full preset data (Pattern B,
  waveform, subs, envelopes, chords, chorus, chain, per-step octaves). Opening it restores
  everything exactly; explanation, preview A/B and undo stay. Shipped styles stay plain recipes,
  own recipes without `state` keep working. Start empty (*✎ Eigenes*) moves into 📂 Open as the
  first built-in entry.
- **D23. 📂 Open lists everything.** A popup with **Built-in** (today's factory presets) and
  **Own** (every recipe in `%APPDATA%\AudioSynth\own`). ⬇ Import (a JSON from anywhere, also an
  old preset JSON) copies it into the own folder, so it stays in the list. An **Open folder**
  button shows the folder in Explorer.
- **D24. One undo.** Every change is one step of the **whole state**: knob (one drag = one
  step), step button, drum hit, style apply, loop pass, Open/Import, clear. ↶ ↷ in the top bar,
  `Ctrl+Z` / `Ctrl+Y`, 100 steps, this session only. The old *↶ Style* list becomes the history
  list shown by right-clicking ↶ (jump back to any of the last steps). A **mic loop pass** is a
  step that ↶ takes back like before; ↷ cannot bring the audio back.
- **D25. Drum grooves.** About six more built-in grooves (Disco, Hip-Hop, Reggaeton, Techno,
  Rock, Shuffle). The open hi-hat is chosen **per step** (an open-hat lane) instead of always on
  steps 3/7/11/15. **Save groove** next to *Drum Groove* stores only the 4×16 grid (plus open
  hats) under a name in `%APPDATA%\AudioSynth\grooves`; own grooves appear in the Drum Groove list.
  - *Built in #47, proposed by Claude, josy to confirm in the PR:* on the HAT lane a click on a
    step goes off → closed ● → open O → off (right-click still plays the drum). Old grooves and
    presets keep their open hats on 3/7/11/15, so they sound as before. Own grooves show as
    `★ Name` below the built-ins; 💾 Save sits right of the Drum Groove list. Groove files are
    readable text lanes (`"hat": "x.o.x.o."`, o = open); a used name becomes `Name 2`.
- **D26. English UI.** All app texts (buttons, labels, status bar, dialogs, the crash message
  box) are English and live in one place. Style and recipe texts stay German: they are content.
- **D27. UI polish.** Click the status bar (or `F3`) for the last 30 messages with time.
  Readable units (`2 ms`, `1.4 kHz`, `0.36 s`). A bypassed knob is dimmed with an **OFF** dot and
  **can still be turned**: the value changes and applies when it is switched back on. The title
  bar shows the current sound, e.g. `AudioSynth — Mein Loop 2 •` (• = changed since saved or
  opened).
  - *Built in #48:* texts in `Core/UiText.cs`; kit names Sanft → Soft, Metall → Metal (ids stay).
    The title name comes from Open, Apply (style), Save and Export; Empty clears it.
- **D28. Natural drums** (josy 2026-12-19). Part of Phase 2 (sound enablers), not a phase of its
  own. One **"Natural"** amount knob: 0 = today's sound, so every kit including "standard" keeps
  its D21 sound and the golden tests stay; more = velocity and ghosts, per-hit variation, Feel
  (humanize), click-free re-trigger, real filters, 808 hat, snare/kick/clap detail, stereo + room,
  drum bus + sidechain. The list with numbers is in ROADMAP.md.
- **D40. Natural accents and ghosts are automatic** (josy 2026-12-20, part of D28). No new clicks:
  more Natural adds accents on the downbeats and quiet ghost snares/hats between the hits,
  deterministic per step. Natural 0 stays today's sound.
- **D41. "Chords:" label and violet HIGH** (josy 2026-12-20, confirmed after v0.5.1). The FX box
  label reads **Chords:** (was "Chord progression:") so the ECHO / METAL row fits. The HIGH track
  button, its steps and the Vox knobs use the FX violet (`UiColors.High`), no own colour.
- **D30. One Play/Stop** (josy 2026-12-20). START SEQUENCER becomes a plain **Play / Stop** for
  everything that runs on the clock: bass, drums, HIGH and chords. Drums no longer free-run while
  stopped, so bass and drums always share step 1. The step lights run only while playing. Muting
  stays in the mixer (right-click BASS, DRUMS, CHORDS).
- **D31. Metronome** (josy 2026-12-20). An optional click on the four beats, accent on "1", with an
  on/off switch (off by default). Where the switch sits, its sound, its key and whether it also
  counts in before a loop recording: to decide before building.
- **D32. Placement stays** (josy 2026-12-20). Bass and drum steps stay behind the track switch in
  box 2 (`BASS | HIGH | DRUMS`, D19); no stacked always-visible lanes for now.
- **D33. Listen in from the style popup** (josy 2026-12-20). In "Was willst du spielen?" a
  **right-click** or a **long left-click (0.5 s)** on a style card previews that style **and starts
  playback right away**; the popup stays open, so the next card can be heard too. A normal click
  keeps today's behaviour (popup closes, preview card with Apply / Back).
- **D34. ◀ ▶ styles in SIMPLE** (josy 2026-12-20). In SIMPLE mode two buttons ◀ ▶ sit in the top
  bar right of SIMPLE / ADVANCED. They **apply** the previous / next style directly (no preview
  step, ↶ undoes it), in the order of the style popup.

### SIMPLE: understand why it grooves (V1 + V2, josy 2026-12-20)
Goal: a 4-year-old sees what plays, where the beat is and which style is on. Pictures carry the
meaning; words stay short and English (D26).
- **D44. Track pictures above the SIMPLE grid** (josy 2026-12-20). A row of big picture buttons
  picks what the 16 big steps edit: **whale = Bass, big drum = Kick, small drum = Snare,
  bell = Hat, hands = Clap**, each with its English word underneath. The grid takes the picked
  track's colour. The four beats are marked **1 · 2 · 3 · 4**, steps 1, 5, 9, 13 stand out.
  Clicking a step that turns on plays that sound once (listen while you click).
- **D45. One SIMPLE / ADVANCED button** (josy 2026-12-20). One button switches between the two
  views and says where it goes; **F2** switches too.
- **D46. Drawn colour pictures, kits kids know** (josy 2026-12-20). Track, kit and slider pictures
  are drawn in colour like the style cards (emoji glyphs show only black and white in WinForms).
  Kit pictures: **Standard = drum, Boom = elephant, Acid = lemon, Soft = teddy, Metal = robot**;
  the kit name stays small under the picture.
- **D47. Pictures at the slider ends** (josy 2026-12-20). Tempo **snail ↔ rabbit**, Sound
  **moon ↔ sun**, Volume **small ↔ big speaker**.
- **D48. Style card in SIMPLE** (josy 2026-12-20). Next to Play and Kit: the style's drawn
  picture, its title and the recipe's one-line summary. Click = open the style popup.

### SIMPLE: playfulness (V4, grilled with josy 2026-12-20)
Plan and josy's background list: [docs/ideas/simple-playfulness.md](../ideas/simple-playfulness.md).
Built in **one PR** (josy).
- **D50. Bouncing steps** (josy 2026-12-20). A step that is playing lights up (bright border,
  brighter fill) and fades back over about 150 ms. Glow only, the step does not change size.
- **D51. 🎲 Surprise** (josy 2026-12-20). A drawn dice with the word **Surprise**, right of the
  track pictures (D44). One click varies the **whole groove**: bass and all four drums, not HIGH
  (SIMPLE has no HIGH track to see it). The base is always the **current style's original
  pattern**, so clicks never drift away (no style: the current pattern). Per click: bass 2–4
  steps (a note from the scale, or on / off), each drum 1–3 steps. Kept: kick on 1 and snare /
  clap on 2 and 4 when the style has them. One click = one ↶ step.
- **D137. Copy a pattern** (josy 2026-12-29: "add copy pattern buttons a => b, a <= b", #225). Two buttons right of **Chain**
  in box 2: **A → B** and **A ← B**. They copy the bass line with all step settings; HIGH and the drums belong to both patterns
  and stay. The selected pattern stays selected, one ↶ takes it back, no question before. ADVANCED only, no key.
- **D132. Surprise in ADVANCED** (josy 2026-12-27). The same dice sits next to Pattern A / B in box 2.
  There it changes **only the selected pattern**: 2–4 bass steps. The other pattern, HIGH and the drums
  (one set for A and B) stay. The base is the selected pattern itself, so clicks do not drift; a change
  by hand, a style or ↶ is the new base. Surprise in SIMPLE stays as in D51.
- **D133. Every style brings its own Pattern B** (josy 2026-12-28: "Yes, write them", #210). Recipe:
  `lanes.bassB`, a step lane like `lanes.bass`, optional. The style's line goes to A, the answer to B, in the
  same scale and with the same rhythm. Always these places, not "the selected pattern": a chain switches A
  and B while you listen. The selected pattern stays selected, because the mic loop has one slot per
  pattern; on B you hear the answer. Without `bassB` the line plays in both, so nothing from the last style
  stays behind. Back and ↶ restore both. Surprise in SIMPLE on B starts from the answer.
  *Fixed places, unchanged selection and the 18 lines are Claude's pick, measured, not yet heard by josy.*
- **D52. Background per style, SIMPLE only** (josy 2026-12-20). Drawn in the SIMPLE panel
  itself; the steps stay normal buttons on top, so the background shows in the gaps and margins.
  Subtle: low contrast, at most 40 particles, about 30 frames per second; paused while SIMPLE is
  hidden or the window is minimised. Not in ADVANCED.
- **D53. Optional `"backdrop"` block in the recipe JSON** (josy 2026-12-20: "nicht jeder Style
  braucht Backgrounds"). Schema change, all fields optional:
  `kind` (bubbles | lines | circles | dots | stars | wave | bands), `colors` (1–3), `count`
  (≤ 40), `direction` (degrees, 270 = up), `speed` (0–1), `size` (0–1), `reactsTo`
  (none | kick | beat | bpm | filter). A style without the block looks as today; unknown values
  give a load warning and no background, never an error. First three: **Unterwasser** (bubbles
  rising), **Dino** (big soft circles, ground pulse on the kick), **Downhill** (diagonal lines,
  speed follows the BPM). The other styles from the list follow later as JSON only. 💾 Save
  keeps the style's backdrop in the own recipe.
- **D54. Animation on / off** (josy 2026-12-20). Right-click on the style card (D48) switches
  the background animation on or off for **all** styles; saved, on by default, the status bar
  says "Animation off / on" and the card's tooltip names the right-click.
- **D55. Clearer backgrounds, every style has one** (josy 2026-12-20: "deutlicher und machs für
  alle presets"). About twice as visible: base alpha 70, at most 115 of 255 (about 45 %), shapes
  about 20 % larger; steps stay readable. All 14 styles get a `"backdrop"` block after josy's
  list in `docs/ideas/simple-playfulness.md`. Four new kinds so the list looks as written:
  `petals` (Kirschblätter: pink petals drifting sideways, slowly turning), `squares` (Roboter:
  grey / orange squares plus a grid that pulses on the beat), `sparks` (Feuerwerk: a burst of
  sparks from below on each kick, otherwise dark) and `wheels` (Fahrrad-Flitzer: horizontal lines
  plus turning wheels at the edge). The others use the existing kinds. D54's off switch still
  turns all of them off.

### SIMPLE hand-test feedback (josy 2026-12-20)

- **D57. Stop stops everything** (josy 2026-12-20). Play/Pause in SIMPLE and START/STOP in
  ADVANCED stop the drums and the noise bed too. The drums no longer run free while the sequencer
  is stopped; a drum key or pad still plays its hit.
- **D58. A style turns its parts back on** (josy 2026-12-20). Picking a style switches Bass,
  Drums (and Kick / Snare / Hat / Clap), Chords and HIGH Vox back on (knob on/off) and sets the
  style's volumes. Master volume and Master mute stay as they are. Back restores the on/off
  states from before the preview.
- **D59. Sound on click** (josy 2026-12-20). The track pictures in SIMPLE play their sound when
  clicked (whale = a short bass note on the root, the drums their hit). A step switched on plays
  once in SIMPLE and ADVANCED (the D44 rule: drums always, the bass only while stopped); the bass
  preview was cut off at once before and is now a short note.
- **D60. Music and Drums switches in SIMPLE** (josy 2026-12-20). Two on/off switches in the
  track row: **Music | Bass | Drums | Kick | Snare | Hat | Clap | Surprise**. Music sits under
  Play/Pause and switches Bass, Chords and HIGH Vox; Drums switches the drums (the noise bed rides
  along). They work like the knobs' on/off (right-click), so ADVANCED shows the same. Green = on,
  grey = off; English text with a note and a drum picture.

### Kids always hear something (josy 2026-12-20)
Strategy: in SIMPLE a kid always gets sound and feedback, whatever was set in ADVANCED before.

- **D62. Mic loop in SIMPLE** (josy 2026-12-20). A big button with a microphone picture below
  Clear All, the same loop as MIC in ADVANCED: click = record, then it plays along in time, click
  again = sing on top (dub), hold 1 s = clear. It shows the same colours and bar count.
- **D63. Switching on means full volume** (josy 2026-12-20). When Music goes on, Bass, Chords and
  HIGH Vox go to 100 %; when Drums goes on, DRUM VOL goes to 100 % and every drum is switched on.
  Switching off keeps the volumes.
- **D64. SIMPLE makes sure it sounds** (josy 2026-12-20). Switching to SIMPLE (button, F2 or the
  app starting in SIMPLE) switches Bass, Drums (each drum too), Chords (unless the style turns
  them off, D58) and HIGH Vox on, takes MASTER out of mute (its value stays) and lifts MASTER to
  at least 30 %. Volumes of the parts stay as they are.

### Windows scaling (josy 2026-12-21)
Bug report: on a 1920×1080 laptop at 150 % Windows scaling the text grew, but the hand-placed
buttons and knobs did not, so labels overlapped and the window was cut off.

- **D67. The whole window scales to fit** (josy 2026-12-21). Positions, sizes, pictures and text
  all grow by one factor: the Windows scaling, but at most so much that the window still fits the
  screen's work area (1920×1080 at 150 % gives about 140 %). Never below 100 %; a screen too small
  even at 100 % keeps scrolling as before. Pop-ups (style picker, Save / Open, small dialogs) use
  the same factor. The layout stays designed at 100 % (1280×752).
- **D93. Long press resets a lane or a track** (josy 2026-12-23, #143). ADVANCED, left button held
  1 s like every other "hold = clear". NOTE = all 16 steps off; GATE / ACCENT / SLIDE / OCT = that
  lane back to its start value, notes stay; both on the track that is shown (bass pattern A or B,
  or HIGH). BASS = this bass pattern empty, HIGH = HIGH line empty, DRUMS = all drums empty,
  KICK / SNARE / HAT / CLAP = that drum empty. One ↶ step each. A short click works as before.
  SIMPLE keeps Reset Drums and Clear All instead: small hands hold buttons by accident.
- **D95. A style picked in SIMPLE stays in SIMPLE** (josy 2026-12-23, #144; proposal
  accepted the same day). The preview card covered Play, the kit and the style card. In SIMPLE a style or own
  sound now applies at once, like ◀ ▶ (D34); one ↶ step brings the old sound back. ADVANCED keeps the
  card with A/B, Apply and Back. Listening in (right-click, hold) is unchanged.

- **D114. Design makeover** (josy 2026-12-26, "YESS" to the three open questions in DESIGN.md, then "implement all
  design recommends", #181). ADVANCED is dark like SIMPLE. The greys have names in `UiColors`: Window, Panel, Button
  (`ButtonOff`), Border, Beat, plus Go, Stop and three text colours; `UiTheme` gives them to the plain Windows
  controls. Text on a colour is white or dark, whichever is readable (`UiColors.TextOn`, contrast 4.5 or more).
  Five text sizes in `UiFonts`: 8, 9.5, 11, 13, 16 pt; only the letters inside drawn pictures keep their own.
  Every button, list and checkbox in ADVANCED is at least 24 px high (#183).
- **D115. One look for all lists** (same request). Every closed list is a `PickBox`, every menu a `PickMenu` look: dark, a
  green dot on the current entry.
- **D116. One Play / Stop** (same request, finishes D30). Both views show ▶ Play in green, and ⏹ Stop in red while the
  loop runs. SIMPLE used to show "▶ / ⏸" all the time, but it never paused.
- **D117. Names for screen readers** (same request). Knobs say title and value; buttons with only a sign and lists have
  a name. Not tried with a real screen reader yet.

- **D118. A click on Kit or Voice opens the list** (josy 2026-12-26, "Ja, Liste öffnen", replaces the left click of
  D79). In both views; ▾ on the button says so. Right-click does the same. The kit arrows ◀ ▶ in ADVANCED still step.

- **D119. Settings in the top bar, Styles on the right** (josy 2026-12-27, #185). The top bar reads
  `💾 Save · 📂 Open · ⬇ Import · ⬆ Export · ↶ ↷ · ? Help · >_ · ⚙ Settings`, then on the right `🎵 Styles` and the view
  button (replaces the order in D22). Settings used to be in ADVANCED only, now SIMPLE has it too. In SIMPLE the arrows
  ◀ ▶ stand on both sides of Styles. The places are in `Core/TopBar.cs`.

- **D120. Dark, Light or Windows** (josy 2026-12-27, #186). ⚙ Settings → Window → **Look** (`UserInterface:Theme`), Dark
  stays the default, Windows follows the app mode of Windows. Light covers SIMPLE and ADVANCED, the popups and the
  shapes drifting behind SIMPLE. Knob caps, oscilloscope, spectrum, status bar and level meters stay dark, like the
  displays of a real device.

- **D123. The look changes at once** (josy 2026-12-27). Saving the setting recolours the open window; sound, loops and ↶ go
  on. `UiTheme.Switch` gives every control the partner colour of the other look, so a new fixed colour must go through
  `UiColors` (a name or `Adapt`) and a picture with adapted colours through `UiTheme.Picture`. "Like Windows" is read at
  the start and when the settings are saved.

## Verification
- [ ] Tests for each decision, red against the old code where it fixes a bug
- [ ] App starts, fits 1280×752 including the title bar
- [ ] Manual: Save → appears in Open; Import an old preset JSON → appears in Open; ↶ ↷ through
      knob, step, style and loop changes; save a groove → appears in Drum Groove
