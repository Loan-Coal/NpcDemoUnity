# Engine fixtures

Captured 2026-12-16 from the live release stack at `engine-v0.2.0` (6f14b5db), in one run on a freshly seeded world, in the
order of the table. Bodies are the raw response bytes unless a note says otherwise.
Every `POST /v1/action` body is `{"action_id":"<new uuid>","player_id":"player_demo","action":<the action below>}`.

| File | Request | Status | Notes |
|---|---|---|---|
| `dialogue_ok.json` | `POST /v1/dialogue` `{"player_id":"player_demo","npc_id":"mira_innkeeper","player_message":"Good evening. Busy night?"}` | 200 | Wrapped in the `OkEnvelope`. `memories_recalled` holds three ids (it was empty at 0.1.0) |
| `relationship_ok.json` | `GET /v1/npc/mira_innkeeper/relationship/player_demo` | 200 | All zeros after one neutral exchange: test a non-zero copy too |
| `relationship_nonzero.json` | — | — | Hand-crafted copy of `relationship_ok.json` with trust=25, fear=5, affection=10, standing=FRIENDLY (G4.2) |
| `pending_ok.json` | `GET /v1/dialogue/pending?player_id=player_demo` | 200 | Empty list. The call consumes the queue |
| `error_404.json` | `GET /v1/graph/nodes/character/no_such_npc` | 404 | Error envelope: `error` only, no `success` field |
| `character_nodes.json` | `GET /v1/graph/nodes/character?limit=50` | 200 | **Edited:** each node's `embedding` vector is removed and the JSON re-serialized |
| `heard_account_ok.json` | `GET /v1/graph/edges/HEARD_ACCOUNT?src_id=player_demo` | 200 | After Sorn, Mira and Henryk were each asked "What is happening with the war in the north?" |
| `accept_quest_ok.json` | `accept_quest` of `aldric_deliver_quest` | 200 | The quest has two choices, so `currency_reward` is null |
| `player_quests_ok.json` | `GET /v1/player/player_demo/quests` | 200 | Right after that accept. A fresh world answers an empty list |
| `complete_quest_choice_ok.json` | `complete_quest` of `aldric_deliver_quest` with `"choice_id":"aldric"` | 200 | Unlocks `demo_patrol_duty` |
| `complete_quest_ok.json` | `complete_quest` of `demo_patrol_duty` (no choices) | 200 | After accepting it, moving to `loc_market_square` and `loc_tavern`, and talking to Sorn |
| `trade_aldric_ok.json` | `GET /v1/npc/aldric_merchant/trade/player_demo` | 200 | Before the buy: one item for sale, nothing he would buy |
| `buy_refused.json` | `buy` of `northern_spice_bundle` from `aldric_merchant` at 101, his price is 202 | 409 | The code is `ITEM_NOT_OWNED`, not `PRICE_TOO_LOW`: 0.2.0 gives every refused trade that code (NPCSystem ISSUE-516) |
| `buy_ok.json` | `buy` of `northern_spice_bundle` from `aldric_merchant` at 202 | 200 | The player's gold was set to 500 through the graph API first: the quests pay too little for it |
| `sell_ok.json` | `sell` of `northern_spice_bundle` to `aldric_merchant` at 67 | 200 | 67 is the price in `would_buy` after the buy |
| `clock_advance.json` | `POST /v1/clock/advance` `{"delta_ticks":1}` | 200 | From tick 44 to 45. `proactive_lines` is not empty |
| `clock_state.json` | `GET /v1/clock/state` | 200 | Tick 45 |
| `emotion_ok.json` | `GET /v1/npc/aldric_merchant/emotion` | 200 | Aldric at tick 45, because Mira is neutral on a fresh world. An unknown npc_id also answers 200, with a neutral emotion |
