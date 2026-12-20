# Idea: SIMPLE playfulness — bouncing steps, 🎲 surprise, style backgrounds

- **Status:** `promoted`
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md) → Phase "Understand", V4
- **Promoted Spec:** [ui-cleanup.md, D50–D54](../specs/ui-cleanup.md) (grilled 2026-12-20)
- **Picked by josy (2026-12-20):** bouncing steps + 🎲 surprise + a subtle background per style.
  This file is planning only: nothing is built yet; josy decides how it goes on.

## Problem / Spark
SIMPLE now shows *what* plays (D44–D48). It still feels static: nothing moves with the music
except the playhead. Goal: more fun without noise. Movement follows the beat, so it also helps
to *understand* the groove (you see the kick land). Calm enough for a 4-year-old, never distracting.

## 1. Bouncing steps
- An "on" step lights up when the playhead hits it and fades back over ~150 ms (a glow on its
  border and a slightly brighter fill), instead of only the lime playhead box.
- Optional: the step grows by 4–6 px for one frame and settles (to try: WinForms buttons can
  jitter when resized; a drawn glow may be enough).
- Driven by the existing 50 ms SIMPLE timer and `ActiveStepIndex`; no work on the audio thread.

## 2. 🎲 Surprise
- One big button in SIMPLE: a new groove that always sounds good.
- Rules: notes only in the style's scale (scale lock), kick on 1, snare / clap on 2 and 4,
  density limits (not too empty, not too full), bass and drums keep the style's kit and sound.
- One click = one ↶ step (undo goes back to before the surprise).
- Only the picked track (D44) or everything? → open question.

## 3. Style background: one system, one parameter set per style
All styles use the same small particle / line system; each style only sets parameters (shape,
colour, direction, speed, how it reacts to the beat). josy's list (2026-12-20):

| Style | Background |
|---|---|
| Regen auf Blechdach | falling lines, blue-grey |
| Kirschblätter | pink dots, drifting sideways, slowly rotating |
| Wald am Morgen | green light dots, slowly rising |
| **Unterwasser** | **bubbles rising, blue gradient** |
| Weltraum | stars, slow zoom, dark |
| Feuerwerk | rare sparks from below, only on the kick |
| Roboter | square particles, grid pulse, grey / orange |
| Nachtzug | horizontal light streaks, window rhythm |
| Regenbogen | soft colour bands, very slow |
| **Dino** | **big soft circles, ground pulse on the kick** |
| Disco Funk | coloured dots on the beat, dimmed |
| Classic Acid | yellow-green wave line, the filter opening sets its height |
| **Downhill DnB** | **diagonal speed lines, fast but thin** |
| Fahrrad-Flitzer | horizontal lines plus rotating circles at the edge |

### Claude's three to start with (proposal)
They cover the three kinds of movement the system needs, so the other eleven are only
parameters afterwards:
1. **Unterwasser: rising bubbles.** Free movement (particles with speed, drift, fade). The
   calmest one, good as the default feel, and a kids style.
2. **Dino: big soft circles, ground pulse on the kick.** Beat-coupled: the floor pulses when the
   kick plays, so you *see* the kick. Strongest "understand why it grooves" effect.
3. **Downhill DnB: diagonal speed lines.** Tempo-coupled: line speed follows the BPM, so a
   faster tempo looks faster. Proves the system stays light at 174 BPM.

### Subtle means
- Low contrast (about 15–25 % over the background), thin lines, few particles (≤ 40).
- Steps, tabs and sliders stay fully readable; the background never flashes.
- About 30 frames per second, drawn in one double-buffered layer; it pauses when SIMPLE is
  hidden or the window is minimised.
- An off switch (reduced motion), off also for styles without parameters (they keep today's look).

### How it could be built (to grill)
- WinForms has no transparent controls (AGENTS.md gotcha). Option A: draw the background in the
  SIMPLE panel's own paint, the steps stay opaque buttons on top; the background shows in the
  gaps and margins. Option B: draw the whole grid by hand in one control (more work, full freedom).
- Style parameters: in code per style id (like the style card pictures), or as an optional
  `"backdrop"` block in the recipe JSON so new styles bring their own (schema change).
- Beat input: the UI timer reads the active step and whether the kick lane is on at that step;
  the audio thread stays untouched.

## Open Questions (to grill)
- [ ] Bouncing: glow only, or glow plus a small size bounce?
- [ ] 🎲: changes only the picked track or the whole groove? Keep the style's notes as a base or
      fully new? Where does the button sit (top row, next to Play)?
- [ ] Background: option A (behind opaque buttons) or B (hand-drawn grid)?
- [ ] Background parameters in code or in the recipe JSON?
- [ ] Reduced-motion switch: where (settings, right-click on the card), and on or off by default?
- [ ] Also in ADVANCED (e.g. behind the visualizers) or SIMPLE only?
- [ ] Order: one PR per item (bouncing → 🎲 → backgrounds with the three styles → the rest)?
- Out of scope for v1: sound changes, new styles, animation editors.
