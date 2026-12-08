# Decisions

Ids: `D-NNN` for code/process, `ART-DEC-NNN` for art. Monotonic, never reused. Engine-side decisions live in
NPCSystem (`planning/DECISIONS.md`, e.g. DEC-374 for this repo's existence).

## D-001: Realistic art, and testing local 3D generation is a goal in itself
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner)
Realistic look. The bake-off measures TRELLIS.2, Hunyuan3D-2.1, SF3D and MPFB2 on our own subjects; overnight
and weekend runs are acceptable. The art bible is locked only after the source inventory (A1), because several
sources may be toon-shaded. Without MetaHumans, emotion is carried by tone, body animation and an emotion badge;
close-ups only for bodies with usable blendshapes.

## D-002: Serial roadmap execution now; the parallel loop later, behind criteria
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner)
Tasks run one per session through `/expand-next`, in the NPCSystem LOOP:QUEUE format (`Deps:`, `Files:`), so the
queue is loop-ready. NPCSystem's overnight loop (~3,300 lines tied to make, Python and Neo4j) is not ported.
Re-open when all hold: the gate has been reliable for 20 tasks; scenes are generated; `Library/` is excluded from
the worker `git clean`; a local Unity Accelerator runs. Each worktree needs its own Library import and editor.

## D-003: Scenes are built from data by Editor builders
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED
Scene and prefab YAML is merge-hostile and not agent-verifiable. Builders in `Assets/Game/Editor/SceneBuild/`
regenerate scenes from `Assets/Game/Data/*.json`; tasks change code and data only.

## D-004: One roadmap for code and art; the UE art-roadmap skill is not ported
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED
Art is track A of `planning/ROADMAP.md`, not a second ART_ROADMAP (one path per concept). The UE skills
`asset-checks`, `blender-build` and `art-review` are ported as `demo-asset-checks`, `demo-blender-build` and
`demo-art-review` (project skills; the UE originals stay untouched for the frozen UE project).

## D-005: XR game assets are personal-use sources
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner)
Extracted assets are used directly where they fit, otherwise as image-to-3D references. The audience is the
owner only. Every such asset carries `redistributable: no` in `docs/ASSET_MANIFEST.md`; anything shared beyond
the owner must first replace them. Raw extractions stay in `ArtSource/raw/` (gitignored).

## D-006: Characters use a hybrid route
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner, side session)
MPFB2 provides the deforming body and the rig. Hunyuan meshes supply clothing, hair and accessories. XR 2D art
is the likeness and texture reference. Clothing gets its skin weights from the body via Blender Data Transfer.
Pre-rigged XR meshes are still used directly where they fit.

## D-007: Generators: hosted Hy3D 3.6 for hero pieces, Hunyuan3D-2.1 for local bulk
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner, side session)
Hosted Hy3D 3.6 (free web tier, about 20 generations a day, owner-run) makes hero props and building façades.
Only our own concept sheets are uploaded, never XR images. Hunyuan3D-2.1 is the only local bulk generator.
TRELLIS.2 and SF3D are dropped (removed from A0.2, A4.1 and `docs/BAKEOFF.md`); Hy3D 3.6 replaces them as a
bake-off route.

## D-008: Rigging: MPFB2 game rig or Rigify for humanoids
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner, side session)
Humanoids use the MPFB2 game rig or Rigify, mapped to a Unity Humanoid avatar. UniRig and Puppeteer are only for
non-humanoids (monsters). AccuRig and Mixamo are dropped (not local or not open).

## D-009: Animation sources, in priority order
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner, side session)
1. Quaternius Universal Animation Library 1 and 2, free Standard packs (CC0).
2. GVHMR video-to-motion from footage the owner films.
3. HY-Motion 1.0 text-to-motion (local).

All clips are retargeted through Unity Humanoid. The UAL Source pack ($14.99) is bought only if a needed clip is
missing.

## D-010: Environment: CC0 first, tileables on large surfaces
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner, side session)
CC0 first: Poly Haven for models, HDRIs and textures; ambientCG for tileable materials. Tileable materials go on
large surfaces; generated textures only on single objects. A separate session catalogues free assets into
`docs/FREE_ASSET_CANDIDATES.md`; that file is owned by that session and is not edited here.

