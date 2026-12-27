# Product

- **Status:** draft by Claude, 2026-12-26. "What holds" and "What is built" come from the repo; the [open questions](#open-questions) are josy's.
- **Goes with:** [DESIGN.md](DESIGN.md) · [SECURITY.md](SECURITY.md) · [ROADMAP](../ROADMAP.md)

## In one sentence
Click, play, understand why it grooves: a loop-first acid groovebox for kids and groovebox beginners.

## For whom, and for whom not
- **Kids:** big pictures, something sounds at once, nothing can break. That is SIMPLE.
- **Beginners with a groovebox:** want to know what a knob does. That is ADVANCED, with the learnings and the lessons.
- **Not for** people who arrange whole songs. There is no piano roll, no timeline, no track automation.

## What holds
1. **Playing first.** Everything else is an adapter around it.
2. **Forgiving.** One undo for every change, autosave, own sounds are never overwritten.
3. **Open.** Sounds are readable JSON recipes that explain themselves.
4. **No account, no ads, no tracking, offline by default.**
5. **AI only if playing alone is not enough** (D14 – D16).

## What is built (v0.12.0)

| Goal | Built | Still missing |
|---|---|---|
| Click and play | 18 styles with pictures, SIMPLE, 🎲 Surprise, drum kits | a test with a real child (P1.8) |
| Understand | "What happens if …?" with four learnings, 16 lessons, `>_` search | missions inside the app (V5) |
| Make it yours | recipes, own grooves, mic loop, karaoke, song as WAV | saving the mic loops with the sound (#55) |
| Play deeper | HIGH track, E-Piano, ECHO, METAL, NATURAL | MIDI keyboard, LFO on CUTOFF ([WOBBLE](specs/wobble.md)), pattern banks |

## The strategy (D109, josy 2026-12-26)
New work has to serve one of these four, in this order:

| Focus | Already here | Next gap |
|---|---|---|
| **1. Understand** | four learnings, 16 lessons, explained recipes | missions in the app (V5), the kids test |
| **2. Usability** | one undo, pictures, `>_` search, two views | hidden right-clicks, a test with a screen reader ([DESIGN.md](DESIGN.md)) |
| **3. Functions that mesh** | one state for both views, one list of values, a style sets sound, kit and background | mic loops are not saved with the sound (#55); learnings and lessons are apart |
| **4. Sharing** | Export and Import as JSON, import from the clipboard, song as WAV | no way to copy a sound **to** the clipboard |

More depth (second LFO, mod matrix, pattern banks) waits until it helps one of the four. That moves the planned v0.13.0 (Modulation & FX) behind them.
Its first part, one LFO on CUTOFF, may start because it comes with its own learning (D129, D130, josy 2026-12-27).

**New features come with their learning** (D129, josy 2026-12-27): one spec, built together.

## How we would notice that it works
Nothing is measured, and nothing should be tracked. So it takes watching:
- A child gets a sound it likes within a minute, without help.
- It changes something and can say what became different.
- It comes back on another day.

These three are a proposal; no one has tried them yet.

## Open questions
1. **Which age?** Nothing in the repo names one. *Recommendation: decide after the kids test.*
2. **German or English?** The app is English (D26), the style names and recipe texts are German. *Recommendation: a German text set for SIMPLE first.*
