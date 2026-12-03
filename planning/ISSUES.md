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

## ISSUE-002: Scene builders are not byte-deterministic
**Found:** 2026-12-03, during G0.3
**Severity:** P2 (annoying; blocks G2.1's "Done when")
**Where:** every builder under `Assets/Game/Editor/SceneBuild/`
**Description:** Rebuilding `Smoke.unity` from the same code gives a different file: Unity assigns each new object
a random local fileID (`--- !u!1 &216026794`). G2.1 requires "two runs → identical scene file".
**Why deferred:** G0.3 only needs the scene to build and play; single-task focus.
**To fix:** In G2.1, either assign stable fileIDs (e.g. `Unsupported.SetLocalIdentifierInFileForPersistentObject`
or a hash of each object's hierarchy path, with an EditMode test that builds twice and compares bytes), or
redefine the criterion as content-equal (same hierarchy, components and serialized values).