## D-011: Engine-free tasks no longer wait for the first engine release
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner)
`engine-v0.1.0` (G0.1) will not exist for a while, so Unity-only work is unblocked: G0.3 (agent-only
verification) → `Deps: none`; G2.1 keeps `Deps: G0.3`; G1.2 is split into G1.2a (SafeEnum and its tests, no
generated DTOs, `Deps: none`) and G1.2b (the fallback line on timeout or engine-down, `Deps: G1.1`). Every task
that calls the engine or uses generated DTOs stays behind G0.2.

## D-012: `/demo-next`, its headless `--auto` mode and the serial loop runner
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner)
- The project command is renamed `/expand-next` → `/demo-next`: a global `~/.claude/commands/expand-next.md`
  (the project harness) shadowed it. D-002's wording predates the rename.
- `/demo-next --auto` never asks a question. It picks the first ready G task that does not depend on G0.1/G0.2,
  has no `Owner-run:` line and needs no live Editor, and ends with exactly one line:
  `AUTO_STATUS: TASK_COMPLETE <id>` | `AUTO_STATUS: OWNER_RUN <id>` | `AUTO_STATUS: HALT <reason>`.
- `scripts/run-loop.ps1` runs fresh `claude -p "/demo-next --auto"` sessions one after another (D-002: no
  parallelism) with the Unity Editor closed. It stops on HALT, OWNER_RUN, a red gate it re-runs itself, a dirty
  tree, or `-MaxTasks` (default 3), and appends one row per task to `planning/LOOP_LOG.md` (uncommitted).
- Permissions: `.claude/settings.json` allowlists only what tasks need (unity test/status, git add/commit/status/
  diff, `py -3.12` roadmap lint and tests, the gate script, Read/Edit in the repo) and denies history rewrites,
  `ProjectSettings/`, `Packages/`, generated DTOs, the asset-candidates file. Self-protection
  (`.claude/`, the runner, its settings, `check.ps1`) and the sibling-repo deny (`Edit(../**)`, moved there by D-014's session) live in `scripts/loop.settings.json`, loaded only by the
  headless sessions, so interactive sessions can still maintain the loop. Never `--dangerously-skip-permissions`.

## D-013: Scene-builder idempotency is content-equal, not byte-identical
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (headless G2.1 session; confirmed by owner)
G2.1's "two runs → identical scene file" is met as **content-equal** (the second of ISSUE-002's two sanctioned
options): same hierarchy, component types and serialized values. Unity assigns every newly created object a fresh
random local fileID on save, so the raw YAML is never byte-identical, and the documented stable-fileID APIs are
fragile to drive headless. `WorldSceneBuilderTests.Rebuild_Produces_Identical_Content` builds twice and compares a
canonical signature (hierarchy + component full-type names + localPosition/euler/scale + BoxCollider trigger/size/
centre). Generated scenes (`Thornfield.unity`) are therefore not committed as task artifacts; the builder
regenerates them on demand. Resolves ISSUE-002.

## D-014: Clothing and hair come from MPFB, not Hunyuan (amends D-006)
**Date:** 2026-12-03 · **Status:** ✅ ACCEPTED (owner, AssetLab pipeline review)
Hunyuan3D-2.1 gives one closed, thick solid per image, in the drawing's proportions and with baked lighting. A
garment made that way needs the full post-chain plus shrinkwrap, Data Transfer and manual poke-through cleanup, and
still clips when it deforms. Clothing therefore uses, in order: (1) an MPFB/MakeHuman library garment re-textured
from the 2D art, then (2) a garment derived from the body (select body faces → MPFB MakeClothes; suits swimsuits,
leggings, tight tops). (3) Hunyuan only for **rigid accessories** (hats, belts, bags, jewellery, weapons) and the
rare garment with no library match. Hair uses MPFB/MakeHuman hair-card assets, never a Hunyuan solid. Proxies
follow the body's shape keys and carry delete-groups, which removes most fitting work. The owner installs the
MakeHuman system-asset pack (CC0) when clothing work starts. The owner judges generated-asset quality by eye in
Blender; agents don't view outputs.

