# NpcDemoUnity — Roadmap (full v1)

**How to use:** one task per session with `/demo-next`. It picks the first open task whose `Deps:` are all
ticked, by default from track G. Track A is mostly `Owner-run` (you judge the art) or overnight generation in
`..\AssetLab`. The detail lives here so a session loads one task, not the whole design.

**Source of the mechanics:** `..\DemoGame\docs\game_design_roadmap.md` (phase N here ≈ design phase N).
**Format** (linted by `scripts/check_roadmap.py`, part of the gate):
- every open task has `Deps:` (`none` allowed; task or phase ids) and `Files:` (backticked paths);
- no task in G0–G6 may depend on track A: the greybox never waits for art;
- `Owner-run:` = a human step; `/demo-next` stops and prints the instructions instead of doing it.

Two tracks run in parallel in *your* time: track G in sessions, track A overnight/weekends. They meet at G7/G8.

<!-- LOOP:QUEUE start -->

### Phase G0 — Engine link (design phase 0)
- [ ] **G0.1** Cut the first engine release and bring the demo stack up
  Files: `ENGINE_VERSION`, `scripts/engine-up.ps1`
  Deps: none
  Owner-run: in NPCSystem, on a commit where `make check` is green: `git tag engine-v0.1.0 <sha>`. Then here: `scripts\engine-up.ps1`.
  Done when: `/health` reports the tag's short sha; `docker volume ls` shows `npc-engine-release_*` volumes separate from `npcsystem_*`; seed ran without error.
- [ ] **G0.2** Generate the DTOs from the tagged spec
  Files: `scripts/gen-api.ps1`, `Assets/Game/EngineApi/Generated/`, `Assets/Game/EngineApi/NpcDemo.EngineApi.asmdef`
  Deps: G0.1
  Spec: run `scripts\gen-api.ps1`. Add the Newtonsoft reference to the EngineApi asmdef (`overrideReferences` + `Newtonsoft.Json.dll`). If the generated models need generator support files (`AbstractOpenAPISchema`, `ClientUtils`), keep only those; delete the generated client/API classes.
  RED anchor: EditMode `GeneratedDtoTests.DialogueResponse_Deserializes_RecordedPayload` against a payload captured from the live stack into `Assets/Game/Tests/EditMode/Fixtures/`.
  Done when: the project compiles with the generated code; the test passes; `GENERATED_FROM.txt` names the tag.
- [x] **G0.3** Prove agent-only verification end to end
  Files: `Assets/Game/Editor/SceneBuild/SmokeSceneBuilder.cs`, `Assets/Game/Tests/EditMode/SmokeSceneBuilderTests.cs`, `AgentScripts/SmokeProbe.cs`, `docs/AGENT_PLAYBOOK.md`
  Deps: none
  Spec: an Editor builder creates `Assets/Scenes/Smoke.unity` (camera, light, one capsule, a UI text). Drive it with no human: build scene → Play → `script eval` reads state → screenshot → console check (skill `unity-pipeline`). Write the exact command sequence into `docs/AGENT_PLAYBOOK.md`. If any step cannot be done by CLI, log it in ISSUES and switch to the CoplayDev "MCP for Unity" fallback.
  Done when: the playbook's sequence runs clean twice in a row; the screenshot is attached to the session summary.

### Phase G1 — Engine client (design phase 1)
- [ ] **G1.1** Config and REST transport
  Files: `Assets/Game/EngineApi/EngineConfig.cs`, `Assets/Game/EngineApi/RestTransport.cs`, `Assets/Game/Tests/EditMode/RestTransportTests.cs`
  Deps: G0.2
  Spec: load `Config/engine.local.json` (template `Config/engine.example.json`); Bearer header; the dual envelope (`/v1/dialogue` and `/v1/action` return the raw model, everything else `OkEnvelope`) per `..\DemoGame\docs\ENGINE_CONTRACT.md` §2. Transport behind `IHttpSender` so tests use a fake (2 implementors: real + fake).
  RED anchor: `RestTransportTests.Unwraps_OkEnvelope_But_Not_Dialogue`.
  Done when: envelope, auth header, 3 s health timeout and 30 s dialogue timeout are tested.
