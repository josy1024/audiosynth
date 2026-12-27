# Design

- **Status:** by Claude, 2026-12-26, updated after the makeover (#181). Describes what the app does today.
- **Goes with:** [PRODUCT.md](PRODUCT.md) · decisions in [ui-cleanup.md](specs/ui-cleanup.md) · code in [ArchitectualDesignPatterns.md](ArchitectualDesignPatterns.md)

## The guide in one picture
![Design guide: colours, building blocks, proposals and usability check](images/design-guide.svg)

Proposals A to E in it are decided and built (D114 to D118 in [ui-cleanup.md](specs/ui-cleanup.md)); "today" in the picture is the look before.

## Principles
1. **One sound, two views.** SIMPLE and ADVANCED show the same loop. Switching loses nothing (D45).  
2. **Pictures before words** in SIMPLE: whale, drums, bell, hands; snail and rabbit for the tempo (D44, D46, D47).
3. **Every click answers** with a sound, a light or a line in the status bar (D59).
4. **Every step back is one click.** One undo for everything (D24).
5. **Say what is going on.** The mic says whether it waits, records or plays, in words and in colour.
6. **Everything fits without scrolling:** 1280×752 with the title bar; the window scales as a whole (D67).

## SIMPLE and ADVANCED side by side
| What | SIMPLE | ADVANCED |
|---|---|---|
| Background, text, borders | dark, or light if chosen in the settings (D120) | the same |
| Play | green ▶ Play, red ⏹ Stop while the loop runs | the same button (D116) |
| Lists and menus | dark, green dot on the current entry | the same (D115) |
| Kit, Voice | a click opens the list (D118) | the same; the arrows ◀ ▶ next to the kit step |
| Drum colours | one colour per drum, so children can tell them apart | all drums red |
| Beat numbers 1 to 4 | above the steps | none |
| HIGH track | not shown | BASS, HIGH, DRUMS switch |

Neither view has a clock or a position display; the playing step lights up light green in both.

**Not a list:** a click on the chord sound (Pad, E-Piano), the noise type and the swing grid goes to the next value.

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

Greys and text colours have names too (D114): `Window`, `Panel`, `ButtonOff`, `Border`, `Beat`, `Go`, `Stop`,
`Text`, `TextQuiet`, `TextDark`. `UiTheme` gives them to the plain Windows controls.
**Light look (D120):** the named greys and `Text` have a second value. A fixed dark colour goes through `UiColors.Adapt`,
which turns it light and keeps the hue. For text on the window use `UiColors.Text`, not `Color.White`.
The look changes while the app runs (D123): never keep an adapted colour in a `static readonly` field, and set a picture
with adapted colours through `UiTheme.Picture`.

Text on a colour comes from `UiColors.TextOn`: white or dark, whichever reaches a contrast of 4.5.

## Text
- App texts are English and belong in `Core/UiText.cs` or `Core/UiText.Window.cs` (D26). Short, plain words.
- Font: Segoe UI in five sizes from `UiFonts`: small 8, normal 9.5, button 11, title 13, big 16 pt.
- A closed list is a `PickBox`, a menu a `PickMenu`.

## Before a UI change
- Ask josy first: layout, colours, names, key bindings ([AGENTS.md](../AGENTS.md)).
- Look at it at 100 % and 150 %, dark and light.
- Anything to click is at least 24 px high (WCAG 2.2).
- Take a colour from `UiColors`; a new meaning gets a new name there.

## What is not in order yet
Counted in `UI/` and `Core/` on 2026-12-26, after the makeover.
- **Colours:** still 242 different fixed colour values, 191 of them used once. Most belong to the drawn pictures and backgrounds.
- **Texts:** messages with values in them are still in the window code instead of `UiText`.
- **Screen readers:** knobs, lists and buttons with only a sign have names (D117); nobody has tried it with a real one.

## Answered questions
All by josy, 2026-12-26.
1. **Name the greys and blues?** Yes, together with the dark theme (D114).
2. **Fewer font sizes?** Yes, five (D114).
3. **Which proposals from the picture get built?** All (D114).
4. **Do SIMPLE and ADVANCED match, and all dropdowns?** See the table above (D115, D116, D118).
