# NpcDemoUnity — Roadmap (full v1)

> **Retired 2026-12-09.** Tasks live in `planning/specs/` (one file per task; schema in `../Orchestrator/docs/SPEC_SCHEMA.md`), organised by the milestones M1-M7 (each has a `Showcase` spec). Do not add or tick tasks here: this file is kept only for its decisions, milestones and history.

**How to use:** one task per session with `/demo-next`. It picks the first open task whose `Deps:` are all
ticked, by default from track G. Track A is mostly `Owner-run` (you judge the art) or overnight generation in
`..\AssetLab`. The detail lives here so a session loads one task, not the whole design.

**Source of the mechanics:** `docs/GAME_DESIGN.md`. **Engine facts:** `contracts/openapi_v1.json` and `CHANGELOG.md` at the pinned tag, in `..\_work\NPCSystem\npc-engine-release`.
**Format** (linted by `scripts/check_roadmap.py`, part of the gate):
- every open task has `Deps:` (`none` allowed; task or phase ids) and `Files:` (backticked paths);
- no task in G0–G6 may depend on track A: the greybox never waits for art;
- `Owner-run:` = a human step; `/demo-next` stops and prints the instructions instead of doing it;
- `Needs:` (optional) = backticked input files, relative to this repo; the loop starts no session while one is missing;
- an open task cited in `Spec:` or `Done when:` must be among the task's deps.

Two tracks run in parallel in *your* time: track G in sessions, track A overnight/weekends. They meet at G7/G8.
**D-025:** engine tasks run in the loop on a fake transport and recorded fixtures (`Assets/Game/Tests/EditMode/Fixtures/`). Whatever needs the live
engine is `Owner-run:` (G4.3, G6.2, G8.2b, G10.2).
**D-017:** the loop runs unattended. A loop task's `Done when` is proven by tests; anything to look at is rendered by code into
`docs/review/<id>/` and listed in `planning/REVIEW.md`. You review that list in the morning and ask for small redos.
`Owner-run:` is kept for what only you can do; it never blocks unrelated tasks.
**D-018:** the runner picks the task. One that halted is skipped until its text changes or you pass `-Retry <id>`.

## Milestones (owner, 2026-12-09)

- **MVP: the player walks up to one NPC and talks to it, live.** It runs on engine 1.0 (`engine-v0.1.0`) and the one
  promoted body, `lira_fence`. Done: G2.2 (move), G4.1 (dialogue panel), G7.2a (animation), G7.3a and G7.3b (camera,
  emotion). Left: G7.2c (Lira alone in the body map), G7.5 (the playable scene: nothing wires the player, the bodies
  and the dialogue panel together yet), G4.3 (the live pass) and G7.6 (your MVP sign-off).
- **v2: a house and three NPCs** (any house and NPCs, owner 2026-12-09): the tavern with Mira, Sera and Lira. G7.2d
  and G7.4; Mira's and Sera's bodies come from AssetLab's MVP pipeline.
- Track A here is superseded by `../AssetLab/planning/ROADMAP.md`: its open tasks are `Owner-run` pointers.
- **Beyond v2:** the village, the quest fork, the gossip chain, the five heroes and G8 to G10.

<!-- LOOP:QUEUE start -->

### Phase G0 — Engine link
- [x] **G0.1** Cut the first engine release and bring the demo stack up
  Files: `ENGINE_VERSION`, `scripts/engine-up.ps1`
  Deps: none
  Owner-run: in NPCSystem, on a commit where `make check` is green: `git tag engine-v0.1.0 <sha>`. Then here: `scripts\engine-up.ps1`.
  Done when: `/health` reports the tag's short sha; `docker volume ls` shows `npc-engine-release_*` volumes separate from `npcsystem_*`; seed ran without error.
- [x] **G0.2** Generate the DTOs from the tagged spec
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
- [ ] **G0.4** Move to engine-v0.2.0 (actions and quests)
  Files: `ENGINE_VERSION`, `Assets/Game/EngineApi/Generated/`, `Assets/Game/Tests/EditMode/Fixtures/`
  Deps: G0.2
  Owner-run: once NPCSystem has tagged `engine-v0.2.0`: `scripts\engine-upgrade.ps1 0.2.0`. It sets `ENGINE_VERSION`, **wipes the demo's Neo4j volume**, rebuilds, re-seeds, regenerates the DTOs and runs the gate. Then have a session re-record the fixtures from the requests in the Fixtures README.
  Done when: `GENERATED_FROM.txt` and the Fixtures README name engine-v0.2.0; the gate is green.

### Phase G1 — Engine client
- [x] **G1.1** Config and REST transport
  Files: `Assets/Game/EngineApi/EngineConfig.cs`, `Assets/Game/EngineApi/IHttpSender.cs`, `Assets/Game/EngineApi/RestTransport.cs`, `Assets/Game/EngineApi/EngineError.cs`, `Assets/Game/Tests/EditMode/RestTransportTests.cs`
  Deps: G0.2
  Spec: load `Config/engine.local.json` (template `Config/engine.example.json`); Bearer header. Every successful `/v1` response, dialogue included, is `{"success":true,"data":...}`: return `data`. An error is `{"error":{"code","message","details"}}`, with no `success` field: return a typed `EngineError(status, code, message)`. An LLM failure is HTTP 503 with code `llm_unavailable`, `llm_timeout`, `llm_invalid_output` or `llm_output_blocked`; that turn is not saved, so sending it again is safe. Contract: `contracts/openapi_v1.json` and `CHANGELOG.md` at the tag. Transport behind `IHttpSender` so tests use a fake (2 implementors: real + fake).
  RED anchor: `RestTransportTests.Unwraps_OkEnvelope_On_Every_Route_Including_Dialogue` (fixtures `dialogue_ok.json`, `clock_advance.json`).
  Done when: envelope, auth header, 3 s health timeout and 30 s dialogue timeout are tested; `error_404.json` parses into an `EngineError`; a 503 keeps its `llm_*` code.
- [x] **G1.2a** Enum fallbacks (engine-free)
  Files: `Assets/Game/EngineApi/SafeEnum.cs`, `Assets/Game/Tests/EditMode/SafeEnumTests.cs`
  Deps: none
  Spec: an unknown enum value parses to a declared `Unknown`, never throws. Generic over any enum that declares `Unknown`; no generated DTOs needed (D-011).
  RED anchor: `SafeEnumTests.Unknown_Value_Falls_Back`.
  Done when: unknown, null, empty and differently-cased values are tested.
- [x] **G1.2b** The fallback line on timeout, engine-down or LLM failure
  Files: `Assets/Game/Core/FallbackLines.cs`, `Assets/Game/Data/fallback_lines.json`, `Assets/Game/Tests/EditMode/FallbackLinesTests.cs`
  Deps: G1.1
  Spec: a timeout, engine-down or any 503 `llm_*` code returns a per-NPC canned line from `fallback_lines.json` (author one for each of the 5 NPCs with a body, `docs/GAME_DESIGN.md` §3). No automatic retry: the player may send the message again.
  RED anchor: `FallbackLinesTests.Engine_Down_Yields_Npc_Line`.
  Done when: timeout, engine down and each of the four 503 codes → the NPC's line after exactly one request, tested with the fake transport.

### Phase G2 — World skeleton and tick (`docs/GAME_DESIGN.md` §2)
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
- [x] **G2.4** Village exterior greybox and multi-village layout (ART-DEC-001)
  Files: `Assets/Game/Data/layout.json`, `Assets/Game/Editor/SceneBuild/WorldSceneBuilder.cs`, `Assets/Game/Tests/EditMode/LayoutTests.cs`
  Deps: none
  Spec: every location gets a `village` id; add the outdoor village hub (streets, house plots, a `village_slice` street corner for A6.9) with doors into the 4 sets. More villages = more JSON, no code.
  RED anchor: `LayoutTests.Every_Location_Belongs_To_A_Village`.
  Done when: the builder regenerates Thornfield with the exterior; the existing layout tests still pass; content-equal rebuild (D-013).
- [x] **G2.3** Tick on arrival with an arrival subtitle
  Files: `Assets/Game/Core/WorldClock.cs`, `Assets/Game/Presentation/ArrivalSubtitle.cs`, `Assets/Game/Tests/EditMode/WorldClockTests.cs`, `Assets/Game/Tests/PlayMode/ArrivalLiveTests.cs`
  Deps: G2.1, G1.1
  Spec: entering a location posts `{"delta_ticks":1}` to `/v1/clock/advance` once (never in the back room, never on re-entering the current location); the subtitle shows the location's arrival line (`docs/GAME_DESIGN.md` §2). The tick comes from the response: never assume the clock starts at 0 or that it moved by exactly 1 since the last read (fixtures `clock_state.json`, `clock_advance.json`; ISSUE-008).
  RED anchor: `WorldClockTests.Arrival_Advances_Once_Per_Location_Entry`.
  Done when: tested with the fake transport, starting from the tick in `clock_state.json`; a PlayMode test shows the subtitle on arrival. A `[Explicit, Category("Live")]` test, `ArrivalLiveTests.Arrival_Advances_The_Engine_Clock_And_Shows_The_Subtitle`, enters a location, sees the engine clock advance and the subtitle show against the release stack (written, not run by the loop).
  Live: checked in G4.3.