- [x] **G1.2a** Enum fallbacks (engine-free)
  Files: `Assets/Game/EngineApi/SafeEnum.cs`, `Assets/Game/Tests/EditMode/SafeEnumTests.cs`
  Deps: none
  Spec: an unknown enum value parses to a declared `Unknown`, never throws (ENGINE_CONTRACT §7). Generic over any enum that declares `Unknown`; no generated DTOs needed (D-011).
  RED anchor: `SafeEnumTests.Unknown_Value_Falls_Back`.
  Done when: unknown, null, empty and differently-cased values are tested.
- [ ] **G1.2b** The fallback line on timeout or engine-down
  Files: `Assets/Game/Core/FallbackLines.cs`, `Assets/Game/Data/fallback_lines.json`, `Assets/Game/Tests/EditMode/FallbackLinesTests.cs`
  Deps: G1.1
  Spec: a timeout or engine-down returns a per-NPC canned line from `fallback_lines.json`.
  RED anchor: `FallbackLinesTests.Engine_Down_Yields_Npc_Line`.
  Done when: engine down → fallback line, tested with the fake transport.
- [ ] **G1.3** WebSocket streaming client
  Files: `Assets/Game/EngineApi/WsFrames.cs`, `Assets/Game/EngineApi/DialogueStream.cs`, `Assets/Game/Tests/EditMode/WsFramesTests.cs`
  Deps: G1.1
  Spec: `ClientWebSocket` to `/ws/dialogue` with Bearer auth. Hand-write the 4 frame types (`token`, `done`, `error`, `proactive_line`) from the tag's `src/npc_engine/api/routes/dialogue/ws_frames.py` (NPCSystem ISSUE-408 tracks publishing them). Fixture frames are copied from the tag.
  RED anchor: `WsFramesTests.Parses_All_Four_Frame_Types`.
  Done when: frames parse; an unknown frame type is logged and skipped; a `[Explicit, Category("Live")]` test streams a non-empty reply from `mira_innkeeper`.

### Phase G2 — World skeleton and tick (design phase 2)
- [x] **G2.1** Layout data and the scene builder
  Files: `Assets/Game/Data/layout.json`, `Assets/Game/Editor/SceneBuild/WorldSceneBuilder.cs`, `Assets/Game/Tests/EditMode/LayoutTests.cs`
  Deps: G0.3
  Spec: greybox boxes for `loc_tavern` (+ back room), `loc_market_square`, `loc_guard_barracks`; doors as triggers. The builder regenerates `Assets/Scenes/Thornfield.unity` from `layout.json`. No hand-edited scene YAML.
  RED anchor: `LayoutTests.Every_Location_Has_A_Spawn_And_Exit`.
  Done when: the builder is idempotent (two runs → identical scene file).
- [x] **G2.2** Player controller and interaction
  Files: `Assets/Game/Presentation/PlayerController.cs`, `Assets/Game/Presentation/Interactor.cs`
  Deps: G2.1
  Spec: third-person move/run (Input System; Starter Assets as the reference, not a copy), E to interact, Tab for the journal stub.
  RED anchor: PlayMode `InteractorTests.E_Near_Npc_Raises_Interact`.
  Done when: a PlayMode test walks the capsule into a trigger and raises the event.
- [ ] **G2.3** Tick on arrival with an arrival subtitle
  Files: `Assets/Game/Core/WorldClock.cs`, `Assets/Game/Presentation/ArrivalSubtitle.cs`, `Assets/Game/Tests/EditMode/WorldClockTests.cs`
  Deps: G2.1, G1.1
  Spec: entering a location calls `/v1/clock/advance` once (never in the back room); the subtitle shows the new time.
  RED anchor: `WorldClockTests.Arrival_Advances_Once_Per_Location_Entry`.
  Done when: tested with the fake transport; live run shows the subtitle.

