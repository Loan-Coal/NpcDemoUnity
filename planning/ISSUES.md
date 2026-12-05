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

## ISSUE-004: The UI subtitle has no serif font yet
**Found:** 2026-12-06, during G9.1a
**Severity:** P3 (nice-to-fix; cosmetic)
**Where:** `Assets/Game/Presentation/UI/Resources/UiKit.uss` (`.npc-subtitle`)
**Description:** G9.1a's spec wants a serif subtitle font. The headless loop has no network and no CC0 serif
font to drop in, so the subtitle renders in UI Toolkit's default (sans) font. The kit is structured so a serif
font is a one-asset swap: add the font under `Assets/Game/Presentation/UI/Resources/`, set
`-unity-font-definition` on `.npc-subtitle`, and give it a manifest row.
**Why deferred:** A new binary font asset needs a source and licence the loop cannot obtain unattended; the
Done-when (keyboard reach + render) does not require it.
**To fix:** Owner drops a CC0 serif font (e.g. EB Garamond, Cardo) and the next session wires it in.
