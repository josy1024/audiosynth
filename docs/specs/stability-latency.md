# Spec: Stability & Latency

- **Status:** `shipped` *(v0.3.0; manual checks still open, see Verification)*
- **Idea:** *(none — from the project analysis, 2026-12-16)*
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md) → v0.1.1
- **Target Release:** `v0.1.1` (tracked in [CHANGELOG.md](../../CHANGELOG.md))

## Goal

AudioSynth is playable without a noticeable delay, never goes silent without telling the user why, and no longer clips hard when bass, drums and chords play together. The engine gets a clean threading model and a test project, so v0.2.0 (settings) and v0.2.1 (MIDI) build on solid ground.

## Non-Goals

- No new sound features (accent/slide, drive knob, new FX): that is v0.3.0.
- No GUI layout changes or `KeyPlayerForm` split: that is v0.4.0.
- No settings file: latency, device and sample rate stay constants in code until v0.2.0.
- No audio device selection in the UI: always the Windows default device.
- No following a *changed* default device while the old one still works (e.g. user switches the default in Windows). Only an actual failure triggers recovery.
- No ASIO and no WASAPI exclusive mode.
- Knob parameters (cutoff, volumes …) keep being written directly from the UI thread. Single `float`/`double`/`bool` writes are atomic; routing every knob through the queue is not worth it now.

## Current State (what this spec fixes)

| # | Problem | Where |
|---|---|---|
| 1 | `WaveOutEvent` with its default `DesiredLatency` of 300 ms: key → sound feels late | `SynthEngine` constructor and `Reset()` |
| 2 | No `PlaybackStopped` handler: unplugging the headset leaves the app silent until "Reset Audio" | `SynthEngine` |
| 3 | `StepTriggered`, `ArrangementChanged`, `DrumFreeRunStepTriggered` fire on the audio thread; the form calls `BeginInvoke` from there on every step (allocations, empty `catch {}`) | `StepSequencer.AdvanceSample`, `MasterGrooveboxProvider.Read`, `KeyPlayerForm.WireSequencerStepEvent` |
| 4 | A `Task.Run` thread polls the note queue with `Thread.Sleep(1)`: CPU wake-ups, timing jitter, a third thread touching the voice | `KeyPlayerForm.ProcessNoteCommands` |
| 5 | Bass + drums + chords summed at full level, then `Math.Clamp(-1, 1)`: harsh digital clipping | `MasterGrooveboxProvider.Read` |
| 6 | PolyBLEP anti-aliasing off by default: aliasing on higher notes ("grumpy 8-bit") | `MonoBassVoice.UseAntiAliasing`, `GrooveboxPreset.UseAntiAliasing` |
| 7 | Leftovers from the old FM synth: `NoteAction.UpdateFmMultiplier`, `NoteCommand.FmMultiplier`, `SynthEngine.UpdateAllVoicesFmMultiplier` (sets resonance!) | `NoteAction.cs`, `SynthEngine.cs` |
| 8 | Sound-shaping state read back from the button text (`Text.Contains("BYPASSED")`) on reset | `KeyPlayerForm.cs` (`Reset_Click`) |
| 9 | No tests; `dotnet.yml` builds only | — |
| 10 | **Bypass bug:** every knob can be bypassed with a right-click (`KnobControl.OnMouseDown`), but only 10 of the 20 visible knobs change the sound when bypassed. The other 10 show `[OFF]`, lock the knob and change nothing: `FLT ATK`, `FLT DECAY`, `FLT SUS`, `AMP ATK`, `AMP DEC`, `AMP SUS`, `AMP REL`, `SUB1 PITCH`, `SUB2 PITCH`, `MASTER VOL`. A 21st knob, `knobSnareHatVol`, was never added to the form, but "Reset Audio" still read it and overwrote the SNARE and HI-HAT volumes. |
| 11 | **Reset Audio loses state:** the new engine got default patterns, the default drum grid, no drum master volume, no filter/amp envelope values except release, no chord settings, and no drum/chorus bypass | `KeyPlayerForm.ApplyEngineSettings` | `KnobControl.cs`, `KeyPlayerForm.Designer.cs`, `KeyPlayerForm.cs` |

