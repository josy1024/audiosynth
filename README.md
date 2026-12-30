# audiosynth

* Draufklicken. Spielen. Verstehen, warum es groovt.
* a loop-first acid groovebox for kids and groovebox beginners: click a style picture, hear it, change it, make it yours
* solid, transparent, forgiving, robust - no account, no feed, offline by default; AI may not be necessary at all
* open Sound Recipes (JSON): explained, editable patches, import your own, save your loop as a recipe

* transparency and open - i want to share progress

* [CHANGELOG](CHANGELOG.md) · [ROADMAP](ROADMAP.md) · **[LearningSynth: learn by playing](docs/learning/LearningSynth.md)**

## Screenshots - 2026-12

Advanced view, before the NATURAL knob landed next to ROOM:

![AudioSynth 2026-12](docs/images/Screenshot-2026-12.png)

Style popup: click a picture, hear the style, Apply or Back:

![Style selection 2026-12](docs/images/Screenshot-2026-12-presets.png)

## features

* 19 style recipes incl. the rock styles Vollgas and Garagen-Krach, DnB Downhill, Fahrrad-Flitzer (D49) and Rückenwind (D136) and the jazz styles Katzen-Jazzclub and Nachtcafé (D56) with picture cards (kids first, then beginner), preview with A/B, Apply / Back, plain-language explanation and try-next tips
* Simple / Advanced views over the same loop and state (one button or F2): Simple is big steps plus Tempo, Sound, Volume; Advanced is the full groovebox
* SIMPLE for kids: track pictures (whale = Bass, drums, bell, hands) that play their sound on click, beats numbered 1 · 2 · 3 · 4, a style card with ◀ ▶, kit and slider pictures, Music and Drums switches, 🎲 Surprise, Reset Drums / Clear All, steps that light up as they play and a moving background for every style
* acid bass sequencer: 16 steps, accent, slide, gate, octave, swing (16ths or jazz 8ths), drive, resonant filter, pattern A/B, arrangement chains
* drums: kick, snare, hat (closed/open per step), clap; nine synthesized kits (Standard, Boom, Acid, Soft, Metal, Jazz, 8-Bit, Trap, Garage) with TUNE, DECAY and DRUM DRIVE for the whole kit, built-in grooves, save your own groove
* NATURAL knob: 0 = the classic drum sound, exactly; more = human Feel timing, accents and quiet ghost notes, a little pitch/decay variation per hit, click-free re-triggers, real drum filters, 808-style hat, richer snare/kick/clap, stereo placement with room send, kick ducks the bass (sidechain)
* ROOM reverb knob and stereo chorus; styles with reverb get real reverb; rest the mouse on ROOM for SIZE, DECAY, MIX, PRE-DLY
* NOISE knob with Rain/Wind/Air/Metal type button: styles that ask for weather get their real noise bed
* HIGH Vox: styles with a high line sing it with a synthetic choir voice (Wald am Morgen, Kirschblätter im Wind, Weltraum Schweben, Regen auf Blechdach)
* HIGH track ([guide](docs/guides/high-track.md)): switch BASS | HIGH | DRUMS to edit the high line step by step, play it live on the keys and record a HIGH loop over the bass; VOWEL, VIBRATO, BRIGHTNESS, ATTACK, RELEASE, HARMONY and VOX VOL; sung by Vox or played on an E-Piano with chords
* ECHO: tempo-synced ping-pong echo on bass, HIGH and chords, one knob; METAL: a ringing FM strike on the bass (Robot, Fireworks)
* chords with progressions, as soft pad or E-Piano, held or in a rhythm (Charleston, Offbeats, Quarters)
* note loop (REC / PLAY / DUB) and mic loop with clear states: grey Sing!, amber Ready… countdown (not recording yet), red RECORDING (also on top), green Playing; in SIMPLE the tile splits into + On top (keeps the take, stops after one round) and New (replaces it, undo brings it back); mic loop WAV export; the whole song recorded live as WAV (Export → Song)
* one save system: Save · Open · Import · Export, your sound is an own recipe JSON, never overwritten; one undo/redo for every change
* recipes are open JSON: import from file or clipboard, download new styles on click, externally generated recipes work without code changes
* oscilloscope + spectrum with display auto-gain: quiet fills the height, loud stops short of the edge, silence stays flat
* computer keyboard playing, two note layouts (note names or piano row with 19 keys, L Ö Ä and O P Ü included), waveform with Tab / Shift+Tab
* audio follows the Windows default output, or pick a fixed device; mic monitor always on a headset, so speakers cannot feed back
* crash-safe autosave of the session, settings in `appsettings.json` with a ⚙ editor (dark or light look)

