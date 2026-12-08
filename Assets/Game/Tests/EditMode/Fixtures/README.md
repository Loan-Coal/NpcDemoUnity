# Engine fixtures

Captured 2026-12-08 from the live release stack at `engine-v0.1.0` (7d8940f1), freshly seeded.
Bodies are the raw response bytes unless a note says otherwise.

| File | Request | Status | Notes |
|---|---|---|---|
| `dialogue_ok.json` | `POST /v1/dialogue` `{"player_id":"player_demo","npc_id":"mira_innkeeper","player_message":"Good evening. Busy night?"}` | 200 | Wrapped in the `OkEnvelope` |
| `error_404.json` | `GET /v1/graph/nodes/character/no_such_npc` | 404 | Error envelope: `error` only, no `success` field |
| `character_nodes.json` | `GET /v1/graph/nodes/character?limit=50` | 200 | **Edited:** each node's `embedding` vector is removed (136 KB before) and the JSON re-serialized |
| `clock_advance.json` | `POST /v1/clock/advance` `{"delta_ticks":1}` | 200 | |
