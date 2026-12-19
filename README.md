# audiosynth

* audiosynth is a simple keyboard pressed audio tone generator
* play and tryout different sounds - playground/sandboxing
* it uses simple software synthisizer technics creating audio with the Naudio Library

* transparency and open - i want to share progess

* [CHANGELOG](CHANGELOG.md)

![FRONTEND: Audio Synth Player](doc/audioSynthPlayer.png)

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