### Phase G3 — Seed check (`docs/GAME_DESIGN.md` §3)
- [x] **G3.1** npc_id → body map and the startup check
  Files: `Assets/Game/Data/npc_bodies.json`, `Assets/Game/Core/SeedCheck.cs`, `Assets/Game/Tests/EditMode/SeedCheckTests.cs`
  Deps: G1.1
  Spec: every seed npc_id maps to a body id or to `OffScreen`. At startup list the NPCs with `GET /v1/graph/nodes/character?limit=&offset=`, paged until a page is shorter than the limit. `player_demo` (`is_player: true`) is not an NPC. Missing or unmapped ids fail with one message listing both. The seed at engine-v0.1.0 has 14 NPCs: 5 bodies (`mira_innkeeper`, `lira_fence`, `aldric_merchant`, `captain_sorn`, `old_henryk`) and 9 `OffScreen` (`bren_smith`, `dorn_dockmaster`, `garrick_deserter`, `harwick_guard`, `nel_pickpocket`, `nessa_priestess`, `sera_barmaid`, `tilda_herbalist`, `vex_spymaster`). Use the character list only: `GET /v1/npc/{id}/emotion` answers 200 with a neutral emotion for an unknown id.
  RED anchor: `SeedCheckTests.Unmapped_Id_Fails_With_List`.
  Done when: `character_nodes.json` passes with the shipped map, also when served in several pages; a renamed NPC produces a readable startup error.

### Phase G4 — Dialogue and relationships, greybox (`docs/GAME_DESIGN.md` §4)
- [x] **G4.1** Dialogue panel
  Files: `Assets/Game/Presentation/DialoguePanel.cs`, `Assets/Game/Core/DialogueSession.cs`, `Assets/Game/Tests/EditMode/DialogueSessionTests.cs`, `Assets/Game/Tests/PlayMode/DialogueLiveTests.cs`
  Deps: G1.1, G1.2b, G2.2
  Spec: E on an NPC opens the panel; a message goes to `POST /v1/dialogue` with `player_id` from the config (`player_demo`). The whole reply arrives at once; the 20 ms/word reveal is cosmetic. 30 s client timeout → fallback line; `memories_recalled` badge, hidden when the list is empty. Input rules: `docs/GAME_DESIGN.md` §4.
  RED anchor: `DialogueSessionTests.Timeout_Yields_Fallback_Line`.
  Done when: tested with the fake transport and `dialogue_ok.json`: the reply is revealed word by word, the badge follows `memories_recalled`, a timeout shows the fallback line. A `[Explicit, Category("Live")]` test, `DialogueLiveTests.Mira_Replies_In_The_Panel`, sends Mira a message and sees her reply, not the fallback line, in the panel against the release stack (written, not run by the loop).
  Review: also render the panel into `docs/review/G4.1/` and add its unticked line to `planning/REVIEW.md`. This review is optional: it is not in `Done when`, so G4.2 and G4.4 build on the placeholder panel without waiting for it.
  Live: checked in G4.3.
- [x] **G4.2** Relationship meter
  Files: `Assets/Game/Presentation/RelationshipMeter.cs`, `Assets/Game/Tests/PlayMode/RelationshipMeterTests.cs`, `Assets/Game/Tests/PlayMode/RelationshipMeterLiveTests.cs`
  Deps: G4.1, G3.1
  Spec: read `GET /v1/npc/{npc_id}/relationship/{player_id}` when the panel opens and after each reply; show trust, fear, affection and the standing. The engine decides what Mira tells the player: the game holds no trust gate (D-027). Known limit: an NPC can be talked into telling what its secret hides (NPCSystem ISSUE-510).
  RED anchor: `RelationshipMeterTests.Meter_Shows_Relationship_Value`.
  Done when: tested with the fake transport: `relationship_ok.json` (all zeros, NEUTRAL) and a copy with non-zero values both show; the meter moves when the second read differs. A `[Explicit, Category("Live")]` test, `RelationshipMeterLiveTests.Meter_Matches_The_Engine_After_A_Friendly_Exchange`, has a friendly exchange and sees the meter show the relationship the engine then returns against the release stack (written, not run by the loop).
  Live: checked in G4.3.
- [x] **G4.4** Proactive lines from the pending queue
  Files: `Assets/Game/Core/ProactiveLines.cs`, `Assets/Game/Tests/EditMode/ProactiveLinesTests.cs`, `Assets/Game/Tests/PlayMode/ProactiveLinesLiveTests.cs`
  Deps: G4.1, G2.3
  Spec: after each clock advance, `GET /v1/dialogue/pending?player_id=player_demo`. An entry from an NPC in the current location opens the dialogue panel with its `reason` as the NPC's opening line (there is no other text field). **The call consumes the queue**: keep entries from NPCs elsewhere until the player reaches them, highest `score` first; drop one more than 20 ticks old.
  RED anchor: `ProactiveLinesTests.Pending_Line_In_Location_Opens_Panel`.
  Done when: tested with the fake transport: `pending_ok.json` (recorded empty) opens nothing; a hand-written entry of the contract's `ConversationIntentResponse` opens the panel; one from elsewhere is kept and opens on arrival. A `[Explicit, Category("Live")]` test, `ProactiveLinesLiveTests.Engine_Pending_Line_Opens_The_Panel`, advances the clock until the engine queues a line and sees it open the panel against the release stack (written, not run by the loop).
  Live: checked in G4.3.
- [ ] **G4.3** Live pass
  Files: `docs/LIVE_PASS.md`
  Deps: G2.3, G4.1, G4.2, G4.4
  Owner-run: not on an NPCSystem night. Add `TICK_AUTOPILOT_ENABLED=false` to `..\_work\NPCSystem\npc-engine-release\.env` (ISSUE-008), run `scripts\engine-up.ps1`, then `scripts\gpu-run.ps1 powershell -NoProfile -File scripts\check.ps1 -Full -Live` (it reserves the GPU and frees it afterwards, D-030).
  Spec: the live side of G2.3 (the subtitle on arrival), G4.1 (Mira replies), G4.2 (the meter after a friendly exchange) and G4.4 (a pending line). Also read `GET /v1/graph/edges/HEARD_ACCOUNT?src_id=player_demo` after an NPC tells the player a rumor.
  Done when: the live tests ran and pass: `ArrivalLiveTests.Arrival_Advances_The_Engine_Clock_And_Shows_The_Subtitle`, `DialogueLiveTests.Mira_Replies_In_The_Panel`, `RelationshipMeterLiveTests.Meter_Matches_The_Engine_After_A_Friendly_Exchange`, `ProactiveLinesLiveTests.Engine_Pending_Line_Opens_The_Panel`; `docs/LIVE_PASS.md` records the tag, the date, the results and whether the player holds a `HEARD_ACCOUNT` edge.

### Phase G5 — Quests and faction fork (`docs/GAME_DESIGN.md` §5)
- [ ] **G5.1** Quest log and confirm prompt
  Files: `Assets/Game/Core/QuestLog.cs`, `Assets/Game/Presentation/QuestLogView.cs`, `Assets/Game/Tests/EditMode/QuestLogTests.cs`
  Deps: G4.2, G0.4
  Spec: `POST /v1/action` only, with types `accept_quest` and `complete_quest`. `action_id` is the retry key: a new uuid per player intent, the same one when that intent is sent again. Quest content comes from the engine's quest `definition`, never from game data. Never call `/v1/quest/offer` or `/v1/quest/{id}/choose` (deprecated in 0.1.0, removed in 0.2.0). The opening hook and chain A: `docs/GAME_DESIGN.md` §5.
  RED anchor: `QuestLogTests.Accepting_Offer_Adds_Active_Quest`.
  Done when: tested with the fake transport and the 0.2.0 fixtures: chain A is accepted and completed; a resend reuses its `action_id`.
- [ ] **G5.2** Aldric-or-Lira faction fork and Aldric's price
  Files: `Assets/Game/Core/FactionFork.cs`, `Assets/Game/Presentation/FactionForkView.cs`, `Assets/Game/Tests/EditMode/FactionForkTests.cs`
  Deps: G5.1, G0.4
  Spec: the fork of `docs/GAME_DESIGN.md` §5 through `POST /v1/action`, with G5.1's `action_id` rule; the back-room door; `buy` / `sell` for Aldric's price, which follows the relationship. The engine owns the price rule: in 0.1.0's contract the client sends `price`, so if 0.2.0 offers no price to read, halt (NPCSystem issue), do not compute it here.
  RED anchor: `FactionForkTests.Choice_Is_Final_And_Sent_Once`.
  Done when: both branches are played in PlayMode tests with the fake transport.

