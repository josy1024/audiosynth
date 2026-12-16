# Planning & Release Workflow

This document connects every phase of work in **AudioSynth** — from a rough idea all the way to a tagged GitHub Release.

## End-to-End Flow

```mermaid
flowchart LR
    A["1. Brainstorming<br/>ROADMAP.md Ideas / docs/ideas/"] --> B["2. Grilling<br/>/grill-me"]
    B --> C["3. Spec Planning<br/>docs/specs/ + /plan"]
    C --> D["4. Roadmap & Build<br/>ROADMAP.md (Now)"]
    D --> E["5. Changelog<br/>CHANGELOG.md [Unreleased]"]
    E --> F["6. Release<br/>git tag vX.Y.Z -> GitHub Release"]
```

| Phase | Where it lives | What happens |
| --- | --- | --- |
| **1. Brainstorming** | [ROADMAP.md](ROADMAP.md) (`Ideas`) or [`docs/ideas/`](docs/ideas/README.md) | Capture rough sparks, options, and open questions. |
| **2. Grilling** | Chat (`/grill-me`) → [`docs/specs/`](docs/specs/README.md) | Stress-test edge cases, audio/UI thread boundaries, and scope before coding. |
| **3. Spec Planning** | [`docs/specs/<slug>.md`](docs/specs/_template.md) | Lock in decisions (`Grill Log`), behavior, and acceptance criteria. |
| **4. Implementation** | Code + [ROADMAP.md](ROADMAP.md) (`Now`) | Build and verify locally (`dotnet build` / `dotnet test`). |
| **5. Changelog** | [CHANGELOG.md](CHANGELOG.md) (`## [Unreleased]`) | Log user-facing changes under `Added`, `Changed`, or `Fixed` as work lands. |
| **6. Release** | Git tag `v*` + [`.github/workflows/release.yml`](.github/workflows/release.yml) | Tagging `vX.Y.Z` builds `audiosynth-win-x64.zip` and publishes a GitHub Release with notes extracted from `CHANGELOG.md`. |

---

## How to Cut a Release

### 1. Choose the version
Use semantic versioning prefixed with `v`: `vMAJOR.MINOR.PATCH` (for example, `v0.0.7`).
The release workflow triggers on any tag matching `v*`.

### 2. Finalize `CHANGELOG.md` and `ROADMAP.md`
1. In [CHANGELOG.md](CHANGELOG.md):
   - Rename `## [Unreleased]` items into a new `## [vX.Y.Z]` section (for example, `## [v0.0.7]`).
   - Add a fresh empty `## [Unreleased]` section at the top for the next cycle.
   - Keep the exact `## [vX.Y.Z]` heading format — the release workflow searches `CHANGELOG.md` for that heading to build the GitHub Release body.
   - A heading that contains "prerelease" (for example `## [v0.4.0] — GUI prerelease`) publishes the GitHub Release as a prerelease, so it is not marked as Latest.
2. In [ROADMAP.md](ROADMAP.md):
   - Move completed items from **Now** / **Next** to **Shipped (Released)**.
3. In any finished [`docs/specs/`](docs/specs/README.md) files:
   - Update `Status:` to `shipped` and set `Target Release: vX.Y.Z`.

### 3. Verify locally before tagging
Make sure your working tree is clean and the solution builds:

```powershell
dotnet build audiosynthSOL/audiosynth/audiosynth.csproj --configuration Release
```

### 4. Commit, tag, and push
```powershell
git add CHANGELOG.md ROADMAP.md docs/
git commit -m "chore: prepare release v0.0.7"
git tag --annotate v0.0.7 --message "Release v0.0.7"
git push origin main --follow-tags
```

*(If you only want to push the tag after `main` is already pushed: `git push origin refs/tags/v0.0.7`.)*

### 5. What GitHub Actions does automatically
Once `vX.Y.Z` is pushed, [`.github/workflows/release.yml`](.github/workflows/release.yml) runs on `windows-latest`:
1. Publishes a self-contained single-file `win-x64` build.
2. Zips the output into `audiosynth-win-x64.zip`.
3. Extracts the `## [vX.Y.Z]` section from `CHANGELOG.md` into `release-notes.md`.
4. Creates the GitHub Release with `audiosynth-win-x64.zip` and the extracted changelog notes.
