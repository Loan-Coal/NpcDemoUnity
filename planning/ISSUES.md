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

## ISSUE-007: NpcAnimatorController has no clips, so every NPC body is in the Humanoid default pose
**Found:** 2026-12-08, rendering the G7.2a review stills
**Severity:** P1 (no NPC animates; the G7.2a done-when is met only by state names)
**Where:** `Assets/Game/Editor/SceneBuild/NpcAnimatorControllerBuilder.cs`, `Assets/Game/Presentation/NpcAnimator.cs`
**Description:** The builder adds the Idle/Walk/Talk/Think states but assigns no `Motion` to any of them. On `lira_fence`
every state therefore shows the same static Humanoid default pose with the hips at the floor (ankles 0.65 m below it);
Idle, Talk and Think are identical. Walk adds foot IK, which pins the ankle bone itself to the hit point, so the ankle
sits at floor height with no foot offset. The look-at works (the face turns 81 to 8 degrees toward a player at the side).
`NpcBodyRenderTests` renders what really happens and logs `KNOWN GAP`; its strict assertions (a clip plays, ankles on
the floor, the pose leaves the bind pose and the states differ) switch on by themselves once the controller has clips.
**Why deferred:** choosing and wiring the clips (D-009: UAL1/UAL2) and fixing the foot offset is more than a one-line fix
in a task that only renders.
**To fix:** give each state a UAL clip in the builder (Idle_Loop, Walk_Loop, a talking and a thinking loop), regenerate the
controller, offset the foot IK goal by the ankle height, then re-run `NpcBodyRenderTests` and review `docs/review/G7.2a/`.

## ISSUE-008: The demo engine's clock runs by itself
**Found:** 2026-12-08, recording the G0.2 fixtures
**Severity:** P2 (time must pass only when the player travels)
**Where:** `scripts/engine-up.ps1` (the release stack's `.env`)
**Description:** the engine's `TICK_AUTOPILOT_ENABLED` defaults to true and is not tied to `CLOCK_MODE=game_driven`, so the stack advances
one tick every 10 s with nobody playing: tick 45 to 165 in 20 minutes after a single `/v1/clock/advance`. Gossip, moods and NPC positions
drift, and the "freshly seeded" runs of G6.2 are not comparable.
**Why deferred:** needs a restart of the release stack; the loop's fake-transport tasks are not affected.
**To fix:** have `engine-up.ps1` write `TICK_AUTOPILOT_ENABLED=false` into the release `.env`. Until then it is a step of G4.3.
