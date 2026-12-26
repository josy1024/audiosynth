# Architectural design patterns

Which patterns AudioSynth uses, where they apply (*Einsatzbereich*) and when to leave them out. Checked against the code on 2026-12-26.
The layers and their rules are in [architecture-frame.md](architecture-frame.md), the rules for agents in [AGENTS.md](../AGENTS.md).

## Which pattern for which job

| You want to … | Use | Look at |
|---|---|---|
| add a sound value | Registry | `Core/ParameterRegistry.cs` |
| change a value from code | Writer with echo guard | `Core/ParameterWriter.cs` |
| make something undoable | Memento | `Core/UndoHistory.cs` |
| tell the audio thread to do something | Command queue | `Audio/MasterGrooveboxProvider.cs` |
| add a recorder or looper | State machine | `Audio/LoopRecorder.cs` |
| add a sound source or an output step | Pipes and filters | `ISampleProvider` classes in `Audio/` |
| decide something complicated | Plan, then do | `Core/RecipeApplier.cs`, `ConfigEditorTool.Plan()` |
| cope with a missing building block | Named fallback | `Core/RecipeResolver.cs` |
| try a sound without losing the own one | Sound on hold | `Core/SoundHold.cs` |
| write a file | Atomic write | `PresetManager.WriteAtomic` |
| add an area to the window | Logic in `Core`, display in its own control | `Core/LoopPanel.cs`, `UI/LearnCard.cs` |

## The patterns

### Registry: one list, everything reads it
- **Where it applies:** every value with a range and a default. Saving, clamping, recipes and the `>_` search use the same entry.
- **Leave it out for:** window state, and values only one method needs.
- **Guarded by:** `ParameterListTests`, `ParameterKnobsTests`. A forgotten entry turns them red.

### Writer with echo guard
- **Where it applies:** code sets a knob, and the knob reports the change back. The guard ignores that echo.
- **Leave it out for:** controls that code never sets.

### Memento: undo by snapshot
- **Where it applies:** many small values that change together. One drag is one step.
- **Leave it out for:** large data. A mic take is not in the snapshot; it has an action step instead, which cannot be redone.

### Command queue
- **Where it applies:** notes and loop switches from the window to the audio thread. They take effect at the start of the next audio block.
- **Leave it out for:** plain values such as volume. A `volatile` field is enough there.

### State machine with a shared base (template method)
- **Where it applies:** things with clear phases: ready, recording, playing. The note, HIGH and mic loops share `LoopStateMachine`.
- **Leave it out for:** a simple on/off switch.

### Pipes and filters
- **Where it applies:** sound. Each stage reads from the one before it, so a stage can be tested without a sound card.
- **Leave it out for:** control flow. A chain that decides things is hard to follow.

### Observer (events)
- **Where it applies:** the window follows the engine: step played, bar started, device changed. The engine does not know the window.
- **Watch out:** such an event may arrive on another thread; switch to the UI thread before touching a control.

### Plan, then do
- **Where it applies:** decisions with many cases. The plan is plain data, so a test needs no window, network or sound.
- **Leave it out for:** one-step actions.

### Named fallback
- **Where it applies:** something is missing: a building block, the editor, the network. The app takes the next best thing **and says so**.
- **Leave it out for:** programming errors. They should fail loudly.

### Sound on hold
- **Where it applies:** previews and learnings. Autosave, closing and a crash save the player's own sound, not the one on trial.

### Atomic write
- **Where it applies:** every file the user would miss. Temp file first, then swap; the session also keeps a backup.

## Rules behind the patterns
- **No window in `Core`.** It may use `System.Drawing` and a few audio types, but no WinForms. No test guards this yet.
- **The audio thread never waits.** No locks: `volatile`, queues and ring buffers only.
- **Recipes are immutable.** Changes make a copy.
- **A test counts once it was red.** See [AGENTS.md](../AGENTS.md).

## Where we are not there yet: `KeyPlayerForm`
The main window is one class in 27 files with about 8,400 lines. The files look separate, but every area can reach every field.
The logic of four areas moved to `Core` in #95; the split into own controls is still open in the [ROADMAP](../ROADMAP.md) (v0.4.0).

How far an area is tangled: fields it declares, and how many of them other files use (2026-12-26, counted by name).

| Area | Lines | Fields | Used by other files | Split |
|---|---|---|---|---|
| Song export | 137 | 6 | 1 | easy |
| Learning | 238 | 4 | 1 | easy, the card is already its own control |
| Palette | 177 | 10 | 2 | easy, its window is already its own class |
| Style bar | 576 | 17 | 4 | medium |
| HIGH track | 250 | 10 | 4 | medium |
| Simple | 674 | 35 | 10 | medium to hard |
| Loops | 805 | 44 | 20 | hard |
| Acid | 311 | 12 | 12 | hard, shared by everyone |

**Rule for new work:** a new area starts as its own control. An old one is split when it is changed anyway, one PR per area.
