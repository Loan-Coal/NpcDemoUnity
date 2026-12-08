# Engine fixtures

Captured 2026-12-08 from the live release stack at `engine-v0.1.0` (7d8940f1), within half an hour of seeding.
Bodies are the raw response bytes unless a note says otherwise.

| File | Request | Status | Notes |
|---|---|---|---|
| `dialogue_ok.json` | `POST /v1/dialogue` `{"player_id":"player_demo","npc_id":"mira_innkeeper","player_message":"Good evening. Busy night?"}` | 200 | Wrapped in the `OkEnvelope` |
| `error_404.json` | `GET /v1/graph/nodes/character/no_such_npc` | 404 | Error envelope: `error` only, no `success` field |
| `character_nodes.json` | `GET /v1/graph/nodes/character?limit=50` | 200 | **Edited:** each node's `embedding` vector is removed (136 KB before) and the JSON re-serialized |
| `clock_advance.json` | `POST /v1/clock/advance` `{"delta_ticks":1}` | 200 | Tick 45, not 1: the stack's clock also runs by itself (ISSUE-008) |
| `clock_state.json` | `GET /v1/clock/state` | 200 | Tick 165 |
| `relationship_ok.json` | `GET /v1/npc/mira_innkeeper/relationship/player_demo` | 200 | All zeros after one neutral exchange: test a non-zero copy too |
| `relationship_nonzero.json` | — | — | Hand-crafted copy of `relationship_ok.json` with trust=25, fear=5, affection=10, standing=FRIENDLY (G4.2) |
| `emotion_ok.json` | `GET /v1/npc/mira_innkeeper/emotion` | 200 | An unknown npc_id also answers 200, with a neutral emotion |
| `pending_ok.json` | `GET /v1/dialogue/pending?player_id=player_demo` | 200 | Empty list. The call consumes the queue |
