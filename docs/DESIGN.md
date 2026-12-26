# Design

- **Status:** draft by Claude, 2026-12-26. Describes what the app does today; the [open questions](#open-questions) are josy's.
- **Goes with:** [PRODUCT.md](PRODUCT.md) · decisions in [ui-cleanup.md](specs/ui-cleanup.md) · code in [ArchitectualDesignPatterns.md](ArchitectualDesignPatterns.md)

## The guide in one picture
![Design guide: colours, building blocks, proposals and usability check](images/design-guide.svg)

Proposals A to E in it are not decided.

## Principles
1. **One sound, two views.** SIMPLE and ADVANCED show the same loop. Switching loses nothing (D45).
2. **Pictures before words** in SIMPLE: whale, drums, bell, hands; snail and rabbit for the tempo (D44, D46, D47).
3. **Every click answers** with a sound, a light or a line in the status bar (D59).
4. **Every step back is one click.** One undo for everything (D24).
5. **Say what is going on.** The mic says whether it waits, records or plays, in words and in colour.
6. **Everything fits without scrolling:** 1280×752 with the title bar; the window scales as a whole (D67).

## Colour: one per sound source
Defined in `audiosynthSOL/audiosynth/UI/UiColors.cs`, used for knobs, steps and mixer alike.

| Meaning | Colour | RGB |
|---|---|---|
| Bass | orange | 240, 140, 40 |
| Acid | yellow | 240, 190, 30 |
| Drums | red | 226, 75, 74 |
| Chords, keys | teal | 29, 158, 117 |
| HIGH, effects | violet | 127, 119, 221 |
| Mic | pink | 212, 83, 126 |
| Global | grey | 140, 150, 165 |
| Playing step | light green | 80, 255, 120 |

States of the mic loop: grey = empty, amber = get ready, red = recording, green = playing (`Core/LoopPanel.cs`).

## Text
- All app texts are English and belong in `Core/UiText.cs` (D26). Short, plain words.
- Font: Segoe UI, mostly 8 to 11 pt.

## Before a UI change
- Ask josy first: layout, colours, names, key bindings ([AGENTS.md](../AGENTS.md)).
- Look at it at 100 % and 150 %.
- Take a colour from `UiColors`; a new meaning gets a new name there.

## What is not in order yet
Counted in `UI/` and `Core/` on 2026-12-26.
- **Contrast:** white text on the source colours reaches 1.3 to 3.9; the WCAG standard asks for 4.5. Dark text reaches it on all of them.
- **Muted knobs:** title and value have 2.7 and 3.1 on the window background.
- **Small buttons:** the track and drum buttons in ADVANCED are 22 px high, WCAG 2.2 asks for 24.
- **Colours:** 258 different fixed colour values, 199 of them used once. Part of that is the drawn pictures and backgrounds, which is fine;
  the greys and blues of buttons and borders should get names.
- **Font sizes:** 19 different ones, some only a quarter point apart.
- **Texts:** some are still in the window code instead of `UiText`.
- **Screen readers:** only one control sets its own accessible name. Drawn pictures and knobs may stay silent; nobody has tested it.
- **Dark theme:** not consistent yet (roadmap v0.4.0).

## Open questions
1. **Name the greys and blues?** *Recommendation: yes, together with the dark theme, not on its own.*
2. **Fewer font sizes?** *Recommendation: five: small, normal, button, title, big.*
3. **Which proposals from the picture get built?** *Recommendation: A (dark text on coloured steps) and B (readable muted knobs) first.*
