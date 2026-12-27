# Spec: <Feature or Fix Title>

- **Status:** `grilling` | `ready` | `in-progress` | `shipped`
- **Idea:** *(link to `../ideas/<slug>.md`, if applicable)*
- **Roadmap:** [ROADMAP.md](../../ROADMAP.md)
- **Target Release:** `vX.Y.Z` (tracked in [CHANGELOG.md](../../CHANGELOG.md))

## Goal
Clear, 1–3 sentence summary of what this change delivers.

## Non-Goals
Explicitly list what we are *not* building in this iteration.

## Grill Log (Resolved Decisions)
Record key decisions made during `/grill-me` or design review so future changes don't re-litigate them:
- **Decision 1:** ... *(Why: ...)*
- **Decision 2:** ... *(Why: ...)*

## Behavior & Design
### Audio / Engine
- Thread-safety, parameter ranges, DSP/sequencer behavior.

### UI / Controls
- Controls, layout, keyboard shortcuts, state persistence.

### Learning (D129)
- What the player tries, hears and reads: steps for "What happens if …?", learning page, lessons.

## Implementation Plan
- [ ] Step 1
- [ ] Step 2

## Verification / Acceptance Criteria
- [ ] Builds cleanly (`dotnet build`)
- [ ] Tests pass (`dotnet test`)
- [ ] Manual audio/UI check: ...