## D-015: Art lands in NpcDemoUnity; binaries in Git LFS
**Date:** 2026-12-04 · **Status:** ✅ ACCEPTED (owner)
Approved AssetLab outputs are promoted into `Assets/Art/<Kind>/<id>/` (Characters, Animation, Modular, Props, Ground,
Vegetation) with a manifest row, and are checked there by NpcDemoUnity's own import checks (G7.1, G8.0). No side Unity
projects: the scratch `AssetLab/scratch/UnityHumanoidCheck` is ported into G7.1 and deleted once Rino passes in this
project. Art binaries (`*.fbx *.blend *.png *.jpg *.tga *.exr *.psd *.wav *.ogg`) are tracked by Git LFS. Unity locks a
project to one Editor: batch checks need the Editor closed, otherwise they drive the running Editor (`unity-pipeline`).

## D-016: Everything that does not need the engine runs before the release (amends D-011, G6.2)
**Date:** 2026-12-04 · **Status:** ✅ ACCEPTED (owner)
The old rule "no art integration (G7+) before the greybox gate G6.2" is dropped. A task waits for G0.1/G0.2 (or a task
behind them) only if it calls the engine or uses generated DTOs. Mixed tasks are split into an engine-free part and an
engine part (G7.2, G7.3, G8.2, G9.1). The roadmap lint's R4 still holds: the greybox never waits for art.
The owner's goal: prove that the pipeline can build the whole world (several villages, many NPCs), then build it, tie
the seed to it, release the engine and code the rest of the game.

## ART-DEC-001: A village exterior joins the four sets
**Date:** 2026-12-04 · **Status:** ✅ ACCEPTED (owner)
Beyond the four designed sets (tavern, back room, market square, barracks), the world gets an outdoor village that joins the
sets: streets, houses, ground and vegetation. `layout.json` gains a village id per location, so further villages are
data (task G2.4).

## ART-DEC-002: MegaKit to realistic, split by kind of asset (experiment)
**Date:** 2026-12-04 · **Status:** 🧪 EXPERIMENT (owner), decided by the slice (A6.9)
The Quaternius Medieval Village MegaKit (CC0, stylised low-poly, 176 pieces) is the layout source, made realistic:
- **Modular pieces** (walls, roofs, floors, doors, windows) keep their geometry, so the grid and the snapping edges
  survive. Headless Blender bevels them, sets weighted normals and world-space UVs at a fixed texel density, and puts
  ambientCG / Poly Haven PBR sets on them (recipe B `realify_modular`). Regenerating these pieces with Hunyuan would break
  the grid and the seams, and would bake lighting in (D-010).
- **Props** are regenerated with AI: a turntable render → ComfyUI img2img → Hunyuan3D-2.1 shape and paint → post-chain → fit
  to the original's bbox and pivot (recipe C `prop_regen`). Each prop is scored against its Poly Haven CC0 equivalent.
- **Ground and vegetation** come from CC0 tileables and Poly Haven models first, and are generated only for gaps (recipe D).
Risk: stylised proportions survive realistic materials. The slice (one street corner) shows whether that's acceptable before any bulk work.

## ART-DEC-003: The body comes from the drawing, not from sliders (experiment)
**Date:** 2026-12-04 · **Status:** 🧪 EXPERIMENT (owner), decided by A8.5
MPFB never reads the drawing: today someone shapes 02_body by eye. Two routes remove that, scored on Rino (A8.4):
- **Route B, StdGEN → MPFB fit (main candidate):** StdGEN is trained on anime characters and returns body, clothes
  and hair as separate layers in A-pose, so the MPFB macros are fitted to the bare body, not the outfit. MPFB keeps
  what made Rino pass in Unity: the Humanoid rig, 67 face shapes and separate clothes. StdGEN's clothes and hair
  layers may later replace library pieces (not in scope).
- **Route A, AniGen alone:** one image → mesh, skeleton and skin weights, no MPFB. No face shapes and a generated
  skeleton to remap, so it is aimed at background villagers and animals (MPFB makes only people).
- **Route B goes beyond the sliders (owner, 2026-12-05):** after the macro fit, the MPFB body is conformed to StdGEN's
  surface as a smoothed shape key with a strength (A8.2). MPFB's topology, rig and face shapes stay; the shape can
  exceed MPFB's macro range. Raw StdGEN mesh + auto-rig was rejected: uneven joint topology, no face shapes, guessed weights.