## controls worth knowing

* Stop stops everything: bass, chords, HIGH, drums and the noise bed; drum keys and pads still play their hit
* picking a style switches bass, drums, chords and HIGH back on (MASTER stays as it is)
* hold NOTE / GATE / ACCENT / SLIDE / OCT for a second = reset that lane; hold BASS / HIGH / DRUMS or one drum = empty it; ↶ brings it back
* right-click a knob = off / mute (red OFF dot, value stays, turning still works); right-click MASTER = mute everything, right-click again = exact level back
* NOISE knob + type button (Rain/Wind/Air/Metal): weather bed under the loop, plays with the transport, fades out on Stop
* HIGH next to BASS above the steps: the steps, the keys and loop 1 now work on the HIGH voice; BASS switches back
* hover ROOM for half a second (Advanced): a small panel with the room details
* drag or mouse wheel turns knobs; a click lights the knob ring
* Ctrl+K or `>_` in the top bar (Advanced): type a word, Enter shows where the control is or opens the setting
* `? Help` in the top bar (or F1) shows the learning path with your progress, and opens the [key list](docs/learning/keys.md) and the lessons online, translated into your Windows language; click the status bar or press F3 for the last messages

## status

* Phase 1 Sound Recipes: done in code, kids test with a real child still open
* Phase 2 sound enablers: done - ROOM, NOISE, ECHO, METAL, HIGH Vox with its own track and loop, Natural drums; every style recipe plays natively, no fallback left
* Phase "Understand" (SIMPLE): pictures, style card, Surprise, backgrounds, Music/Drums switches and the "What happens if …?" learning path done; missions next
* next: more mic loops, see [ROADMAP](ROADMAP.md)
* v0.13.1 is released (Copy a pattern), see [CHANGELOG](CHANGELOG.md) and [Releases](https://github.com/josy1024/audiosynth/releases)

## Documentation

* [docs/learning/LearningSynth.md](docs/learning/LearningSynth.md) - four first experiments, then 19 step-by-step lessons, one per style, plus loop, drum and recipe labs
* [docs/guides/high-track.md](docs/guides/high-track.md) - how to use the HIGH track, feature by feature
* [docs/PRODUCT.md](docs/PRODUCT.md) · [docs/DESIGN.md](docs/DESIGN.md) · [docs/SECURITY.md](docs/SECURITY.md) - for whom, how it looks, what it does with your data (drafts)
* [CHANGELOG.md](CHANGELOG.md)
* [ROADMAP.md](ROADMAP.md)
* [RELEASING.md](RELEASING.md)
* [AGENTS.md](AGENTS.md) - working agreement for coding agents
* [Prompts.md](Prompts.md)

## why

* sound playground for me and the kids
* i like coding :-) improve make c# .net10 coding skills
* test code generation, test github workflows

## Input Device

* Computer-Keyboard Inputs
![Mini Keyboard Example png](docs/images/mini-keyboard-example.png)

## CODE Core Components

* [Project CSPROJ](audiosynthSOL/audiosynth/audiosynth.csproj)
* [ADSR: Attack, Decay, Sustain, Release](audiosynthSOL/audiosynth/Audio/Dsp/ADSR.cs)
* [VoiceProvider functions: Saw, Square, Triangle, Sine, Noise, FM](audiosynthSOL/audiosynth/Audio/Voices/VoiceProvider.cs)