### Phase G6 — Gossip chain and journal: THE GREYBOX GATE (`docs/GAME_DESIGN.md` §6)
- [ ] **G6.1** Rumor journal
  Files: `Assets/Game/Core/RumorJournal.cs`, `Assets/Game/Presentation/RumorJournalView.cs`, `Assets/Game/Tests/EditMode/RumorJournalTests.cs`
  Deps: G5.2, G4.3
  Spec: Tab opens the journal; portrait cards use placeholders until G7. Entries are the `HEARD_ACCOUNT` edges the player holds (`account`, `distortion_level` 0–100, `source_character_id`), if `docs/LIVE_PASS.md` says the engine writes them for the player. Otherwise halt: the owner logs an NPCSystem issue for a player rumor route. (Reading the 0.1.0 source: gossip skips the player, so expect no edges.)
  RED anchor: `RumorJournalTests.Distorted_Version_Is_Linked_To_Original`.
  Done when: a rumor and its distorted retelling show as linked cards.
- [ ] **G6.2** Gossip-chain acceptance: 5 runs out of 5
  Files: `Assets/Game/Tests/PlayMode/GossipChainLiveTests.cs`, `docs/GREYBOX_GATE.md`
  Deps: G6.1
  Owner-run: on a freshly seeded release stack: `scripts\gpu-run.ps1 powershell -NoProfile -File scripts\check.ps1 -Full -Live` (D-030).
  Spec: act at the barracks (Sorn) → travel → Mira → Henryk retells it distorted (`docs/GAME_DESIGN.md` §6). A `[Explicit, Category("Live")]` test plays it 5 times on a freshly seeded stack.
  RED anchor: the live test, run before any tuning.
  Done when: 5/5 recorded in `docs/GREYBOX_GATE.md` with the engine tag. Below 5/5 → an NPCSystem ISSUE, not a game workaround. (Art no longer waits for this gate: D-016.)