- **Dropped: AniGen → MPFB fit.** It discards AniGen's rig, and its fused, clothed mesh measures the outfit, not the body.
Both need a full-body drawing; clothed is fine. Not used: DRiVE (no confirmed official code release), SMPL-X fitting
(made for photos, research licence). Licences go in AssetLab `VERSIONS.md`; outputs stay personal-use.

## D-017: The loop runs unattended all night, beside the NPCSystem loop, and may work in AssetLab
**Date:** 2026-12-04 · **Status:** ✅ ACCEPTED (owner) · amends D-002, D-012
The owner reviews once in the morning and asks for small redos, rather than being needed at every stage.
- **Runner** (`scripts/run-loop.ps1`): a per-session timeout with a process-tree kill; stale Unity lockfile, orphan
  batch Unity and `.git/index.lock` cleared before each task; TASK_COMPLETE believed only with a new commit naming the
  id, a ticked box and a green gate (AssetLab's tests too when it changed); a failed task (HALT, unproven, timeout)
  is stashed and skipped and the night goes on (stop after 3 failures in a row); a usage limit sleeps until the
  named reset (both loops share one Claude account); BelowNormal priority; ends at `-StopAt`, `-MaxTasks`, an empty
  queue or a red HEAD. Covered by `scripts/test_run_loop.py` with a fake `claude`.
- **Picking:** either track, file order, skipping Owner-run tasks and tonight's failures; `OWNER_RUN` only when
  nothing else is left. Visual checks are PNGs rendered by code into `docs/review/<id>/`, listed in
  `planning/REVIEW.md` for the morning review.
- **AssetLab:** sessions get `--add-dir ../AssetLab`, its tests and `git -C ../AssetLab` add/commit (AssetLab first,
  then the tick here). The sibling deny is now explicit: `../NPCSystem*`, `../npc-engine-release` and the frozen UE project
  (the NPCSystem loop stops its night when its worktrees change).
- **GPU:** one lock shared with NPCSystem (DEC-376) and AssetLab; replaces CLAUDE.md's "never two" rule.
- **Gate reports** move to `Logs/gate/` (gitignored, readable by sessions); a batch failure prints the failing tests.

## D-018: Lean loop sessions; the runner picks the task; halts are remembered; limits are resumed
**Date:** 2026-12-06 · **Status:** ✅ ACCEPTED (owner) · amends D-012, D-017
Sessions started at 40–52k tokens, read the whole roadmap, and some went to tasks that could not finish (A6.3, A6.6, A6.8).
- **The runner picks** (`scripts/roadmap_task.py --next`) and sends `scripts/loop_prompt.md` plus the phase intro and that
  one task on stdin. `/demo-next` is interactive only; `--auto`, `--skip` and `OWNER_RUN` are gone.
- **Lean flags:** sonnet, effort medium (was high; no high fallback, a failed task is not retried and is handled by hand in the morning), project and local settings only, no MCP servers, six tools. `usage.csv` gets a row
  per session.
- **Remembered halts:** `halted.json` maps a failed task to a hash of its text. It is skipped until the text changes or
  `-Retry <id>`. An API error is not held against the task.
- **`Needs:`** names input files; a missing one starts no session. Lint rule R5: a cited open task must be a dep.
- **Permissions:** sessions skip prompts (`bypassPermissions`); the deny rules stay, with the `git -C` forms added. A shell
  command can get around an edit deny, so a commit touching a protected file is moved to `loop-failed/<id>-protected`.
- **No ungated commits:** the commits of any other task that did not complete are moved to `loop-failed/<id>`.
- **Usage limit:** the tree stays, the runner waits and continues the same session; past `-StopAt` the next launch does.
  `-MaxUsageSleeps` is gone.
- A6.6 and A6.8 are split. A6.8b may download from polyhaven.com only.

## D-019: Loop sessions load only this repo's instructions
**Date:** 2026-12-07 · **Status:** ✅ ACCEPTED (owner) · amends D-018
Measured first call, before the task prompt: 18.3k tokens, now 9.4k. `--setting-sources project,local` does not stop
`~/.claude/rules` from loading.
- `loop.settings.json`: `claudeMdExcludes` drops the user's global rules; `includeGitInstructions: false` drops the CLI's
  commit and PR guide (`loop_prompt.md` has its own git rules, and the deny rules still block push, reset and the rest).
- The runner sets `CLAUDE_CODE_DISABLE_AUTO_MEMORY=1`.
- `-StopAt` defaults to `none`: the night ends at `-MaxTasks`, an empty queue, a red HEAD or `-MaxFailures`.

## D-020: The gate runs the loop runner's tests only when a loop script changed
**Date:** 2026-12-07 · **Status:** ✅ ACCEPTED (owner) · amends D-017
The 19 tests in `test_run_loop.py` launch the real runner, and every gate paid for them: 250 to 530 s on 2026-12-07, beside the
NPCSystem loop. The other 18 script tests take 0.05 s. Each task runs the gate at least twice, and a loop session may not
change the runner at all.
- `check.ps1` runs them only when a loop script has uncommitted changes, or when git cannot say. `-LoopTests` forces them.
- A hand edit to the runner still triggers them, because the gate runs before the commit.

## D-021: The gate puts back committed review renders that its tests rewrote
**Date:** 2026-12-07 · **Status:** ✅ ACCEPTED
Render tests write to `docs/review/<id>/` in every gate, and the bytes differ from run to run. G7.2a's test left the tree
dirty after G7.3a's green gate, which stopped the loop; every later task would have stopped it too.
- `check.ps1` restores a committed render that was unchanged before the gate. New renders and ones already edited stay.
- To change a committed render on purpose, run only its test after the gate, then commit the PNG.

## D-022: Promoted assets carry their textures; .blend sources live in ArtSource
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner) · amends D-016
Promoted FBXs arrived without their textures, and each asset's `.blend` sat beside the FBX in `Assets/`, where Unity imported it
for nothing.
- `ArtSource/<Kind>/<id>/` holds the `.blend` sources and is tracked through LFS; `ArtSource/raw` stays ignored. No `.blend` lives
  under `Assets/` (an EditMode test enforces it).
