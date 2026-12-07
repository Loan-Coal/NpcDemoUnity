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

## ISSUE-005: A promoted asset never appears in the gallery, and Blender backups are promoted with it [FIXED]
**Found:** 2026-12-06, reviewing the A6.3 loop commit
**Fixed:** 2026-12-07, A6.6b
**Severity:** P2 (the gallery is where art is reviewed)
**Where:** `../AssetLab/pipeline/promote.py` (gallery entry), `Assets/Game/Data/art_gallery.json`
**Description:** `promote` appends to an `assets` list; `GallerySceneBuilder` reads only `entries`. `lira_fence` is in the
file but not in the scene. Its `path` is also a folder, while `entries` name the FBX. `promote` also copied
`body.blend1` and `clothed.blend1` (5 MB of Blender backups, not covered by Git LFS).
**Why deferred:** found while piloting the loop runner (D-018), not part of it.
**To fix:** make `promote` write `entries` with the FBX path, and skip `*.blend1`; move the `lira_fence` entry; `git rm`
the two backups and their `.meta`; add a test that every promoted asset is placed by the builder.

## ISSUE-006: `Walking_Into_Npc_Range_And_Pressing_E_Raises_Interact` fails when run with all PlayMode tests
**Found:** 2026-12-07, A6.6b gate run
**Severity:** P2 (gate fails non-deterministically)
**Where:** `Assets/Game/Tests/PlayMode/InteractorTests.cs:Walking_Into_Npc_Range_And_Pressing_E_Raises_Interact`
**Description:** The test passes in isolation but sometimes fails when Unity runs the full PlayMode suite. The test
uses `InputSystem.QueueStateEvent` for physics-based player movement; running after asset-import-heavy tests may
leave Unity in a state where the physics step fires before the input loop-hook runs, so `position.z` never advances
past 0.02 m.
**Why deferred:** Flaky, not consistently reproducible; passes on re-run. Task A6.6b is not responsible.
**To fix:** Isolate test using `[UnitySetUp]` domain reload, or add `yield return new WaitForFixedUpdate()` after
each `yield return null` in the walk loop to guarantee physics has run before position is checked.
