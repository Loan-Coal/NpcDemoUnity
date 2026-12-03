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
