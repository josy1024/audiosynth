# Changelog — AudioSynth

All notable changes to this project are documented in this file.
When cutting a release, the GitHub Release workflow automatically extracts the matching `## [vX.Y.Z]` section from this file. See [RELEASING.md](RELEASING.md) for the full release process.

## [Unreleased]

### Added

- **See your learning path (D138, #227):** ? Help starts with "Learning path": all steps at a glance, with a tick on what is done. A step ticks itself once you tried it, and you can set or take back every tick by hand, also on the card. **Continue** goes on at the first open step.
- **A tip at the start (D138, #227):** a small card under ? Help asks whether you want to go through the learning path. **Don't ask again** switches it off, the overview switches it on again. Your progress is kept per Windows user in `%APPDATA%\AudioSynth\learning.json`.

### Changed

- **Settings editor 0.6.0:** ⚙ Settings downloads the pinned json-config-editor 0.6.0 (SHA256 re-pinned). New in the editor: an .env mode for scripts, defaults from `.example.env`/`.env.example`, no JSON.
- **LOUD lifts instead of scratching (D139, #229):** the bass opens up and only the hi-hats between the beats ring. DRIVE rises a little instead of to 60 – 85 %, room, echo and drum length go less than half of the way. Before, every hi-hat was open and the chorus sounded like noise.
- **A learning in ? Help goes on where you stopped (#227):** it begins at its first open step, and from the start again once it is done.

## [v0.13.1] — Copy a pattern

### Added

- **Copy a pattern (D137, #225):** **A → B** and **A ← B** next to **Chain** in ADVANCED copy the bass line with every accent, slide and octave. Copy, change two notes, set **Chain** to A/B, and your line has its own answer. One ↶ takes it back. [Lesson 12](https://github.com/josy1024/audiosynth/blob/main/docs/learning/LearningSynth.md#lesson-12) shows how.

### Fixed

- **Saving changes no knob (#223):** ROOM, ECHO, METAL, WOBBLE and NOISE lost their value when you saved or exported a sound while they were off, and DRUM DRIVE went on. Now a knob that is off stays off and keeps its value, also after loading.

## [v0.13.0] — Rock & Wobble

### Added

- **WOBBLE (D130, D131, #201):** in ADVANCED, box 1, a new knob opens and closes the bass filter by itself, in time with the music. The button next to it sets the speed: 1/4, 1/8 or 1/16. It is saved, shared and undone like every knob, and your old sounds play as before. LIVE ENVELOPES got smaller to make room; the cutoff in Hz is still in the spectrum.
- **Make it wobble (D129, #201):** a fifth learning in ? Help, only in ADVANCED: what happens if the filter moves by itself, faster, and opens up? It plays **Downhill** (D134), because its long, dark bass notes make the wobble easy to hear.
- **Three more learnings in ADVANCED (D135, #195):** ? Help has "Thick and rough" (SUB1 MIX, DRIVE), "Near and far" (ROOM, ECHO, CHORUS WET) and "Funny drums" (TUNE, DECAY, NATURAL), each with a short page.
- **Garage drum kit (D125, #197):** a dry kick, a ringing snare and washy hi-hats, like a band in a garage. Ninth kit, with a drumming raccoon as its picture in SIMPLE.
- **DRUM DRIVE (D126, #198):** a red knob on the right of the ADVANCED mixer row makes the whole drum kit crunchy and rough, like a loud band in a small room, without getting louder. 0 % sounds exactly as before, right-click = off. Saved with the sound, one ↶ step back; a style brings its own value or starts without it.
- **Two rock styles (#204):** **Vollgas** (143 BPM, the bass pushes in eighths) and **Garagen-Krach** (130 BPM, quiet verse, loud chorus with the Effect slider), both on the Garage kit, with card pictures, backgrounds and [lessons 17 and 18](https://github.com/josy1024/audiosynth/blob/main/docs/learning/LearningSynth.md#lesson-17). Recipes can now set the drum drive (`lanes.drums.drive`) and closed or open hats (`lanes.drums.openHat`).
- **LOUD (D127, D128, #212):** quiet verse, loud chorus with one press. From the next bar the Effect slider goes to the right end and all hi-hats open; press again and exactly the sound from before is back. Key `4` and a button in both views, in every style. LOUD is not saved and is no ↶ step. In SIMPLE, Reset Drums and Clear All now share one row.
- **Surprise in ADVANCED (D132, #206):** the dice sits next to Pattern A / B and varies the bass line of the selected pattern only. The other pattern, HIGH and the drums stay; one ↶ takes it back.
- **New style Rückenwind (D136, #219):** drum and bass as fast as Downhill, but bright and wide: warm chords that change every bar, a round bass with long notes, room and echo. With a card picture, a background and [lesson 19](https://github.com/josy1024/audiosynth/blob/main/docs/learning/LearningSynth.md#lesson-19): what happens without the chords?
- **Every style has its own Pattern B (D133, #210):** a second bass line that answers Pattern A in the same scale. Set **Chain** to let them take turns. Before, B kept the line that was there, often with wrong notes for the new style. Recipes: optional `lanes.bassB`.

### Changed

- **REC records on top (D124):** the first REC of the note loop (key `1`, BASS and HIGH) no longer empties the pattern. Only the steps you play are replaced, the rest stays. To start empty, hold `1` for 1 s; `Ctrl+Z` / `↶` takes back either one.
- **Settings editor 0.5.2:** a value that AudioSynth writes while you edit now shows up in the editor, and its window no longer hangs on a locked settings file or an unreachable network folder, also when you reset a value, sort a list or set a favorite. Hints stay up to date when the file changes. "Open in text editor" never starts a script.

### Fixed

- **CHORUS WET shows what you hear (#221):** a style with chorus (Disco Funk, Unterwasser …) turns the knob on and sets its value. Before, it stayed at 50 % and off, and a saved sound lost its chorus. A style without chorus now ends the chorus of the last one, and **Back** and ↶ bring your own setting back.
- **Back in the style preview (#214):** a knob you had switched off with a right-click (DRUM DRIVE, ROOM, ECHO, METAL, NOISE, WOBBLE) was on again after **Back**, or had lost its value. Now it is off again, with the value it had.
- **Green dots in open lists (#208):** in Drum Groove, Chain and the other lists the dot marks only the chosen entry again. It used to stay on every row the mouse passed.

## [v0.12.0] — Light look

### Added

- **Clear the mic loop with one click (D121, #189):** while your take plays, a small **Clear** button sits next to + On top and New, in SIMPLE and ADVANCED. ↶ brings the take back, also after a second Clear.
- **Light look (D120, #186):** ⚙ Settings → Window → Look: Dark, Light or like Windows. It covers SIMPLE, ADVANCED and the backgrounds of the styles. Dark stays the default; the open window changes as soon as you save, while the music plays on (D123).

### Changed

- **Settings in both views, Styles on the right (D119, #185):** ⚙ Settings is in the top bar now, also in SIMPLE. Styles moved to the right, in SIMPLE between ◀ and ▶.
- **Keys and help is an online page (D122, #190):** ? Help → Keys and help opens a page with pictures of both note layouts and tables, in your Windows language. The long text window is gone.

## [v0.11.0] — One look, better sound

### Added

- **Build a drop (D108, #165):** a fourth learning in ? Help, in SIMPLE and ADVANCED: let the drums wait, let the sound slowly turn bright, then bring everything back at once.

### Changed

- **One look for SIMPLE and ADVANCED (D114 – D116, #181):** ADVANCED is dark now too. Text on coloured steps and buttons is dark where white was hard to read, and muted knobs stay readable. Play is the same button in both views: green ▶ Play, red ⏹ Stop while the loop runs. All lists and menus look alike, with a green dot on the current entry. The style window speaks English and its card names are no longer cut.
- **A click on Kit or Voice opens the list (D118, #181):** before, a click went to the next one and only a right-click showed all. The arrows next to the kit in ADVANCED still step.
- **Easier to hit (#183):** every button, list and checkbox in ADVANCED is at least 24 pixels high, the 1/16 swing button was 16.
- **Names for screen readers (D117, #181):** knobs tell their title and value, buttons with only a sign have a name.
- **The Effect slider works in every style (D113, #179):** in SIMPLE it did nothing unless you sang with a voice effect. Now the middle is the style as it is, and left and right change what fits the style: Dino's drums get short and high or long and deep, Acid whistles more, Nachtcafé moves into a bigger room. It still sets the strength of a picked voice. Your own sounds keep the effect of their style.
- **No leftover noise (#179):** ten styles kept the wind or rain of the style before. Now a style without noise is quiet.
- **Better sounding styles (D112, #175):** Regenbogen has a soft kick instead of a laser, Dino, Nachtzug and Downhill are clean instead of distorted, chords can be heard in all styles that have them, and the cat in Katzen-Jazzclub sings louder. The noise is halved in every style, and styles and a fresh start play with NATURAL 20 %. Your own saved sounds do not change.
- **Drums with feeling (D111, #173):** a style now plays its quiet drum hits quieter, before every hit was equally loud. The loudest hit stays full, and a step you click is full. Saving, sharing, ↶ and Surprise keep it; your saved sounds play as before.
- **Louder drums in every style (D110, #171):** the drums of all 16 styles play 6 dB louder, they were buried under the bass. Your own saved sounds keep their level.

### Fixed

- **Translated online help (#176):** no more "abuse detection" page from GitHub now and then. The translated lessons come from https://josy1024.github.io/audiosynth/ now.
- **Shared sounds are checked the same way everywhere (#167):** a sound over 256 KB from the clipboard was reported as imported and then missing; now the app says it is too big. Titles are one line of at most 80 characters, and the style download stops at the size limit.

## [v0.10.0] — What happens if …?

### Added

- **Find any control (D103, D104, #159):** in ADVANCED press **Ctrl+K** or the new **>_** button and type a word, in English or German: `reso`, `echo`, `Hall`. Enter shows where the control is with an orange frame, also when it is hidden (HIGH knobs, ROOM details). Nothing changes in your sound.
- **The search finds the settings too (D107, #161):** type `latency`, `Latenz` or `Mausrad`: the list shows the value, Enter opens Settings at that setting and frames it (#163). This needs settings editor 0.5.0; ⚙ Settings offers the download once.
- **What happens if …? (D97, D99 – D101, #154):** ? Help → **Loud and fast** asks three questions about tempo and volume, in SIMPLE and ADVANCED. Only the controls of the step stay bright, everything else is faded and does not react. After trying, the card says why. Two more learnings follow (#157): **Who is playing?** switches music, bass, drums and chords off and on, **Dark and bright** plays with the filter. It plays a practice sound; your own sound comes back exactly, also after a crash.
- **? Help in SIMPLE and ADVANCED (D98, #147):** one button in the top bar, or F1, with the key list and the online help.
- **Online help in your language (D102, #147):** the lessons open in your Windows language through Google Translate. "Online help (English)" opens the original.
- **First steps (#147):** three short pages to try out: Loud and fast, Who is playing?, Dark and bright.

### Changed

- **Style hint (D98, #147):** the grey line next to ↶ ↷ is now the tooltip of Styles. The "? Keys and help" button in the mixer is gone, it is in the Help menu.
- **LearningSynth** no longer promises a volume limit for kids styles. That limit was removed in v0.5.2.

### Fixed

- **Preview keeps your sound safe (#149):** closing the app or a crash while a style preview is open no longer saves the previewed style over your own sound. Only Apply takes it over.
- **Styles always sound the same (#150):** open hats you set by hand, or cleared with Reset Drums, no longer stay in the next style. Back brings yours back.

## [v0.9.0] — Jazz & E-Piano

### Added

- **E-Piano for the chords (D87, #139):** a small button next to the Chords list in ADVANCED switches between the soft pad and an E-Piano.
- **Chord rhythms (D88, #139):** right-click that button to let the chords play Charleston (long, short), Offbeats or Quarters instead of one long chord per bar.
- **Real jazz swing (D89, #139):** the new 1/16 | 1/8 button under SWING picks what swings. 1/8 at about 67 % is the jazz feel: ding, ding-ga-ding.
- **E-Piano to play yourself (D91, #141):** select HIGH and pick E-Piano under the knobs in box 1. Hold several keys for a chord; the HIGH steps and the HIGH loop play it too.
- **More piano keys (D92, #143):** in the piano-row layout L Ö Ä go on with D E F, and O P Ü are C# D# F#. That makes 19 keys from C3 to F#4.
- **Hold to reset (D93, #143):** in ADVANCED hold NOTE, GATE, ACCENT, SLIDE or OCT for a second to reset that lane on all 16 steps; hold BASS, HIGH, DRUMS or a single drum to empty the whole track. ↶ brings it back.

### Changed

- **Katzen-Jazzclub and Nachtcafé (#139)** now play E-Piano chords in Charleston rhythm with real jazz swing. Your own sounds stay as they are.
- **Quieter noise (D94, #143):** rain, wind, air and metal are about 35 % quieter in all six styles that use them.
- **Picking a style in SIMPLE stays in SIMPLE (D95, #144):** it plays at once and nothing covers the big buttons any more; ↶ brings the old sound back. ADVANCED keeps the preview card.
- **E-Piano in four more styles (D96, #144):** Nachtzug (now with the Jazz kit), Disco Funk, Wald am Morgen and Weltraum Schweben.
- **A lesson for every style:** four new ones in [LearningSynth](https://github.com/josy1024/audiosynth/blob/main/docs/learning/LearningSynth.md) for Fahrrad-Flitzer, Katzen-Jazzclub, Downhill and Nachtcafé.

## [v0.8.0] — Drums & Export

### Added

- **Record your song as WAV (D85, D86, #56):** Export in the top bar now offers "Sound (JSON)" and "Song (WAV)". Song records everything you hear, KARAOKE and knob turns too, until you click the red button again. Works in SIMPLE and ADVANCED.
- **Three new drum kits (D83, #135):** Jazz (a ride cymbal that goes ding, a brushed snare), 8-Bit (beeps like an old video game) and Trap (very deep, long kick, tiny fast hats). Katzen-Jazzclub and Nachtcafé now play the Jazz kit.
- **TUNE and DECAY for the whole kit (D84, #135):** two knobs in ADVANCED next to METAL make the drums deeper or higher, shorter or longer. In the middle the kit sounds as made.

### Changed

- **"Export WAV…" in the MIC LOOP box is now "Export voice…" (D86, #56):** it saves only the mic loop.
- **Every drum kit has its own character (D82, #135):** hi-hat, clap, snare and kick click had the same filters in every kit as soon as NATURAL was on. Each kit now has its own, and all kits are about equally loud. Your drums may sound a bit different; NATURAL at 0 is exactly the old sound.

## [v0.7.1] — Voice levels

### Added

- **Effect strength 1 to 5 (D77, #133):** the new Effect slider in SIMPLE sets how strong the voice effect is, 5 = full is the start value. In ADVANCED it sits in the right-click menu of the Voice button.
- **Right-click to pick directly (D79, #133):** the Voice button and the drum kit open a menu with all choices, in SIMPLE and ADVANCED. A left click still steps to the next one.
- **`+ On top` and `New` in ADVANCED (D80, #133):** the mic tile splits into the two buttons while the loop plays, like in SIMPLE.

### Changed

- **Milder Monster (D76, #133):** a fifth down instead of a whole octave.
- **SIMPLE sliders in two rows (D78, #133):** Tempo and Volume, below them Sound and Effect.
- Hand-test v0.7.1 done by josy 2026-12-23: functionally ok, release ok, polish comes with time.

### Fixed

- **Knob titles no longer run into the ring (D81, #133),** and `Monitor` and `Follow slot` in the MIC LOOP box are no longer cut off.
- **Pressing the mic tile in ADVANCED (#133):** a refresh could cancel the press before you let go, so the click or the 1 s hold was lost.

## [v0.7.0] — Sing along

### Added
- **Voice effects (D75, #128):** one click on the new picture button in SIMPLE (top row, left of KARAOKE) or the Voice button in the ADVANCED MIC LOOP box cycles your voice: Normal → Hall → Echo → Robot → Monster (deep) → Mouse (high). The effect sits before the loop recorder, so what you hear with KARAOKE or Monitor is what is recorded — every layer can have its own voice (a robot below, a mouse on top) and Export WAV contains it. Normal is your plain voice, untouched, and the start value; the pick is never saved. Hall reuses the ROOM reverb, Echo repeats in time with the tempo (3/16), and Monster / Mouse report their 5.5 ms delay into the loop latency compensation, so a recorded clap still lands on its step.
- **KARAOKE (D72 – D74, #127):** a big KARAOKE button in SIMPLE (top row right, the style card got narrower for it) and a Karaoke checkbox next to Monitor in ADVANCED send your live voice to the speakers — also while the music is stopped, so singing without music works. Safe by default: always off at app start and never saved, the level follows MIC VOL (a little quieter), MASTER mute silences it at once, and a feedback guard (120 Hz high-pass, loud without a break turns it down 12 dB) catches howling and says so in the status bar. The first click on built-in speakers shows one line: "Howling? Move the microphone away from the speaker." Monitor stays headset-only; KARAOKE and Monitor switch each other off, so nobody hears themselves twice. While KARAOKE is on the mic backlog cap drops from 100 ms to 30 ms, so you hear yourself sooner (about 20 ms capture + up to 30 ms ring + 30 ms output with default settings).

### Changed
- **Clear MIC states (D68 – D71, #126):** red means recording, always and only — also when singing on top, which was orange before. Waiting for the bar is amber `Ready… 4` down to `Ready… 1` (not recording yet), playing is green `Playing`, empty is grey `Sing!`. Every state has its own word and picture (microphone, microphone with red dot, speaker, microphone with plus), and while recording a bar fills along the tile's lower edge with a level dot from the mic, so a dead microphone shows at once. The slot moved into the ADVANCED group title (`5. MIC LOOP · A`); key `5` still taps through the states and holding it 1 s still clears.
- **`+ On top` and `New` in SIMPLE (D70, D71):** while the mic loop plays, the tile splits. `+ On top` sings over the loop and the old take stays; in SIMPLE it stops by itself after one round and plays, in ADVANCED it runs until you press `5` again. `New` records again and replaces the old take — the old loop plays until the bar, then recording starts, and ↶ brings the old take back. Nobody has to know the 1 s hold any more.

### Fixed
- **Mic loop ↶:** while the loop still waits for the bar, ↶ only cancels and the old take stays (it could be deleted before). ↶ also brings back the loop length in bars, so a 2-bar take plays to its end again.

## [v0.6.2] — Fits 150 % screens

### Fixed
- **Windows scaling 150 % (D67):** on a 1920 × 1080 laptop at 150 % the text grew but buttons and knobs did not, so labels overlapped and the window was cut off. Now the whole window grows by one factor: the Windows scaling, but only so far that it still fits the screen (about 140 % there). Positions, text, pictures, knobs, the style picker and Save / Open grow together; at 100 % nothing changes. Replaces the first quick fix: no per-monitor DPI setting, and long button labels keep their full text size again (josy 2026-12-21); a screen too small even at 100 % still scrolls. `AUDIOSYNTH_UI_SCALE=1.4` forces a factor for testing.

## [v0.6.1] — Kids always hear something

### Added
- **Mic loop in SIMPLE (D62):** a big microphone button below Clear All: click = record your voice, it plays along in time, click again = sing on top, hold 1 s = clear. The same loop as MIC in ADVANCED.

### Changed
- **Kids always hear something (D63, D64):** switching to SIMPLE turns Bass, Drums (each drum too), Chords and HIGH back on, takes MASTER out of mute and lifts it to at least 30 %. Switching Music or Drums on puts their volumes to 100 %.
- **Quieter rain (D65):** Regen auf Blechdach brings its rain at 15 % instead of 50 %.
- **NATURAL starts at 10 % (D66):** a fresh start and every style play the drums with a little Natural; own sounds keep their value, and Back restores what it was.

### Fixed
- **A newer app beats an older download (D61):** after an app update, styles you downloaded earlier no longer hide what the update brought to the same styles (that is why the new backgrounds stayed invisible). The download now remembers which app fetched it; with a different app, the bundled styles play, styles that exist only in the download stay, and downloading again makes the downloaded copies win again.

## [v0.6.0] — SIMPLE: click, play, understand

### Added
- **Two jazz styles (D56):** **Katzen-Jazzclub** (kids, 92 BPM: walking bass, the hats play the ride's ding, ding-ga-ding, soft seventh chords, a short scat line on HIGH; a cat with sunglasses at a piano on the card) and **Nachtcafé** (beginner, 118 BPM, dorian: walking bass with a leading note, quiet snare on 2 and 4; a café window at night). Both with their own background. They use a light shuffle on the normal grid; real jazz swing, an E-Piano and a jazz kit come later ([idea](docs/ideas/jazz.md)).
- **Reset Drums + Clear All in SIMPLE (#113):** two buttons right of the big steps. Reset Drums empties only the drums (bass and HIGH keep playing), Clear All empties bass, HIGH and drums — knobs, style and mic loops stay. No confirm dialog; ↶ brings the patterns back in one step.
- **DnB pack (D49):** two new styles, **Downhill** (beginner, 174 BPM: two-step beat, rolling low bass, a mountain biker racing down a trail on the card) and **Fahrrad-Flitzer** (kids, 160 BPM: simple two-step, bouncy bass in the scale, a bike-bell line on HIGH). Drum Groove (ADVANCED) gets **DnB Two-Step** and **DnB Rolling**.
- **SIMPLE shows what plays (D44):** big picture buttons above the steps pick what they play: whale = Bass, big drum = Kick, small drum = Snare, bell = Hat, hands = Clap. The steps take that track's colour, the beats are numbered 1 · 2 · 3 · 4 and their first steps stand out. A step you switch on plays once (the bass while stopped, so it never cuts the loop).
- **Style card in SIMPLE (D48):** the style's picture, title and one line about it, next to Play and the kit. Click = pick a style.
- **SIMPLE plays along (D50 – D54):** a step that just played lights up and fades back. **🎲 Surprise** (next to the track pictures) makes a new variation of the style's groove, bass and drums, always from the style's own pattern and in its scale; kick on 1 and snare / clap on 2 and 4 stay, ↶ takes it back. Unterwasser, Dino and Downhill get a subtle moving background (rising bubbles, big circles with a ground that stomps on the kick, speed lines that follow the tempo). Right-click the style card to switch the animation off or on; it is remembered. Recipes describe it in an optional `backdrop` block, and 💾 Save keeps it.
- **Music and Drums switches in SIMPLE (D60):** the track row now reads Music · Bass · Drums · Kick · Snare · Hat · Clap · Surprise. **Music** switches bass, chords and HIGH Vox off and on together, **Drums** the drum machine. Green = on, grey = off. They work like the knobs' on/off (right-click), so ADVANCED shows the same.
- **Kit and slider pictures (D46, D47):** the kit button shows drum, elephant (Boom), lemon (Acid), teddy (Soft) or robot (Metal); Tempo goes snail ↔ rabbit, Sound moon ↔ sun, Volume small ↔ big speaker. All drawn in colour.

### Changed
- **One SIMPLE / ADVANCED button (D45):** it says where it goes; F2 switches too.
- **Every style has a background, and you can see it (D55):** the SIMPLE backgrounds are about twice as visible and a bit larger. All 14 styles now have one: rain lines, drifting cherry petals, rising forest lights, stars drifting out of the middle, sparks bursting on the kick (Feuerwerk), robot squares on a grid that flashes on the beat, night-train light streaks, rainbow bands, disco dots on the beat, an acid wave that grows with the filter and turning bike wheels (Fahrrad-Flitzer).

- **Stop stops everything (D57):** with the sequencer stopped the drums no longer keep running on their own, and the weather noise fades out too. A drum key or pad still plays its hit.
- **A style turns its parts back on (D58):** picking a style switches Bass, Drums (and each drum), Chords and HIGH Vox back on, so nothing stays silent from before. A style whose chords lane is off keeps Chords off. Master volume and mute stay as they are; Back restores what was on.

### Fixed
- **Clicks make a sound again (D59):** a bass step you switch on in SIMPLE was cut off before you could hear it; it now plays a short note. In ADVANCED a step you switch on plays once too (drums always, bass while stopped), and the track pictures in SIMPLE play their sound (the whale its root note while stopped).
- **Saved grooves keep their number:** loading a sound clamped the drum groove to Shuffle, the last groove so far; now every built-in groove survives save → load.

## [v0.5.2] — No volume cap, styles sound like they say, tidier code

### Changed
- **No volume cap from styles (D43):** kids styles no longer limit MASTER to -12 dB and beginner styles no longer to -6 dB, so the speakers get as loud as the MASTER knob says. The orange "Kids-Deckel" label is gone. Kids styles still keep their notes in the scale.
- **One parameter list (#92, #94):** every sound setting is registered once with its range and default; loading a sound clamps it from there and the window saves and loads it through the same list. No visible change.
- **Window logic out of the window (#95):** loop pedal, HIGH track, SIMPLE view and style bar logic now live in window-free classes in `Core/` with their own tests. No visible change.
- **Source folders (#96):** the code is sorted into `Audio/` (with `Dsp/` and `Voices/`), `UI/` and `Core/`; namespaces stay as they were (josy 2026-12-20). Files only moved.
- **Docs tidy (#98):** the course moved to `docs/learning/LearningSynth.md`, the shipped Phase 1 work packages to `docs/archive/phase1-work-packages.md`, the screenshots from `doc/` to `docs/images/`; all links updated, `Prompts.md` stays in the root.
- **Tests named by behaviour (#97):** the tests from `Issue11FixTests` and `Issue28FixTests` now live where someone would look for them. Move only, same test count.
- **CI starts the app on pull requests too (#102):** the startup smoke test runs before a merge, not only after.

### Fixed
- **Styles sound like they say (D42):** a style now sets the bass waveform, sub, attack/release, filter envelope and ENV DEPTH it describes, and its chord progression (Kirschblätter, Wald am Morgen: Minor Pad; Disco Funk: Acid Fifths). Before, the bass kept whatever was set, so e.g. Unterwasser played without its soft sine. Back restores your values. Releases longer than 0.8 s (Unterwasser, Weltraum, Kirschblätter) play at the knob's 0.8 s.
- **Back restores CHORUS WET:** after a style preview, Back (and A/B → A) now also restores your chorus amount; before, it fell back to an old value.
- **Tooltips for all controls:** every knob and button explains itself on hover.

### Added
- **? Keys and help knows HIGH:** the help box names the BASS / HIGH / DRUMS tracks, what HIGH does (steps, keys and loop 1 on the Vox voice, the Vox knobs, NOTE clicks), that loop 1 follows the selected track, VOX VOL in the mixer and the ROOM hover panel. The text now lives in `Core/UiText.cs`.
- **Learning docs:** [docs/learning/LearningSynth.md](docs/learning/LearningSynth.md), a step-by-step course with one lesson per style (listen, try, why, make it yours), a learning tree, a concept map and loop, drum and recipe labs; [docs/guides/high-track.md](docs/guides/high-track.md) explains the HIGH track feature by feature.

## [v0.5.1] — HIGH track, ECHO, METAL, ROOM details, Natural drums complete

### Added
- **Natural drums, the rest (D28, D40):** with Natural up, the beats get a little louder and the in-between steps softer, and quiet ghost snares and hats fill some gaps between the eighths (automatic, no new clicks). Every hit varies a little in pitch (±1.5 %) and length (±5 %). A new hit no longer clicks when it cuts the old one, and a closed hat cuts the open hat cleanly. The snare has two tones with their own decays and a small pitch drop, the kick a pitched 1.8 kHz click and a short hold, the clap uneven bursts and a tiny room tail. Natural 0 still sounds exactly as before.
- **HIGH track (loop-pedal D19, D26, D38, D39):** the track switch reads BASS | HIGH | DRUMS. With HIGH selected, the step buttons and lanes edit the HIGH line (NOTE click = on/off, right-click = next note, drag = ±1 semitone; GATE, ACCENT, OCT), the keys play the Vox voice live, and loop 1 records a HIGH loop over the bass. Box 1 becomes "1. HIGH Vox" with VOWEL, VIBRATO, BRIGHTNESS, ATTACK, RELEASE and HARMONY (Unison / +3rd / +5th / Triad). VOX VOL joins the mixer. All saved with the sound, undoable.
- **METAL (D36):** an FM metal tone on the bass, knob next to ECHO. 0 = today's bass, more = a ringing, bell-like strike that settles. Robot and Fireworks set it with their own colour (FM ratio); other styles turn it off. Right-click = off; saved, undoable.
- **ROOM details (D37):** rest the mouse on ROOM for half a second (Advanced) and a small panel opens with SIZE, DECAY, MIX and PRE-DLY; it closes when the mouse leaves. MIX is the ROOM knob itself. Styles set the size from their reverb; saved, undoable. At the defaults the room sounds exactly as before.
- **ECHO (D35):** a tempo-synced echo on bass, HIGH and chords behind one knob in the FX box (new row under the chord progression). More = louder and more repeats, bouncing left/right; the style sets the length (e.g. 3/16) and it follows the tempo. Right-click = off; saved with the sound and the session, undoable. The six delay styles no longer use the pattern-echo fallback.
- **Noise lane (Phase 2.2, D29 type + amount):** a NOISE knob as fourth FX knob (CHORUS WET / ROOM / NATURAL / NOISE) with a type button under it cycling Rain / Wind / Air / Metal. The six styles that ask for noise (Regen auf Blechdach, Wald am Morgen, Kirschblätter im Wind, Feuerwerk, Roboter aus Eisen, Nachtzug) now get their real bed — rain patter, LFO-swept wind, breathing air, ringing metal — from the recipe's type/amount/filter/movement/volume, instead of hat-ghost substitutes. Deterministic seeded noise (same render every time), stereo decorrelated, plays with the transport and fades out on Stop, right-click = off, saved with the sound/session and part of undo/A/B. Amount 0 is exact silence; MASTER mute and the kids ceiling cover it. Unknown noise types are named in the preview and stay off. Still fallback: delay (6 recipes), FM metal (2).
- **Listen in from the style popup (D33):** in "Was willst du spielen?" a right-click or holding a card for 0.5 s plays that style right away; the popup stays open, so the next card can be heard too. A normal click still chooses.
- **◀ ▶ styles in Simple (D34):** two buttons next to Simple apply the previous / next style directly (↶ undoes it), in the order of the style popup.

### Changed
- **FX box:** the "Chord progression:" label reads "Chords:" so the new ECHO / METAL row fits under CHORUS and ROOM; the mixer strip is 4 px tighter for VOX VOL.
- **Recipes:** delay and FM metal are native now, so the 8 styles that asked for them no longer get the pattern-echo or square-resonance fallback.

## [v0.5.0] — Sound recipes, styles, ROOM, HIGH Vox, Natural drums

### Added
- **Natural drums (D28, #79, supersedes #73):** the NATURAL knob next to ROOM (0 = today's sound, exactly; right-click = off, saved with the sound and the session). More Natural = human Feel timing (deterministic per step, downbeat kicks tight, hats loose up to 5 ms), real filters (hat band-pass 8 kHz, snare high-pass 1.5 kHz, clap band-pass 1.2 kHz), an 808-style hat (six squares into the band-pass, open hat rings longer), stereo placement (hat right, clap left, kick/snare centre) with a short room send, and a drum bus whose kick ducks the bass. Still open from D28: per-step velocity/accent/ghosts, pitch/decay variation, click-free re-trigger, snare/kick/clap detail.
- **MASTER mute (josy, #80):** right-click MASTER (or Volume in Simple) mutes everything — bass, drums, chords, mic loop, reverb, monitor — red OFF on the knob, red MUTE in Simple; the volume value stays, right-click again brings the exact level back. Runtime only, never saved; scope/spectrum show the silence.
- **HIGH Vox voice (josy, #71, PR #72, loop-pedal D25):** Wald am Morgen, Kirschblätter im Wind, Weltraum Schweben and Regen auf Blechdach now play their high line: a synthetic "aah-ooh" choir (two detuned saws per note through vowel formants A→U, vibrato, a little breath, harmony unison / third / fifth / triad, ensemble chorus); the rain drops stay a plain sine. Saved with the sound and the session, part of undo; a style without a high line ends it. No HIGH controls yet (next slices: D19, D26).
- **ROOM reverb (Muse + Claude, #65, D29):** one ROOM knob next to CHORUS WET adds a stereo room to the whole mix; right-click turns it off. It is saved with the sound and the session and is part of undo; styles with reverb now get real reverb instead of the chorus stand-in. The chord progression dropdown moved one row lower.
- **Scope/spectrum normalize (josy, #54, PR #67):** the oscilloscope and the spectrum auto-gain their *display* so quiet sounds fill the height and loud ones stop short of the edge, instead of the level deciding how much you see. Smoothed (fast down, slow up), silence stays flat. Display only: sound, MASTER, limiter, recording and WAV export are unchanged.
- **BPM in the mixer (josy, #63):** the BPM knob moved from ACID to the mixer row, right next to MASTER. ACID is one row shorter; MIC LOOP moved up and has room for more mic loops (#55).
- **English UI and polish (josy, #48, ui-cleanup D26/D27):** the remaining German app texts (crash box, simple view, audio and monitor, recipe download, import messages, source labels, drum kit names "Soft" and "Metal") are English and live in `Core/UiText.cs`; styles and recipes stay German. Click the status bar or press **F3** for the last 30 messages with time (knob hover texts stay out). Knobs read **2 ms / 0.36 s / 1.4 kHz**. A bypassed knob is dimmed with a red **OFF** dot and can still be turned: the value applies when it is switched back on. The title bar shows the sound, e.g. `AudioSynth — Mein Loop 2 •` (• = changed since opened or saved), and keeps it across restarts.
- **Drum grooves (josy, #47, ui-cleanup D25):** six new grooves (Disco, Hip-Hop, Reggaeton, Techno, Rock, Shuffle). The open hi-hat is now set **per step**: on the HAT lane a click goes closed ● → open O → off; old grooves and presets keep their open hats on 3/7/11/15 and sound as before. **💾 Save** next to Drum Groove stores the drum steps under a name in `%APPDATA%\AudioSynth\grooves`; own grooves show as ★ in the list.
- **One undo (josy, #46, ui-cleanup D24):** ↶ ↷ in the top bar, Ctrl+Z / Ctrl+Y (also Ctrl+Shift+Z) undo and redo **every** change: knobs (one drag = one step), steps, drums, styles, Open, loop passes. Right-click ↶ lists the last steps with time; click one to jump back. 100 steps, this session. While a loop records, ↶ still takes back its last pass; a mic loop pass can be undone but not redone. Replaces the ↶ Style history files.
- **One save system (josy, #45, ui-cleanup D22/D23):** the top bar reads Styles · 💾 Save · 📂 Open · ⬇ Import · ⬆ Export. Save keeps the **complete sound** in the own recipe (both patterns, waveform, subs, envelopes, chords, chorus, chain) and it shows in 📂 Open → Own next to the built-in sounds and "Empty — start fresh"; 📁 Open folder shows `%APPDATA%\AudioSynth\recipes`. Import also takes old preset JSON files. The bottom preset row (Preset, Save/Load JSON, Save/Restore State) is gone; the mixer moved up. Own recipes no longer write `null` sections the schema rejects.
- **Crash-safe saving (josy, #43, app-settings D17):** the session saves itself 3 s after a change (at the latest every 60 s), not only on close. Writes are flushed to disk through a unique temp file and keep the previous good file as `session.bak`. A broken `session.json` is kept as `session.broken-<time>.json` and the backup is loaded. A crash saves the session, writes `%APPDATA%\AudioSynth\logs\crash-<time>.txt` (last 10 kept) and the crash message says "Your session is saved and comes back at the next start.". Starting AudioSynth a second time brings the open window to the front.
- **Audio outputs (josy, #52, PR #59):** the sound now follows the Windows default output when Windows switches (headset → speakers), without stopping the loop. A picker under Reset Audio chooses "Windows default (follows)" or a fixed device, saved in the session. MIC LOOP *Monitor* gets its own output that is always a headset ("Auto" = first headset, or pick one); the mic is no longer mixed into the main output, so speakers cannot feed back.
- **Reversed knobs (josy):** drag down / wheel down now turns a knob up. Set `Mouse:InvertKnobs` to `false` to switch back.
- **Recipe reload (P1.7):** "↻ New recipes" in the style popup downloads style recipes from the repo into the AppData cache, only on click, with progress, cancel and 30s timeout; broken files skipped, bundled recipes keep working offline.
- **Settings editor download (like PraxisRecorder):** ⚙ Settings now finds or downloads the real json-config-editor instead of opening an empty `appsettings.local.json`. It asks first, downloads the pinned release 0.4.6 from GitHub, checks the SHA256, stores it in `%ProgramData%\JsonConfigEditor\<version>` (or `%LOCALAPPDATA%\AudioSynth\tools\…`) and checks it again before every start. Missing .NET Desktop Runtime, download off (`Tools:AllowDownload`) or a blocked place fall back to the text editor with the reason in the status bar.
- **Drum kits (D21):** five synthesized kits — Standard (the original sound), Boom, Acid, Soft, Metal (English names since #48). Every style recipe suggests one (`lanes.drums.kit`); it plays with the preview, Back restores the old kit. Switch with "KIT ◀ Name ▶" in the drum group or the big KIT button in Simple. Saved in presets, the session and the style history. Decay times now follow the sample rate, so 48 kHz sounds like 44.1 kHz.
- **Sound Recipe foundation (P1.0, #6):** spec [docs/specs/sound-recipe.md](docs/specs/sound-recipe.md) (ready for phases 1–2, decisions D11–D16), open JSON schema `recipes/sound-recipe.schema.json` and 12 style recipes in `recipes/style/` (kids first, then beginner, German explanations with try-next tips). CI validates every recipe against the schema; a broken recipe fails the build. Recipes are explained, editable patches — click, play, understand why it grooves. Keep room for creativity; AI may not be necessary at all.
- **Architecture frame (P1.0b, #7):** `GrooveboxState` as single source of truth, parameter registry with stable addresses (`transport.bpm`, `bass.filter.cutoff`, …) carrying range, default, unit, plain kids name, technical name, capability and safety flag, commands with snapshot/undo as the only change path, and the app capability set (`acidCore, noteLoop, micLoop, drums, chords, chorus`; today also `reverb` and `highVox`). The cutoff knob is the proof slice and now changes the engine only via registry + command; audible behaviour unchanged. 
- **Recipe model (P1.1):** `SoundRecipe` model and `RecipeLoader`: structural errors reject in plain language, numbers clamp with warnings, scale lock folds notes with warnings. All 12 style recipes load.
- **Kids ceiling display (D19):** while a kids style limits the volume, the MASTER knob shows the ceiling.
- **Style card pictures:** each style popup card shows a drawn preview scene (rainbow, dino, robot, ...), own recipes get a music-note scene.
- **Simple/Advanced view:** toggle in the style bar, same state and loop; Simple shows big steps plus Tempo, Sound (cutoff) and Volume (master), Advanced is the full groovebox; switching loses nothing.
- **Style popup + #18 fixes:** Styles opens a popup with large picture cards (no scrolling, D18), slim bar stays. Preview syncs state from the player's knobs first so Back restores their values, applied values show on drive/accent/slide/cutoff knobs, noise ghost notes stay audible.
- **JSON import + save own (P1.6, #16):** import a recipe from file or clipboard into the own folder with the same validation, preview and undo as style buttons; save the current loop as an own explained recipe that survives restarts. Open JSON (D14): externally generated recipes work without code changes.
- **Style bar + preview card (P1.5, #13):** large style buttons at the top, kids first (green) then beginner, own recipes from the library, collapsible, an empty start one click away. Click previews with A/B toggle, card shows summary, substitutions in plain language and try-next tips; Apply commits as one undo step, Back restores pattern, drums, root and knobs exactly. Patterns and the kids master ceiling are bound to the engine; master knob stays the user's (D17).
- **Recipe apply path (P1.4):** `RecipeApplier` turns a resolved recipe into one command on the `GrooveboxState` with snapshot and exact undo, A/B preview with exact revert, recipe-unit to registry-unit mapping clamped to the app (BPM 60-200, resonance Q to 14), patterns carried in the plan for the engine binding, start at next bar. Master volume is always preserved (D17); a kids recipe yields a -12 dB master ceiling as a hard gate, even for a manipulated recipe.
- **Recipe resolver (P1.3):** `RecipeResolver` resolves a recipe against the app capabilities and returns an effective recipe plus a substitution report (native / approx / reduced, blocked only for safety). Reverb becomes chorus + longer release, delay becomes pattern echo in free steps, noise becomes hat/clap substitutes, HIGH Vox becomes a pling voice, FM metal becomes square + resonance/drive. Deterministic, original recipe unchanged, kids and beginner texts per substitution. All 12 style recipes resolve today, none blocked. Since then reverb (#65) and HIGH Vox (#71) are native; noise, delay and FM metal still use these fallbacks.
- **Recipe library (P1.2):** `RecipeLibrary` shows bundled recipes (`recipes/style/`, now shipped next to the exe), downloaded ones (`%APPDATA%\AudioSynth\recipes-cache\`, read only) and own ones (`%APPDATA%\AudioSynth\recipes\`) in one list. Same id: own beats downloaded beats bundled, and each entry carries its source (Built-in / Downloaded / Own). Order: style recipes kids → beginner in `INDEX.md` order, own recipes after them. Broken, invalid, unreadable or oversized files are skipped with a note; missing folders are normal. Master volume is preserved by recipes (spec D17).
- **Two note key layouts:** note names (C D E F G A B, sharps Q W V T U, as before) or piano row (A S D F G H J K = C…C, black keys W E T Z U), switched live with the new **⌨ Keys** button in the mixer; the session remembers the choice. Both lists are editable in ⚙ Settings (`ComputerKeyboard:NoteBindings` / `PianoBindings`, start value `ComputerKeyboard:Layout`).

### Changed
- **Waveform key:** `Tab` / `Shift+Tab` = next / previous waveform instead of `X`, which sat right next to the note key `C`. `X` is free for note bindings.

### Fixed
- **No sound on a broken output device (josy, #75):** when Windows cannot open the picked output (e.g. Realtek speakers failing with 0x88890004), the WaveOut fallback now opens the same device instead of the Sound Mapper, which played somewhere else or nowhere. If both fail, the status bar says "No sound: <device> fails in Windows …" and AudioSynth keeps retrying, also right away when Windows reports a device change, so sound comes back by itself.
- **Knob click flash (josy, #76):** a click on a knob now lights up the knob's own dial ring in green for a moment, instead of a white rectangle around the whole knob with its title and value. Buttons keep the frame.
- **Groove 💾 Save button (#63):** its white text was unreadable on the light group; it has a dark background now.
- **Mixer row at the bottom (josy):** ACID and MIC LOOP covered the mixer column (#26/#30). The six mixer knobs, ⌨ Keys and ? help are now one row at the bottom; the visualizers are 28 px flatter, ACID and MIC LOOP start at the top right. The style preview card moved to the top, so the mixer stays usable during a preview. The drum KIT row no longer overlaps the FX line.
- **"↻ New recipes" moved into the style popup (josy):** it covered the Simple/Advanced buttons; after a download the popup reopens with the new styles.
- **Undo, redo and previews (#28):** a knob set in code no longer echoes a new undo entry or clears redo; the guard now lives in `CommandHistory` (`IsApplying`) for every knob.
- **Own recipes (#28, D20):** saving or importing a used name becomes "Mein Loop 2" instead of overwriting; the style popup pages ◀ ▶ (15 per page).
- **Simple view (#28):** the Sound slider is logarithmic, the sliders follow the knobs without writing back, the big steps show the playhead.

## [v0.4.0] — GUI prerelease
First step of the GUI refactor: a new layout that groups what belongs together. The bigger refactor items in [ROADMAP.md](ROADMAP.md) (panels, transport bar, dark theme, undo) follow.

### Added
- **MIXER row** at the bottom with every volume in one place: `BASS`, `KEYS/MIDI`, `DRUMS`, `CHORDS`, `MIC LOOP`, `MASTER`. Right-click = mute / off.
- **KEYS/MIDI** volume: level of the notes you play live (computer keys, later a MIDI keyboard). Saved in presets as `KeysVol` (older presets: 100 %).
- **Track switch** `BASS | DRUMS` above the steps: BASS shows the lanes NOTE / GATE / ACCENT / SLIDE / OCT, DRUMS shows KICK / SNARE / HAT / CLAP and `● REC 3`.
- `? Keys and help` button with all keys and mouse actions; key hints on the buttons (`● LOOP 1`, `● REC 3`) and as tooltips.

### Changed
- `BASS` (was SEQ VOL) only sets the sequencer / note loop bass line; live keys follow `KEYS/MIDI` alone, so muting BASS no longer mutes your playing.
- **One color per sound source** on knobs, step buttons and the mixer: bass voice orange, acid yellow, drums red (all four drums the same), chords / keys teal, chorus purple, mic pink, BPM / master gray.
- **Chain** (arrangement) moved into the sequencer; the bottom bar keeps presets and state.
- Column 3 shows the drum levels and the FX (chorus, chord progression); `MASTER` and the other volumes moved to the mixer.
- Titles: "1. Bass Sound", "2. Sequencer", "Pattern A" / "Pattern B" (without "Acid Drive" / "Bounce").

### Fixed
- Switching from DRUMS to the BASS track now disarms drum `● REC`, so hits are never recorded while the REC button is hidden.
- The first note after start or "Reset Audio" no longer blips at full level when BASS or KEYS/MIDI is muted or low.

### Removed
- The key log box, the permanent help text (now behind `? Keys and help`), the arp range (`0, 12, 2` / Arp to Steps — the NOTE lane and the note loop do this better) and the header mode label.

---

## [v0.3.0] — Acid Core, Note Loop, Mic Loop, App Settings
### Added
- **Acid core (v0.3.0)**, spec [docs/specs/acid-core.md](docs/specs/acid-core.md):
  - Per step: **accent**, **slide**, **octave** (−1/0/+1) and **gate length**, edited with the new lane switch `NOTE | GATE | ACCENT | SLIDE | OCT` above the step grid (left/right click). Accent, slide and octave marks show on the step buttons in every lane; accented steps get a yellow border. The NOTE lane shows note names and works as before.
  - **Accent**: +6 dB and extra filter envelope with a shorter filter decay; consecutive accents stack into a sweep that gets brighter and squelchier. `ACCENT` knob (0–100 %, right-click = accents off).
  - **Slide**: the step ties into the next one and glides to its pitch without retriggering; `SLIDE` knob 10–200 ms (same time for any interval). A slide into a rest holds the note for the full step. Overlapping keys on the computer keyboard glide too.
  - **Swing** knob 50–75 %; bass, drums (also free-running) and chords follow the same clock.
  - **Drive** knob before the filter (tanh, level-compensated).
  - **BPM knob** (60–200, double-click = 125) replaces the BPM slider.
  - New 4th knob column **4. ACID** (`ACCENT`, `SLIDE`, `DRIVE`, `SWING`, `BPM`, `SEQ VOL`); the window is wider (fits 1366 px).
  - **SEQ VOL** knob: level of the bass line (sequencer and keyboard), right-click = mute; saved in presets as `SeqVol` (older presets: 100 %).
  - **Preset v3** with per-step accents/slides/octaves, swing, drive, accent amount and slide time; v1/v2 presets load without accents, straight, no drive. The factory preset "Classic 303 Acid" has a real acid line (accents, slides, octave jump).
- **Note loop (v0.3.1)**, spec [docs/specs/loop-pedal.md](docs/specs/loop-pedal.md) phase 1: `● LOOP` button and key `1` record live playing into the 16 steps of the current Pattern A/B. REC → PLAY → DUB → PLAY …, starts on step 1 of the next bar (blinking while armed; starts the sequencer if stopped), hold 1 s = clear, `Ctrl+Z` / `↶` = undo the last pass. Notes go to the nearest step, the gate comes from how long the key was held, overlapping keys set slide, pitch is stored relative to the current transposition. Overdub replaces only the steps you play. While a key is held the sequencer leaves the bass voice alone (live priority).
- **Mic loop (v0.3.2)**, spec [docs/specs/loop-pedal.md](docs/specs/loop-pedal.md) phase 2: new column **5. MIC LOOP** with `● MIC` (key `5`, same REC/PLAY/DUB/clear/undo), length 1/2/4 bars, `MIC GAIN` with level meter, `MIC VOL`, `FEEDBACK` (older layers fade per DUB pass, default −1 dB), `Follow slot`, `Monitor` and **Export WAV** (16-bit mono). One mic loop per pattern A/B. Latency is compensated automatically (output latency + capture buffer) plus the new setting `Audio:MicOffsetMs`. The microphone starts on first use; a blocked or missing microphone shows a message in the status bar and the rest of the app keeps working; a lost microphone is retried every 5 s and the loops are kept (also over "Reset Audio").
- **App settings** (`appsettings.json` next to the exe): startup behavior, audio output device, sample rate (44.1/48 kHz), latency, computer keyboard map as MIDI notes, window position. Layers: factory file < `%ProgramData%\AudioSynth\appsettings.json` (IT) < `%APPDATA%\AudioSynth\appsettings.local.json` (user) < IT `Locked`. Broken or invalid settings never stop the app; the status bar says what was skipped.
- **⚙ Settings** button opens [json-config-editor](https://github.com/josy1024/json-config-editor) (descriptor `appsettings.editor.json`); changes apply live, audio changes restart the output with the current state kept.
- **Save State / Restore State** buttons: the complete state goes to `%APPDATA%\AudioSynth\session.json`. The state is also saved on close and restored at start (`Startup:RestoreLastSession`).
- **Presets v2 hold the complete state**: step gate lengths, sound shaping on/off, bypass of DRUM VOL / KICK / SNARE / HI-HAT / CLAP / CHORUS WET, and the octave. v1 presets still load.
- Spec [docs/specs/app-settings.md](docs/specs/app-settings.md).
- **Low-latency audio**: output via WASAPI shared mode at 30 ms (was `WaveOutEvent` with about 300 ms). Falls back to WaveOut at 100 ms if WASAPI cannot start.
- **Audio device recovery**: if the device fails during playback (e.g. headset unplugged), AudioSynth retries after 1 s, 2 s, 5 s and then every 5 s on the current default device. Pattern and knob settings survive. The status bar shows the audio state.
- **Test project** `audiosynth.Tests` (xUnit) with engine tests for the envelope, sequencer timing, presets, note queue and mix bus; CI now builds and tests the whole solution.
- Spec [docs/specs/stability-latency.md](docs/specs/stability-latency.md).

### Changed
- Keys `1` (note loop), `2` (play the selected drum — KICK / SNARE / HAT / CLAP; with `● REC` it records the hit), `3` (drum `● REC` on/off; hold 1 s = clear the selected drum's 16 steps, `Ctrl+Z` brings them back) and `5` (mic loop), also on the number pad, are reserved and cannot be note keys.
- Holding a loop key to clear can be undone with `Ctrl+Z` / `↶`.
- **Mouse**: the scroll wheel changes the knob or step button under the pointer (it no longer goes to the control that has the focus). Knobs also change with right button + drag up/down; a right click without moving still bypasses. Step buttons: wheel or right-drag moves the value of the selected lane (note ±1 semitone, gate ±10 %, accent/slide on/off, octave; drum lanes: hit on/off); a right click without moving does what it did before.
- **Mic level** was far too low: `MIC GAIN` now goes up to +48 dB and starts at +18 dB, the mic uses its loudest channel instead of the average, the mix no longer takes 6 dB off the mic, and `MIC VOL` goes to 200 % (default 100 %). The meter shows dB (−60 … 0) with a yellow target mark at −12 dB.
- **Column 3 is now "Drums & FX"**: the buttons *DRUM MACHINE*, *STEREO CHORUS* and *CHORDS* are gone. Right-click on `DRUM VOL`, `CHORUS WET` or the new `CHORD VOL` knob switches that part off and on (shown as BYPASS). A new FX section holds `SEQ VOL`, `CHORUS WET`, `CHORD VOL` and the chord progression; the chord volume slider became the `CHORD VOL` knob. `MASTER VOL` moved to column 4 (where `SEQ VOL` was). Presets keep their meaning: an old "drums off" / "chorus off" / "chords off" loads as a bypassed knob.
- Holding `● REC` for 1 s clears the selected drum's 16 steps, like holding key `3`.
- Group titles show their "&" again (they were swallowed as a keyboard shortcut marker).
- Loop switches say in the status bar what happens next (armed, recording, playing back, overdub); the `● MIC` button counts the bars while recording.
- The BPM range is 60–200 (was 70–175).
- Presets are clamped on load (every value into its knob range); a broken preset file shows a message instead of crashing. Presets and the session are written atomically.
- The draft `config/appdata.example.json` became the shipped `appsettings.json`; unused keys (`DraftOnly`, `Theme`, `Language`, `BaseMidiNote`) removed.
- **Mix bus**: -6 dB headroom and a tanh soft limiter instead of a hard clamp, so bass + drums + chords no longer clip harshly.
- **Anti-aliasing (PolyBLEP) on by default**, also for new and factory presets.
- **Master volume defaults to 100 %** (was 85 %) to make up for the headroom.
- Note events go into a queue in the audio engine and are applied at the start of each audio block; the extra polling thread (`Thread.Sleep(1)`) is gone.
- Step lights and arrangement display are updated by the UI timer; the audio thread no longer calls into the UI.
- Right-click bypass only on knobs with a clear "effect off" meaning (cutoff, resonance, env depth, sub mixes, drum volumes, chorus wet). Envelope times, sub pitches and master volume have no bypass anymore.
- `NoteCommand` cleaned up: old FM fields and unused `SynthEngine` methods removed.

- **CLAP knob** in the drum section, next to KICK / SNARE / HI-HAT (default 85 %, right-click mutes, saved in presets as `ClapVol`; older presets load with 85 %). The five drum knobs are now slightly narrower to fit in one row.

### Fixed
- Un-bypassing SUB1 MIX / SUB2 MIX (or switching sound shaping back on) did not bring the sub back: the bypass overwrote the stored mix level with 0, and the sub came back out of phase with the main oscillator. The mix level is now kept separately and the sub phases keep running while silent.
- Bypassing envelope, pitch or master knobs showed `[OFF]` and locked the knob without changing the sound.
- "Reset Audio" lost the patterns, the drum grid, envelope values, drum master volume, chord settings and bypass states, and overwrote the snare and hi-hat volumes from a hidden, unused knob.
- "Reset Audio" read the sound-shaping state from the button text.

---

## [v0.1.0]
### Added
- **PO-32 Inspired Drum Step Recorder & Clap Voice**: Added synthesized 3-burst `Clap` voice and a `4 × 16` editable drum step grid (`KICK`, `SNARE`, `HAT`, `CLAP`, `● REC`) with live `Space` / click punch-in recording in `DrumMachine` and `KeyPlayerForm`.
- **Polyphonic Chord / Pad Layer (`PolyChordSynth`)**: 4-voice detuned Saw pad with 12 dB LPF, Pad ADSR, `Chord Vol`, and 4 progression modes (`Minor Pad`, `Acid Fifths`, `Deep 7th Pad`, `Octave Unison`) synced to bar boundaries and transposition.
- **Arrangement Chains (`ArrangementMode`)**: Automatic bar-level switching (`Manual`, `Chain: A -> B`, `Chain: A -> A -> B -> B`, `12-Bar (Root -> 4th -> 5th)`).
- **Factory & JSON Presets (`PresetManager`)**: 4 factory presets plus `Save JSON...` / `Load JSON...` for full Groovebox state persistence.
- **Full Dual ADSR & Filter Controls**: Exposed `FLT ATK`, `FLT SUS`, `AMP ATK`, `AMP DEC`, `AMP SUS`, bipolar `ENV DEPTH` (`-6.5..+6.5 oct`), `24dB / 12dB LPF` slope toggle, and a live dual-envelope meter (`pnlEnvMeter`).
- **Spectrum Cutoff Marker**: Live dashed `LPF <Hz>` cutoff frequency line rendered on `SpectrumViewer`.
- **Shift / Ctrl ("Between-Step") Fine Tuning**: `KnobControl.SnapToInteger` snaps pitch knobs (`-24..+24 st`) to whole semitones normally and enables fine micro-pitch / fractional tuning when holding `Shift` or `Ctrl`.

### Changed
- Replaced overlapping WinForms `ToolTip` popups and spectrum overlay with the dedicated `lblStatusBar` below `WaveformViewer` and `SpectrumViewer`.
- Fixed Group 2 (`grpSequencer`) vertical spacing (`trackBarBpm.AutoSize = false`) and shortened sub-wave dropdown labels to prevent clipping.
- Upgraded `DrumMachine` Kick synthesis (`220 Hz → 52 Hz` sweep + `Math.Tanh` saturation + attack click) for clear audibility.

### Fixed
- Fixed `NullReferenceException` on startup when `cboFactoryPreset` triggered `ApplyPreset` before `BuildInteractiveStepButtons()` initialized `stepButtons[]`.
- Filtered modifier keys (`Shift`, `Ctrl`, `Alt`, `Win`) from `KeyUp` history logging.

---

## [v0.0.7]
### Added
- 5 selectable drum groove patterns (`House (4-on-Floor)`, `Acid / Electro`, `Breakbeat`, `Half-Time`, `Minimal`) with closed & open hi-hat synthesis
- Independent drum master, kick, snare, and hi-hat volume knobs with right-click bypass support
- Free-running drum clock in `MasterGrooveboxProvider` so drums play even when the bass sequencer is stopped
- Dedicated status bar (`lblStatusBar`) displaying live knob values and parameter descriptions
- Connected planning & release structure (`docs/ideas/`, `docs/specs/`, `ROADMAP.md`, `RELEASING.md`) and automated `CHANGELOG.md` release-note extraction in `.github/workflows/release.yml`

### Changed
- Updated `KnobControl` status formatting and light-theme label contrast
- Re-apply current UI knob and toggle settings on `Reset` (`ApplyEngineSettings`)

### Fixed
- Respect knob bypass state on drum and chorus volume controls

---

## [v0.0.6]
- Release tagged `v0.0.6` (GUI fixes and knob/bypass updates)

## [v0.0.5]
- Release tagged `v0.0.5`

## [v0.0.4]
- Maintenance / incremental release

## [v0.0.3] — Acid Bass Groovebox & Subtractive Sound Shaping
### Added
- Subtractive Synth Engine with PolyBLEP anti-aliased Sawtooth & Sub-Oscillator (-12st)
- 24 dB/oct Resonant State Variable Low-Pass Filter (SVF) with soft saturation
- Dual independent ADSR envelopes (Filter Envelope modulating cutoff frequency & Amp Envelope)
- Sample-accurate 16-Step Sequencer with Pattern A/B switching and real-time +5 semitones (4th) pitch transposition
- Clock-synced 808-style rhythm drum engine (synthesized Kick, Snare, Hi-Hats)
- Stereo Modulated Delay Chorus (10–30ms, dual quadrature LFOs) for stereo widening
- Relaunched 3-panel UI: Sound Shaping, Sequencer & Performance, Backing Drums & Master FX

## [v0.0.2]
- Added `VisualizationSampleProvider`

## [v0.0.1]
- Initial Release
