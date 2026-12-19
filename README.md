# audiosynth

* Draufklicken. Spielen. Verstehen, warum es groovt.
* a loop-first acid groovebox for kids and groovebox beginners: click a style picture, hear it, change it, make it yours
* solid, transparent, forgiving, robust - no account, no feed, offline by default; AI may not be necessary at all
* open Sound Recipes (JSON): explained, editable patches, import your own, save your loop as a recipe

* transparency and open - i want to share progess

* [CHANGELOG](CHANGELOG.md)

![FRONTEND: Audio Synth Player](doc/audioSynthPlayer.png)

## Screenshots - 2026-12

![AudioSynth 2026-12](doc/Screenshot-2026-12.png)

![Style selection 2026-12](doc/Screenshot-2026-12-presets.png)

## Documentation

* [CHANGELOG.md](CHANGELOG.md)
* [README.md](README.md)
* [ROADMAP.md](ROADMAP.md)
* [RELEASING.md](RELEASING.md)
* [Prompts.md](Prompts.md)
* [AGENTS.md](AGENTS.md)

## why

* sound playground for me and the kids
* i like coding :-) improve make c# .net10 coding skills
* test code generation, test github workflows

## features

* wave forms (sine,Sine,Saw,Square,Triangle,FM)
* keyboard input keydown + keyup (show last 10 notes)
* main tones CDEFGA(H|B)
* half tones with strg/alt (CDFGA) => 12 buttons
* octave switching with controlled by previous track and next track
* UX - waveform switching with Tab / Shift+Tab; two note layouts (note names or piano row), switched with the ⌨ button
* visualizer

## planned

* [ROADMAP](ROADMAP.md)

## Input Device

* Computer-Keyboard Inputs
![Mini Keyboard Example png](doc/mini-keyboard-example.png)

## CODE Core Components

* [Project CSPROJ](audiosynthSOL/audiosynth/audiosynth.csproj)
* [ADSR: Attack, Decay, Sustain, Release](audiosynthSOL/audiosynth/ADSR.cs)
* [VoideProvider Fuctions: Saw, Square, Triangle, Sine, Noise, FM](audiosynthSOL/audiosynth/VoiceProvider.cs)
