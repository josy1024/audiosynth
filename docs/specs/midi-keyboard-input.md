# Spec: USB MIDI Keyboard Input

- **Status:** `ready`
- **Idea:** `USB MIDI keyboard support`
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** `Later` *(moved from v0.2.1 on 2026-12-16; the device setting already exists in v0.2.0 App Settings)*

## Goal

Allow a standard USB MIDI keyboard to control the AudioSynth bass/lead voice as soon as the user
selects an available MIDI input. MIDI notes, velocity, sustain, and pitch bend will use the same
synthesis engine as the existing computer keyboard while remaining isolated from WinForms key handling.

## Non-Goals

- Polyphonic MIDI playback: the AudioSynth bass voice remains monophonic.
- Recording or exporting MIDI files.
- MIDI learn for controls or arbitrary CC-to-knob mapping.
- Automatic routing of MIDI messages to drums, chords, or the step sequencer.
- MIDI clock, transport, SysEx, and MPE support.
- Automatic hot-plug switching to a replacement device is outside the initial implementation.

## Grill Log (Resolved Decisions)

- **Decision 1:** Introduce a dedicated MIDI input service instead of handling device events in `KeyPlayerForm`.
  *(Why: MIDI parsing, threading, device lifecycle, and UI state are separate concerns.)*
- **Decision 2:** Normalize MIDI Note-On/Off and control messages into the existing command queue.
  *(Why: synthesis must remain owned by the existing background command processor rather than executing on the MIDI callback thread.)*
- **Decision 3:** Use MIDI note number 60 as middle C. Convert notes with equal-tempered tuning:
  `440 Hz * 2^((note - 69) / 12)`.
- **Decision 4:** The bass voice remains monophonic. The latest Note-On is the active pitch; Note-Off
  releases only when the released note is the active note or the sustain pedal is released.
- **Decision 5:** Sustain is implemented as MIDI CC 64. Values 64-127 hold notes; values 0-63 release them.
- **Decision 6:** Pitch bend is a center-relative bipolar value from -1.0 to +1.0 and defaults to a
  +/-2 semitone range.
- **Decision 7:** MIDI velocity is normalized to 0.0-1.0 and forwarded to `MonoBassVoice.NoteOn`.
  A neutral clamp of 0.20-1.0 prevents silent or unexpectedly inaudible Note-On events.
- **Decision 8:** Device selection is explicit: an input dropdown plus Refresh and Connect/Disconnect actions.
  A matching previously selected device is restored on startup when available.
- **Decision 9:** MIDI callback errors never enter the UI thread directly and never crash the application.
- **Decision 10:** Computer keyboard input remains supported and can remain active while MIDI input is connected.

## Behavior & Design

### MIDI Input Service

- Add a small `MidiInputService` class responsible for:
  - enumerating input devices;
  - opening and closing a selected device;
  - receiving `MidiInMessageEventArgs`;
  - translating MIDI messages;
  - disposing and detaching callbacks safely;
  - reporting status and errors to the form through events or callbacks marshalled to the UI thread.
- Keep `MidiIn` callbacks and parser work off the audio thread.
- Add a neutral input abstraction such as `IMusicalInputSource` only if needed for testing; do not
  create abstractions for a single implementation unless they reduce testability.
- Use an existing NAudio MIDI package compatible with the current NAudio version.
- Add no network calls or background services.

### Message Mapping

- Channel-voice Note-On with velocity greater than zero:
  - enqueue `NoteOn`;
  - store note number and normalized velocity;
  - set the active MIDI note;
  - apply current pitch-bend offset to the resulting frequency.
- Channel-voice Note-On with velocity zero:
  - treat it as Note-Off.
- Channel-voice Note-Off:
  - mark the note released;
  - if sustain is held, wait until sustain is released;
  - otherwise release only if the released note is active.
- CC 64:
  - sustain Down from 64-127;
  - sustain Up from 0-63.
- Channel pitch bend:
  - update a pitch-bend state field;
  - enqueue an `UpdateNote` command for the active pitch.
- Ignore unsupported status types, channels that cannot be parsed, and other CCs.

### Monophonic Voice Rules

- Multiple simultaneous held notes use a LIFO active-note stack.
- When the active note is released, fall back to the most recently released? No: fall back to the
  latest still-held note.