### Phase G3 — Seed check (design phase 3)
- [ ] **G3.1** npc_id → body map and the startup check
  Files: `Assets/Game/Data/npc_bodies.json`, `Assets/Game/Core/SeedCheck.cs`, `Assets/Game/Tests/EditMode/SeedCheckTests.cs`
  Deps: G1.1
  Spec: every seed npc_id maps to a body id or to `OffScreen`. At startup read the NPC list from the engine; missing or unmapped ids fail with one message listing both. v1 bodies: the design's 5 (`mira_innkeeper`, `lira_fence`, `aldric_merchant`, `captain_sorn`, `old_henryk`); the other 6 are `OffScreen` until G10.3.
  RED anchor: `SeedCheckTests.Unmapped_Id_Fails_With_List`.
  Done when: a renamed NPC in the seed produces a readable startup error.

### Phase G4 — Dialogue and trust gate, greybox (design phase 4)
- [ ] **G4.1** Dialogue panel with streamed tokens
  Files: `Assets/Game/Presentation/DialoguePanel.cs`, `Assets/Game/Core/DialogueSession.cs`
  Deps: G1.3, G2.2
  Spec: E on an NPC opens the panel; tokens stream in word by word (20 ms/word cosmetic reveal); 30 s timeout → fallback line; `memories_recalled` badge.
  RED anchor: `DialogueSessionTests.Timeout_Yields_Fallback_Line`.
  Done when: live: talking to Mira streams a reply; screenshot in the summary.
- [ ] **G4.2** Relationship meter and Mira's information gate
  Files: `Assets/Game/Core/TrustGate.cs`, `Assets/Game/Presentation/RelationshipMeter.cs`
  Deps: G4.1, G3.1
  Spec: read `/v1/npc/{id}/relationship/{player}`; Mira reveals the recipient's location only above the design's trust threshold.
  RED anchor: `TrustGateTests.Below_Threshold_Withholds`.
  Done when: tested; live run shows the meter move after a friendly exchange.

### Phase G5 — Quests and faction fork (design phase 5)
- [ ] **G5.1** Quest log and confirm prompt
  Files: `Assets/Game/Core/QuestLog.cs`, `Assets/Game/Presentation/QuestLogView.cs`
  Deps: G4.2
  Spec: `/v1/quest/offer` and `/v1/quest/{id}/choose`; the opening hook (stranger with a delivery, recipient found through 2+ NPCs).
  RED anchor: `QuestLogTests.Accepting_Offer_Adds_Active_Quest`.
  Done when: quest chain A can be started and completed in the greybox.
- [ ] **G5.2** Aldric-or-Lira faction fork and Aldric's price gate
  Files: `Assets/Game/Core/FactionFork.cs`, `Assets/Game/Presentation/FactionForkView.cs`
  Deps: G5.1
  Spec: the fork per design phase 5; the back-room door; Aldric's trade price follows the relationship.
  RED anchor: `FactionForkTests.Choice_Is_Final_And_Sent_Once`.
  Done when: both branches playable in the greybox.

### Phase G6 — Gossip chain and journal: THE GREYBOX GATE (design phase 6)
- [ ] **G6.1** Rumor journal
  Files: `Assets/Game/Core/RumorJournal.cs`, `Assets/Game/Presentation/RumorJournalView.cs`
  Deps: G5.2
  Spec: Tab opens the journal; entries come from dialogue; portrait cards use placeholders until G7.
  RED anchor: `RumorJournalTests.Distorted_Version_Is_Linked_To_Original`.
  Done when: a rumor and its distorted retelling show as linked cards.
- [ ] **G6.2** Gossip-chain acceptance: 5 runs out of 5
  Files: `Assets/Game/Tests/PlayMode/GossipChainLiveTests.cs`, `docs/GREYBOX_GATE.md`
  Deps: G6.1
  Spec: act at the barracks (Sorn) → travel → Mira → Henryk retells it distorted. A `[Explicit, Category("Live")]` test plays it 5 times on a freshly seeded stack.
  RED anchor: the live test, run before any tuning.
  Done when: 5/5 recorded in `docs/GREYBOX_GATE.md` with the engine tag. Below 5/5 → an NPCSystem ISSUE, not a game workaround. **No art integration (G7+) before this passes.**