- AssetLab's promote step now copies an asset's `Textures/` and writes `materials.json` (slot -> maps and scalars) beside the FBX.
  `promote-textures` is the backfill for assets promoted earlier: lira_fence and the 11 modular pieces.
- Every asset is self-contained: 79 texture files hold only 28 distinct images, copied per asset rather than shared.
- U3 turns `materials.json` into URP Lit materials and remaps the FBX's slots to them.

## D-023: Loop runner hardening: required AssetLab hardware, status line, review hold
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner brief U6) · amends D-017, D-018
- **AssetLab suite fails instead of skipping:** `Invoke-Gates` sets `AL_REQUIRE_BLENDER=1` and `AL_REQUIRE_GPU=1` for that suite only
  and restores the old values after it, failure included. It still runs only before the night and after a task that moved
  AssetLab's HEAD.
- **Stop hook:** `scripts/loop_stop_hook.py`, registered in `loop.settings.json` only, blocks the end of a session whose last message has
  no `AUTO_STATUS:` line (the runner's rule). It blocks once: `stop_hook_active` lets the next stop through, and unreadable input lets
  the session stop with the reason on stderr.
- **Missing status line:** with no API error and proof (new commit naming the id, box ticked), the task counts as complete on the
  same terms as before (protected files, gate, clean tree), and the log row says the line was missing. Unproven stays FAIL, an API
  error stays ERROR.
- **Review hold:** a task whose Done-when names `docs/review/` is logged `REVIEW` (a success). `scripts/review_hold.py` holds, for the
  runner, (1) such a task whose own `- [ ] <id>:` line in `planning/REVIEW.md` is still open and (2) every task that depends on one
  unless all its REVIEW.md lines are ticked (a missing line is not approved; the id matches exactly). Held tasks reach
  `roadmap_task.py --next` through a temporary copy of halted.json, never the real file. Only the owner ticks: the runner sets aside a
  session whose commits add or change a REVIEW.md line to ticked.

## D-024: AssetLab GPU steps reserve the card and free it
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner) · extends NPCSystem DEC-376; the AssetLab side of D-030
- `pipeline/gpu_reservation.py` is used by every `gpu` step and by `run_queue.py` GPU batches. It waits only on the shared lock; the
  timeout names the holder's pid and owner, and unloads nothing.
