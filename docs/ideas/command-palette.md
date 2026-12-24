# Idea: `>_` command palette — jump to a control, search the docs

- **Status:** `promoted`
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md) → Ideas
- **Promoted Spec:** [command-palette.md, D103 – D106](../specs/command-palette.md) (josy accepted the suggestions, 2026-12-24)
- **From josy (2026-12-24):** a `>_` button like the one on GitHub: type, jump to a control
  ("Regler"), and search the Markdown docs. For ADVANCED. Planning only, nothing is built.

## Problem / Spark
ADVANCED has about 40 knobs plus switches, lanes and menus. If you know the word ("resonance",
"echo") but not the place, you have to look for it. The answers are in LearningSynth and the guides,
but outside the app. One search field covers both: **where is it** and **what does it do**.

GitHub's model: a `>_` button at the top, a field with results below it, a scope shown in front of
the text (`josy1024 / api`), and a prefix character that switches the mode.

## How it could work
Type `reso`:

| Group | Result | Enter / click |
|---|---|---|
| Controls | RESONANCE · 35 % | closes the palette, the knob gets a bright frame for about 2 s |
| Docs | LearningSynth › Lesson 9: timbre, resonance, drive | opens that section |
| Actions | *(only when something fits, e.g. "Save", "Undo", "Simple / Advanced")* | does it |

- **Jumping only shows, it never changes a value.** If the control is hidden (ROOM details, HIGH
  knobs in box 1), the palette opens that place first.
- **Both languages find it.** The parameter registry already has a German plain name and an English
  technical name per setting: "Hell oder dunkel" and "Filter cutoff" both lead to CUTOFF.
- **Empty field:** the last few jumps, then the actions.

## What is already there
- `ParameterRegistry` (names, unit, range) and `ParameterKnobs` (setting → knob on the window): most
  of the control list comes for free, and a new setting shows up by itself.
- The learning path (D97 – D102) plans a frame around a control: use the same one.
- The **? Help** menu (D98) opens lessons online, translated.

## What to watch
- **Letters play notes.** While the palette is open, typing must not play or trigger anything
  (1, 2, 3 and 5 are loop, drum and mic keys), and held notes must end when it opens.
- **Docs are not shipped with the app** today, only the recipes are. Offline search needs the
  `docs/learning` and `docs/guides` files next to the exe.
- The docs are English, so a German word finds controls but often no lesson.

## Open Questions (to grill)
- [ ] **Key:** Ctrl+K (as on GitHub, free today) · F4 · only the button. *Suggestion: Ctrl+K plus the `>_` button.*
- [ ] **Where does a doc result open?** a) the lesson in the browser, as in **? Help** · b) a reader
      inside the app. *Suggestion: a, with the matching line shown in the list.*
- [ ] **Which docs?** a) learning + guides · b) also specs and ideas. *Suggestion: a, specs are for building.*
- [ ] **Actions in v1?** a) controls + docs only · b) also Save, Export, styles and so on.
      *Suggestion: a, actions as step 2.*
- [ ] **Set values by typing** ("bpm 120")? *Suggestion: later, one ↶ step each.*
- [ ] **SIMPLE:** no button there, or does the key switch to ADVANCED? *Suggestion: ADVANCED only, as josy said.*

## Steps
1. Controls: field, list, jump, frame (small, useful alone).
2. Docs: ship learning + guides, search headings and text.
3. Actions and typed values, if still wanted.
