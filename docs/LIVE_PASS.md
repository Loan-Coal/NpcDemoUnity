# Live pass (G4.3)

The live tests (`Category("Live")`) run against the release engine stack, with Ollama on the shared GPU, through
`scripts\gpu-run.ps1 powershell -NoProfile -File scripts\check.ps1 -Full -Live`.

## 2026-12-10: 4 of 5 pass; not done

| Item | Value |
|---|---|
| Engine tag | `engine-v0.1.0` (`7d8940f1`), freshly seeded by `scripts\engine-up.ps1` |
| Release `.env` | `TICK_AUTOPILOT_ENABLED=false` (ISSUE-008); the clock stayed at tick 4683 for 30 s before the run |
| Unity | 6000.6.12f1, batch mode |
| LLM | Ollama `qwen2.5:7b`, unloaded by `gpu-run` afterwards |
| Rest of the gate | EditMode, PlayMode and the 3 Slow tests green; Live EditMode has no tests (0 ran) |

| Live PlayMode test | Result | Time |
|---|---|---|
| `ArrivalLiveTests.Arrival_Advances_The_Engine_Clock_And_Shows_The_Subtitle` | Passed | 5.7 s |
| `DialogueLiveTests.Mira_Replies_In_The_Panel` | Passed | 8.2 s |
| `RelationshipMeterLiveTests.Meter_Matches_The_Engine_After_A_Friendly_Exchange` | Passed | 2.7 s |
| `ProactiveLinesLiveTests.Engine_Pending_Line_Opens_The_Panel` | **Failed**: no line queued within 30 clock advances | 97.2 s |
| `EmotionBadgeLiveTests.Badge_Shows_The_Engine_Emotion` (not in G4.3's list) | Passed | 0.0 s |

**Why the proactive test fails:** `player_demo` has no `LOCATED_AT` edge, so the engine finds no NPC co-located with the
player and never runs a proactive check (ISSUE-011). Not a timing or LLM problem.

**`HEARD_ACCOUNT`:** `GET /v1/graph/edges/HEARD_ACCOUNT?src_id=player_demo` returned no edge: the player holds no
`HEARD_ACCOUNT` edge after the run.

**Before this run:** the first attempt the same day failed all five live tests because `Config/engine.local.json` (gitignored)
did not exist; it was created from `Config/engine.example.json` with the release stack's `API_KEY_SECRET`.

**Also worth a look:** the EmotionBadge test passing in 0.0 s suggests it may not wait for the engine at all.
