# Open issues

Format: `## ISSUE-NNN: title` with Found / Severity (P1 blocking, P2 annoying, P3 nice-to-fix) / Where /
Description / Why deferred / To fix. Ids are monotonic. When fixed, mark `[FIXED]`, add `**Fixed:**`, and move the
entry to `planning/archive/ISSUES_RESOLVED.md`. Engine problems go to NPCSystem's ISSUES, not here.

## ISSUE-001: PlayMode tests in an open Editor run async and are polled by `check.ps1`
**Found:** 2026-12-03, during the scaffold
**Severity:** P3 (nice-to-fix)
**Where:** scripts/check.ps1 `Invoke-OpenEditorTests`
**Description:** `unity command test run --mode playmode` needs `--async-tests`; the gate polls `test status`
every 3 s. The open-Editor path writes no NUnit report, unlike the batch path.
**Why deferred:** Works; only matters for `--affected` / `--rerun-failed`, which need the batch report.
**To fix:** If the Pipeline package gains a report option, write `%LOCALAPPDATA%\NpcDemoUnity\reports\*.xml` in both paths.

## [FIXED] ISSUE-003: G2.2 was ticked without meeting its Done-when
**Found:** 2026-12-03, reviewing the headless G2.2 run (`6f82389`)
**Severity:** P2 (annoying)
**Where:** `Assets/Game/Tests/PlayMode/InteractorTests.cs`, `Assets/Game/Presentation/PlayerController.cs`
**Description:** Done-when is "a PlayMode test walks the capsule into a trigger and raises the event". The test
places an NPC 1.5 m away and calls `Interactor.TryInteract()` directly: nothing moves, no trigger, no E press,
and `PlayerController` (move/run) has no test. There is also no negative case (NPC out of range → no event).
**Why deferred:** Found after the loop committed; the loop stops at the engine boundary, so it is fixed in session.
**To fix:** Add PlayMode tests that drive `PlayerController` with a simulated Input System keyboard
(`InputTestFixture`) into an NPC trigger and press E; add the out-of-range case. `/demo-next --auto` now checks
Done-when literally before ticking.
**Fixed:** 2026-12-03 — `InteractorTests` rewritten to extend `InputTestFixture`; uses `KeyboardState` full-state
events (avoids `DeltaStateEvent` constraints in InputSystem 1.20.1); adds out-of-range negative case and a
walking-into-range combined test with a position-based loop (reliable across batch-mode `Time.deltaTime`); gate green.
