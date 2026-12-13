# Game design: what the open tasks need

The mechanics behind `planning/ROADMAP.md`. The engine's seed at the pinned tag is the only world source: where this file
and the seed differ, the seed wins. Older notes cite "design phase N": phase 5 is §5, phase 6 §6, phase 8 §7 and §8,
phase 9 §9, phase 10 §10.

## 1. The game in short
A third-person social RPG in the town of **Thornfield**. The player is a stranger with a delivery who has to read the
social graph to finish it. NPCs remember, gossip, distort what they hear, and tell more to people they trust. No combat,
jump, inventory screen, crafting or fast travel. At least one step of every quest chain is a social discovery, never
"walk to a marker".

**The wow:** the player learns something from Captain Sorn, travels, and Old Henryk already knows it, but wrongly.

## 2. Locations and time
| Location | What it is | Ticks on arrival | Arrival line |
|---|---|---|---|
| `loc_tavern` | The Broken Flagon: hearth, bar, tables | yes | "Evening settles over the Broken Flagon." |
| back room (game-only, part of the tavern) | Dim storeroom behind the bar, where Lira deals | **no** | none |
| `loc_market_square` | Cobbled square, stalls, notice board | yes | "Afternoon at the market square." |
| `loc_guard_barracks` | Courtyard outside the barracks | yes | "A cold wind crosses the barracks yard." |

Travel is what makes time pass: one tick per arrival at a new location, none on re-entering the current one. The line
fades after 3 s. Standing still should freeze the world (today it does not: ISSUE-008).

## 3. The five NPCs with a body
| npc_id | Role | Character |
|---|---|---|
| `mira_innkeeper` | Social hub, the first lead | Gossipy, nervous for her business |
| `lira_fence` | The other side of the fork, guild contact | Hooded, dishonest, sees the war as leverage |
| `aldric_merchant` | The recipient, a wine merchant | Cautious; came from Riverwheel, where he traded textiles |
| `captain_sorn` | Holds the true account of the war | Direct, honest, slow to trust |
| `old_henryk` | The end of every rumor chain | Believes and repeats everything, embellished |

## 4. Dialogue and Mira's reveal
- Free text, one turn at a time, 1 to 1000 characters; empty or longer input is refused before any request. Input is locked
  while waiting, and the NPC shows a thinking state with `...`, no timer.
- The last 4 exchanges stay visible. `session_id` goes back with each later turn.
- The `memories_recalled` badge shows for 5 s when the list is not empty. The list holds node ids: never show them raw.
- **Mira's reveal:** as she warms to the player she lets out more: first that soldiers were asking about Aldric, later
  that someone in the back deals in private business. The engine decides when; the game never checks a trust value (D-027).

## 5. Quests and the fork
**Opening hook:** the player arrives with an amulet for "the wine merchant from Riverwheel" and no name. They find Aldric by
talking to at least 2 NPCs.

**Chain A, the amulet:**
1. Find the recipient (Aldric).
2. Deliver the amulet to Aldric, **or** sell it to Lira.
3. Aldric's confession, which links the amulet to the war.

> "This amulet — I took it as trade debt in Riverwheel from a soldier passing through. He needed coin quickly; I didn't ask
> why. That was weeks ago. Now I have guardsmen coming to my stall asking what I know. I understand it now: that man
> deserted his post. He fled the northern garrison before the skirmish was reported, and this is what he left behind. I'm
> holding his evidence. That's what they want."

**The fork:** a two-button choice, final, sent once. Aldric leans to the Guard, Lira to the Thieves' Guild. Both end chain A; the
choice changes standing and which quest comes next: Sorn's patrol or the missing goods.

**The back-room door** opens once Mira has told the player about the dealer in the back. **Aldric's price:** his reward follows
the relationship (the design value is +30 % for a player he trusts); the engine owns the rule.

**Ids in the engine-v0.1.0 seed:** item `ancient_amulet`; quests `aldric_deliver_quest` (reward 50),
`demo_patrol_duty` → `demo_captain_report`, `demo_missing_goods` → `demo_fence_confrontation`. The seed has no separate quest for
"find the recipient" or for the confession.

## 6. The gossip chain
The event is `northern_war_begins`. Intended path of the story, with the versions a player should be able to tell apart:

| Hop | NPC | Version |
|---|---|---|
| Source | Sorn | Soldiers are deserting; a skirmish at the northern pass is kept out of the reports |
| 1 | Mira | There is fighting up north; half the garrison moved out last week |
| 2 | Henryk | The whole northern army fled to the hills; the war has started |

The route: talk to Sorn at the barracks → tavern → market, where Henryk retells it. The journal (Tab) shows the chain as linked
cards: NPC, account, and a badge: Firsthand, Rumor or Distorted. A hop appears only after the player has talked to that NPC.

**At engine-v0.1.0:** the seed words these accounts differently, and Sorn, Mira, Henryk and the player all know the event from the start.
`distortion_level` runs from 0 to 100, so the badge needs two named thresholds.

## 7. Light per location
Each room has one motivated hero light, and air that catches it (haze, dust).

| Room | Hero light | Contrast and colour | Focal point | Detail |
|---|---|---|---|---|
| Tavern | The hearth, flickering, 2700–3200 K | Cool ~6500 K shafts from windows and door; never all orange | Mira behind the bar | Dust in the shafts; dense clutter |
| Back room | One lantern near Lira, hard | Falls off to near black; no global darkening | Lira's half-lit hooded face | Crates and barrels as silhouettes |
| Market | Low warm late-afternoon sun, 15–25° above the horizon | Long raking shadows, cool sky fill | Aldric at his stall, then the notice board | Goods on the stalls; varied, damp cobbles |
| Barracks | Sun, but colder and later than the market, or thin overcast | Harder and flatter; desaturated stone and steel | Sorn at the gate arch | Banners, weapon racks, gravel and mud |

One shared tonemapping base, tuned per location. Dialogue close-ups get a small key light (catchlights, a rim) and a shallow
depth of field.

## 8. Props per room
- **Tavern:** hearth, bar, tables, candles, wooden beams, tankards, candle stubs, hanging utensils.
- **Back room:** crates, barrels, a lantern, a booth.
- **Market:** cobblestones, merchant stalls, awnings, notice board, produce, baskets, cloth, sacks.
- **Barracks:** stone walls, gate arch, training props, banners, weapon racks, notice board.

## 9. The seven UI screens, and sound
1. Dialogue panel: history, input field, memory badge; parchment or dark wood.
2. Relationship meter: small portrait and bars per NPC met, in a HUD corner.
3. Quest log: list with the active step highlighted and done steps ticked; no map markers.
4. Quest confirm prompt, and the fork's two-button choice.
5. Rumor journal: connected cards; badge green (Firsthand), yellow (Rumor), red (Distorted).
6. Arrival subtitle: serif, centred, 3 s fade.
7. Notice-board text panel.

Ambience: tavern (hearth, murmur, creaks), market (bustle, wind, carts), barracks (distant drills, metal, wind). UI sounds: quest
accepted, journal opened or closed, trust gained, fork confirmed.

## 10. Notice boards
One board in the tavern, the market and the barracks, each with 3 authored tiers: before the war news, rumors spreading,
widely distorted. The tier rises as ticks pass. The texts are in `Assets/Game/Data/notice_boards.json`.
Distorted texts are always rushed scribbling, never well written.
