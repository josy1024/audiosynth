## Spec: Sound Recipe (Style Buttons, AI Prompts, Voice, MCP)

- **Status:** `ready` for phases 1-2 *(grilled 2026-12-17, Q1-Q6 decided or deferred, D11-D16; schema and 12 style recipes validated, no code yet; phases 3-5 optional adapters, D14-D16)*
- **Schema:** [`recipes/sound-recipe.schema.json`](../../recipes/sound-recipe.schema.json)
- **Style recipes:** [`recipes/style/`](../../recipes/style/INDEX.md) *(12 recipes, kids first, then beginner)*
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Learn with the styles:** [docs/learning/LearningSynth.md](../learning/LearningSynth.md), one lesson per style recipe; [Save and share lab](../learning/LearningSynth.md#lesson-share) for own recipes
- **Target Release:** proposal — phase 1 in the next minor after the v0.4 GUI work; later phases each shippable on their own

## Goal

Click, play, understand why it grooves.

AudioSynth is a sound playground for kids and groovebox beginners on top of a
real acid groovebox: click and have fun, solid base, transparent, forgiving
of mistakes, robust. A **Sound Recipe** is the shared format for every way of
asking for a sound:

> Wish in plain language → visible recipe → editable loop → explanation of
> what changed.

Style buttons, text AI, speech and an MCP interface all produce the same
recipe. AI is a translator into editable parameters and patterns, never a
black box that outputs finished audio. The loop always belongs to the player.

Examples: "make a beat that sounds completely like a robot, tinny and iron"
and "like cherry leaves blowing in the wind" are both style recipes in
`recipes/style/` (`robot-iron.json`, `cherry-blossom-wind.json`).

## Phases

| Phase | Delivers | Why this order |
| --- | --- | --- |
| 1 | Recipe core: load/validate/apply, capability resolver with fallbacks, preview A/B, undo snapshot, 12 style buttons | Offline, instant, no AI cost or privacy question; proves the format |
| 2 | Sound enablers in recipe-impact order: simple one-knob reverb (12/12 recipes), noise lane (6), delay (6), HIGH Vox voice before full Vox (4), FM metal (2) | Each step makes existing recipes sound more like their name |
| 3 | Text AI: prompt → recipe → preview + explanation + follow-ups (more wind, darker, faster) | Needs phase 1 validation and preview; provider/privacy decision first |
| 4 | Voice: push-to-talk, simple commands direct, creative wishes as text to phase 3 | Thin input on top of text; transcript visible and editable |
| 5 | MCP server for experimenting: read state, propose recipe, render preview, apply with snapshot/undo and log | For agents and power users; read/propose by default |

Each phase is shippable on its own.

## Non-Goals

- AI-generated finished audio. Recipes stay editable parameters and patterns.
- A DAW: no piano roll, no timeline, no arranging.
- Always-listening voice input. Push-to-talk only.
- Cloud accounts, ads or tracking, especially in kids mode.
- Recipes addressing files, devices, accounts or deletions. The schema has
  no fields for that, on purpose.
- Artist imitation prompts ("sounds like <artist>") in the AI layer.

## Grill Log (Resolved Decisions)

- **D1:** A recipe is a **partial patch**, not a preset. Missing sections mean
  "leave unchanged". A preset remains the complete state; applying a recipe
  and saving the result creates a preset.
- **D2:** `explanation` is **required**: summary, concrete changes, and
  "try next" tips. No recipe without a reason a kid or beginner can follow.
- **D3:** `intent` records the original wish, audience (`kids` / `beginner` /
  `pro`) and source (`style` / `text-ai` / `voice` / `mcp` / `manual` /
  `import`), so every loop keeps its provenance.
- **D4:** Notes are **semitone offsets from the root** (`rootMidi` + `scale`),
  `null` is a rest. Same idea as the note loop pitch rule in the loop-pedal
  spec (D12). *(Your answer, Q1 decided 2026-12-17: offsets; MIDI export
  computes rootMidi + offset.)*
- **D5:** Units are musical where it helps (BPM, ms, Hz, dB, MIDI), otherwise
  normalized 0–1 for knobs. The app maps to internal knob ranges.
- **D6:** `safety` and `apply.preserve` are part of the format: kids mode,
  master volume cap, scale lock; mic loop, master volume, audio device and
  user presets are protected even under `replaceAll`.
- **D7:** Preview is mandatory: A/B against the current loop, changes listed,
  affected knobs marked/animated, substitutions shown. Apply starts at the
  next bar by default, always after a snapshot, always undoable.
- **D8:** Missing capabilities never silently mutilate and never reject a
  recipe. The resolver substitutes by fixed rules (below) and reports it.
  `blocked` exists only for safety: if kids volume cap or scale lock cannot
  be guaranteed, do not apply.
- **D9:** The original recipe stays unchanged in the session. After an app
  update adds a capability, the same recipe sounds fuller without editing.
- **D10:** Style recipes are plain JSON files in the repo
  (`recipes/style/*.json`) and feed the style buttons directly. Open: see Q2.

- **D11. Three recipe sources, one library view.** *(Your answer, Q2 decided
  2026-12-17: `recipes/` in repo root; recipes may be reloaded over Git;
  own recipes live in AppData.)*
  1. **Bundled:** `recipes/` in repo root, shipped with the app, works
     offline, is the fallback that always exists.
  2. **Downloaded:** optional reload from the Git repo (raw files or a
     release asset, no Git client needed on the user machine) into a cache
     under `%AppData%/AudioSynth/recipes-cache/`. New style recipes arrive
     without an app update. Download is explicit or a quiet check with a
     visible "new recipes" hint, never a silent swap mid-session.
  3. **Own:** `%AppData%/AudioSynth/recipes/` for user/AI/voice/MCP-created
     recipes. Writable, survives app updates, easy to back up and share as
     plain JSON files.
  Merge order for identical `id`: own wins over downloaded wins over
  bundled, and the UI shows the source (Mitgeliefert / Heruntergeladen /
  Eigenes). Downloaded and own recipes pass the same schema validation and
  safety clamps as bundled ones; a recipe is data only, never code, so a
  hostile recipe can at worst sound bad within the volume cap. A broken
  download or invalid file is skipped with a note, the bundled library
  keeps working.

- **D12. Style bar at the top, always visible.** *(Your answer, Q3 decided
  2026-12-17.)* One row of large buttons (icon + name) above the groovebox,
  collapsible for experienced users. Click starts preview, then apply or
  back. A later Play level reuses the same library as large tiles; the bar
  is not throwaway code.

- **D13. German recipe texts first, schema ready for more languages.**
  *(Your answer, Q4 decided 2026-12-17.)* Field names and specs stay
  English; recipe title, explanation and try-next tips are written in the
  audience's language, German first, with `intent.language` naming it.
  Optional per-language blocks (e.g. `explanation.en`) may be added later
  without a schema break; the UI picks the app language, else the first
  available text.

- **D14. Open JSON first, built-in text AI later.** *(Your answer, Q5
  deferred 2026-12-17: "wenn das json offen bekannt ist kann ich auch extern
  jsons generieren".)* The schema is public in the repo, so any external
  tool or AI (chat, script, agent) can generate recipe JSON; the app only
  needs import: drop a `.json` file, paste JSON, or place it in the AppData
  recipes folder (D11), then validate, preview, apply, undo like any style
  recipe. No provider, key, account, server or kids-cloud question in
  phases 1-2. A built-in text prompt (phase 3) becomes an optional adapter
  that produces the same JSON, decided later with real usage behind it.

- **D15. Keep room for creativity; AI may not be necessary at all.**
  *(Your addition, 2026-12-17: "Raum für Kreativität behalten. Vielleicht
  ist das mit KI gar nicht notwendig?!?")* The core is playing: clicking,
  turning, looping, surprising yourself. Recipes are starting points and
  explanations, never a feed of finished results and never a replacement
  for the player's own idea. Concretely: a blank/own start is always one
  click away, every recipe stays fully editable with try-next tips instead
  of a next prompt, mutate/surprise works offline without AI, and no AI
  surface (text, voice, MCP) may crowd the playing surface or become a
  requirement for any core flow. If style recipes, import and manual play
  already deliver the fun, phases 3-5 simply never happen, and that is a
  success, not a missing feature.

- **D16. MCP later, creativity first.** *(Your answer, Q6 decided
  2026-12-17.)* No MCP server in phases 1-2; external JSON generation plus
  import (D14) covers experimenting without a live interface, transport or
  token surface in the app. If a live agent loop ever earns its place, MCP
  proposes the same recipe JSON for preview, read/propose before apply,
  and stays optional per D15.

- **D17. Master volume is preserved.** *(Your answer, 2026-12-19: "Preserve
  Master vol".)* A recipe never changes the master volume: `masterVolume` in
  `apply.preserve` wins over `mixer.masterDb` and over `safety.maxMasterDb`.
  Open for P1.4: how the kids cap (`maxMasterDb`) is enforced without
  touching the master knob. *(Cap removed by D43.)*

- **D18. Style popup with picture cards, no scrolling.** *(josy, 2026-12-19:
  "Definitiv nicht scrollen".)* The style bar stays slim (Styles / Eigenes /
  Import / Speichern); Styles opens a popup of large picture cards, kids
  first. Simple/extended GUI levels are the same state, later.

- **D19. #18 decisions.** *(josy, 2026-12-19.)* Style undo is the style
  history (#22, last 10 states, ↶ Style button + list); Ctrl+Z stays loop
  undo, no extra key. Preview starts immediately with auto-play. Kids
  master ceiling is shown at the MASTER knob *(ceiling removed by D43)*.
- **D20. #28 decisions.** *(josy, 2026-12-19.)* Saving or importing an own
  recipe with an id that is already used (own or shipped) never overwrites:
  it is saved as `<id>-2`, title "<Titel> 2", and so on. The style popup
  shows 15 cards per page with ◀ ▶ page buttons, still no scrolling (D18).
  Rules for all agents live in `AGENTS.md`.
- **D21. Drum kits.** *(josy, 2026-12-19.)* Five synthesized kits, no
  samples: **Standard** (the original sound), **Boom** (deep, long kick),
  **Acid** (tight kick, bright hats), **Sanft** (soft kick, brushy snare,
  quiet hats), **Metall** (clangy snare, metallic hats). A recipe suggests
  one in `lanes.drums.kit`; it is applied with the preview, Zurück restores
  the kit, Übernehmen keeps it, and it is part of presets, the session and
  the style history. An unknown kit is a warning; the current kit stays.
  The player switches with "KIT ◀ Name ▶" in the drum group, and in
  Einfach with one big KIT button (click = next kit).
  Style mapping: Boom for Dino, Nachtzug, Weltraum; Acid for Classic Acid,
  Disco Funk; Sanft for Kirschblätter, Wald, Unterwasser; Metall for
  Roboter, Regen auf Blechdach; Standard for Feuerwerk, Regenbogen.

## Open Questions

None blocking phases 1-2. Q5 (built-in text AI) and Q6 (MCP) are
deferred by decision, see D14-D16; revisit only if manual play, style
recipes and JSON import leave a real gap.

> Q1 decided 2026-12-17: note offsets from root (see D4).
> Q2 decided 2026-12-17: `recipes/` in repo root, plus Git reload and
> AppData user recipes (see D11).
> Q3 decided 2026-12-17: style bar at the top, always visible (see D12).
> Q4 decided 2026-12-17: German recipe texts first, schema i18n-ready (D13).
> Q5 deferred 2026-12-17: no built-in text AI for now; the open JSON is
> generated externally and imported (see D14). Q5 does not block `ready`
> for phases 1-2.
> Q6 deferred 2026-12-17: MCP later, creativity first (see D15/D16).

2. **Recipe library path (D10):** `recipes/style/` in repo root, or under
   `presets/` next to the existing factory presets?
3. **Style UI:** where do 12 style buttons live without crowding the v0.4
   layout — own row, dialog, or a "Play" level above the groovebox?
- `fmMetal` → square wave, resonance +0.15 (max 0.95), drive +0.2,
  cutoff ×1.4, decay ×0.7.
- `chorus` → release ×1.2 plus chord pad if present.
- `chords` → layer omitted; optional root/fifth as quiet bass notes in free
  steps when the bass line is sparse.
- Drum velocity without velocity support → threshold: <0.25 off, >0.8 accent.
- `acidCore` missing (old version) → notes and gate play, accent/slide
  ignored and reported.
- `midiIn` / `micLoop` → computer keyboard / pattern input. A preserved mic
  loop is protected even without mic capability.

Kids messages stay in plain words, e.g. "Die Sing-Stimme übt noch, die Töne
plingen erst einmal." Beginner messages name the substitution technically.

### Current state against the 12 style recipes

Native today: `acidCore, noteLoop, micLoop, drums, chords, chorus`.
Missing: `reverb` in 12/12 recipes, `noise` 6, `delay` 6, `highVox` 4,
`fmMetal` 2. None blocked; all 12 are clickable today and fun, some just do
not sound fully like their name yet. That count is the phase-2 build order.

### UI

- Style buttons in recipe order: kids and wonder first (Regenbogen Hüpfen,
  Dino Stampfen, Regen auf Blechdach, Wald am Morgen, Kirschblätter im Wind,
  Unterwasser, Weltraum Schweben, Feuerwerk), then beginner groove (Roboter
  aus Eisen, Nachtzug, Disco Funk, Classic Acid).
- Preview card: title, summary, changes, substitutions, try-next tips,
  A/B toggle, Apply, Discard. Affected knobs highlight and animate on apply.
- Three levels, same state, nothing lost when switching: Play (big buttons,
  loop, surprise), Discover (one concept per mission), Groovebox (full acid
  machine). Missions teach basics by cause and effect, no quiz, no points.

### Text AI, voice, MCP (phases 3–5)

- Text AI returns a recipe validated against the schema, never free-form
  settings. Invalid output is repaired or rejected before preview.
- Voice is push-to-talk with visible transcript. Simple commands (faster,
  darker, record loop, stop) execute directly; creative wishes become text
  prompts.
- MCP tools: read state, explain state, propose recipe, render preview,
  apply recipe (snapshot + undo + log), undo, export WAV, create mission.
  Default is read/propose; apply is local, token-guarded, no file or delete
  rights.

## Implementation Plan

### Phase 1 — Recipe core and style buttons

- `SoundRecipe` model + JSON load, schema validation in tests
  (all `recipes/style/*.json` must validate in CI).
- Capability set + resolver producing effective recipe and report; unit tests
  per substitution rule.
- Apply path onto existing state (patterns, voices, mixer) with snapshot,
  next-bar start, preserve and safety enforcement.
- Style buttons + preview card with A/B, explanation, substitutions.
- CHANGELOG entry under `[Unreleased]`.

### Phase 2 — Sound enablers

- One-knob reverb, noise lane with filter (noise generator already exists as
  a waveform), delay, HIGH Vox voice, FM metal — in that order.
- Each enabler removes its fallback and updates the resolver tests.

### Phases 3–5

- Text AI behind provider/privacy decision (Q5), voice push-to-talk, MCP
  server behind transport decision (Q6).

## Verification / Acceptance Criteria

- Builds cleanly (`dotnet build`), tests pass (`dotnet test`, also in CI).
- All 12 style recipes validate against the schema in CI.
- Clicking any style button previews within a second, A/B is audible, Apply
  lands on the next bar, Undo restores the exact prior loop.
- Kids recipes never exceed −12 dB master and never leave the scale.
- A recipe needing missing capabilities still plays, shows every substitution
  in plain words, and keeps its original form for later updates.
- Mic loop, master volume, audio device and user presets survive every apply.
- A kid can start a loop in under a minute and point to the knob that makes
  it faster, deeper or sharper.


- **D29. Phase 2 grilling (josy, 2026-12-19).** Reverb: RAUM knob, hover detail layer in Erweitert (size/decay/mix/predelay). Noise: type + amount. Delay: ECHO knob tempo-synced. HIGH: Vox directly, no pling first. FM: METALL knob. Natural drums kit (realistic acoustic kit) added to Phase 2.
  - *Update (josy, 2026-12-19, #65):* the knob is called **ROOM**, not RAUM (English UI, ui-cleanup D26). It sits next to CHORUS WET; the chord progression moved one row lower. Right-click = off. The value is saved with the sound and in the session and is part of undo; a style's reverb moves the knob.
- **D35. ECHO** (josy 2026-12-20). One **ECHO** knob = how much echo (mix and repeats together).
  The echo time follows the tempo; the style sets it (e.g. `3/16`), default `3/16`. Right-click = off,
  like ROOM. Saved with the sound and the session, part of undo. Place: a new knob row in the FX box
  under the chord progression, ECHO first.
- **D36. METAL** (josy 2026-12-20). The FM metal sound (Robot, Fireworks) gets a knob named
  **METAL** (English UI), next to ECHO in the new FX row. 0 = today's bass, more = bell/metal FM tone
  on the bass. Styles set it; right-click = off; saved, undoable.
- **D37. ROOM details on hover** (josy 2026-12-20). In Advanced, resting the mouse on ROOM for about
  0.5 s opens a small panel next to it with four mini knobs: size, decay, mix, pre-delay. It closes
  when the mouse leaves both. Saved with the sound, undoable.
- **D42. A style brings the bass sound it describes** (josy 2026-12-20). Picking a style now sets
  the bass waveform, SUB1 MIX, both envelopes (AMP ATK/DEC/SUS/REL, FLT ATK/DECAY/SUS), ENV DEPTH
  and, when it has chords, the chord progression. Values are clamped to the box 1 knobs (a 1.2 s
  release plays as 0.8 s). Back and A/B restore the player's values; Apply is one ↶ step.
  Drum velocities stay on/off for now.

- **D43. No volume cap from recipes** (josy 2026-12-20: "remove kids audio cap (-12db) speakers are
  too quiet"; all caps, not only kids). No recipe limits MASTER any more: the kids ceiling (-12 dB)
  and the beginner styles' `safety.maxMasterDb` (-6 dB) are gone, and so is the orange
  "Kids-Deckel" label at MASTER. Only the MASTER knob sets the volume. `maxMasterDb` is still
  read from recipes and ignored. The kids gate stays: a kids recipe without `kidsMode` and
  `scaleLock` is still blocked. Replaces the ceiling parts of D17 and D19.
- **D49. DnB pack** (josy 2026-12-20). Two new styles and two new drum grooves for fast
  breakbeat music. **Downhill** (beginner, 174 BPM): two-step beat, rolling low bass, fast hats,
  a little ROOM; picture: a mountain biker racing down a trail with dust and pine trees (an
  original drawing, no logo copied). **Fahrrad-Flitzer** (kids, 160 BPM): a simple two-step,
  bouncy bass in the scale, a bike-bell line on HIGH. Drum Groove (ADVANCED) gets
  **DnB Two-Step** (kick on 1 and the and of 3, snare on 2 and 4, 8th hats with an open hat) and
  **DnB Rolling** (two-step with 16th hats and a second kick). Not taken: Jungle Break and Liquid
  styles, Jungle and Halftime grooves. *(Liquid comes back as its own style: D136, [liquid-style.md](liquid-style.md).)*
- **D56. Jazz styles, step 1** (josy 2026-12-20, idea: `docs/ideas/jazz.md`). Two styles from
  what the engine has today, no new sound code. **Katzen-Jazzclub** (kids, 92 BPM, minor
  pentatonic, scale locked): walking bass on the quarters, seventh chords (`deepSeventhPad`),
  the hats play the ride rhythm, a short scat line on HIGH Vox; card: a cat with sunglasses at a
  piano in a spotlight; backdrop: warm spotlight dots on the beat. **Nachtcafé** (beginner,
  118 BPM, dorian): walking bass with a leading note, quiet snare on 2 and 4, seventh chords;
  card: a café window at night with a steaming cup; backdrop: slow rising smoke rings.
  **Counting:** the normal 16th grid with a light shuffle (swing ~62 %), so beat numbers and
  tempo stay right (josy 2026-12-20). Real 8th-note jazz swing needs an engine option later;
  E-Piano chords and a jazz kit are steps 2 and 3 of the idea.
- **D61. A newer app beats an older download** (josy 2026-12-20). A downloaded copy of a style
  normally wins over the bundled one (D11). But after an app update the download can be older
  than the bundled style, and then it hides what the update brought (the D55 backgrounds were
  invisible this way). Rule: a download remembers which app build fetched it
  (`download-info.json` in the cache folder). If the running app is a different build, the
  downloaded copies of styles the app bundles are passed over and the bundled style plays; styles
  that exist only in the download stay. A new download makes the downloaded copies win again.
  A cache without `download-info.json` (from before this rule) counts as older. The app has no
  release number of its own yet, so "build" means its build id (version + commit).
- **D65. Quieter rain** (josy 2026-12-20: "Regen viel zu laut"). Regen auf Blechdach brings its
  rain at 15 % instead of 50 %.
- **D66. NATURAL starts at 10 %** (josy 2026-12-20: "klingt meist besser"). A fresh start and
  every style set NATURAL to 10 %; own sounds keep their saved value, and presets from before
  D28 still load with 0 (the sound they were made with).
- **D82. Every kit has its own filters** (josy 2026-12-23: "Klang + 2 Regler"). With NATURAL on,
  all kits used the same hi-hat, clap, snare and kick-click filters and sounded alike. Now each
  kit has its own, fully heard from NATURAL 10 % (the start value, D66), and all kits are about
  equally loud there. NATURAL 0 stays exactly the sound from before (D28).
- **D83. Three more kits: Jazz, 8-Bit, Trap** (josy 2026-12-23). Jazz (`jazz`): ride cymbal that
  goes ding, brushed snare, soft kick; Katzen-Jazzclub and Nachtcafé use it. 8-Bit (`eightbit`):
  beeps and crunchy noise like an old video game. Trap (`trap`): very deep, long kick, cracking
  snare, tiny fast hats. Pictures: cat with sunglasses, gamepad, snake (the snake is the
  agent's pick, josy may change it). Older apps warn about an unknown kit and keep theirs (D21).
- **D84. TUNE and DECAY for the whole kit** (josy 2026-12-23), in ADVANCED next to METAL. TUNE:
  −12 to +12 semitones, noise filters move half as far. DECAY: 25 to 175 %. In the middle
  (0 / 100 %) the kit plays exactly as made. Both are saved and undone like the other knobs; a
  style brings its kit, so it sets both back to the middle.
- **D85. Song as WAV, recorded live** (josy 2026-12-23: "Live mitschneiden", #56). Start and stop
  by click; everything you hear lands in the file, KARAOKE and knob turns too. Stereo, 16 bit, at
  most 30 minutes. The headset Monitor is not in it. Stop opens the save dialog; after Cancel the
  Export menu still offers the last song, and closing the app asks first.
- **D86. One Export button in both views** (josy 2026-12-23): `⬆ Export` in the top bar opens
  "Sound (JSON)…" and "Song (WAV): start recording". While it records the button is red and
  shows the time (D68). The old "Export WAV…" in the MIC LOOP box saves only the voice and is
  now called "Export voice…".
- **D87. E-Piano for the chords** (josy 2026-12-23, #139). A second chord sound next to the pad,
  FM like a Rhodes: bright strike, round tail, dies away. In ADVANCED a small button next to the
  Chords list: click = Pad / E-Piano, right-click = menu. SIMPLE has no control for it, the style
  brings it. Recipe: `lanes.chords.sound` = `pad` (default) or `epiano`.
- **D88. Chord rhythms, patterns first** (josy 2026-12-23: "Beides, Muster zuerst"). Held (as
  before), Charleston (long, short), Offbeats, Quarters, in the same right-click menu and for both
  sounds. Free chord steps come later. Recipe: `lanes.chords.rhythm`.
- **D89. Jazz swing** (josy 2026-12-23). A small button 1/16 | 1/8 under SWING. 1/16 is as before;
  1/8 delays every second 8th, 67 % is the triplet. Beats never move, also when switched while
  playing. Recipe: `music.swingGrid` = `16th` (default) or `8th`. A style that names none of the
  three goes back to the defaults. Katzen-Jazzclub and Nachtcafé use E-Piano, Charleston and 8ths
  at 66 %; their "ga" and the scat moved onto the swung 8th.
- **D90. II-V-I later** (josy 2026-12-23), as its own step together with a bass that follows.
- **D94. Noise 35 % quieter in every style** (josy 2026-12-23: "15 => 10", #143): Kirschblüten 27 %
  (was 42), Nachtzug 20 (30), Wald 16 (25), Feuerwerk 14 (22), Roboter 12 (18), Regen 10 (15, D65).
  Own sounds keep their value.
- **D96. Jazz kit and E-Piano in more styles** (josy 2026-12-23, #144; choice of
  styles accepted the same day). Nachtzug: Jazz kit, E-Piano seventh chords on the offbeats. Disco Funk:
  E-Piano on the offbeats, kit stays Acid. Wald am Morgen: E-Piano instead of the pad, held.
  Weltraum Schweben: new quiet E-Piano seventh chords, held. Unchanged: Kirschblüten keeps its soft
  pad; loud, fast or acid styles have no use for an E-Piano.
- **D110. Drums 6 dB louder in every style** (josy 2026-12-26, #171). Measured, they sat about 5 to
  16 dB below the music. Most styles now have `drumsDb` -5 (was -11), Downhill and Roboter -3 (-9),
  Nachtcafé -7 (-13), Katzen-Jazzclub -8 (-14), Kirschblüten -12 (-18). In a shipped style the drums
  are never mixed below the bass (`StyleDrumLevelTests`). Own sounds keep their value.
- **D111. The strength of a drum hit is heard** (josy 2026-12-26: "Ja, mach weiter", #173). The numbers in
  a recipe's drum lanes were only on or off. Now the loudest hit of a style plays full and the others
  relative to it (0.7 next to 1.0 is 3 dB quieter); the loudness of the drums stays with `drumsDb`
  (D110). Relative instead of absolute is the agent's pick: Katzen-Jazzclub hits at 0.6 only and would
  lose the 6 dB again. A step switched on by hand is full, a new hit from Surprise is as quiet as the
  quietest one in its lane. Saved as `DrumLevels` (own grooves: `levels`), only when a hit is not full;
  sounds without it play as before. The step buttons do not show the strength.
- **D112. Styles tuned after listening** (josy 2026-12-26, #175). Noise halved again (after D94):
  Kirschblüten 14 %, Nachtzug 10, Wald 8, Feuerwerk 7, Roboter 6, Regen 5. NATURAL starts at 20 %
  instead of 10 (changes D66). Regenbogen plays the Soft kit: under its high bass the Standard kick
  stood alone and its falling pitch sounded like a laser. Dino, Nachtzug and Downhill have no DRIVE,
  a darker filter and less filter envelope; Dino's bass is a triangle. Chords are 9 to 12 dB louder in Nachtcafé,
  Disco Funk, Kirschblüten, Wald and Weltraum, 14 dB in Nachtzug and Katzen-Jazzclub, whose HIGH is
  sung at full strength and longer. Feuerwerk is less shrill, Roboter less driven. Classic Acid,
  Fahrrad-Flitzer and Unterwasser keep their parameters.
- **D113. The Effect slider changes the music in every style** (josy 2026-12-26, #179: "der effekt soll auf alle
  fälle änderungen am ton oder drums bewirken"). It only set the microphone voice strength (D77) and was silent in all
  16 styles. Optional recipe block, values by registry address:
  `"effect": { "less": { "drums.decay": 50 }, "more": { "drums.decay": 165, "fx.reverb.amount": 50 } }`.
  - **Positions:** 0 to 10. 5 = the style as it is, 0 = `less`, 10 = `more`, straight lines between. The position is read
    back from the current values, so ↶, A/B and loading move the slider.
  - **Not allowed:** tempo, volumes and cutoff, they have their own sliders. Only values every style sets, so nothing
    stays behind in the next style (`StyleEffect.Allowed`). `fx.delay.time` holds for the whole slider.
  - **No block, or a broken one:** default effect with room, echo and drum length. A wrong value warns, the style loads.
  - **Own sounds** keep the block and add `middle`, so a sound saved at the right end opens there and can go back.
  - **Voice:** moving the slider also sets the strength 1 to 5 of a picked voice (middle = 3); right-click on Voice still picks it directly.
  - **Noise:** a style with drums but no noise lane now sets the noise to 0.
  *Mapping per style by Claude, measured, not yet heard by josy.*
