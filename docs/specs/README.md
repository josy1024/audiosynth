# Specs (Phase 2: Grilling & Planning)

> Using the features rather than building them? See the guides in [`docs/guides/`](../guides/high-track.md) and the lessons in [docs/learning/LearningSynth.md](../learning/LearningSynth.md).

This folder holds **grilled, implementation-ready specifications** for features and non-trivial fixes.

## Workflow
1. **Start from an idea** in [`docs/ideas/`](../ideas/README.md) (or a bug/item in [ROADMAP.md](../../ROADMAP.md)).
2. **Grill the design** (e.g. run `/grill-me` in chat) until all open questions, edge cases, and UI/audio-thread interactions are settled.
3. **Write the spec** using [`_template.md`](_template.md) at `docs/specs/<slug>.md`, recording all resolved decisions in the **Grill Log**.
4. **Plan & Implement** (e.g. with `/plan` in chat), updating [ROADMAP.md](../../ROADMAP.md) status to **Now (In Progress)**.
5. **Log the result** under `## [Unreleased]` in [CHANGELOG.md](../../CHANGELOG.md) when merged, and mark the spec `shipped` when released.