- Repeated Note-On for the same note does not create duplicate stack entries.
- On sustain release, release all notes that were held while sustain was Down.
- Pitch bend applies in semitones to the active note frequency.
- `NoteOff` must not release the active voice if an older held note remains, unless the engine
  explicitly chooses last-note priority.
- Sending All Notes Off is not interpreted as MIDI piano sustain; it releases all active MIDI notes.

### Engine and Command Changes

- Extend `NoteCommand` with the input source and a `Velocity` value so computer keyboard and MIDI
  input can share queue processing.
- Preserve `Keys` for computer keyboard commands; add a MIDI note ID or stable source identity.
- Add velocity support to `SynthEngine.NoteOn` and `MonoBassVoice.NoteOn`.
- `MonoBassVoice` must consume velocity instead of accepting it but ignoring it.
- Add a safe non-clipping velocity scale based on the amp envelope. The initial implementation may
  scale oscillator output or filter? For explicit scope, velocity should scale the amp envelope
  output without changing oscillator/filter state.
- A subsequent pitch, waveform, or control update must not replace a MIDI state update with stale
  computer-keyboard state.

### UI / Controls

- Add a compact MIDI section to the main form:
  - `MIDI Input` label;
  - device `ComboBox`;
  - `Refresh` button;
  - `Connect` / `Disconnect` button;
  - short status text.
- Populate the dropdown from `MidiIn.NumberOfDevices`.
- Add `midiManufacturerName` or status text only as diagnostic information if it is stable.
- Restore a matching saved device name on startup.
- If no devices exist, show `No MIDI input devices found`.
- If opening a device fails, show the device name and a short actionable error, then remain in
  a usable state with computer keyboard input.
- Add MIDI connection state to `textBoxHistory` as concise lines, for example:
  - `MIDI connected: <device>`
  - `MIDI note 60: 0.82`
  - `MIDI disconnected`
- Do not poll MIDI devices with a timer. Refresh at startup and when the user presses Refresh.

### Device Lifecycle

- Open only one MIDI input at a time.
- Disconnect closes `MidiIn`, unsubscribes callbacks, and releases held MIDI notes.
- Form close disconnects MIDI before engine/audio shutdown.
- Device removal or callback failure disconnects with an error and leaves the dropdown usable.
- Reset stops/disposes audio and also releases MIDI-held state, but must not close an intentionally
  connected device.
- Persist only the selected device name, if settings persistence exists for that feature.

## Implementation Plan

- [ ] Add an appropriate NAudio MIDI package reference and pin it to the existing NAudio release line.
- [ ] Add unit-testable MIDI message translation helpers for note, velocity, sustain, pitch bend,
  held-note stack behavior, and frequency conversion.
- [ ] Implement `MidiInputService` with device enumeration, open/close, callback, status, and
  exception-safe disposal.
- [ ] Add normalized velocity and stable source identity to `NoteCommand`.
- [ ] Implement velocity scaling in `MonoBassVoice` and guard against over-scale/clipping.
- [ ] Add pitch-bend and sustain state to the form-to-engine command path.
- [ ] Add the MIDI device dropdown, Refresh, Connect/Disconnect control, and status.
- [ ] Persist the selected device name and restore it when available.
- [ ] Update footer/help text to document MIDI input and controls.
- [ ] Add focused tests for MIDI parsing and state transitions.
- [ ] Build and manually verify with at least one USB MIDI keyboard.

## Verification / Acceptance Criteria

- [ ] Builds cleanly (`dotnet build`) in Release configuration.
- [ ] The project self-contained `win-x64` publish still succeeds.
- [ ] A connected USB MIDI keyboard appears in the device dropdown after startup or Refresh.
- [ ] Note-On produces sound at the equal-tempered MIDI pitch.
- [ ] Note-Off releases the note and Sustain CC behavior matches the rules above.
- [ ] MIDI velocity changes amp level without changing pitch or filter state unexpectedly.
- [ ] Pitch bend remains stable at center and moves the active note within +/-2 semitones.
- [ ] Multiple held MIDI notes select only the latest still-held note.
- [ ] Disconnect, unplug, Reset, and form close do not throw or leave hanging voices.
- [ ] Computer keyboard input still works while no MIDI device is connected.
- [ ] Unsupported MIDI messages do not alter the synth state.
- [ ] The feature has no effect on startup when no MIDI device is installed.