## Grill Log (Resolved Decisions)

- **Decision 1:** Output via NAudio `WasapiOut` in shared mode, event-driven, 30 ms latency. If WASAPI fails to initialize, fall back to `WaveOutEvent` with `DesiredLatency = 100`, `NumberOfBuffers = 3` and say so in the status bar.
  *(Why: shared mode works with any device and other apps; 30 ms feels immediate for a bass synth; the fallback keeps old drivers working.)*
- **Decision 2:** Recovery recreates only the output device, never the `MasterGrooveboxProvider`. Pattern, knobs and sequencer position survive.
  *(Why: today `Reset()` builds a new provider and the form re-applies the UI; recovery should be invisible except for a status line.)*
- **Decision 3:** Recovery is triggered by `PlaybackStopped` with an exception (not by a normal stop). Retries at 1 s, 2 s, 5 s, then every 5 s while the app runs. Each attempt runs on the UI thread via a WinForms timer, never inside the NAudio callback.
  *(Why: disposing the device inside its own callback can deadlock; a timer keeps it simple and testable.)*
- **Decision 4:** The audio thread never calls into the UI. The sequencer stores its state in `volatile` fields (`CurrentStepIndex`, `ArrangementVersion` counter); the existing 33 ms `envMeterTimer` reads them and updates step buttons and arrangement UI when they changed.
  *(Why: no allocations or marshalling on the audio thread; 30 fps is plenty for step lights.)*
- **Decision 5:** `StepTriggered` and `BarStarted` stay as audio-internal events (drums and chords subscribe to them inside the audio thread). The form no longer subscribes to them.
- **Decision 6:** Note commands go into a `ConcurrentQueue<NoteCommand>` owned by `MasterGrooveboxProvider`. `Read()` drains it at the start of each block before rendering. The `ProcessNoteCommands` thread and its `CancellationTokenSource` are removed.
  *(Why: one owner for the voice; notes land at block boundaries (≤ about 10 ms with WASAPI) instead of 1 ms polling plus scheduler jitter; MIDI in v0.2.1 uses the same queue.)*
- **Decision 7:** Mix bus: `sum × 0.5` (-6 dB headroom) → `MasterVolume` → soft limiter `tanh(x)` → final `Math.Clamp` as a safety net only.
  *(Why: tanh rounds peaks instead of cutting them; the clamp should never be reached in normal use.)*
- **Decision 8:** Anti-aliasing default becomes `true` in `MonoBassVoice`, `GrooveboxPreset` and the checkbox. Saved presets keep their stored value; factory presets get `true` except one that is meant to sound lo-fi (if any).
- **Decision 9:** `NoteCommand` keeps only what is used: `Action` (`NoteOn`, `NoteOff`, `UpdateNote`), `Source` (the `Keys` value for now), `Frequency`, `WaveType`. Unused `NoteAction` values and `SynthEngine` methods are deleted; used ones are renamed to what they do (e.g. `UpdateAllVoicesFmMultiplier` → `SetResonance`).
  *(Why: the MIDI spec extends `NoteCommand` with velocity and source identity; it should not inherit FM names.)*
- **Decision 10:** UI state that the engine owns is read from the engine (e.g. `BassVoice.SoundShapingEnabled`), never parsed from control text.
- **Decision 11:** New test project `audiosynthSOL/audiosynth.Tests` (xUnit, `net10.0-windows`), run by `dotnet.yml`. Engine classes are tested directly without a sound device.
- **Decision 12 (bypass contract):** Bypass means **the knob's effect is switched off**; un-bypass switches it back on with the knob's value unchanged. A knob offers bypass only if "effect off" has a clear meaning: new property `KnobControl.CanBypass` (default `false`). Right-click on a knob without bypass does nothing.
  *(Why: answer to open question 1; a knob that shows `[OFF]` but still sounds the same is the bug.)*

  | Knob | Bypass | "Effect off" means |
  |---|---|---|
  | CUTOFF | yes | filter fully open (as today) |
  | RESONANCE | yes | no resonance peak (as today) |
  | ENV DEPTH | yes | filter envelope has no effect (as today) |
  | SUB1 MIX, SUB2 MIX | yes | sub oscillator silent (as today) |
  | DRUM VOL, KICK, SNARE, HI-HAT | yes | that drum voice / the drums muted (as today) |
  | CHORUS WET | yes | chorus dry (as today) |
  | FLT ATK, FLT DECAY, FLT SUS, AMP ATK, AMP DEC, AMP SUS, AMP REL | **no** | an envelope stage has no "off"; ENV DEPTH already switches the filter envelope off |
  | SUB1 PITCH, SUB2 PITCH | **no** | a pitch has no "off"; SUB MIX switches the sub off |
  | MASTER VOL | **no** | would mute everything by accident |
