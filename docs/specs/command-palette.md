# Spec: `>_` command palette, jump to a control and search the lessons

- **Status:** `in-progress` (D103 – D107 and the [details](#details) accepted by josy 2026-12-24; stage 1 built in #159, settings in #161 and #163, stage 2 open)
- **Idea:** [docs/ideas/command-palette.md](../ideas/command-palette.md)
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** `v0.10.0` (controls and settings), stage 2 open

## Goal
In ADVANCED you press **Ctrl+K** or click **`>_`**, type a word and see where the control is and which
lesson explains it. Enter jumps there. Nobody has to know in which box a knob sits.

**For whom:** people who know a word ("resonance", "echo") but not the place, and people who read a
lesson and look for the knob it names.

## Non-Goals (first version)
- Running actions (Save, Export, Undo, picking a style) and typing values (`bpm 120`), see D106.
- SIMPLE: it has only a few big controls.
- Searching specs, ideas, changelog or the text inside recipes.
- A Markdown reader inside the app. Typo correction.

## Grill Log (Resolved Decisions)
Claude's suggestions, accepted by josy on 2026-12-24.

- **D103. Ctrl+K and a `>_` button, only in ADVANCED.** *(Why: the key GitHub uses, free in the app. The button
  makes it findable. Rejected: F4; button only.)*
- **D104. A jump only shows the control.** The palette closes and the control gets a bright frame for a
  moment. Its value never changes, so there is no ↶ step and no `•` in the title bar.
- **D105. The search covers the lessons and guides, a hit opens the browser** the way **? Help** does
  (Windows language, D102). *(Rejected: specs and ideas, they are for building; a reader in the app, much
  more work for the same text.)*
- **D106. Actions and typed values come later.** *(Why: jumping and searching are useful alone. Actions need their own
  rules for ↶ and for recording.)*

## Behavior & Design

### Audio / Engine
Nothing changes in the engine. Opening the palette ends notes held on the computer keyboard, because their key-up
would go to the palette and the note would hang. Sequencer, loops and recordings keep running.

### The palette
- A window owned by the main window: a text field, below it the results. No scope label or prefix characters
  like on GitHub: there are only two groups.

| Typed | Controls | Lessons |
|---|---|---|
| `reso` | RESONANCE · box · value | LearningSynth › Lesson 9 — Roboter aus Eisen: timbre, resonance, drive |
| `hell` | CUTOFF · box · value | *(none: the lessons are English)* |
| `zzz` | "Nothing found. Try another word." | |

- **Because it is its own window, typing reaches only the text field.** Letters play no notes, and 1, 2, 3 and 5
  start no loop, drum or mic.
- **Keys:** ↑ ↓ choose, Enter opens, Esc or a click outside closes. Ctrl+K again closes too.

### Finding controls
- **Source:** `ParameterRegistry` + `ParameterKnobs`. A new setting with a knob appears by itself.
- **Searched per control:** the label on the screen (CUTOFF), the technical name (Filter cutoff) and the German
  plain name (Hell oder dunkel). Upper and lower case do not matter, and `u` finds `ü`.
- **By hand, in one list:** what the registry does not know as a knob, such as the HIGH knobs (VOWEL, VIBRATO,
  BRIGHTNESS …), the lanes (GATE, ACCENT …), and dropdowns such as waveform and drum groove.
- **Left out:** settings without a control on the window, for example the noise filter that a style brings.
- **Order** (settings too): starts with the word, then a word inside starts with it, then contains it.

### Jumping
- The control may be hidden. The palette first opens its place: the HIGH track for VOWEL, the ROOM
  details for SIZE. This changes only what you see, not the sound.
- The frame is click-through, so the knob can be turned at once. Same orange as the learning path (D99).

### Finding settings (D107, #161)
josy, 2026-12-24: the search finds the app settings too.
- **Source:** the fields and labels of `appsettings.editor.json`, plus German words in `Core/SettingsSearch.cs`. Hidden fields are left out.
  Of the start sound only the section is listed: its values are knobs on the window.
- A line shows the section and the value in use. Enter opens the settings editor with `--section` and, from editor 0.5.0 on, `--search` with the
  label of the field (#163). The editor then shows only that field with a frame, advanced ones too. The typed word is not handed over: the editor
  does not know the German words.
- An older editor (bundled or `Tools:ConfigEditorPath`) stops at `--search`, so its file version is read first. It gets only the section, and the
  status bar names the field.
- **⚙ Settings**, the audio output and the mic monitor output are on the main window and get a normal jump.

### Finding lessons
- **Files:** `docs/learning/*.md` and `docs/guides/*.md` ship next to the exe, as the recipes do. The search works
  offline; only opening a hit needs the internet.
- **One hit = one section** (heading plus its text). A match in the heading ranks above one in the text. The list
  shows page › heading and the matching line.
- **Link:** `HelpLinks` also learns the guides folder and the section address.
- **Known limit:** on github.com a link lands on the section. A translated page often opens at the top instead
  (two of three tries failed, see [learn-path](learn-path.md#checked-and-not-checked)). LearningSynth is long, so the
  list names the lesson, and **Shift+Enter** opens the English original at the exact section.
- **Version:** the shipped text matches the app, the browser shows `main`. A renamed heading then opens the
  page at the top.

### When it does not open
- **SIMPLE:** no button; Ctrl+K only says "Search is in Advanced (F2)." in the status bar.
- **Learning path open:** Ctrl+K is off, like the other keys there (D100).

### Building blocks
| Block | Job |
|---|---|
| `Core/PaletteSearch.cs` | entries, matching and order; knows no window, fully testable |
| `Core/DocIndex.cs` | Markdown files → sections with heading, text and address |
| `Core/HelpLinks.cs` | add guides folder and section |
| `UI/CommandPalette.cs` | the window |
| `UI/KeyPlayerForm.Palette.cs` | button, Ctrl+K, open the place, show the frame |

## Details
Claude's suggestions, accepted by josy on 2026-12-24 with "Build stage 1":
1. The `>_` button sits in the top bar to the right of **? Help**. There is free room up to the SIMPLE / ADVANCED button.
2. The palette opens at the top centre, about 600 px wide, with up to 8 results.
3. The frame stays 2 seconds.
4. Shift+Enter opens the English original at the exact section.
5. The empty field shows the last 5 jumps, forgotten when the app closes.
6. Texts are English (D26): `Search controls and lessons…`, tooltip `Find a control or a lesson (Ctrl+K).`
   Until stage 2 they name only controls.

## Implementation Plan
One issue and one PR per stage; each is usable on its own.

- [x] **Stage 1, controls** (#159)**:** button, Ctrl+K, palette, search, jump with frame.
      *Done when:* every knob in `ParameterKnobs` can be found and jumped to, also the hidden ones, and no value changes.
- [ ] **Stage 2, lessons:** ship the files, index, links, Shift+Enter.
      *Done when:* `resonance` lists lesson 9, Enter opens the page in the Windows language, and searching works offline.

## Verification / Acceptance Criteria
- [x] Tests: every `ParameterKnobs` entry has a result; label, English and German name all find it; order; `u` = `ü`;
      no result for settings without a control
- [ ] Tests: every section address belongs to a real heading; every shipped page exists in the repo
- [x] Sound before = sound after a jump; no new ↶ step
- [x] Typing `12345 cdefg` in the palette plays and records nothing; a note held while opening ends
- [x] App starts, fits 1280×752; palette and frame looked at in 100 % and 150 %
- [ ] The release zip contains the lesson and guide files
- [ ] By hand: josy finds five controls and two lessons

## Checked and not checked
- **Checked in the code (2026-12-24):** Ctrl+K is not used; the registry has German and English names; the top bar is free
  right of **? Help**; only the recipes are shipped with the app today.
- **Checked in the running window (stage 1, 100 % and 150 %):** every entry was jumped to; its control was visible, uncovered
  and framed, and the sound and ↶ were the same as before.
- **E-Piano:** VOWEL and ATTACK rest while HIGH plays the E-Piano. The jump then frames the Vox button and the status bar says why.
- **Not checked:** how the palette feels while playing, and how much of the German wording people really type.
