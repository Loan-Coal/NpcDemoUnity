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
**D-016:** every task that does not call the engine runs before the release; only engine-bound tasks wait for G0.1/G0.2.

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
- [ ] **G2.4** Village exterior greybox and multi-village layout (ART-DEC-001)
  Files: `Assets/Game/Data/layout.json`, `Assets/Game/Editor/SceneBuild/WorldSceneBuilder.cs`, `Assets/Game/Tests/EditMode/LayoutTests.cs`
  Deps: none
  Spec: every location gets a `village` id; add the outdoor village hub (streets, house plots, a `village_slice` street corner for A6.9) with doors into the 4 sets. More villages = more JSON, no code.
  RED anchor: `LayoutTests.Every_Location_Belongs_To_A_Village`.
  Done when: the builder regenerates Thornfield with the exterior; the existing layout tests still pass; content-equal rebuild (D-013).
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
  Done when: 5/5 recorded in `docs/GREYBOX_GATE.md` with the engine tag. Below 5/5 → an NPCSystem ISSUE, not a game workaround. (Art no longer waits for this gate: D-016.)

### Phase G7 — Characters and dialogue camera (design phase 7)
- [ ] **G7.1** Character import check in this project (replaces AssetLab's scratch Unity project, D-015)
  Files: `Assets/Game/Editor/Import/CharacterImportCheck.cs`, `Assets/Game/Tests/EditMode/CharacterImportCheckTests.cs`, `Assets/Art/Animation/`, `../AssetLab/unity_check/run_check.py`
  Deps: A6.1
  Spec: an AssetPostprocessor + check for `Assets/Art/Characters/`, ported from `../AssetLab/unity_check/HumanoidCheck.cs`: valid Humanoid avatar and bone map, blend shapes recorded, ≤ 4 bones per vertex, URP Lit (or the bible's shared skin/hair shader), triangle budget from `docs/ART_BIBLE.md`; plays UAL clips with the Animator on AlwaysAnimate (a batch Editor has no camera). The UAL1/UAL2 Unity FBXs move to `Assets/Art/Animation/` with manifest rows. `run_check.py` targets this project (batch if the Editor is closed, `unity-pipeline` otherwise).
  RED anchor: `CharacterImportCheckTests.Generic_Rig_Is_Rejected`.
  Done when: Rino imports clean with the scratch numbers (52 bones mapped, 67 blend shapes, 4 bones/vertex); the owner OKs deleting `../AssetLab/scratch/UnityHumanoidCheck`.
- [ ] **G7.2a** NPC bodies: animation and look-at (engine-free)
  Files: `Assets/Game/Presentation/NpcBody.cs`, `Assets/Game/Presentation/NpcAnimator.cs`
  Deps: G7.1, A6.3
  Spec: a body from `Assets/Art/Characters/` replaces a capsule; idle, walk, talk and think from the D-009 sources (Quaternius UAL 1+2 first) through Unity Humanoid; Foot IK on locomotion states (Rino's walk dips 3 cm without it); look-at toward the player.
  Done when: Rino stands, idles, talks and looks at the player in the greybox; screenshot.
- [ ] **G7.2b** Seed npc_id → body mapping for the bodies
  Files: `Assets/Game/Data/npc_bodies.json`
  Deps: G7.2a, G3.1
  Spec: the 5 design NPCs (and later more) map to promoted bodies; the rest stay `OffScreen`.
  Done when: all mapped NPCs stand in their locations; screenshot per NPC.
- [ ] **G7.3a** Dialogue camera (engine-free)
  Files: `Assets/Game/Presentation/DialogueCamera.cs`
  Deps: G7.2a
  Spec: Cinemachine medium shot for every NPC; a close-up only when the body has usable blendshapes.
  Done when: interacting with each body frames it (fake dialogue source).
- [ ] **G7.3b** Emotion badge
  Files: `Assets/Game/Presentation/EmotionBadge.cs`
  Deps: G7.3a, G1.1
  Spec: tone carried by body animation and the emotion badge (`/v1/npc/{id}/emotion`).
  Done when: the emotion badge changes with the engine's emotion.

### Phase G8 — Environment (design phase 8)
- [ ] **G8.0** Environment import check and the gallery scene
  Files: `Assets/Game/Editor/Import/EnvironmentImportCheck.cs`, `Assets/Game/Tests/EditMode/EnvironmentImportCheckTests.cs`, `Assets/Game/Data/art_gallery.json`, `Assets/Game/Editor/SceneBuild/GallerySceneBuilder.cs`
  Deps: A6.1
  Spec: a check for `Assets/Art/{Modular,Props,Ground,Vegetation}/`: metres, applied transforms, UV0, triangle budget per kind (ART_BIBLE), named material slots, a manifest row. `GallerySceneBuilder` builds `Assets/Scenes/Gallery.unity` from `art_gallery.json`: every imported asset on a grid under URP lighting, labelled with tris, route and source. The owner reviews art here (D-003: built, not edited).
  RED anchor: `EnvironmentImportCheckTests.Missing_Manifest_Row_Fails`.
  Done when: the gallery builds from data with one sample asset; screenshot via `unity-pipeline`.
- [ ] **G8.1** Real sets and the village from the kit
  Files: `Assets/Game/Data/layout.json`, `Assets/Game/Editor/SceneBuild/WorldSceneBuilder.cs`
  Deps: A5.2, G2.4
  Spec: the builder places kit pieces and props (from A5.2) instead of boxes, in the 4 sets and the village exterior; the layout stays data.
  Done when: all 4 sets and the exterior built; frame rate ≥ 60 in the editor on the laptop.
- [ ] **G8.2a** Lighting
  Files: `Assets/Game/Editor/SceneBuild/LightingBuilder.cs`, `docs/PERF.md`
  Deps: G8.1
  Spec: URP with Adaptive Probe Volumes and baked GI; warm tavern, daylight market, colder barracks (design §7.1.1). Profile VRAM without the engine stack.
  Done when: lit per the design table; `docs/PERF.md` records the engine-less VRAM.
- [ ] **G8.2b** The VRAM gate with the engine stack up
  Files: `docs/PERF.md`
  Deps: G8.2a, G0.1
  Done when: VRAM < 10 GB with the engine stack up; `docs/PERF.md` records the numbers.

### Phase G9 — UI polish and audio (design phase 9)
- [ ] **G9.1a** UI style kit (engine-free)
  Files: `Assets/Game/Presentation/UI/`
  Deps: none
  Spec: theme (USS), serif subtitle font, panel frames, portrait-card template rendered from the bodies in `Assets/Art/Characters/`; a UI gallery screen shows every element.
  Done when: the UI gallery is reachable by keyboard; screenshot.
- [ ] **G9.1b** UI pass on the 7 screens
  Files: `Assets/Game/Presentation/UI/`
  Deps: G9.1a, G6.1
  Spec: the 7 screens styled with the kit; portrait cards from the real characters.
  Done when: every screen reachable by keyboard; screenshots in the summary.
- [ ] **G9.2** Audio
  Files: `Assets/Game/Presentation/Audio/`, `docs/ASSET_MANIFEST.md`
  Deps: G8.1
  Spec: 3 ambience loops, 4 UI sounds (CC0), each with a manifest row.
  Done when: ambience follows the location; sounds play on UI events.

### Phase G10 — Content polish and acceptance (design phase 10)
- [ ] **G10.1** Notice boards and authored text
  Files: `Assets/Game/Data/notice_boards.json`
  Deps: none
  Spec: the 9 notice-board texts; Aldric's confession (design open item).
  Done when: all boards readable in game.
- [ ] **G10.2** v1 acceptance run
  Files: `docs/ACCEPTANCE.md`
  Deps: G6.2, G7.2b, G7.3b, G8.2b, G9.1b, G9.2, G10.1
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
  Deps: A1.1, A6.9
  Spec: from the inventory and the slice (A6.9): character realism level, one skin/hair shader decision, per-location palettes and references, triangle and texture budgets (hero NPC 30–60k, props ≤ 2k small / ≤ 10k hero, 2K textures default), the casting of each of the 11 NPCs to a source or route.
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
  Deps: A4.2, A6.9
  Spec: Mira, Lira (female route), Sorn, Aldric, Henryk (male route), through the winning chain. Morning review: you flag defects in `../AssetLab/review.md`; the next session writes corrective jobs.
  Done when: all 5 pass `demo-asset-checks` and you accept them; manifest rows have provenance.
- [ ] **A5.2** Kit and props for the four sets and the village
  Files: `Assets/Art/Modular/`, `Assets/Art/Props/`, `docs/ASSET_MANIFEST.md`
  Deps: A4.2, A6.9
  Spec: CC0 first (Poly Haven models, HDRIs and textures; ambientCG tileables), then free Asset Store, then Blender MCP modular kit, then generation (Hy3D 3.6 for hero props and façades, Hunyuan 2.1 for bulk). Tileable materials on large surfaces; generated textures only on single objects (D-010). Candidates: `docs/FREE_ASSET_CANDIDATES.md` (read-only here). Props by room as listed in design phase 8.
  Done when: every prop in the design list exists, passes `demo-asset-checks`, and has a manifest row.

### Phase A6 — World-pipeline slice (D-015, D-016, ART-DEC-002)
Goal: prove on one street corner that every kind of asset goes through the pipeline into this project, then bulk (A5).
- [x] **A6.1** Git LFS for art binaries
  Files: `.gitattributes`
  Deps: none
  Spec: LFS for `*.fbx *.blend *.png *.jpg *.tga *.exr *.psd *.wav *.ogg`; keep the managed Unity merge block.
  Done when: `git lfs track` lists the patterns; a test FBX commits as an LFS pointer.
- [ ] **A6.2** `promote`: one command from an approved run into `Assets/Art/`
  Files: `../AssetLab/pipeline/promote.py`, `../AssetLab/tests/test_promote.py`, `docs/ASSET_MANIFEST.md`
  Deps: A6.1
  Spec: `python -m pipeline promote <run> --id <asset_id> --kind character|modular|prop|ground|vegetation` copies the approved outputs to `Assets/Art/<Kind>/<id>/`, appends the manifest row (route, source, licence, `redistributable` from `run.json`) and a gallery entry (`Assets/Game/Data/art_gallery.json`). Reuse `run_queue.py --promote`.
  Done when: unit tests cover each kind, a refused unapproved run, and an existing id.
- [ ] **A6.3** Rino as `lira_fence`
  Files: `Assets/Art/Characters/lira_fence/`, `docs/ASSET_MANIFEST.md`
  Deps: A6.2, G7.1
  Owner-run: review 07 (`blender --python blender/launch_review.py -- runs/rino-s-swim-20261204-110122`), then redo 04 with period clothing for a hooded fence (MPFB library, D-014); 06/07 re-run with your approved settings.
  Done when: promoted; passes G7.1's check; manifest row `redistributable: no` (XR source, D-005).
- [ ] **A6.4** NPC #2 through recipe A
  Files: `Assets/Art/Characters/`, `docs/ASSET_MANIFEST.md`
  Deps: A6.2, G7.1
  Owner-run: pick the image and the npc_id; shape 02–05 in Blender.
  Done when: promoted and passing G7.1; hand-work minutes recorded in `docs/BAKEOFF.md`.
- [ ] **A6.5** GPU step kind for the pipeline
  Files: `../AssetLab/pipeline/executors/gpu.py`, `../AssetLab/tests/test_gpu_executor.py`
  Deps: A0.2
  Spec: a `gpu` step runs a compose service (pinned image) on the attempt's inputs, behind `pipeline/guards` (engine stack and VRAM baseline). Fix ISSUE-A001 and ISSUE-A002 on the way.
  Done when: a recipe step runs the `noop` service end to end; preflight refusal tested.
- [ ] **A6.6** Recipe B `realify_modular` (no GPU)
  Files: `../AssetLab/recipes/realify_modular.json`, `../AssetLab/blender/steps/realify.py`
  Deps: A6.2
  Spec: import MegaKit pieces (metres, inventory) → material map (MegaKit slot → ambientCG/Poly Haven set, a reviewed table) → realify (bevel, weighted normals, world-space UVs at a fixed texel density, PBR, optional displacement) → export with the locked FBX settings. Pieces stay on the kit grid.
  Done when: one house's pieces (~10) pass G8.0's check in the gallery.
- [ ] **A6.7** Recipe C `prop_regen` (AI)
  Files: `../AssetLab/recipes/prop_regen.json`, `../AssetLab/blender/steps/turntable.py`, `../AssetLab/blender/steps/fit_to_source.py`
  Deps: A6.5, A6.2
  Spec: turntable render of the low-poly prop → ComfyUI img2img (realistic) → Hunyuan3D-2.1 shape + paint → decimate to budget, re-unwrap, bake → fit to the original's bbox and pivot → export.
  Done when: 5 MegaKit props pass G8.0's check, each beside its Poly Haven CC0 equivalent in the gallery.
- [ ] **A6.8** Recipe D `ground_vegetation`
  Files: `../AssetLab/recipes/ground_vegetation.json`, `Assets/Art/Ground/`, `Assets/Art/Vegetation/`
  Deps: A6.2, G8.0
  Spec: cobble street, mud and grass from ambientCG/Poly Haven tileables (Terrain layers or a road mesh); 1–2 Poly Haven trees and bushes with LODs and a wind-ready material; generation only for gaps. G8.0's check gets `ground`/`vegetation` budgets.
  Done when: the assets pass G8.0's check in the gallery.
- [ ] **A6.9** The slice: one village street corner
  Files: `Assets/Game/Data/layout.json`, `docs/BAKEOFF.md`
  Deps: A6.3, A6.4, A6.6, A6.7, A6.8, G2.4, G7.2a, G8.0
  Spec: the house (B), the 5 props (C), the street, verge and trees (D) and both NPCs (A) placed by the builder at `village_slice`. `docs/BAKEOFF.md` gets a row per asset: wall time, peak VRAM, tris, **hand-work minutes**, owner score 1–5.
  Owner-run: score the rows; accept the slice or change a route.
  Done when: accepted. Then A2.1 locks budgets on this evidence and A5 bulk writes queues per village.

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
| 2026-12-04 | plan | D-015/D-016, ART-DEC-001/002: art lands here (LFS), engine-free tasks run before the release (G7–G10 split), village exterior (G2.4), world-pipeline slice phase A6. |
| 2026-12-04 | A6.1 | Git LFS tracks fbx/blend/png/jpg/tga/exr/psd/wav/ogg; a staged FBX became a pointer; URP.png renormalised to LFS. |
