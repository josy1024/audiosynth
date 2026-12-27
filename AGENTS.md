# AGENTS.md

Rules for every coding agent in this repo (Claude, Muse, others). josy owns the
product and merges every PR.

## Working agreement

- **josy decides.** Ask josy before any design decision (UI layout, colours, names,
  behaviour) and before choosing or changing a key binding. Offer options with a
  recommendation. Write each answer into the spec right away (`docs/specs/*.md`,
  numbered decisions like D19), so the other agent sees it.
- **Feature and learning together** (josy, 2026-12-27, D129). A new feature is planned and built with the
  part that helps to understand it ("What happens if …?", learning page), not as a later follow-up.
- **Claim first.** Comment "claimed by <agent>" on the issue before you start, and
  check the issue and open PRs for an existing claim.
- **One shared checkout.** Agents may share this folder. Run
  `git branch --show-current` before every edit, commit and push; leave other
  agents' uncommitted files alone.
- **PR flow.** One branch per issue, a PR that names the issue, green CI, josy merges.
  Reviews go into the PR as comments. Mark agent commits with a
  `Co-Authored-By: <agent>` line.
- **Docs go straight to main** (josy, 2026-12-19). A change that touches only Markdown
  files (`ROADMAP.md`, `CHANGELOG.md`, `docs/**/*.md`, this file) needs no branch or PR:
  pull, commit on `main`, push. Anything else (code, tests, JSON, recipes, workflows)
  keeps the PR flow above.

## Before you open or update a PR

Done means every box holds:

1. `dotnet test -c Release -m:1` in `audiosynthSOL` is green, with a test that goes
   **red** on the bug you fix (run it against the old code once).
2. The app **starts**: unit tests never open the window, so a constructor crash
   stays green (#33). CI has a startup smoke test; locally, start the exe once.
3. After merging `main` into your branch, read `git diff origin/main` line by line:
   every removed line is one you meant to remove. Merges have silently dropped
   another agent's fix before (#33 dropped the undo guard from #32).
4. The window still fits **1280×752** including the title bar (#26).

## Gotchas

- **Knob echo.** Setting a knob in code fires its `ValueChanged`, which may write
  the value a second time. `ParameterWriter.SetFromControl` ignores that echo while values are
  applied; send style and preview values through `ParameterWriter.Apply`. Undo is `UndoHistory` only.
- **No transparent WinForms controls.** `BackColor = Color.Transparent` on a plain
  `Control` throws. Overlays like the click flash use a small owned, click-through
  window (`ClickFlash.cs`).
- **Long press on a button:** use `HoldToReset` (`KeyPlayerForm.Resets.cs`). `Click` fires before
  `MouseUp`, so a hold must swallow the click that follows it (`HoldClick`).
- **Small buttons cut their text.** A `Button` about 16 px high shows half letters; use a `Label`
  with a click handler, and look at the window at 100 % and 150 %.
- **Own recipes never overwrite.** Saving or importing a used id gives `<id>-2`
  ("Mein Loop 2"), see `RecipeImport.ImportJson`.
- **New sound setting = registry first.** Register it in `DefaultParameters.CreateRegistry()`
  with range, default and `PresetField:` (its `GrooveboxPreset` property). Loading clamps it
  from there (`PresetParameters.Clamp`); don't add a hand-written line to `Sanitize`.
  `ParameterListTests` goes red if the field is missing, its default differs, or a value
  does not survive save → load (#92). The window saves and loads it through `ParameterKnobs`
  (#94): add its knob field name there, or, without a knob, to `Special` plus
  `KeyPlayerForm.ReadSpecialParameter` / `WriteSpecialParameter`. `ParameterKnobsTests` goes red otherwise.
  A new right-click-off switch goes into `ParameterKnobs.OffSwitches`; any other new save-file field
  into `SavedByHand`, plus its lines in `CaptureCurrentPreset` and `ApplyPreset` (#153).
