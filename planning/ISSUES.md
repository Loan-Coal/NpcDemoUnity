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

## ISSUE-008: The demo engine's clock runs by itself
**Found:** 2026-12-08, recording the G0.2 fixtures
**Severity:** P2 (time must pass only when the player travels)
**Where:** `scripts/engine-up.ps1` (the release stack's `.env`)
**Description:** the engine's `TICK_AUTOPILOT_ENABLED` defaults to true and is not tied to `CLOCK_MODE=game_driven`, so the stack advances
one tick every 10 s with nobody playing: tick 45 to 165 in 20 minutes after a single `/v1/clock/advance`. Gossip, moods and NPC positions
drift, and the "freshly seeded" runs of G6.2 are not comparable.
**Why deferred:** needs a restart of the release stack; the loop's fake-transport tasks are not affected.
**To fix:** have `engine-up.ps1` write `TICK_AUTOPILOT_ENABLED=false` into the release `.env`. Until then it is a step of G4.3.

## ISSUE-009: Ground tile normal maps are imported as plain colour textures
**Found:** 2026-12-08, swapping the A6.8a grass tile
**Severity:** P3 (nice-to-fix; bumps look flat or wrong on three tiles)
**Where:** `Assets/Art/Ground/{cobblestone_floor_05,brown_mud_dry,dirt_floor}/*_nor_gl_2k.jpg.meta`
**Description:** `GroundSurfacePrefabBuilder` used to assign the normal maps without configuring the importer, so the three
older tiles have `textureType: 0` (Default) and `sRGBTexture: 1` on their normal maps. Unity then reads them as colour, and
the normal-mapped lighting is wrong. The builder now routes maps through `MaterialTextureImport.Configure`, and the new
`leafy_grass` tile has a proper normal map; the three older tiles were left untouched.
**Why deferred:** the owner reviewed those tiles as they look today and did not object; changing them changes the look.
**To fix:** run `MaterialTextureImport.Configure(path, MapKind.Normal)` on each of the three normal maps (the .meta change),
re-render `docs/review/A6.8a/`, and let the owner re-judge the three tiles.

## ISSUE-010: Skin shows at Lira's armpit in the walk
**Found:** 2026-12-08, the G7.2a render review
**Severity:** P3 (nice-to-fix)
**Where:** `Assets/Art/Characters/lira_fence/character.fbx`, right armpit; the first frames of `docs/review/G7.2a/walk.png`
**Description:** a small ragged patch of skin shows between the sleeve and the body of the hoodie while the arm swings. It was
there before the neckline fix of the same day.
**Why deferred:** small, and outside the redos the owner asked for.
**To fix:** find the cause first (not investigated). It may lie in the hoodie's weights or in the skin cut under it.

## ISSUE-011: The engine never knows where the player is, so proactive lines never fire
**Found:** 2026-12-10, the G4.3 live pass (`docs/LIVE_PASS.md`)
**Severity:** P1 (blocks G4.3: `ProactiveLinesLiveTests.Engine_Pending_Line_Opens_The_Panel` cannot pass)
**Where:** the engine seed at `engine-v0.1.0` and the game's travel code (`WorldClock.EnterLocationAsync` only advances the clock)
**Description:** `player_demo` has no `LOCATED_AT` edge in the release stack's graph (NPCs all have one). The engine's
proactive engine only checks NPC/player pairs at the same location (`CYPHER_COLLOCATED_PAIRS` in
`graph/location/player_location_reader.py`) and returns before logging when there are none, so over 31 clock advances it
produced no line and no `proactive_tick_done` log. The test's location resolver only fakes co-location on the client side.
The tag's OpenAPI has no player-move endpoint; the only way to place the player is the generic `POST /v1/graph/edges/LOCATED_AT`.
**Why deferred:** owner decision 2026-12-10: player location is the engine's job (NPCSystem ISSUE-515), not a
game-side write through the generic edges API. Waits for a new engine tag.
**To fix:** `../TICKETS.md` items 13 (engine: seed the player, add a move route, new tag) and 14 (game: bump
`ENGINE_VERSION`, call the route on travel, re-run G4.3; `docs/LIVE_PASS.md` lists the other results, already green).