### Phase G7 — Characters and dialogue camera
- [x] **G7.1** Character import check in this project (replaces AssetLab's scratch Unity project, D-015)
  Files: `Assets/Game/Editor/Import/CharacterImportCheck.cs`, `Assets/Game/Tests/EditMode/CharacterImportCheckTests.cs`, `Assets/Art/Animation/`, `../AssetLab/unity_check/run_check.py`
  Deps: A6.1
  Spec: an AssetPostprocessor + check for `Assets/Art/Characters/`, ported from `../AssetLab/unity_check/HumanoidCheck.cs`: valid Humanoid avatar and bone map, blend shapes recorded, ≤ 4 bones per vertex, URP Lit (or the bible's shared skin/hair shader), triangle budget from `docs/ART_BIBLE.md`; plays UAL clips with the Animator on AlwaysAnimate (a batch Editor has no camera). The UAL1/UAL2 Unity FBXs move to `Assets/Art/Animation/` with manifest rows. `run_check.py` targets this project (batch if the Editor is closed, `unity-pipeline` otherwise).
  RED anchor: `CharacterImportCheckTests.Generic_Rig_Is_Rejected`.
  Done when: EditMode tests: the UAL mannequin FBX (CC0) imports as a valid Humanoid and plays a clip with its feet above −5 cm; the same FBX forced Generic is rejected; the check records bones, blend shapes and bones/vertex. Rino's numbers are checked in A6.3.
- [x] **G7.2a** NPC bodies: animation and look-at (engine-free)
  Files: `Assets/Game/Presentation/NpcBody.cs`, `Assets/Game/Presentation/NpcAnimator.cs`
  Deps: G7.1, A6.3
  Spec: a body from `Assets/Art/Characters/` replaces a capsule; idle, walk, talk and think from the D-009 sources (Quaternius UAL 1+2 first) through Unity Humanoid; Foot IK on locomotion states (Rino's walk dips 3 cm without it); look-at toward the player.
  Done when: PlayMode tests: the body's Animator reaches idle, talk and walk; Foot IK is on for walk; the head turns toward the player within 1 s. Renders of each state in `docs/review/G7.2a/`.
- [ ] **G7.2b** Seed npc_id → body mapping for the bodies
  Files: `Assets/Game/Data/npc_bodies.json`
  Deps: G7.2a, G3.1, A5.1
  Spec: of the 14 seed NPCs, the 5 of `docs/GAME_DESIGN.md` §3 (and later more) map to promoted bodies; the other 9 stay `OffScreen`.
  Done when: a test places every mapped body in its location; a render per NPC in `docs/review/G7.2b/`.
  Reopened 2026-12-09: the owner rejected the first run, 4 of 5 NPCs rendered as capsules because only lira_fence had a body. Wait for real promoted bodies (no stand-ins); never render a capsule in place of a mapped body.
- [ ] **G7.2c** MVP body map: Lira alone, no capsules
  Files: `Assets/Game/Data/npc_bodies.json`, `Assets/Game/Tests/EditMode/NpcBodyMapTests.cs`
  Deps: G7.2a, G3.1
  Spec: in `npc_bodies.json`, `mira_innkeeper`, `aldric_merchant`, `captain_sorn` and `old_henryk` become `OffScreen` (bodyId `OffScreen`, locationId `""`, position zero) until their bodies are promoted. `lira_fence` keeps `body_lira_fence` at `loc_tavern_backroom`. Add a test that every placed entry has a promoted body at `Assets/Art/Characters/<npcId>/character.fbx`.
  RED anchor: `NpcBodyMapTests.Every_Placed_Npc_Has_A_Promoted_Body` (fails today for the four).
  Done when: that test and `NpcBodyMapTests.Body_Npcs_Are_Placed_At_Their_Location` pass; the gate is green.
- [ ] **G7.2d** v2 body map: the tavern trio
  Files: `Assets/Game/Data/npc_bodies.json`, `Assets/Game/Tests/EditMode/NpcBodyMapTests.cs`, `docs/review/G7.2d/`
  Deps: G7.2c
  Needs: `Assets/Art/Characters/mira_innkeeper/character.fbx`, `Assets/Art/Characters/sera_barmaid/character.fbx`
  Spec: v2 is the tavern (`loc_tavern`) with Mira, Sera and Lira; the seed puts all three there. Map `mira_innkeeper` to `body_mira_innkeeper` at `loc_tavern` (x 0, y 0, z 2.5) and `sera_barmaid` to `body_sera_barmaid` at `loc_tavern` (x -3, y 0, z 1). Their bodies come from AssetLab's L7.10.
  Done when: `NpcBodyMapTests.Every_Placed_Npc_Has_A_Promoted_Body` and `Body_Npcs_Are_Placed_At_Their_Location` pass with three placed NPCs; a still per NPC is in `docs/review/G7.2d/`, listed in `planning/REVIEW.md`.
- [ ] **G7.4** v2 acceptance: the tavern with three NPCs, live
  Files: `docs/ACCEPTANCE.md`
  Deps: G7.6, G7.2d
  Owner-run: as G7.6, and talk to Mira, Sera and Lira in turn.
  Done when: you sign the v2 section of `docs/ACCEPTANCE.md`.
- [x] **G7.3a** Dialogue camera (engine-free)
  Files: `Assets/Game/Presentation/DialogueCamera.cs`
  Deps: G7.2a
  Spec: Cinemachine medium shot for every NPC; a close-up only when the body has usable blendshapes.
  Done when: a PlayMode test with a fake dialogue source frames each body (head in the upper third); renders in `docs/review/G7.3a/`.
- [x] **G7.3b** Emotion badge
  Files: `Assets/Game/Presentation/EmotionBadge.cs`, `Assets/Game/Tests/PlayMode/EmotionBadgeTests.cs`, `Assets/Game/Tests/PlayMode/EmotionBadgeLiveTests.cs`
  Deps: G7.3a, G1.1
  Spec: tone is carried by body animation and the badge. It reads `GET /v1/npc/{id}/emotion` when the panel opens, then `DialogueResponse.emotion` after each reply; a null emotion leaves it unchanged; an unknown label shows as neutral.
  RED anchor: `EmotionBadgeTests.Opening_The_Panel_Shows_The_Engine_Emotion`.
  Done when: tested with the fake transport: `emotion_ok.json` sets the badge, a reply with an emotion changes it, `dialogue_ok.json` (emotion null) does not. A `[Explicit, Category("Live")]` test, `EmotionBadgeLiveTests.Badge_Shows_The_Engine_Emotion`, opens the panel and sees the badge show the emotion the engine returns against the release stack (written, not run by the loop).
  Live: checked in G10.2.

- [ ] **G7.5** The playable scene: walk to an NPC and talk
  Files: `Assets/Game/Editor/SceneBuild/WorldSceneBuilder.cs`, `Assets/Game/Presentation/NpcMarker.cs`, `Assets/Game/Presentation/`, `Assets/Game/Tests/PlayMode/`, `docs/review/G7.5/`
  Deps: G2.1, G2.2, G4.1, G7.2a, G7.2c
  Spec: today each part is tested alone. Nothing in `Assets/Scenes/Thornfield.unity` spawns an NPC body, and nothing subscribes to `Interactor.InteractRequested`. Wire them in the builder. Place the player (`PlayerController` + `Interactor`) at `loc_tavern`'s `spawn` in `layout.json`. For each placed entry of `npc_bodies.json`, place `Assets/Art/Characters/<npcId>/character.fbx` at its position, with `NpcBody`, the G7.2a animator and an `NpcMarker` that carries its `npcId` (add that field). Pressing E in range opens G4.1's dialogue panel for that `npcId` through the engine client.
  RED anchor: PlayMode `PlayableSceneTests.Walking_To_Lira_And_Pressing_E_Opens_Her_Dialogue` (fake transport; the panel shows the fake reply).
  Done when: that test passes on the built Thornfield scene; a still of the player facing Lira is in `docs/review/G7.5/` and listed in `planning/REVIEW.md`.
- [ ] **G7.6** MVP acceptance: walk to Lira and talk, live
  Files: `docs/ACCEPTANCE.md`
  Deps: G4.3, G7.5
  Owner-run: with the engine-v0.1.0 stack up (`scripts\engine-up.ps1`), open `Assets/Scenes/Thornfield.unity`, press Play, walk into the back room, press E at Lira and talk for three turns.
  Done when: you sign the MVP section of `docs/ACCEPTANCE.md` (date, tag, what worked, defects).
### Phase G8 — Environment (`docs/GAME_DESIGN.md` §7 and §8)
- [x] **G8.0** Environment import check and the gallery scene
  Files: `Assets/Game/Editor/Import/EnvironmentImportCheck.cs`, `Assets/Game/Tests/EditMode/EnvironmentImportCheckTests.cs`, `Assets/Game/Data/art_gallery.json`, `Assets/Game/Editor/SceneBuild/GallerySceneBuilder.cs`
  Deps: A6.1
  Spec: a check for `Assets/Art/{Modular,Props,Ground,Vegetation}/`: metres, applied transforms, UV0, triangle budget per kind (ART_BIBLE), named material slots, a manifest row. `GallerySceneBuilder` builds `Assets/Scenes/Gallery.unity` from `art_gallery.json`: every imported asset on a grid under URP lighting, labelled with tris, route and source. The owner reviews art here (D-003: built, not edited).
  RED anchor: `EnvironmentImportCheckTests.Missing_Manifest_Row_Fails`.
  Done when: the gallery builds from data with one sample asset (Poly Haven `WoodenChair_01`, CC0, with its manifest row) and the rebuild is content-equal (D-013); a render in `docs/review/G8.0/`.
- [ ] **G8.1** Real sets and the village from the kit
  Files: `Assets/Game/Data/layout.json`, `Assets/Game/Editor/SceneBuild/WorldSceneBuilder.cs`
  Deps: A5.2, G2.4
  Spec: the builder places kit pieces and props (from A5.2) instead of boxes, in the 4 sets and the village exterior; the layout stays data.
  Done when: the builder places every kit piece and prop named in `layout.json` (test); a PlayMode test averages ≥ 60 fps over 10 s per set; renders per set in `docs/review/G8.1/`.
- [ ] **G8.2a** Lighting
  Files: `Assets/Game/Editor/SceneBuild/LightingBuilder.cs`, `docs/PERF.md`
  Deps: G8.1
  Spec: URP with Adaptive Probe Volumes and baked GI; warm tavern, daylight market, colder barracks (`docs/GAME_DESIGN.md` §7), as per-location data in `Assets/Game/Data/lighting.json`.
  Done when: a test checks each location's key light colour temperature and angle against `lighting.json`; renders per location in `docs/review/G8.2a/`.
- [ ] **G8.2b** The VRAM gate with the engine stack up
  Files: `docs/PERF.md`
  Deps: G8.2a, G0.1
  Owner-run: with the release stack up, start the game with `scripts\gpu-run.ps1 <the built game .exe>` (D-030). Talk to an NPC so the model loads, visit each location and note the peak VRAM.
  Done when: VRAM < 10 GB with the engine stack up; `docs/PERF.md` records the numbers.

### Phase G9 — UI polish and audio (`docs/GAME_DESIGN.md` §9)
- [x] **G9.1a** UI style kit (engine-free)
  Files: `Assets/Game/Presentation/UI/`
  Deps: none
  Spec: theme (USS), serif subtitle font, panel frames, portrait-card template rendered from the bodies in `Assets/Art/Characters/`; a UI gallery screen shows every element.
  Done when: a PlayMode test reaches every element of the UI gallery by keyboard; a render in `docs/review/G9.1a/`.
- [ ] **G9.1c** The UI style is changed in one place
  Files: `Assets/Game/Presentation/UI/Resources/UiKit.uss`, `Assets/Game/Presentation/UI/UiKit.cs`, `Assets/Game/Presentation/UI/GalleryContent.cs`, `Assets/Game/Tests/`
  Deps: G9.1a
  Spec: the owner approved the G9.1a look as a first draft and wants to refine it later (2026-12-08). Today each colour and size is written in `UiKit.cs` and again in every rule of `UiKit.uss`. Put each one once, as a named variable (`--npc-…`) in a `:root` block at the top of `UiKit.uss`; every rule uses `var(--npc-…)`. Remove the colour and size constants from `UiKit.cs` (the class names and resource paths stay) and the inline colours and sizes from `GalleryContent.cs`, which loads the stylesheet. The values do not change.
  RED anchor: `UiKitStyleSheetTests.Colours_And_Sizes_Are_Only_In_The_Root_Block`.
  Done when: that test passes; a PlayMode test reads the resolved background, text, accent and frame colours of the UI gallery and they equal today's values.
- [ ] **G9.1b** UI pass on the 7 screens
  Files: `Assets/Game/Presentation/UI/`
  Deps: G9.1a, G9.1c, G6.1
  Spec: the 7 screens styled with the kit; portrait cards from the real characters.
  Done when: a PlayMode test reaches every screen by keyboard; renders in `docs/review/G9.1b/`.
- [ ] **G9.2** Audio
  Files: `Assets/Game/Presentation/Audio/`, `docs/ASSET_MANIFEST.md`
  Deps: G8.1
  Spec: 3 ambience loops, 4 UI sounds (CC0), each with a manifest row.
  Done when: PlayMode tests: entering a location switches the ambience; each UI event plays its sound.

### Phase G10 — Content polish and acceptance (`docs/GAME_DESIGN.md` §10)
- [x] **G10.1** Notice boards and authored text
  Files: `Assets/Game/Data/notice_boards.json`
  Deps: none
  Spec: author the 9 notice-board texts (3 tiers × 3 locations, `docs/GAME_DESIGN.md` §10; town name Thornfield); Aldric's confession is already authored (§5 there). Interacting with a board shows its current-tier text.
  Done when: a test opens each board at each tier and reads its text; the 9 texts are listed in `planning/REVIEW.md` for your read.
- [ ] **G10.2** v1 acceptance run
  Files: `docs/ACCEPTANCE.md`
  Deps: G6.2, G7.2b, G7.3b, G8.2b, G9.1b, G9.2, G10.1
  Owner-run: play the full scenario start to finish on a freshly seeded stack; record defects. Before that, `scripts\gpu-run.ps1 powershell -NoProfile -File scripts\check.ps1 -Full -Live` (D-030).
  Done when: `EmotionBadgeLiveTests.Badge_Shows_The_Engine_Emotion` ran and passes; you sign off in `docs/ACCEPTANCE.md`.
- [ ] **G10.3** Stretch: bodies for the nine `OffScreen` seed NPCs
  Files: `Assets/Game/Data/npc_bodies.json`
  Deps: G10.2, A5.1
  Spec: `bren_smith`, `dorn_dockmaster`, `garrick_deserter`, `harwick_guard`, `nel_pickpocket`, `nessa_priestess`, `sera_barmaid`, `tilda_herbalist`, `vex_spymaster` move from `OffScreen` to bodies; their locations get greybox rooms first.
  Done when: each is reachable and talks, tested with the fake transport.

### Phase A0 — Generation lab (overnight infrastructure)
- [x] **A0.1** AssetLab repo, runner and VRAM preflight
  Files: `../AssetLab/compose.yaml`, `../AssetLab/run_queue.py`, `../AssetLab/README.md`
  Deps: none
  Spec: separate local git repo. One compose service per model, pinned tags, GPU reservation, shared model-cache volume. `run_queue.py` reads `queue/*.json`, refuses to start if more than 1 GB of VRAM is in use, writes `out/<job>/` with `metrics.json` (wall time, peak VRAM, triangles).
  Done when: a forced preflight failure refuses; a dummy job writes metrics.
- [x] **A0.2a** Service images and smoke jobs (no GPU needed to write them)
  Files: `../AssetLab/services/`, `../AssetLab/compose.yaml`, `../AssetLab/queue/smoke/`, `../AssetLab/docs/VERSIONS.md`
  Deps: A7.5
  Spec: real Dockerfiles for `hunyuan3d` (Hunyuan3D-2.1 shape + paint, pinned commit, sm_120 wheels, low-VRAM/offload mode on) and `comfyui` (pinned); drop `trellis2`/`sf3d` (D-007, ISSUE-A002); one smoke job each in `queue/smoke/`. Jobs take the GPU lock (A7.5).
  Done when: unit tests parse every smoke job and the compose services they name; `VERSIONS.md` lists the pinned commits and images.
- [ ] **A0.2b** Run the GPU smoke
  Files: `../AssetLab/docs/VERSIONS.md`
  Deps: A0.2a, A8.1
  Owner-run: before bed, one command beside the loop: `python ..\AssetLab\run_queue.py ..\AssetLab\queue\smoke` (it waits for the GPU lock, builds the images once, runs each job). The folder also holds the A8.1 jobs (StdGEN on Rino and poledance0, ~18 min each; AniGen on Rino, ~30 min): start it at least 2.5 h before the morning. Hosted Hy3D 3.6 is not part of the lab (D-007).
  Done when: each model produced a GLB (or an image, for ComfyUI), or has an ISSUE explaining why it cannot run on sm_120 in Docker; `VERSIONS.md` records CUDA, driver, peak VRAM and whether offload was needed.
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
  Deps: A1.1, A6.10
  Spec: from the inventory and the slice (A6.9): character realism level, one skin/hair shader decision, per-location palettes and references, triangle and texture budgets (hero NPC 30–60k, props ≤ 2k small / ≤ 10k hero, 2K textures default), the casting of each of the 11 NPCs to a source or route.
  Owner-run: approve the bible.
  Done when: approved; an ART-DEC in `planning/DECISIONS.md`.

### Phase A3 — Concept sheets
- [ ] **A3.1** A-pose turnarounds for the bake-off subjects
  Files: `../AssetLab/queue/concepts/`, `docs/BAKEOFF.md`
  Deps: A0.2b, A2.1
  Spec: ComfyUI jobs producing a front/side/back A-pose sheet in period costume for `mira_innkeeper` and `old_henryk`, from the inventory references (IP-Adapter or img2img); plain background, full body.
  Owner-run: overnight run, then pick one sheet per subject.
  Done when: one approved sheet per subject is committed under `ArtSource/concepts/`.

### Phase A4 — Bake-off
- [ ] **A4.1** Run the bake-off
  Files: `docs/BAKEOFF.md`, `../AssetLab/queue/bakeoff/`
  Deps: A3.1, A0.3
  Owner-run: dropped in AssetLab's roadmap (L7.8 and L11 replace it); this loop does not run it.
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
  Owner-run: hero bodies now come from AssetLab's roadmap (L7.10 for Mira and Sera); this loop does not run it.
  Files: `../AssetLab/queue/production/`, `docs/ASSET_MANIFEST.md`, `Assets/Art/Characters/`
  Deps: A4.2, A6.10
  Spec: Mira, Lira (female route), Sorn, Aldric, Henryk (male route), through the winning chain. Morning review: you flag defects in `../AssetLab/review.md`; the next session writes corrective jobs.
  Done when: all 5 pass `demo-asset-checks` and you accept them; manifest rows have provenance.
- [ ] **A5.2** Kit and props for the four sets and the village
  Owner-run: kit and props now come from AssetLab's roadmap (L4 to L6); this loop does not run it.
  Files: `Assets/Art/Modular/`, `Assets/Art/Props/`, `docs/ASSET_MANIFEST.md`
  Deps: A4.2, A6.10
  Spec: CC0 first (Poly Haven models, HDRIs and textures; ambientCG tileables), then free Asset Store, then Blender MCP modular kit, then generation (Hy3D 3.6 for hero props and façades, Hunyuan 2.1 for bulk). Tileable materials on large surfaces; generated textures only on single objects (D-010). Candidates: `docs/FREE_ASSET_CANDIDATES.md` (read-only here). Props by room as listed in design phase 8.
  Done when: every prop in the design list exists, passes `demo-asset-checks`, and has a manifest row.

### Phase A6 — World-pipeline slice (D-015, D-016, ART-DEC-002)
Goal: prove on one street corner that every kind of asset goes through the pipeline into this project, then bulk (A5).
- [x] **A6.1** Git LFS for art binaries
  Files: `.gitattributes`
  Deps: none
  Spec: LFS for `*.fbx *.blend *.png *.jpg *.tga *.exr *.psd *.wav *.ogg`; keep the managed Unity merge block.
  Done when: `git lfs track` lists the patterns; a test FBX commits as an LFS pointer.
- [x] **A6.2** `promote`: one command from an approved run into `Assets/Art/`
  Files: `../AssetLab/pipeline/promote.py`, `../AssetLab/tests/test_promote.py`, `docs/ASSET_MANIFEST.md`
  Deps: A6.1
  Spec: `python -m pipeline promote <run> --id <asset_id> --kind character|modular|prop|ground|vegetation` copies the approved outputs to `Assets/Art/<Kind>/<id>/`, appends the manifest row (route, source, licence, `redistributable` from `run.json`) and a gallery entry (`Assets/Game/Data/art_gallery.json`). Reuse `run_queue.py --promote`.
  Done when: unit tests cover each kind, a refused unapproved run, and an existing id.
- [x] **A6.3** Rino as `lira_fence`
  Files: `Assets/Art/Characters/lira_fence/`, `docs/ASSET_MANIFEST.md`
  Deps: A6.2, G7.1, A7.1, A7.3
  Needs: `../AssetLab/runs/rino-s-swim-20261204-110122`
  Spec: the run is `../AssetLab/runs/rino-s-swim-20261204-110122`; pass that full path, a bare run name is not found from here. Commands: `python ../AssetLab/al.py status|rewind|decide|run|promote <run path> …` (`--help` lists them). All 7 steps were approved on 2026-12-04, so `rewind` 04 first. Then `fix` 04 and dress her for a hooded fence from the installed MPFB library (`blender/tools/add_assets.py`; a cloak/hood, shirt, trousers or dress, boots: record the picks), then `run` (A7.1) re-runs 05–07 with the approved settings and auto-gates. Promote as `lira_fence`.
  Done when: promoted; passes G7.1's check with Rino's numbers (52 bones mapped, ≥ 60 blend shapes, 4 bones/vertex); manifest row `redistributable: no` (XR source, D-005); the outfit renders are in `planning/REVIEW.md`; a REVIEW.md line proposes deleting `../AssetLab/scratch/UnityHumanoidCheck`.
- [ ] **A6.4a** NPC #2: the drawing
  Files: `ArtSource/inbox/characters/`
  Deps: none
  Owner-run: drop the drawing as `ArtSource/inbox/characters/<npc_id>.png` (the file name is the npc_id) and commit it.
  Done when: the file is committed.
- [ ] **A6.4b** Every inbox drawing through recipe A, unattended
  Owner-run: moved to AssetLab's roadmap (L7.10); this loop does not run it.
  Files: `../AssetLab/recipes/char_from_2d.json`, `Assets/Art/Characters/`, `docs/ASSET_MANIFEST.md`, `docs/BAKEOFF.md`
  Deps: A6.4a, A6.2, A7.2, A7.3, G7.1, A8.5
  Spec: each drawing in `ArtSource/inbox/characters/` without a run gets `new` + `run` (body by the route ART-DEC-003 accepted; recipe presets if it was rejected; auto-gates) and is promoted under its npc_id.
  Done when: promoted and passing G7.1; renders in `planning/REVIEW.md`; hand-work minutes (0 unless you redo a step) in `docs/BAKEOFF.md`.
- [x] **A6.5** GPU step kind for the pipeline
  Files: `../AssetLab/pipeline/executors/gpu.py`, `../AssetLab/tests/test_gpu_executor.py`
  Deps: A7.5
  Spec: a `gpu` step runs a compose service (pinned image) on the attempt's inputs, holding the shared GPU lock (A7.5) and behind `gpu_preflight`; per-step timeout from the recipe.
  Done when: a recipe step runs the `noop` service end to end; preflight refusal tested.
- [x] **A6.6a** Recipe B `realify_modular` (no GPU): the recipe and one piece
  Files: `../AssetLab/recipes/realify_modular.json`, `../AssetLab/blender/steps/realify.py`, `../AssetLab/tests/test_realify.py`
  Deps: A6.2, A7.1
  Needs: `ArtSource/raw/quaternius/MedievalVillageMegaKit_Standard/FBX/Wall_Plaster_Straight.fbx`
  Spec: import a MegaKit piece (metres, inventory) → material map (MegaKit slot → a local ambientCG/Poly Haven set, a reviewed table; the sets are in `ArtSource/raw/cc0/ambientcg/` and `ArtSource/raw/cc0/polyhaven/`) → realify (bevel, weighted normals, world-space UVs at a fixed texel density, PBR, optional displacement) → export with the locked FBX settings. Pieces stay on the kit grid.
  Done when: a headless Blender smoke test takes `Wall_Plaster_Straight.fbx` through the recipe with `run`: same bounding box (grid kept) apart from the bevel, UV0 present, every slot mapped, an FBX written. No promotion.
- [x] **A6.6b** Recipe B: one house's pieces in the gallery
  Files: `Assets/Art/Modular/`, `Assets/Game/Data/art_gallery.json`, `docs/ASSET_MANIFEST.md`, `planning/REVIEW.md`
  Deps: A6.6a, A7.3, G8.0
  Needs: `ArtSource/raw/quaternius/MedievalVillageMegaKit_Standard/FBX`
  Spec: about 10 MegaKit pieces that make one house (walls, a door wall, window walls, corners, floor, roof), each through `realify_modular` with `run`, then `promote --kind modular`. First fix ISSUE-005 if it is still open: until then a promoted asset is not in the gallery.
  Done when: the pieces are promoted and pass G8.0's check in the gallery; renders in `docs/review/A6.6b/` and a line in `planning/REVIEW.md`.
- [ ] **A6.7** Recipe C `prop_regen` (AI)
  Files: `../AssetLab/recipes/prop_regen.json`, `../AssetLab/blender/steps/turntable.py`, `../AssetLab/blender/steps/fit_to_source.py`
  Deps: A6.5, A6.2, A0.2b, A7.4
  Owner-run: dropped in AssetLab's roadmap (AL-DEC-003); this loop does not run it.
  Spec: turntable render of the low-poly prop → ComfyUI img2img (realistic) → Hunyuan3D-2.1 shape + paint → decimate to budget, re-unwrap, bake → fit to the original's bbox and pivot → export.
  Done when: 5 MegaKit props, run with `night` (A7.4) and promoted, pass G8.0's check, each beside its Poly Haven CC0 equivalent in the gallery; renders in `planning/REVIEW.md`.
- [x] **A6.8a** Recipe D `ground_vegetation`: cobble, mud and dirt
  Files: `../AssetLab/recipes/ground_vegetation.json`, `Assets/Art/Ground/`, `Assets/Game/Data/art_gallery.json`, `docs/ASSET_MANIFEST.md`
  Deps: A6.2, G8.0
  Needs: `ArtSource/raw/cc0/polyhaven/cobblestone_floor_05/cobblestone_floor_05_diff_2k.jpg`, `ArtSource/raw/cc0/polyhaven/cobblestone_floor_05/cobblestone_floor_05_arm_2k.jpg`, `ArtSource/raw/cc0/polyhaven/cobblestone_floor_05/cobblestone_floor_05_nor_gl_2k.jpg`, `ArtSource/raw/cc0/polyhaven/brown_mud_dry/brown_mud_dry_diff_2k.jpg`, `ArtSource/raw/cc0/polyhaven/brown_mud_dry/brown_mud_dry_arm_2k.jpg`, `ArtSource/raw/cc0/polyhaven/brown_mud_dry/brown_mud_dry_nor_gl_2k.jpg`, `ArtSource/raw/cc0/polyhaven/dirt_floor/dirt_floor_diff_2k.jpg`, `ArtSource/raw/cc0/polyhaven/dirt_floor/dirt_floor_arm_2k.jpg`, `ArtSource/raw/cc0/polyhaven/dirt_floor/dirt_floor_nor_gl_2k.jpg`
  Spec: a cobble street, mud and dirt from the local CC0 tileables in `Needs:` (Terrain layers or a road mesh). Spares: `ArtSource/raw/cc0/polyhaven/mossy_cobblestone/`, `ArtSource/raw/cc0/ambientcg/Ground069/`, `ArtSource/raw/cc0/ambientcg/Ground081/`, `ArtSource/raw/cc0/ambientcg/Ground110/`, `ArtSource/raw/cc0/ambientcg/PavingStones046/`. No download. G8.0's check gets the `ground` budget. First fix ISSUE-005 if it is still open: until then a promoted asset is not in the gallery.
  Done when: the three surfaces pass G8.0's check in the gallery; a render in `docs/review/A6.8a/`; manifest rows.
- [x] **A6.8b** Recipe D: grass, trees and bushes
  Files: `../AssetLab/recipes/ground_vegetation.json`, `Assets/Art/Vegetation/`, `Assets/Art/Ground/`, `Assets/Game/Data/art_gallery.json`, `docs/ASSET_MANIFEST.md`
  Deps: A6.8a
  Spec: none of these are local. Download them from **polyhaven.com only** (its API and file hosts `api.polyhaven.com`, `dl.polyhaven.org`; CC0) into `ArtSource/raw/cc0/polyhaven/<asset>/`, 2k maps: one grass ground tile, 1–2 trees, 1–2 bushes. Trees and bushes get LODs and a wind-ready material. G8.0's check gets the `vegetation` budget. If the site has nothing that fits, halt; do not use another site.
  Done when: the assets pass G8.0's check in the gallery; a render in `docs/review/A6.8b/`; each download has a manifest row with its page URL and licence.
- [ ] **A6.9** The slice: one village street corner
  Owner-run: beyond v2; the slice waits until AssetLab's MVP lands. This loop does not run it.
  Files: `Assets/Game/Data/layout.json`, `docs/BAKEOFF.md`
  Deps: A6.3, A6.4b, A6.6b, A6.7, A6.8a, A6.8b, G2.4, G7.2a, G8.0
  Spec: the house (B), the 5 props (C), the street, verge and trees (D) and both NPCs (A) placed by the builder at `village_slice`. `docs/BAKEOFF.md` gets a row per asset: wall time, peak VRAM, tris, **hand-work minutes**, an empty owner-score column.
  Done when: the builder places every slice asset (test); renders from 4 street-level views in `docs/review/A6.9/`; BAKEOFF rows filled; a REVIEW.md line asks for the scores.
- [ ] **A6.10** Accept the slice
  Files: `docs/BAKEOFF.md`, `planning/DECISIONS.md`
  Deps: A6.9
  Owner-run: score the BAKEOFF rows 1–5; accept the slice, or name the routes to change (an ART-DEC). This is the one stop before bulk work.
  Done when: scored; ART-DEC-002 moves from EXPERIMENT to ACCEPTED or names the changes.

### Phase A7 — Unattended asset pipeline (D-017)
Goal: AssetLab runs a whole recipe with no one at the keyboard; you review one page per asset in the morning and
`rewind` a single stage when something is off.
- [x] **A7.1** `run`: auto-decide through a recipe, from anywhere
  Files: `../AssetLab/al.py`, `../AssetLab/pipeline/engine.py`, `../AssetLab/pipeline/recipe.py`, `../AssetLab/pipeline/cli.py`, `../AssetLab/tests/test_auto_run.py`
  Deps: none
  Spec: `python ../AssetLab/al.py <command> …` runs the pipeline CLI from any working directory. A recipe step may declare `"auto": {"approve_if": {<metric>: <value or {"min"/"max"}>}}` (fail closed: a missing metric does not pass) or `"auto": "pass"` (manual steps). `run <run>` loops `advance` and auto-decides; each auto decision is logged with `"auto": true` and the gate result; it stops at the first failed step or one whose gate does not pass, leaving it in `review`. Fix ISSUE-A006 (a plain `redo` keeps the redone attempt's params).
  Done when: unit tests cover approve-on-pass, stop-on-fail, a missing metric, auto-pass of a manual step, and redo keeping params.
- [x] **A7.2** Headless 02_body and recipe A gates
  Files: `../AssetLab/blender/steps/make_body.py`, `../AssetLab/recipes/char_from_2d.json`, `../AssetLab/tests/test_blender_smoke.py`
  Deps: A7.1
  Spec: 02_body becomes a `blender` step building the MPFB human from params (height, macros, skin, eyes, hair, clothes) with recipe presets; 03–05 `auto: pass`; 06 `approve_if` no Humanoid problems, not over budget, no skipped assets; 07 `approve_if` lowest toe > −0.05 m and idle hand clearance > 0.12 m. `rewind`/`fix` still opens any stage in Blender for hand work.
  Done when: the Blender smoke test runs recipe A end to end with `run` and every step auto-approves.
- [x] **A7.3** Review renders and the morning page
  Files: `../AssetLab/blender/steps/review_stills.py`, `../AssetLab/pipeline/review.py`, `planning/REVIEW.md`
  Deps: A7.1, A6.2
  Spec: Workbench stills (no GPU lock needed): body beside the drawing, one still per ROM marker, 3 frames per clip, front/side/top for props and pieces. `runs/<run>/review.md` holds the stills, the metrics and which decisions were auto. `promote` copies the stills to `docs/review/<id>/` and appends `- [ ] <id>: … → docs/review/<id>/` to `planning/REVIEW.md`.
  Done when: tests: a smoke run produces the stills and review.md; promote writes the REVIEW.md line.
- [x] **A7.4** `night`: many runs, nothing stops the night
  Files: `../AssetLab/pipeline/night.py`, `../AssetLab/pipeline/runfolder.py`, `../AssetLab/pipeline/executors/blender.py`, `../AssetLab/tests/test_night.py`
  Deps: A7.1
  Spec: `night <queue-dir> [--max-minutes N]`: one `new` + `run` per input not yet run; a failed run is logged and skipped; one heavy step at a time (a global lock beside the run locks); resumable. Fix ISSUE-A005 (record the Blender PID in the attempt, kill it on recovery), the run-lock race (pid written atomically) and ISSUE-A003; per-step `timeout_s` in the recipe.
  Done when: unit tests cover skip-on-failure, resume, the lock race and the orphan kill.
- [x] **A7.5** The shared GPU lock in AssetLab
  Files: `../AssetLab/pipeline/guards.py`, `../AssetLab/run_queue.py`, `../AssetLab/tests/test_guards.py`
  Deps: none
  Spec: the lock of NPCSystem DEC-376: `%LOCALAPPDATA%\hackathons\gpu.lock`, a directory holding the holder's Windows pid (+ `owner`); a dead pid is reclaimed; a pid-less dir younger than 30 s is held. `gpu_preflight` drops the `npcsystem-*` container check (those containers hold no VRAM) and keeps the VRAM baseline; GPU work waits for the lock (timeout) instead of refusing. `run_queue.py` uses it and stops crashing when nvidia-smi fails (ISSUE-A001).
  Done when: unit tests mirror NPCSystem's (exclusive while alive, dead pid reclaimed, release leaves another's lock) and cover the wait timeout.

### Phase A8 — Body from the drawing (ART-DEC-003)
Goal: the drawing sets the body, with no slider work. Two routes are scored on Rino; the owner picks one.
- [x] **A8.1** StdGEN and AniGen service images and smoke jobs
  Files: `../AssetLab/services/stdgen/`, `../AssetLab/services/anigen/`, `../AssetLab/compose.yaml`, `../AssetLab/queue/smoke/`, `../AssetLab/docs/VERSIONS.md`
  Deps: A7.5
  Spec: pinned Dockerfiles (sm_120 wheels, low-VRAM/offload on, 12 GB) for StdGEN (prefer StdGEN++ if its code is public by then; record which) and AniGen (VAST-AI). One smoke job each on Rino's prepped drawing (`runs/rino-s-swim-20261204-110122/01_prep`), taking the GPU lock. `VERSIONS.md` records each repo's commit and licence (AniGen: MIT core, `extensions/CUBVH` non-commercial; StdGEN: as found). A licence that forbids personal use → `HALT A8.1 licence: <model>`.
  Done when: unit tests parse both smoke jobs and the services they name; `VERSIONS.md` has both rows.
- [x] **A8.2** Route B: fit the MPFB body to a reference mesh
  Files: `../AssetLab/blender/steps/fit_body.py`, `../AssetLab/tests/test_fit_body.py`
  Deps: A7.2
  Spec: a headless Blender step taking a body-only mesh in A-pose (StdGEN's body layer) and solving MPFB's macros and height so the MPFB body matches it: scale by height, then least-squares on measurements (shoulder, chest, waist, hip widths and depths, arm and leg lengths, head size) at fixed height ratios. Writes the solved params for 02_body and a residual per measurement. Then **surface conform** (owner, 2026-12-05): the macro-fitted body is projected onto the reference surface (nearest-surface along normals, Laplacian-smoothed, face/hands/feet masked out) and stored as a shape key `AL_conform` with a `conform_strength` param (0 = pure MPFB, 1 = the reference); the armature is re-fitted to the conformed rest shape so bones follow the new silhouette. Metrics: mean and max surface distance after conform.
  Done when: test: an MPFB body built from known non-default macros, exported as the target, is fitted from defaults to every measurement within 2 % of height; the residuals are in the step's metrics. A second test: a target with a shape no macro reaches (a scaled-up chest region) conforms at strength 1 to a mean surface distance under 5 mm, at 0 leaves the macro body unchanged, and the Humanoid check still passes.
- [x] **A8.2b** Prop cutout in 01_prep
  Files: `../AssetLab/pipeline/steps/prep.py`, `../AssetLab/services/stdgen/run_cutout.py`, `../AssetLab/recipes/char_from_2d.json`, `../AssetLab/tests/test_cutout.py`
  Deps: A6.5
  Spec: a drawing with props in contact with the body (a pole, a platform) gets them removed before StdGEN. Optional run params `cutout: {"remove": [{"box": [x0,y0,x1,y1]} | {"points": [[x,y],…]}]}`; when present, a `gpu` step in the StdGEN image (it ships SAM ViT-H) masks each prompt, subtracts it from the figure mask, and writes the RGBA the next step reads; absent params skip the step (`auto: pass`). The one-off `../AssetLab/scratch/cutout_poledance.py` is the reference: read it, do not import it.
  Done when: unit tests cover the param parsing and the skip; a GPU test (skipped when no GPU) cuts `in/poledance0.png`'s source with the prompts the one-off used and reaches mask IoU ≥ 0.95 against `in/poledance0.png`.
- [ ] **A8.2c** Route B on the owner's drawing
  Owner-run: moved to AssetLab's roadmap as L7.1; its own loop runs it, so this one does not.
  Files: `../AssetLab/recipes/char_from_2d.json`, `docs/review/A8.2c/`, `planning/REVIEW.md`
  Deps: A8.2, A8.2b, A6.5, A7.3, G7.1
  Spec: `python ../AssetLab/al.py new` on the poledance0 drawing (with the A8.2b cutout prompts), then `run`: StdGEN `gpu` step → `fit_body` (macros + conform at strength 1) → recipe A 03–07, every step auto-gated. Not promoted (no npc_id yet).
  Done when: the run reaches 07 approved; the export passes G7.1's check; stills (drawing | route B body, front and side, plus the ROM frames) are in `docs/review/A8.2c/` and a REVIEW.md line asks the owner to look; fit residuals and conform distances are in the stills' caption.
- [ ] **A8.3** Route A: AniGen's rig to a Unity Humanoid
  Files: `../AssetLab/blender/steps/anigen_humanoid.py`, `../AssetLab/tests/test_anigen_humanoid.py`
  Deps: A8.1, A0.2b, G7.1
  Owner-run: moved to AssetLab's roadmap as L7.7; its own loop runs it, so this one does not.
  Spec: map AniGen's generated skeleton onto Unity's Humanoid bones (by chain topology and position, not names), keep its skin weights, export with the locked FBX settings. No face shapes (background NPCs and animals only).
  Done when: Rino's AniGen GLB from the A0.2b smoke passes G7.1's Humanoid check and plays the UAL clips, or the test reports which required bones cannot be mapped and the task records that in `docs/BAKEOFF.md`.
- [ ] **A8.4** The body bake-off on Rino
  Files: `../AssetLab/recipes/char_from_2d.json`, `docs/BAKEOFF.md`, `planning/REVIEW.md`
  Deps: A8.2, A8.3, A6.5, A7.3
  Owner-run: moved to AssetLab's roadmap as L7.2 and L7.8; its own loop runs it, so this one does not.
  Spec: route B = a `gpu` StdGEN step → `fit_body` → recipe A 02–07; route A = AniGen → A8.3. Both on Rino's drawing, beside her approved hand-shaped body (the baseline). Each gets a BAKEOFF row: G7.1 pass, deformation at the ROM markers, wall time, peak VRAM, hand-work minutes (0 expected), an empty owner-score column.
  Done when: both rows filled; stills (drawing | baseline | route B | route A, front and side, plus ROM frames) in `docs/review/A8.4/`; a REVIEW.md line asks for the scores.
- [ ] **A8.5** Pick the body route
  Files: `planning/DECISIONS.md`
  Deps: A8.4
  Owner-run: score the A8.4 rows; accept route B, route A (and for which NPCs), or neither (ART-DEC-003).
  Done when: ART-DEC-003 is ACCEPTED or REJECTED with the route named.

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
| 2026-12-04 | plan | D-017: every engine-free task gets a loop-provable Done-when (tests or rendered stills in `docs/review/`); owner steps isolated as Owner-run (A0.2b, A6.4a, A6.10); new phase A7 makes the AssetLab pipeline run unattended. |
| 2026-12-04 | plan | ART-DEC-003: phase A8 scores StdGEN → MPFB fit against AniGen alone on Rino; NPC #2 waits for the pick; one owner smoke run covers all four models. |
| 2026-12-05 | G2.4 | `village` id on every location; outdoor `loc_village_hub` + `village_slice` corner with reciprocal doors into the 3 sets; `Every_Location_Belongs_To_A_Village` test; builder/content-equal tests still green. |
| 2026-12-05 | A7.5, A8.1 | AssetLab 994429a/320de60: shared GPU lock; StdGEN + AniGen on sm_120 pass their smokes on 12 GB (StdGEN 18.4 min, 11.2 GB; AniGen 5.5 min, 11.9 GB). Added A8.2b (prop cutout) and A8.2c (route B on the owner's drawing) so the loop can carry the rest. |
| 2026-12-06 | G10.1 | `notice_boards.json`: 3 boards (tavern/market/barracks) × 3 rumor tiers of authored Thornfield text; `NoticeBoards` loader + `TextFor`; 3 EditMode tests read every board at every tier; 9 texts listed in REVIEW.md. |
| 2026-12-06 | G7.1 | `CharacterImportCheck` (AssetPostprocessor + static Check): Humanoid avatar, mesh budget, URP Lit, UAL clip playback; UAL1/UAL2/Mannequin_F staged to `Assets/Art/Animation/`; `run_check.py` retargeted to NpcDemoUnity; 4 EditMode tests green; gate green. |
| 2026-12-06 | G9.1a | UI Toolkit style kit (`UiKit.uss` + runtime theme, subtitle/body/panel/portrait card/buttons/badge/focus outline); `UiGallery` steps focus by Tab and renders the panel to a RenderTexture; PlayMode reaches every element, render in docs/review/G9.1a/; serif font deferred (ISSUE-004). |
| 2026-12-06 | G8.0 | `EnvironmentImportCheck` (manifest row, UV0, applied transforms, triangle budgets, material slots) + `EnvironmentAssetPostprocessor`; `GallerySceneBuilder` builds Gallery.unity from art_gallery.json with WoodenChair_01 (CC0 Poly Haven, manifest row); content-equal rebuild; render in docs/review/G8.0/; 5 EditMode tests green; gate green. |
| 2026-12-06 | A0.2a | AssetLab Dockerfiles for hunyuan3d (Hy3D-2.1, sm_120 FA3 fix, low-VRAM) and comfyui (EmptyImage→SaveImage smoke, no weights); trellis2/sf3d removed (D-007/ISSUE-A002); smoke jobs + VERSIONS.md non-stub rows; 158/158 tests green. |
| 2026-12-06 | A7.1 | AssetLab 06a8cbf: `al.py` runs the pipeline CLI from any cwd; recipe `auto` (`"pass"` / `approve_if` fail-closed) + `recipe.approve_if_result`; `run` loops advance+auto-decide, stops at a failed step or ungated review; ISSUE-A006 fixed (plain redo keeps the redone attempt's params); 12 new tests, 170/170 AssetLab green. |
| 2026-12-06 | A7.2 | AssetLab 82d2376: 02_body is now a `blender` step (`make_body`, MPFB human from macros + library assets); recipe A auto-gates (01/02 approve_if, 03–05 auto-pass, 06 humanoid_ok/over_budget/skipped_count, 07 toe/idle-hand); rig_export+anim_preview emit the gate scalars; `RecipeAEndToEndTests` runs the recipe end to end with `run` (118 s), every step auto-approves; 171/171 AssetLab green. |
| 2026-12-06 | A7.3 | AssetLab: `review_stills.py` (headless Workbench, no GPU lock) renders body/ROM-marker/clip/prop stills into `runs/<run>/review/`; `pipeline/review.py` builds `review.md` (per-step metrics + auto-vs-human decision + stills); `promote` copies stills + review.md into `docs/review/<id>/` and appends the `- [ ] <id>: … → docs/review/<id>/` line to `planning/REVIEW.md`; Blender smoke renders 2 marker stills + review.md (7.6 s); 177/177 AssetLab green. |
| 2026-12-06 | A6.3 | promoted lira_fence from rino-s-swim-20261204-110122: hooded jacket + cargo trousers + leather boots + bob01 hair; 52 bones / 67 shapes / 4 bones-vert / 58090 tris; CharacterImportCheck now picks blend-shape-rich mesh; 68 stills in docs/review/lira_fence/ |
| 2026-12-07 | G7.2a | NpcAnimator and NpcBody drive idle/walk/talk/think via RuntimeAnimatorController; foot IK flag on Walk; head look-at ramps within 1 s; capsule renders in docs/review/G7.2a/ |
| 2026-12-07 | G7.3a | DialogueCamera positions a CinemachineCamera for medium-shot or close-up framing; head verified in upper third via PlayMode test with renders in docs/review/G7.3a/ |
| 2026-12-07 | A6.6a | Recipe B realify_modular: step, recipe and smoke test; Wall_Plaster_Straight.fbx passes bbox/UV0/slots/FBX checks headlessly via engine.run() |
| 2026-12-07 | A6.6b | 10 MegaKit house pieces (walls, door, windows, corners, floor, roof) realified and promoted; ISSUE-005 fixed (promote now writes entries with FBX path, skips blend1) |
| 2026-12-07 | A6.8a | Ground surfaces cobblestone, mud and dirt promoted via Recipe D ground_vegetation; three gallery prefabs pass G8.0 import check; render in docs/review/A6.8a/ |
| 2026-12-07 | A6.8b | Downloaded CC0 vegetation from polyhaven.com (grass_ground, 2 quiver trees, 2 shrubs); built billboard prefabs with LODGroup+wind material; added 5 gallery/manifest entries; pass G8.0 check |
| 2026-12-07 | A7.4 | night pipeline: skip-on-failure, resume, run-lock PID race fix, Blender orphan kill (ISSUE-A005), superseded manual attempt seal (ISSUE-A003), per-step timeout_s |
| 2026-12-07 | A8.2b | Add 00_cutout step (SAM ViT-H box/point prompts, local passthrough when no params) before 01_prep in char_from_2d; run_cutout.py handles skip and SAM apply; GPU test on poledance0.png. |
| 2026-12-07 | A8.2 | fit_body step: MPFB macro fitting (least-squares, arm-free measurements with x_half_frac filter) + BVHTree world-space conform (FromPolygons to avoid OBJ importer rotation); all 4 tests green |
| 2026-12-08 | G0.1 | engine-v0.1.0 (7d8940f1) up via engine-up.ps1; /health and /readiness ok; seeded 301 objects |
| 2026-12-08 | G0.2 | DTOs generated from engine-v0.1.0 with their two support classes; the recorded dialogue payload deserializes in GeneratedDtoTests |
| 2026-12-08 | plan | Plan fitted to engine-v0.1.0: engine tasks run on fakes and fixtures (D-025), no WebSocket (D-026), the engine decides the reveal (D-027), G5 waits for 0.2.0 (D-028), design facts in `docs/GAME_DESIGN.md` (D-029); new G0.4, G4.3, G4.4; G1.3 dropped. |
| 2026-12-08 | A6.8a | Grass tile replaced by a soft green-tinted leafy_grass after the render review; the owner accepted the ground surfaces |
| 2026-12-08 | G1.1 | EngineConfig, IHttpSender, RestTransport, EngineError and SystemHttpSender created; envelope unwrapping, auth header, timeouts, and error parsing all tested and green. |
| 2026-12-08 | G1.2b | FallbackLines class + JSON data: returns per-NPC canned line on timeout, engine-down, or any 503 llm_* code after exactly one request |
| 2026-12-08 | G2.3 | WorldClock posts one clock/advance per new location, skips back room and re-entry; ArrivalSubtitle shows the arrival line for 3s; tested with fake transport and in PlayMode. |
| 2026-12-08 | G3.1 | npc_id body map and startup check: SeedCheck pages GET /v1/graph/nodes/character, validates all 14 seed NPCs against npc_bodies.json, fails with a readable list when ids are missing or unmapped |
| 2026-12-08 | G4.1 | DialogueSession (Core) and DialoguePanel (Presentation) added: word reveal, memories badge, 30 s timeout fallback; EditMode tests green including anchor test |
| 2026-12-09 | G4.2 | RelationshipMeter MonoBehaviour reads GET /v1/npc/{npc_id}/relationship/{player_id} and exposes trust/fear/affection/standing; tested with both relationship_ok.json (NEUTRAL, all zeros) and relationship_nonzero.json (FRIENDLY, non-zero), including the meter-moves test |
| 2026-12-09 | G4.4 | ProactiveLines fetches pending NPC intents after each clock tick, fires OnPanelOpen for NPCs in the current location, and buffers others with 20-tick expiry |
| 2026-12-09 | G7.2b | NpcBodyMap loads npc_bodies.json with location and world position for the 5 body NPCs; test verifies each is inside its layout room; renders written to docs/review/G7.2b/ |
| 2026-12-09 | G7.3b | EmotionBadge fetches emotion on open and updates from dialogue replies; fake-transport tests green including null and unknown-label cases |