- After acquiring, one VRAM check, because Ollama may have been used without the lock. Over the bar, idle models are unloaded and
  get up to 30 s to free their memory. Still over it, the step fails and names what holds the VRAM.
- On release, on success, failure and interrupt, idle models are unloaded before the lock is given up.
- Idle means: not past its expiry, no request completed for 2 minutes, GPU load low. A busy model, or one that cannot be judged, is
  left alone and logged. Nothing is killed.

## D-025: Engine tasks run overnight on fakes and recorded fixtures; live checks are one owner step
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner) · amends D-011, D-016, D-018
engine-v0.1.0 is out and G0.2 is done, so the runner no longer holds back tasks behind G0.1/G0.2; `Deps:` is enough.
- Loop sessions use a fake `IHttpSender` and the payloads in `Assets/Game/Tests/EditMode/Fixtures/`, recorded at the tag. They may
  write `[Explicit, Category("Live")]` tests but never run them: the demo stack never runs on an NPCSystem night.
- The live checks of G2.3, G4.1, G4.2 and G4.4 are one owner step, G4.3. The badge (G7.3b) is checked live in G10.2: G4.3 is part
  of the greybox, which may not wait for art (lint rule R4).
- G6.2 and G8.2b need the live engine, so they are `Owner-run:` too.

## D-026: No WebSocket client in v1
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner)
The engine generates the whole reply before it cuts it into chunks, so the socket shows the first word no sooner than REST. G1.3 is
dropped, the word-by-word reveal stays cosmetic, and proactive lines come from `GET /v1/dialogue/pending` (G4.4).
Revisit when the engine streams real tokens.

## D-027: The engine decides what an NPC reveals
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner)
G4.2 is only the relationship meter; the game has no trust gate (CLAUDE.md: no engine logic here). Known limit until the engine's LLM
work fixes it: an NPC can be talked into telling what its secret hides (NPCSystem ISSUE-510).

## D-028: Quests and the faction fork wait for engine 0.2.0
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner)
In 0.1.0 every `POST /v1/action` type returns an error, and the `/v1/quest/*` routes are deprecated. G5.1 and G5.2 are built on
`/v1/action` only, after G0.4 moves the demo to 0.2.0. G6 waits with them.

## D-029: The design facts live in this repo
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner)
The earlier Unreal project is dropped as a source. `docs/GAME_DESIGN.md` holds what the open tasks need; the engine seed at the tag wins
where they differ.

## D-030: The GPU is reserved, used, then freed
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner)
Every GPU user in this repo, interactive ones included, starts through `scripts\gpu-run.ps1 <program> [arguments]`.
- It takes the lock shared with NPCSystem and AssetLab (NPCSystem DEC-376), runs the program, unloads every Ollama model and releases the
  lock, also when the program fails. Exit code: the program's own, or 75 when the GPU stayed busy for the whole wait (1 h).
- It never unloads a model or removes a lock while another live process holds the GPU.
- The release stack's `.env` sets `OLLAMA_KEEP_ALIVE=2m` (the 0.1.0 default is 30m), so a model loaded outside gpu-run also goes away soon.
- The gate without `-Live` uses no model and needs no lock.

## D-031: The gate is quick by default; a commit needs `-Full`
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner)
A full gate took 5 to 10 minutes on 2026-12-08, and every inner-loop run paid for PlayMode.
- `check.ps1` runs EditMode only. `-Full` adds PlayMode. `-Fast` is still accepted and changes nothing.
- Whoever proves a commit passes `-Full`: the loop session, the runner's own gates, `/demo-next`, `engine-upgrade.ps1`.
- `scripts\new-worktree.ps1` makes worktrees with a copy of `Library`, so their first Unity run skips the full reimport.

