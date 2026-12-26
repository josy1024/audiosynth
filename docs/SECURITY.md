# Security and privacy

- **Status:** draft by Claude, 2026-12-26, read from the code, not an audit. The [open questions](#open-questions) are josy's.
- **Goes with:** [PRODUCT.md](PRODUCT.md) · settings and editor in [app-settings.md](specs/app-settings.md)

## What we protect
The player's own sounds, the microphone, and the computer the app runs on. There are no accounts, passwords or payments.

## When the app goes online
Only after a click. No telemetry, no update check.

| Click | Goes to | Check |
|---|---|---|
| Download new styles | `raw.githubusercontent.com`, this repo | known file name pattern, at most 256 KB, must load as a recipe |
| Get the settings editor | GitHub release of json-config-editor | asks first, fixed version, SHA256, checked again before every start |
| Online help, learnings | the browser: GitHub, or Google Translate for other languages | none, it is a web page |

Google Translate then sees which help page was opened.

## What is stored, and where

| What | Where |
|---|---|
| Session, own sounds, grooves, settings | `%APPDATA%\AudioSynth` |
| Crash logs, the last 10 | `%APPDATA%\AudioSynth\logs`; error text, Windows and .NET version, possibly file paths |
| Song while recording | `%TEMP%\AudioSynth` until it is saved |
| Mic loop | memory only, until the player exports it |

A crash log is never sent. Whoever shares one should read it first.

## Built in
- **Recipes are data.** They cannot name files, devices or programs, and values are clamped to their range.
- **Size limits:** recipes 256 KB, grooves 16 KB, editor download 50 MB.
- **Editor:** a changed copy is not started. The shared folder can only be written by the installing user, admins and SYSTEM.
- **For IT:** `Locked` in the machine settings wins over the user; `Tools:AllowDownload` = false turns the download off.
- **Saving:** a crash leaves no half file.

## Hearing
- The mic monitor only plays on a headset. KARAOKE may use the speakers; there a guard turns feedback down.
- **There is no volume cap for kids.** It was removed on 2026-12-20 (D43). MASTER and the volume of the computer decide how loud it gets.

## Shared sounds: checked with hostile files (2026-12-26)
C# checks every array access, so a classic buffer overflow is not possible here. What counts is size, content and file names.

| Tried | Result |
|---|---|
| id with a path (`../../evil`) | refused |
| 5,000 nested lists, `1e999`, 20,000 steps | refused or clamped |
| lists of the wrong length in the full sound | ignored |
| over 256 KB from the clipboard | **reported as imported, then missing**; fixed in #168 |
| title of 200 KB or with line breaks | accepted; fixed in #168 |
| huge file in the style download | read whole before the check; fixed in #168 |
| what an exported sound gives away | sound values and its name; no device names, no paths |

## Baseline: small steps, sorted by use

| Step | Effort | State |
|---|---|---|
| Same limits on every way in | done | PR #168 |
| Private reporting on GitHub | one switch | open |
| Dependabot alerts | one switch | open |
| SHA256 next to each release | a few lines in `release.yml` | open |
| Signed release | costs money or a sponsor programme | later |

## What is missing
- **The release zip has no checksum and no signature.** Windows may warn at the first start, and nobody can check the download.
- **Downloaded styles have no checksum.** They come from `main` over HTTPS. Harm is limited, because recipes are only data.
- **No way to report a problem privately.** GitHub's private reporting is off for this repo.
- **No automatic check** for known holes in packages (NAudio, .NET). GitHub's alerts are off.

## Open questions
1. **SHA256 next to each release?** *Recommendation: yes, a few lines in `release.yml`, as json-config-editor already does.*
2. **Turn on private reporting on GitHub?** *Recommendation: yes. It is a switch in the repo settings; then a short `SECURITY.md` in the root can point to it.*
3. **Turn on Dependabot alerts?** *Recommendation: yes, costs nothing.*
4. **Volume cap for kids as an option?** *Recommendation: ask again after the kids test.*