### Phase G7 — Characters and dialogue camera (design phase 7)
- [ ] **G7.1** Character import pipeline (Humanoid avatar, materials, LOD)
  Files: `Assets/Game/Editor/Import/CharacterImportCheck.cs`, `Assets/Game/Tests/EditMode/CharacterImportCheckTests.cs`
  Deps: G6.2, A4
  Spec: an AssetPostprocessor + check for `Assets/Art/Characters/`: valid Humanoid avatar, URP Lit (or the bible's shared skin/hair shader), triangle budget from `docs/ART_BIBLE.md`, blendshape list recorded.
  RED anchor: `CharacterImportCheckTests.Generic_Rig_Is_Rejected`.
  Done when: the bake-off winners import clean.
- [ ] **G7.2** Five NPC bodies in the world
  Files: `Assets/Game/Data/npc_bodies.json`, `Assets/Game/Presentation/NpcBody.cs`
  Deps: G7.1, A5.1
  Spec: swap the capsules for the 5 hero characters; idle, talk and think animations from the D-009 sources (Quaternius UAL 1+2 first), retargeted through Unity Humanoid; look-at.
  Done when: all 5 stand in their locations; screenshot per NPC.
- [ ] **G7.3** Dialogue camera
  Files: `Assets/Game/Presentation/DialogueCamera.cs`
  Deps: G7.2
  Spec: Cinemachine medium shot for every NPC; a close-up only when the body has usable blendshapes; tone carried by body animation and the emotion badge (`/v1/npc/{id}/emotion`).
  Done when: talking to each NPC frames them; emotion badge changes with the engine's emotion.

### Phase G8 — Environment (design phase 8)
- [ ] **G8.1** Real sets from the kit
  Files: `Assets/Game/Data/layout.json`, `Assets/Game/Editor/SceneBuild/WorldSceneBuilder.cs`
  Deps: G6.2, A5.2
  Spec: the builder places kit pieces and props (from A5.2) instead of boxes; the layout stays data.
  Done when: all 4 sets built; frame rate ≥ 60 in the editor on the laptop.
- [ ] **G8.2** Lighting and the VRAM gate
  Files: `Assets/Game/Editor/SceneBuild/LightingBuilder.cs`, `docs/PERF.md`
  Deps: G8.1
  Spec: URP with Adaptive Probe Volumes and baked GI; warm tavern, daylight market. Profile VRAM with the engine stack running.
  Done when: VRAM < 10 GB with the engine stack up; `docs/PERF.md` records the numbers.

### Phase G9 — UI polish and audio (design phase 9)
- [ ] **G9.1** UI pass
  Files: `Assets/Game/Presentation/UI/`
  Deps: G6.2
  Spec: the 7 screens styled to the art bible; serif subtitle font; portrait cards from the real characters once G7.2 lands.
  Done when: every screen reachable by keyboard; screenshots in the summary.
- [ ] **G9.2** Audio
  Files: `Assets/Game/Presentation/Audio/`, `docs/ASSET_MANIFEST.md`
  Deps: G8.1
  Spec: 3 ambience loops, 4 UI sounds (CC0), each with a manifest row.
  Done when: ambience follows the location; sounds play on UI events.

### Phase G10 — Content polish and acceptance (design phase 10)
- [ ] **G10.1** Notice boards and authored text
  Files: `Assets/Game/Data/notice_boards.json`
  Deps: G6.2
  Spec: the 9 notice-board texts; Aldric's confession (design open item).
  Done when: all boards readable in game.
- [ ] **G10.2** v1 acceptance run
  Files: `docs/ACCEPTANCE.md`
  Deps: G7.3, G8.2, G9.1, G9.2, G10.1
  Owner-run: play the full scenario start to finish on a freshly seeded stack; record defects.
  Done when: you sign off in `docs/ACCEPTANCE.md`.
- [ ] **G10.3** Stretch: bodies for the six newer seed NPCs
  Files: `Assets/Game/Data/npc_bodies.json`
  Deps: G10.2, A5.1
  Spec: `bren_smith`, `nessa_priestess`, `dorn_dockmaster`, `vex_spymaster`, `tilda_herbalist`, `garrick_deserter` move from `OffScreen` to bodies; their locations get greybox rooms first.
  Done when: each is reachable and talks.

### Phase A0 — Generation lab (overnight infrastructure)
- [x] **A0.1** AssetLab repo, runner and VRAM preflight
  Files: `../AssetLab/compose.yaml`, `../AssetLab/run_queue.py`, `../AssetLab/README.md`
  Deps: none
  Spec: separate local git repo. One compose service per model, pinned tags, GPU reservation, shared model-cache volume. `run_queue.py` reads `queue/*.json`, refuses to start if more than 1 GB of VRAM is in use, writes `out/<job>/` with `metrics.json` (wall time, peak VRAM, triangles).
  Done when: a forced preflight failure refuses; a dummy job writes metrics.
- [ ] **A0.2** One smoke render per model
  Files: `../AssetLab/services/`, `../AssetLab/docs/VERSIONS.md`
  Deps: A0.1
  Owner-run: overnight: `python run_queue.py queue/smoke` (Hunyuan3D-2.1 shape and paint, UniRig, ComfyUI). Hosted Hy3D 3.6 is not part of the lab (D-007).
  Done when: each model produced a GLB (or an image, for ComfyUI) from the sample input, or has an ISSUE explaining why it cannot run on sm_120 in Docker; `VERSIONS.md` records image tags, CUDA and driver; it records whether the WSL2 sysmem spill worked or the model's offload mode was needed.
- [ ] **A0.3** Blender MCP registered and MPFB2 installed
  Files: `docs/AGENT_PLAYBOOK.md`
  Deps: none
  Owner-run: register the Blender MCP with Claude Code (blender.org/lab/mcp-server; fallback the community `blender-mcp` via `uvx`). Install the MPFB2 add-on in Blender 5.1.
  Done when: `claude mcp list` shows Blender; an agent creates and deletes a cube through it; MPFB2 creates a default human via the MCP.

### Phase A1 — Source inventory
- [ ] **A1.1** Extract and inventory the 12 XR sources
  Files: `docs/SOURCE_INVENTORY.md`, `docs/ASSET_MANIFEST.md`
  Deps: none
  Owner-run: download the games (Succulence is missing) into a folder the agent can read; name it here.
  Spec: per game: engine (detected, not guessed from the folder name), 2D or 3D, extraction tool (AssetRipper / FModel / gdsdecomp / unrpa / RPGM decrypter), extraction result, style (realistic / semi / anime-toon), characters found, rig type, blendshapes, shader, costume fit for a medieval role. Raw output under `ArtSource/raw/<game>/` (gitignored).
  Done when: every row filled; failures (e.g. AES-encrypted `.pak`) recorded with the reason.

### Phase A2 — Art bible
- [ ] **A2.1** Lock the art bible on evidence
  Files: `docs/ART_BIBLE.md`, `planning/DECISIONS.md`
  Deps: A1.1
  Spec: from the inventory: character realism level, one skin/hair shader decision, per-location palettes and references, triangle and texture budgets (hero NPC 30–60k, props ≤ 2k small / ≤ 10k hero, 2K textures default), the casting of each of the 11 NPCs to a source or route.
  Owner-run: approve the bible.
  Done when: approved; an ART-DEC in `planning/DECISIONS.md`.

### Phase A3 — Concept sheets
- [ ] **A3.1** A-pose turnarounds for the bake-off subjects
  Files: `../AssetLab/queue/concepts/`, `docs/BAKEOFF.md`
  Deps: A0.2, A2.1
  Spec: ComfyUI jobs producing a front/side/back A-pose sheet in period costume for `mira_innkeeper` and `old_henryk`, from the inventory references (IP-Adapter or img2img); plain background, full body.
  Owner-run: overnight run, then pick one sheet per subject.
  Done when: one approved sheet per subject is committed under `ArtSource/concepts/`.

### Phase A4 — Bake-off
- [ ] **A4.1** Run the bake-off
  Files: `docs/BAKEOFF.md`, `../AssetLab/queue/bakeoff/`
  Deps: A3.1, A0.3
  Spec: subjects and routes: Mira (extracted mesh if A1 found one, vs the D-006 hybrid: MPFB2 body + Hunyuan 2.1 clothing/hair from the sheet); Henryk (MPFB2 alone vs the D-006 hybrid); one modular wall (Blender MCP + Poly Haven/ambientCG tileables vs a Hy3D 3.6 façade); one hero prop (Hunyuan 2.1 local vs Hy3D 3.6 hosted, owner-run, own concept sheet only). Same post-chain for all: remesh/decimate → re-unwrap → re-bake → metres/orientation → rig (MPFB2 game rig vs Rigify, D-008; clothing weights via Blender Data Transfer) → Unity Humanoid → URP import in a test room.
  Scorecard columns: wall time, peak VRAM, tris before/after, UV/seam defects, deformation (Quaternius UAL walk + talk), blendshapes y/n, screenshot, owner score 1–5.
  Done when: the table is complete.
- [ ] **A4.2** Pick winners
  Files: `planning/DECISIONS.md`
  Deps: A4.1
  Owner-run: score each row 1–5 and pick a route per category (female character, male character, building piece, prop).
  Done when: one ART-DEC per category.

### Phase A5 — Production
- [ ] **A5.1** The five hero NPCs
  Files: `../AssetLab/queue/production/`, `docs/ASSET_MANIFEST.md`, `Assets/Art/Characters/`
  Deps: A4.2
  Spec: Mira, Lira (female route), Sorn, Aldric, Henryk (male route), through the winning chain. Morning review: you flag defects in `../AssetLab/review.md`; the next session writes corrective jobs.
  Done when: all 5 pass `demo-asset-checks` and you accept them; manifest rows have provenance.
- [ ] **A5.2** Kit and props for the four sets
  Files: `Assets/Art/Environment/`, `docs/ASSET_MANIFEST.md`
  Deps: A4.2
  Spec: CC0 first (Poly Haven models, HDRIs and textures; ambientCG tileables), then free Asset Store, then Blender MCP modular kit, then generation (Hy3D 3.6 for hero props and façades, Hunyuan 2.1 for bulk). Tileable materials on large surfaces; generated textures only on single objects (D-010). Candidates: `docs/FREE_ASSET_CANDIDATES.md` (read-only here). Props by room as listed in design phase 8.
  Done when: every prop in the design list exists, passes `demo-asset-checks`, and has a manifest row.

<!-- LOOP:QUEUE end -->

## Session log
| Date | Task | Summary |
|---|---|---|
| 2026-12-03 | scaffold | Repo, layers, gate, roadmap and skills created (see DECISIONS D-001..D-005). |
| 2026-12-03 | A0.1 | AssetLab runner: preflight refuses at 2160 MiB live; noop job wrote a 1-triangle GLB + metrics; 10 unit tests. |
| 2026-12-03 | G0.3 | Smoke scene built by code; playbook sequence (build → Play → frame proof → eval → camera screenshot → console) ran clean twice from the CLI; ISSUE-002 logged. |
| 2026-12-03 | G1.2a | `SafeEnum.Parse<TEnum>` falls back to the enum's `Unknown` for unknown/null/empty/whitespace/cased input, never throws; 5 EditMode tests; gate green. |
| 2026-12-03 | G2.1 | `layout.json` (4 greybox rooms + door triggers) → `WorldSceneBuilder`; idempotency is content-equal (D-013, resolves ISSUE-002); 4 EditMode tests; gate green. |
| 2026-12-03 | G2.2 | `PlayerController` (Input System, WASD+shift run) + `Interactor` (E→OverlapSphere→InteractRequested, Tab→JournalRequested); `NpcMarker`; PlayMode RED confirmed; gate green. |
| 2026-12-03 | ISSUE-003 | Rewrote `InteractorTests` with `InputTestFixture` + `KeyboardState` events; added out-of-range and walking-into-range tests; gate green. |