## D-032: The three repos sit in `GameEngine`, what they spawn in `GameEngine\_work`
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner)
`NPCSystem`, `NpcDemoUnity` and `AssetLab` are side by side, so `..\<repo>` paths keep working. The engine release worktree is
`..\_work\NPCSystem\npc-engine-release` (same folder name, so the same compose project and volumes). `new-worktree.ps1` adds
worktrees under `..\_work\NpcDemoUnity\`.

## D-033: One overnight loop per repo, all running at once
**Date:** 2026-12-08 · **Status:** ✅ ACCEPTED (owner asked for L0.4)
The NpcDemoUnity, AssetLab and NPCSystem loops run at the same time without breaking each other. `scripts\run-loop.ps1` reads
`<Root>\scripts\loop.config.json` when it exists (AssetLab's roadmap runs in a second instance, not a second roadmap in one runner).
Without the file the runner behaves as before (NpcDemoUnity, AssetLab beside it, its unittest suite as that repo's gate).
- The config names the state folder (`%LOCALAPPDATA%\<name>\loop`), roadmap, prompt, protected regexes, gate, the other repo and its
  gate. A bad config, a missing field or a missing named file stops the run (exit 2) before any session. The helper tools stay the
  runner's own.
- Two named system mutexes per checkout, named by a hash of its normalised full path. `loop`: held for the whole run by the runner
  whose Root it is; held already means a second launch, which exits 2 having changed nothing. `tree`: held by whoever may write that
  checkout: its own runner for the whole run, or the other runner while it borrows the checkout for one task. A runner that finds its
  Root's tree held waits for it, up to `-StopAt`, before it clears a lock, checks the tree or runs a gate. A dead holder's mutex counts as
  taken. (A first design took one mutex per pair of repos; it made the two loops take turns, which is not wanted.)
- A task borrows the other repo only when a path on its `Files:` line starts with the config's `otherRepo` (default `../AssetLab`);
  a mention in `Needs:` or `Spec:` is a read. The runner takes the other tree's mutex without waiting. If it is held (that repo's own
  loop runs), every task that needs the repo is passed over for this pick with `<repo> is in use by its own loop`, never halted, and
  the picker goes on. The other tree must be clean and its gate green first (the green HEAD is remembered for the night); otherwise those
  tasks are skipped for the night, one row says why, and the night goes on.
- A borrow never leaves the other repo in a state that stops that repo's own loop. One function (`Close-Borrow`), used by every way
  out of the run (each exit, break, launch error and rewritten-history halt, through a `finally`), leaves it clean and on the HEAD from
  before the task, or on the task's commits when this run proved the gate green. This amends D-017/D-018: a failed borrowed task's
  commits in the other repo are now set aside as in Root (leftovers stashed as `loop <name>: skip <id>`, commits to `loop-failed/<id>`,
  `-protected` after a protected hit, reset to the old HEAD) instead of staying. It acts only while the tree mutex is held and only if
  the old HEAD is still an ancestor; otherwise nothing is touched, the log row says UNTOUCHED and the night stops. A red gate in either
  repo after a borrowed task is a FAIL (both repos undone, remembered in halted.json, the night goes on). A usage-limit wait inside the
  run keeps the borrow; a limit that ends the run (past `-StopAt`, or right after waking) undoes both repos, removes resume.json and
  does not remember the task, so a task that borrows is never resumed across launches (such a resume file, or an old-format one, is
  discarded without touching either repo). Only a killed runner cannot clean up; its borrowed repo stays as it was.
- Without a borrow a runner never writes, stashes, resets, gates, kills a Unity for, clears a lock in, or reads the dirt or HEAD of the
  other repo; the initial gate covers Root only. Only a session that borrowed is given `--add-dir` for the other repo.
- A Unity process counts as open on a repo only when its `-projectPath` is exactly that folder (a look-alike or a worktree path is not it),
  so one loop cannot kill another's batch Unity.
- A session's commits in a borrowed repo are checked against that repo's own protected list (its config, else the NpcDemoUnity list when
  this repo is configured); a hit fails the task, and the commits go to `loop-failed/<id>-protected` there.
- GPU: a `GPU: yes` task is passed over (never halted) while the shared lock is held by a live process; the picker only reads it. After
  such a task the repo's own gate gets `-Gpu` (AssetLab then requires its GPU tests to run); without it `check.ps1` sets `AL_SKIP_GPU=1`,
  so an ordinary gate never waits for the lock. A TIMEOUT on a `GPU: yes` task is not remembered in halted.json (it was probably waiting
  for the lock) but counts towards `-MaxFailures`. NpcDemoUnity's gate never gets `-Gpu`.
