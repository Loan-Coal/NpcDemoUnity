# Agent playbook: verifying Unity with no human

How an agent builds, plays, inspects and screenshots this project from the command line. Proven in G0.3
(2026-12-03, Unity 6000.6.12f1, Unity CLI 1.2.0, `com.unity.pipeline` 1.0.1). `/demo-next` uses this
sequence for every visual change.

## Preconditions
- `unity` on PATH. It lives in `%LOCALAPPDATA%\Unity\bin`; a shell started before the CLI was installed does
  not see it: prepend that folder to `$env:PATH`.
- The Editor is open on this project (`unity status --project-path <repo>` shows `state: ready`). Batch mode
  (Editor closed) is for the gate only; this sequence drives a live Editor.
- No open scene has unsaved changes: builders refuse rather than discard work.
- Always pass `--project-path`; put Pipeline flags after a `--` fence (the CLI owns `--timeout`).

## A worktree for parallel work
`scripts\new-worktree.ps1 <name> <branch>` adds `..\_work\NpcDemoUnity\<name>` and copies the main checkout's `Library` into it, so
the first Unity run there skips the full reimport. Always make worktrees this way. Close the Editor on the main checkout
first. When the work has landed, run `git worktree remove ..\_work\NpcDemoUnity\<name>`: no leftover folders.

## The sequence (PowerShell)
Run from the repo root. Each step must exit 0; the checks after the block say what to read.

<!-- SMOKE:START -->
```powershell
$P = (Get-Location).Path
$Shots = Join-Path $env:LOCALAPPDATA 'NpcDemoUnity\screens'
New-Item -ItemType Directory -Force $Shots | Out-Null
# 0. Save a console cursor: later reads only see this run's entries. Never `console clear`.
$cursor = (unity command console status --project-path $P --format json | ConvertFrom-Json).cursor
# 1. Build the scene from code (D-003); the builder leaves it open.
unity command script eval --project-path $P -- --code 'NpcDemo.Editor.SceneBuild.SmokeSceneBuilder.Build(); return UnityEngine.SceneManagement.SceneManager.GetActiveScene().path;'
# 2. Keep the Editor ticking while unfocused, then Play.
unity command editor set_auto_tick --project-path $P
unity command editor.playmode set_run_in_background --project-path $P
unity command editor.playmode start --project-path $P
unity status --until-ready --project-path $P | Out-Null
# 3. Prove frames advance (a frozen Editor still reports "playing").
unity command job wait --project-path $P -- --condition '{\"member\":\"UnityEngine.Time.frameCount\",\"op\":\"changed\"}' --timeout 10
# 4. Read game state.
unity command script eval --project-path $P -- --file AgentScripts/SmokeProbe.cs
# 5. Screenshot. `camera` works on a locked desktop and URP draws the overlay canvas into it.
unity command capture game_view --project-path $P -- --source camera --output-path (Join-Path $Shots 'smoke.png')
# 6. Console: errors since the cursor, then the ground-truth counters.
unity command console get --project-path $P -- --since $cursor --level error
unity command console status --project-path $P
# 7. Stop Play mode.
unity command editor.playmode stop --project-path $P
```
<!-- SMOKE:END -->

## What "clean" means
| Step | Pass |
|---|---|
| 1 | prints `Assets/Scenes/Smoke.unity` |
| 3 | `met: true`, `framesObserved` > 0 (`timedOut: true` = frozen: unlocked desktop? auto-tick on?) |
| 4 | `playing=True … capsule=(0.00, 1.00, 0.00) text=Smoke OK cam=SmokeCamera` |
| 5 | `savedPath` printed; open the PNG and look: sky, grey capsule, white "Smoke OK" above it. A single flat colour is a failure |
| 6 | `entries: []`; `groundTruth.consoleErrors: 0`, `compilationFailed: false` |

## Notes
- Screenshots go to `%LOCALAPPDATA%\NpcDemoUnity\screens`, outside the repo (like the gate's reports).
- `script eval` sees the project's assemblies, so builders run as `Namespace.Builder.Build()`; anything longer
  than one line goes in a file outside `Assets/` and runs with `script run --file … --entry …`.
- **Quoting:** Windows PowerShell 5.1 breaks a native argument containing `"` at its spaces (a C# string in
  `--code` arrives as several arguments). C# with string literals goes in a file under `AgentScripts/` and runs
  with `--file` (step 4). Short JSON with no spaces may escape the quotes as `\"` (step 3).
- **Builders are not byte-deterministic yet:** Unity gives new objects random fileIDs, so two builds of the same
  scene differ (ISSUE-002). Compare scenes by content, not by file hash, until that is fixed.
- Auto-tick and the run-in-background override stay on for the Editor session; that is intended while an agent
  drives the Editor. Turn them off with `-- --enabled false` on the same two commands.
- If a step cannot be done by CLI: log it in `planning/ISSUES.md` and ask the owner before using the
  "MCP for Unity" fallback.