- **Decision 12b:** The unused `knobSnareHatVol` (never on the form) is deleted. *(Found during implementation.)*
- **Decision 12c:** "Reset Audio" takes a snapshot of the current state (knobs, both patterns with gate lengths, drum grid, toggles, chord settings, sound-shaping state) and pushes all of it into the new engine; every knob runs its own handler, so bypass is included. *(Found during implementation: Current State #11.)*
- **Decision 13:** Presets keep storing the bypass flags they store today. Loading an old preset that has no flag for a knob leaves it not bypassed.
- **Decision 14 (loudness):** `MasterVol` default becomes 100 % (was 85 %) in `GrooveboxPreset`, the knob default and the factory presets, to make up for the -6 dB headroom. *(Answer to open question 2.)*
- **Decision 15 (latency):** 30 ms. *(Answer to open question 3.)*
- **Decision 16 (feedback):** audio state messages go to the status bar only, not to the history box. *(Answer to open question 4.)*
- **Decision 17 (broken output device, josy 2026-12-20, #75):** The output stays on the picked device (or the Windows default it follows). If WASAPI fails, the WaveOut fallback opens **that same device**, never the Sound Mapper. If both fail, the status bar says plainly that there is no sound, which device fails in Windows, and what to do: "No sound: <device> fails in Windows (<error>). Pick another output or restart Windows audio. Retrying…". The app keeps retrying (Decision 3 delays) and also right away when Windows reports a device change, so sound comes back by itself. No silent switch to another device. Refines Decision 1.

## Behavior & Design

### Audio / Engine

**Output (`SynthEngine`)**
- `CreateOutput()` builds `WasapiOut(AudioClientShareMode.Shared, useEventSync: true, latency: 30)`, falls back to `WaveOutEvent` (100 ms, 3 buffers) on exception, subscribes `PlaybackStopped`, calls `Init` with the existing `VisualizationSampleProvider` and `Play`.
- `PlaybackStopped` with `e.Exception != null` → set `State = AudioState.Lost`, raise `AudioStateChanged` (marshalled by the form), start the retry timer.
- Retry: dispose the old output (guarded, exceptions logged), `CreateOutput()`. On success `State = Running`, stop the timer.
- `Reset()` (button "Reset Audio") keeps its current meaning (new provider, re-apply UI) but uses `CreateOutput()`.
- Sample rate: 44,100 Hz as today. WASAPI shared mode resamples if the device runs at 48 kHz.

**Command queue (`MasterGrooveboxProvider`)**
- `public void Enqueue(NoteCommand c)` — called from the UI thread (and later MIDI).
- `Read()` → `while (queue.TryDequeue(out c)) Apply(c);` before the sample loop.
- `Apply` calls `BassVoice.NoteOn/NoteOff`, sets `Frequency` / `Waveform`, exactly what `SynthEngine.NoteOn/NoteOff/UpdateNote` do today.

**Sequencer state for the UI (`StepSequencer`, `MasterGrooveboxProvider`)**
- `volatile int currentStep` (already exists as `CurrentStepIndex`; make the backing field `volatile`).
- `volatile int arrangementVersion`, incremented where `ArrangementChanged` is raised today.
- `ActiveStepIndex` on the provider stays (covers the drum free-run clock); its backing field `drumFreeRunStep` becomes `volatile`.
- `DrumFreeRunStepTriggered` and `ArrangementChanged` events are removed.

**Mix bus (`MasterGrooveboxProvider.Read`)**
```
mix   = (bass + drums + chords) * 0.5f
out   = MathF.Tanh(mix * MasterVolume)
final = Math.Clamp(out, -1f, 1f)
```

### UI / Controls

- Step lights and arrangement UI: updated in the `envMeterTimer` tick only when `ActiveStepIndex` or `ArrangementVersion` differ from the last drawn value.
- Status bar (`lblStatusBar`) shows audio state changes: `Audio: WASAPI 30 ms`, `Audio: fallback WaveOut 100 ms`, `Audio device lost — retrying…`, `Audio restored`.
- "Reset Audio" button stays; it is the manual escape hatch.
- Anti-aliasing checkbox checked by default.
- Key handling unchanged, except `KeyDown`/`KeyUp` call `Groovebox.Enqueue(...)` instead of the form's own queue.
- `KeyPlayerForm_FormClosing`: stop the timer, `synthEngine.StopAndDispose()`; no `cts` anymore.

## Implementation Plan

- [x] Bypass fix (Decision 12): add `KnobControl.CanBypass`, set it on the 10 knobs in the table, ignore right-click otherwise; delete the unused `knobSnareHatVol` (12b)
- [x] Sound-shaping state from the engine, not from button text (Decision 10); Reset Audio restores the full state (12c)
- [x] Add `audiosynth.Tests` project to the solution and to `dotnet.yml` (`dotnet test`)
- [x] Tests first for the current behavior: ADSR stage timing, sequencer step length (125 BPM → 5,292 samples per 16th at 44.1 kHz), gate length, preset save/load round trip
- [x] Clean up `NoteCommand` / `NoteAction` / `SynthEngine` FM leftovers (Decision 9)
- [x] Move the note queue into `MasterGrooveboxProvider`, drain it in `Read()`, remove `ProcessNoteCommands` (Decision 6); test: commands enqueued before `Read()` take effect in that block
- [x] `volatile` step/arrangement state, timer-driven UI updates, remove audio-thread events to the form (Decisions 4–5)
- [x] Mix bus headroom + tanh limiter (Decision 7); test: worst case (all layers at max) never exceeds ±1.0 and is not hard-clipped for a single layer
- [x] Anti-aliasing default on (Decision 8); `MasterVol` default 100 % (Decision 14), also in [appsettings.json](../../audiosynthSOL/audiosynth/appsettings.json)
- [x] `CreateOutput()` with WASAPI + fallback, `PlaybackStopped` recovery with retry timer, status bar messages (Decisions 1–3)
- [x] CHANGELOG `## [Unreleased]`: Added / Changed / Fixed entries
- [ ] Mark the v0.1.1 items in ROADMAP.md done, set this spec to `shipped` on release

## Verification / Acceptance Criteria

- [x] Builds cleanly (`dotnet build`), no new warnings
- [ ] Tests pass (`dotnet test`), also in GitHub Actions *(17 pass locally; GitHub Actions not run yet)*
- [ ] **Latency:** a short key tap on the computer keyboard sounds immediately; side by side with v0.1.0 the difference is obvious
- [ ] **Device loss:** during playback with sequencer and drums, unplug the USB/Bluetooth headset → status bar shows "retrying", sound continues on the next default device within 5 s, pattern and knob settings unchanged, no crash; plug back in → app keeps running
- [ ] **No device at all** (all outputs disabled) → app starts, status bar says audio is unavailable, retries; enabling a device brings sound back
- [ ] **Short taps:** 20 quick key taps → 20 audible notes (the old `NoteOff` timer workaround still works with the new queue)
- [ ] **Long run:** 30 minutes sequencer + drums + chords → step lights stay in sync, memory stays flat (Task Manager), no growing UI lag
- [ ] **Mix:** all factory presets with drums and chords on, master at max → no harsh crackle; the loudest preset sounds saturated, not broken
- [ ] **Anti-aliasing:** high notes (Octave + 2, Saw) sound clean with the default setting
- [ ] **Bypass:** right-click on each of the 10 bypass knobs switches its effect off and on again, the value is kept, the sound changes audibly; right-click on the other 10 knobs does nothing
- [ ] Sound-shaping button state survives "Reset Audio"
- [x] Reset Audio button still works *(app keeps running, status bar shows WASAPI again; checked via UI Automation)*
