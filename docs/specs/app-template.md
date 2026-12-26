# Spec: App template, the reusable parts of AudioSynth

- **Status:** `grilling` (Claude's draft of 2026-12-24, josy asked for it; paused: no first app yet, josy 2026-12-26; the other [open questions](#open-questions) are not decided)
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** none, this becomes its own repository

## Goal
A small template repository for new Windows apps in .NET. A new app starts with settings, search, safe saving, a crash log, CI
and the way of working already in place, instead of copying them out of AudioSynth by hand.

**For whom:** josy and the agents who start a small desktop tool. **Not for:** web projects (only the ideas and the way of
working carry over), and not for AudioSynth itself, which keeps its code.

## Non-Goals
- A framework or a NuGet package. That comes only when a second app shows what is really shared.
- Moving AudioSynth onto the template.
- Anything about sound: engine, knobs, recipes, sequencer.
- An installer or an auto updater.

## The main idea: one list, everything else reads it
Each value of the app is declared once: address, range, default, unit, name on the screen, other names. Saving, clamping and
searching read that list. A test goes red when an entry has no place in the window or does not survive save and load.

Why it is worth it: in AudioSynth the knobs came into the `>_` search by themselves, and an agent who adds a value cannot
forget half of the places.

## What goes in
Sizes and couplings measured on 2026-12-24.

| Part | Source in AudioSynth | Lines | To do before it is general |
|---|---|---|---|
| Search | `Core/PaletteSearch.cs` | 79 | nothing |
| Palette window | `UI/CommandPalette.cs` | 177 | five texts from `UiText` as parameters |
| Settings in the search | `Core/SettingsSearch.cs` | 109 | word list and texts from outside |
| Settings files | `AppSettings.cs` | 363 | keep the layers and the loader, drop the AudioSynth sections |
| Settings editor | `ConfigEditorTool.cs` | 399 | app name as parameter |
| Crash log, one instance | `CrashLog.cs`, `SingleInstance.cs` | 99 | app name as parameter |
| Safe saving | `PresetManager.WriteAtomic`, `DeleteStaleTemps` | ~50 | move into its own class |
| Scaling | `UI/UiScaler.cs`, `Core/UiScale.cs` | 116 | nothing |
| The list | `Core/ParameterRegistry.cs` | 220 | write anew and small: the original names fields of the save file 52 times |
| CI and release | `.github/workflows/` | 2 files | paths and exe name; keep the startup smoke test |
| Way of working | `AGENTS.md`, `docs/ideas`, `docs/specs` with templates | | remove the AudioSynth gotchas |

**Later, if a second app needs it:** undo, the learning path, the frame around a control.

**Left out on purpose:** the main window. `KeyPlayerForm` is about 8,400 lines in many files, but one class. In the template each
area is its own control with its own file, and the main window only puts them together.

## The sample app
One window with two areas, three values in the list, a settings button and the `>_` search. It is small enough to delete, and
it proves in CI that all parts work together.

```
src/<App>/Core      no window, fully testable: list, search, settings, saving
src/<App>/UI        main window, one control per area, palette
tests/<App>.Tests   including the "nothing forgotten" tests
docs/               ideas, specs, templates
AGENTS.md  CHANGELOG.md  .github/workflows/
```

**Rule, checked by a test:** nothing in `Core` uses `System.Windows.Forms`. AudioSynth has this split too, but no test guards it.

## Open questions
Claude recommends the first option each time.

1. **Which app is first?** The template is only proven by a real second app. **Answer (josy, 2026-12-26): none yet.** Nothing is built
   until josy names one or asks for stage 1.
2. **WinForms or WPF?** *Recommendation: WinForms, the parts exist and are tested. json-config-editor is WPF, so WPF would mean writing
   the palette and the scaling anew.*
3. **How is it started?** a) GitHub template repository, "Use this template", then a script renames the app. b) a `dotnet new` template.
   *Recommendation: a, it needs no packaging.*
4. **Public or private, and which licence?** AudioSynth is public but has no licence file, so others may not reuse its code.
   *Recommendation: public with MIT. The settings editor stays AGPL; it is only started as an EXE.*
5. **Name of the repository?** *Recommendation: `winapp-template`.*

## Implementation Plan
- [ ] **Stage 1, core parts:** repository, sample app, search, palette, settings, crash log, safe saving, scaling, CI.
      *Done when:* the sample app starts in CI and every part has its tests.
- [ ] **Stage 2, first real app:** start it from the template and note everything that had to be changed.
      *Done when:* the app runs and the notes are worked into the template.
- [ ] **Stage 3, decide on a package:** only for parts that were fixed in both apps.

## Verification / Acceptance Criteria
- [ ] A new app is renamed, builds and starts with no leftover "AudioSynth" or sample name (checked by a search in CI)
- [ ] A value added to the list without a place in the window turns a test red
- [ ] A setting added to the descriptor is found in the search without further code
- [ ] A crash in the window constructor turns CI red
- [ ] `Core` has no reference to WinForms

## Risks
- **Two copies drift apart.** A fix in AudioSynth does not reach the template. Accepted for now: a shared package too early costs more.
- **A template nobody uses goes stale.** That is why stage 2 needs a named app.
