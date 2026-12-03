# Free asset candidates

**Date:** 2026-12-03 · **Status:** catalogue for the owner to review and pick from. Nothing here is imported into the game; `docs/ASSET_MANIFEST.md` is untouched. · **Written by:** the catalogue session (D-010).

**Sources searched:** Quaternius (UAL1 and UAL2: quaternius.com and quaternius.itch.io pages); Poly Haven (official API and each asset page); ambientCG (official API v2 and docs); Unity Asset Store (store pages, read without login); MakeHuman community asset packs (static.makehumancommunity.org); OpenGameArt and Kenney (audio, asset pages).

**Total downloaded:** 1.86 GB (1,858,643,149 bytes), cap 5 GB. Poly Haven 1.25 GB, ambientCG 0.61 GB: 15 HDRIs, 49 PBR texture sets, 37 models (2K FBX) and 28 ambientCG materials (2K-JPG; only .jpg/.png extracted from the zips), under `ArtSource/raw/cc0/<source>/<asset>/` (gitignored by `/ArtSource/raw/`). Only the Poly Haven and ambientCG official APIs and links were used for downloads; every file passed an extension whitelist and Poly Haven files passed an md5 check. Nothing was executed.

### Owner actions
1. **Quaternius UAL1 Standard (free, CC0):** open <https://quaternius.itch.io/universal-animation-library>, click **Download Now**, enter a price (the page lists no minimum for Standard; only Pro $9.99 and Source $14.99 have minimums), then download `Universal Animation Library[Standard].zip` (15 MB). Itch.io usually offers a "just take me to the downloads" link on the payment step; I did not walk that flow, because I was told not to bypass the page.
2. **Quaternius UAL2 Standard (free, CC0):** same steps at <https://quaternius.itch.io/universal-animation-library-2>, file `Universal Animation Library 2[Standard].zip` (17 MB).
3. **After both downloads:** open the zips and compare the clip names with the lists below. The lists come from Quaternius' own pack images; the itch.io pages show later updates (UAL1 v3.0 on 2026-06-16, UAL2 v2.2 on 2026-09-28) that the images may not reflect.
4. **Unity Asset Store (login needed):** the one free candidate is *Medieval Tavern Pack* (section 2). Owner downloads it from <https://assetstore.unity.com/packages/3d/props/furniture/medieval-tavern-pack-112546>; the licence is the Standard Unity Asset Store EULA, not CC0.
5. **MakeHuman packs (section 5) and audio (section 6):** not downloaded by me, because downloads were allowed only from Poly Haven and ambientCG. Each row gives the page and the pack size. No login is needed for MakeHuman or Kenney; I did not test the OpenGameArt download buttons.

### How to read the tables
- **Licence column:** † Poly Haven: the asset's own page shows a "License: CC0" block and the notice "CC0 1.0 Universal - public domain dedication, no attribution required" (checked per asset on 2026-12-03). ‡ ambientCG: the asset page and <https://docs.ambientcg.com/license/> state CC0 1.0 for all assets; the API has no per-asset licence field.
- **Tris** for Poly Haven models is the API field `polycount`; the API does not say whether that counts triangles or faces. ART_BIBLE budgets: small prop ≤ 2k tris / ≤ 1K texture, hero prop ≤ 10k / ≤ 2K, modular piece lean on a 2 m grid.
- **Texture size:** I downloaded 2K. Poly Haven sources go up to 4K, 8K or 16K; the "source" figure is the largest size offered. Every prop at 2K exceeds the small-prop texture budget (1K); downsample on import.
- **Fit** (1 to 5) comes from the source's own description, tags and category. I opened thumbnails only where a row says "thumbnail checked". Nobody has seen the models or textures in Unity yet: treat Fit as a shortlist filter, not a verdict.
- **Style filter:** everything listed is realistic PBR. Rejections for style, period or budget are listed per section.
- **Brief vs repo:** the task brief says "port town" and asks for dock wood, but design phase 8 and the roadmap cover only the tavern, back room, market square and barracks courtyard. The seed has `dorn_dockmaster`, who only gets a body in stretch task G10.3. Dock rows are marked "(G10.3)".

---
## 1. Animations (humanoid)

| Need (room / use) | Asset | Source URL | Licence (verified) | Tris | Texture size | Downloaded to | Fit 1–5 | Notes |
|---|---|---|---|---|---|---|---|---|
| All humanoid NPC clips (D-009 priority 1) | Universal Animation Library (UAL1), **Standard** tier | <https://quaternius.itch.io/universal-animation-library> | CC0 (itch.io "Asset license: Creative Commons Zero v1.0 Universal"; quaternius.com "License CC0") | n/a | n/a | not downloaded: itch.io pay-what-you-want page (owner action 1) | 4 | Works with Unity, Godot, Unreal; retarget through Unity Humanoid. Root-motion and no-root-motion versions. The page gives no Standard clip count; about 40 by my count of the official image. |
| All humanoid NPC clips | Universal Animation Library 2 (UAL2), **Standard** tier | <https://quaternius.itch.io/universal-animation-library-2> | CC0 per its description ("Free to use ... (CC0 License)") and quaternius.com ("License CC0"). **The itch.io page has no "Asset license" metadata line, unlike UAL1.** | n/a | n/a | not downloaded (owner action 2) | 3 | The pack image says "42 completely free animations". Mostly combat, parkour, farming and zombie clips. |

Paid tiers are out of scope; they are named only so the gap decision is exact: UAL1 **Pro** $9.99 (all 120+ clips, no .blend), UAL1 **Source** $14.99 and UAL2 **Source** $14.99 (all 130+ clips plus .blend). UAL2 has no Pro tier. D-009 mentions only the $14.99 Source pack.

### Clips in the free Standard tiers (from Quaternius' own pack images)
**UAL1 Standard** (<https://quaternius.com/assets/images/fullres/universalanimationlibrary/standard.jpg>):
- Idle: Idle Normal, Idle Talking, Idle Torch
- Walk: Walk Normal, Walk Formal; Jog Fwd; Sprint
- Sitting: Sitting Idle, Sitting Enter, Sitting Exit, Sitting Talking
- Interaction: Interact, Pickup Table, Push, Fixing Kneeling, Driving, Dance, Roll
- Crouch: Crouch Idle, Crouch Fwd
- Jump: Jump Start, Jump Loop, Jump Land
- Combat: Sword Idle, Sword Attack, Punch Jab, Punch Cross, Spell One Handed (Idle, Enter, Exit, Shoot), Pistol (Shoot, Reload, Idle, Aim up/down/neutral), Hit Head, Hit Chest, Death 1
- Swim: Swim Idle Threading, Swim Fwd

**UAL2 Standard** (<https://quaternius.com/assets/images/fullres/universalanimationlibrary2/standard.jpg>), 42 clips:
Chest Open, Climbup 1M, Consume, Harvest, Plant Seed, Watering, Knockback, Knockback_RM, Idle_Fold Arms, Idle_Lantern, Idle_No, Idle_Rail Call, Idle_Rail, Idle_Shield Break, Idle_Shield, Idle_Talking Phone, LayToIdle, Melee_Hook, Melee_Hook_Rec, Sword_Block, NinjaJump_Idle, NinjaJump_Land, NinjaJump_Start, Shield_Dash, Shield_OneShot, Slide_Start, Slide_Exit, Slide_Loop, Overhand Throw, Sword_Dash, Sword_Regular_A, _B, _C, _A_Rec, _B_Rec, _Combo, TreeChopping, Walk_Carry, Yes, Zombie_Idle, Zombie_Scratch, Zombie_Walk_Fwd.

### UAL1 vs UAL2 overlap

No clip has the same name in both free tiers. The overlap is functional only:

| Function | UAL1 Standard | UAL2 Standard | Overlap |
|---|---|---|---|
| Idle | Idle Normal, Idle Talking, Idle Torch | Idle_Fold Arms, Idle_Lantern, Idle_No, Idle_Rail, Idle_Shield | Partial: Idle Torch ≈ Idle_Lantern (a held light) |
| Talk | Idle Talking, Sitting Talking | Idle_Talking Phone (a phone call: anachronistic) | None usable |
| Walk / run | Walk Normal, Walk Formal, Jog Fwd, Sprint | Walk_Carry | None |
| Sit | Sitting Idle / Enter / Exit / Talking | LayToIdle (lying) | None |
| Gestures | Dance | Yes, Idle_No | None |
| Hit reaction | Hit Head, Hit Chest, Death 1 | Knockback, Knockback_RM | Partial |
| Sword | Sword Idle, Sword Attack | Sword_Block, Sword_Regular_A/B/C (+ Rec, Combo), Sword_Dash | Partial: both have a sword attack |
| Jump / climb | Jump Start / Loop / Land | NinjaJump_*, Climbup 1M, Slide_* | Partial |
| Farm / work | none | Harvest, Plant Seed, Watering, TreeChopping | None |
| Container / consume | Interact, Pickup Table | Chest Open, Consume | None |

### What the game needs vs what the free tiers have

| Need | Free Standard tiers | Verdict |
|---|---|---|
| Idle | UAL1 Idle Normal; UAL2 Idle_Fold Arms | **Covered** |
| Walk | UAL1 Walk Normal / Walk Formal | **Covered** |
| Talk | UAL1 Idle Talking, Sitting Talking | **Covered** for the stance. Whether Idle Talking has hand gestures is unknown: clip contents are not described. |
| Gesture (point, beckon, shrug, explain) | Yes, Idle_No (head or body shake), Interact (content unknown) | **Gap**: no named hand-gesture clips |
| Think | none. Nearest: Idle_Fold Arms | **GAP**: no think, chin-stroke or look-up pose in Standard |
| Sit | UAL1 Sitting Idle / Enter / Exit / Talking | **Covered** |
| Carry | UAL2 Walk_Carry; UAL1 Pickup Table | **Partly**: walk-carry exists; no carry idle, no put-down |
| Work: wipe a counter | none | **GAP** |
| Work: hammer (smith, G10.3) | none. TreeChopping is an axe swing | **GAP** |
| Work: pour or serve a drink | UAL2 Consume (drinking, not serving) | **GAP** |
| Work: sweep | none | **GAP** |
| Work: farm (harvest, plant, water) | UAL2 Harvest, Plant Seed, Watering | **Covered** (not on the design list) |

### Gaps and what a paid tier would change

Judged from clip **names** on Quaternius' official lists; I could not open the paid files, so clip content is unverified.

- **Missing from every tier, free or paid (Standard, UAL1 Pro/Source, UAL2 Source):** wipe a counter, hammer, pour or serve, sweep, think pose, hand gestures (point, beckon, shrug). Buying the $14.99 Source pack does **not** close these.
- **Paid clips that help:** UAL2 Source adds `MINING` (a pick swing: a possible stand-in for hammering, unverified), `FARM_PICKINGTREE`, `FARM_SCATTERINGSEEDS`, `SURPRISE`, `BANDAGE_LOOP` and `FISH_*` (docks, G10.3). UAL1 Pro/Source adds Sitting Idle Scratch / Look Around / Nodding, Idle Look Around / Tired / Paper / Rock / Scissors, Drink, Celebration, Crying, Turn 90 L/R, Pickup Kneeling. Those fill small variety gaps (sitting variety, turning), not the work-loop gaps.
- **Consequence for D-009:** the work loops and the think pose go to the next sources in the order: GVHMR from footage the owner films, then HY-Motion text-to-motion. Source is only worth buying for sitting variety, turns and `MINING`.

---
## 2. Environment props, per room (design phase 8)

Poly Haven first (all CC0), then the free Asset Store. Downloaded as 2K FBX plus JPG textures. Poly Haven has **no** bar counter, market stall, awning, notice board, cart, weapon rack, banner or wall hearth: those are gaps (see Recommendations).

| Need (room / use) | Asset | Source URL | Licence (verified) | Tris | Texture size | Downloaded to | Fit 1–5 | Notes |
|---|---|---|---|---|---|---|---|---|
| Tavern: tables | Round Wooden Table 02 (`round_wooden_table_02`) | <https://polyhaven.com/a/round_wooden_table_02> | CC0 † | 4,254 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/round_wooden_table_02/` (9.6 MB) | 3 | Dark-stained pedestal table, slim metal legs ("vintage"): reads 19th C more than medieval. Needs retexture or swap of the legs. |
| Tavern: tables | Small Wooden Table 01 (`small_wooden_table_01`) | <https://polyhaven.com/a/small_wooden_table_01> | CC0 † | 3,410 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/small_wooden_table_01/` (3.1 MB) | 3 | Small vintage table, double stretchers. Plain enough to pass as pre-industrial. |
| Tavern: benches | Painted Wooden Bench (`painted_wooden_bench`) | <https://polyhaven.com/a/painted_wooden_bench> | CC0 † | 630 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/painted_wooden_bench/` (11.8 MB) | 3 | Red painted farmhouse bench, lean mesh. Painted finish is a style choice. |
| Tavern: stools | Wooden Stool 02 (`wooden_stool_02`) | <https://polyhaven.com/a/wooden_stool_02> | CC0 † | 11,146 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_stool_02/` (13.9 MB) | 4 | Handcrafted rustic footstool with tool marks. Best stool candidate. **Over hero-prop budget (≤10k).** |
| Tavern: stools | Wooden Stool 01 (`wooden_stool_01`) | <https://polyhaven.com/a/wooden_stool_01> | CC0 † | 10,946 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_stool_01/` (10.4 MB) | 3 | Worn turned-leg stool; over the 10k hero budget. **Over hero-prop budget (≤10k).** |
| Tavern: chairs | Painted Wooden Chair 01 (`painted_wooden_chair_01`) | <https://polyhaven.com/a/painted_wooden_chair_01> | CC0 † | 724 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/painted_wooden_chair_01/` (4.8 MB) | 3 | Lean painted chair (724 tris). Painted farmhouse look. |
| Tavern: chairs | Wooden Chair 01 (`WoodenChair_01`) | <https://polyhaven.com/a/WoodenChair_01> | CC0 † | 19,992 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/WoodenChair_01/` (6.7 MB) | 2 | Victorian Gothic chair: period too late; ~20k tris over budget. Reference only. **Over hero-prop budget (≤10k).** |
| Tavern: shelving | Wooden Bookshelf Worn (`wooden_bookshelf_worn`) | <https://polyhaven.com/a/wooden_bookshelf_worn> | CC0 † | 10,106 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/wooden_bookshelf_worn/` (15.5 MB) | 2 | "Layered plywood edges, nail holes": plywood is anachronistic. Over 10k tris. **Over hero-prop budget (≤10k).** |
| Tavern: candles | Wooden Candlestick (`wooden_candlestick`) | <https://polyhaven.com/a/wooden_candlestick> | CC0 † | 3,328 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/wooden_candlestick/` (18.4 MB) | 3 | Victorian turned wooden candlestick with melted candle. Small prop but 3.3k tris. **Over small-prop budget (≤2k).** |
| Tavern: lighting | Wooden Lantern 01 (`wooden_lantern_01`) | <https://polyhaven.com/a/wooden_lantern_01> | CC0 † | 8,321 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_lantern_01/` (70.4 MB) | 4 | Colonial/maritime candle lantern, glass panels. Good for tavern and docks. |
| Tavern: lighting (hanging) | Lantern Chandelier 01 (`lantern_chandelier_01`) | <https://polyhaven.com/a/lantern_chandelier_01> | CC0 † | 5,971 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/lantern_chandelier_01/` (17.4 MB) | 2 | Victorian brass lantern with a single bulb socket: electric. Needs the bulb removed. |
| Tavern: tankards / dishes | Brass Goblets (`brass_goblets`) | <https://polyhaven.com/a/brass_goblets> | CC0 † | 9,600 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/brass_goblets/` (20.7 MB) | 3 | Three engraved brass goblets in one mesh (9.6k): split before use. |
| Tavern: tankards / dishes | Wooden Bowl 02 (`wooden_bowl_02`) | <https://polyhaven.com/a/wooden_bowl_02> | CC0 † | 4,666 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_bowl_02/` (11.5 MB) | 4 | Hand-carved looking bowl, honey patina. |
| Tavern: tankards / dishes | Carved Wooden Plate (`carved_wooden_plate`) | <https://polyhaven.com/a/carved_wooden_plate> | CC0 † | 2,112 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/carved_wooden_plate/` (8.2 MB) | 5 | Carved antique plate, 2.1k tris. Best dish candidate. **Over small-prop budget (≤2k).** |
| Tavern: kitchen / bar top | Wooden Cutting Board (`wooden_cutting_board`) | <https://polyhaven.com/a/wooden_cutting_board> | CC0 † | 3,520 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_cutting_board/` (12.0 MB) | 4 | Plain board, period-neutral. |
| Tavern: jug | Metal Jug (`metal_jug`) | <https://polyhaven.com/a/metal_jug> | CC0 † | 6,040 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/metal_jug/` (8.5 MB) | 2 | Chipped-paint "milk jug" with two handles: farmhouse, borderline. |
| Tavern: hearth base | Stone Fire Pit (`stone_fire_pit`) | <https://polyhaven.com/a/stone_fire_pit> | CC0 † | 3,887 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/stone_fire_pit/` (15.0 MB) | 3 | Rustic hand-stacked stone fire pit. Not a wall hearth; usable as the fire ring inside a built surround. |
| Back room: crates | Wooden Crate 01 (`wooden_crate_01`) | <https://polyhaven.com/a/wooden_crate_01> | CC0 † | 6,576 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_crate_01/` (11.6 MB) | 4 | Rope handles, rivets, latch: colonial/maritime crate. |
| Back room: crates | Wooden Crate 02 (`wooden_crate_02`) | <https://polyhaven.com/a/wooden_crate_02> | CC0 † | 5,176 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_crate_02/` (12.7 MB) | 4 | Dovetail joins, brass corner plates, rope handles. |
| Back room: barrels | Wine Barrel 01 (`wine_barrel_01`) | <https://polyhaven.com/a/wine_barrel_01> | CC0 † | 10,820 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wine_barrel_01/` (6.3 MB) | 4 | Oak staves, metal hoops, bung hole. 10.8k tris, just over the 10k budget. **Over hero-prop budget (≤10k).** |
| Back room / Market: baskets | Wicker Basket 01 (`wicker_basket_01`) | <https://polyhaven.com/a/wicker_basket_01> | CC0 † | 22,276 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wicker_basket_01/` (12.0 MB) | 3 | Wicker 22k tris: over budget by 2x. Bake a lower-poly or retopo. **Over hero-prop budget (≤10k); large or modular set piece.** |
| Back room / Market: baskets | Wicker Basket 02 (`wicker_basket_02`) | <https://polyhaven.com/a/wicker_basket_02> | CC0 † | 17,850 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wicker_basket_02/` (14.5 MB) | 3 | Wicker with lid, 17.9k tris: over budget. **Over hero-prop budget (≤10k); large or modular set piece.** |
| Back room / Market: buckets | Wooden Bucket 01 (`wooden_bucket_01`) | <https://polyhaven.com/a/wooden_bucket_01> | CC0 † | 5,116 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_bucket_01/` (14.3 MB) | 4 | Metal-banded wooden bucket. |
| Back room / Market: buckets | Wooden Bucket 02 (`wooden_bucket_02`) | <https://polyhaven.com/a/wooden_bucket_02> | CC0 † | 7,252 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_bucket_02/` (14.4 MB) | 4 | Metal-banded wooden bucket, variant. |
| Market: produce | Food Apple 01 (`food_apple_01`) | <https://polyhaven.com/a/food_apple_01> | CC0 † | 7,012 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/food_apple_01/` (3.2 MB) | 3 | Single apple, 7k tris: far over a small-prop budget; decimate for scatter. |
| Market: produce | Yellow Onion (`yellow_onion`) | <https://polyhaven.com/a/yellow_onion> | CC0 † | 5,444 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/yellow_onion/` (9.5 MB) | 3 | Onion, 5.4k tris: decimate for scatter. |
| Market: tools / dressing | Wooden Broom (`wooden_broom`) | <https://polyhaven.com/a/wooden_broom> | CC0 † | 14,258 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/wooden_broom/` (23.9 MB) | 3 | Straw broom with rusted metal supports; 14k tris, over budget. **Over hero-prop budget (≤10k).** |
| Market / Barracks: ladder | Wooden Ladder 02 (`wooden_ladder_02`) | <https://polyhaven.com/a/wooden_ladder_02> | CC0 † | 6,126 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_ladder_02/` (12.0 MB) | 2 | Step ladder with hinges and screws: reads modern. |
| Barracks: gate door | Large Castle Door (`large_castle_door`) | <https://polyhaven.com/a/large_castle_door> | CC0 † | 12,640 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/large_castle_door/` (17.6 MB) | 4 | Arched medieval double door, iron straps and rivets. 12.6k tris. **Over hero-prop budget (≤10k).** |
| Barracks: gate arch / walls | Modular Fort 01 (`modular_fort_01`) | <https://polyhaven.com/a/modular_fort_01> | CC0 † | 28,218 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/modular_fort_01/` (171.5 MB) | 3 | Stone blocks, battlements, towers, arched gate (colonial). One 28k-tri set piece, 171 MB at 2K; not on a 2 m grid. **Over hero-prop budget (≤10k); large or modular set piece.** |
| Barracks: training / decor | Kite Shield (`kite_shield`) | <https://polyhaven.com/a/kite_shield> | CC0 † | 10,306 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/kite_shield/` (27.8 MB) | 4 | Kite shield, chipped paint, rusted rim. 10.3k tris. **Over hero-prop budget (≤10k).** |
| Barracks: training / decor | Wooden Axe 02 (`wooden_axe_02`) | <https://polyhaven.com/a/wooden_axe_02> | CC0 † | 2,218 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/wooden_axe_02/` (12.7 MB) | 4 | Rustic axe, 2.2k tris. Closest to the small-prop budget. **Over small-prop budget (≤2k).** |
| Barracks: weapons | Ornate War Hammer (`ornate_war_hammer`) | <https://polyhaven.com/a/ornate_war_hammer> | CC0 † | 5,192 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/ornate_war_hammer/` (11.1 MB) | 4 | Medieval war hammer with brass inlays. |
| Barracks: weapons | Antique Estoc (`antique_estoc`) | <https://polyhaven.com/a/antique_estoc> | CC0 † | 8,246 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/antique_estoc/` (12.6 MB) | 3 | Slender thrusting sword. Historic but late medieval/Renaissance. |
| Barracks: weapons | Ornate Medieval Mace (`ornate_medieval_mace`) | <https://polyhaven.com/a/ornate_medieval_mace> | CC0 † | 14,762 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/ornate_medieval_mace/` (13.5 MB) | 3 | Mace, 14.8k tris: over budget. **Over hero-prop budget (≤10k); large or modular set piece.** |
| Barracks: weapons | Wooden Handle Saber (`wooden_handle_saber`) | <https://polyhaven.com/a/wooden_handle_saber> | CC0 † | 4,031 | 2K (source up to 4K) | `ArtSource/raw/cc0/polyhaven/wooden_handle_saber/` (8.6 MB) | 2 | Pirate-era saber; wrong period for a barracks. |
| Docks (G10.3 stretch): pier | Modular Wooden Pier (`modular_wooden_pier`) | <https://polyhaven.com/a/modular_wooden_pier> | CC0 † | 84,780 | 2K (source up to 8K) | `ArtSource/raw/cc0/polyhaven/modular_wooden_pier/` (91.2 MB) | 3 | Modular pier, mossy pilings, ropes. 84.8k tris and 91 MB at 2K; stretch scope only. **Over hero-prop budget (≤10k); large or modular set piece.** |
| Tavern: whole room kit (owner download, login) | Medieval Tavern Pack by 3DeLucas | <https://assetstore.unity.com/packages/3d/props/furniture/medieval-tavern-pack-112546> | **Standard Unity Asset Store EULA** (not CC0); price shown FREE on 2026-12-03 | unknown | unknown | not downloaded: **owner downloads; needs login** | 2 | 304.2 MB, v1.0 released 2018-04-09 for Unity 2017.3: expect Built-in materials to convert to URP. Style, tri counts and texture sizes not inspected. |

**Asset Store candidates rejected:** *PBR Tavern Pack* (<https://assetstore.unity.com/packages/3d/props/furniture/pbr-tavern-pack-145865>) is EUR 22.99: paid. *FREE Medieval Props Asset Pack* (<https://assetstore.unity.com/packages/3d/props/free-medieval-props-asset-pack-131420>) is deprecated from the store. A search also surfaced paid stall and market packs; not listed. The Asset Store search was shallow (one search, three pages read): a deeper owner browse may find more.

**Poly Haven rejected (not downloaded):** `brass_candleholders`: 41.9k tris; 88 MB at 2K; `Lantern_01`: 33.9k tris; 50 MB at 2K; `Chandelier_01/02/03`: Fabric shades and beads (modern); 21-29k tris; `treasure_chest`: 103k tris; `wooden_barrels_01`: 33k tris; 120 MB at 2K (wine_barrel_01 covers the need); `WoodenTable_03`: "aged industrial" sideboard with mesh door; `hatchet`: Rubberised grip: modern camping tool; `vintage_oil_lamp`: Victorian porcelain oil lamp (19th C); `spinning_wheel_01`: 52k tris; `large_iron_gate`: 38k tris; ornate cast iron; `jug_01`: Glazed milk jug with tulip decal; `wine_bottles_01`: 28.8k tris; 36 MB at 2K; `old_bed_frame / GothicBed_01`: 50k / 18.7k tris; bed props not on the design list; `chess_set`: 77k tris; 128 MB at 2K; `dutch_ship_* / ship_pinnace`: Not checked; docks are stretch scope.

---
## 3. Tileable materials for large surfaces

Poly Haven textures are downloaded as 2K JPG: Diffuse, `nor_gl` (OpenGL normal) and `arm` (AO, roughness, metal packed). Tileability is **unknown** from the Poly Haven API (it has no field for it): check each in Unity. ambientCG ships a tiling preview for every material; creation method is noted (photogrammetry vs procedural).

### 3a. Poly Haven

| Need (room / use) | Asset | Source URL | Licence (verified) | Tris | Texture size | Downloaded to | Fit 1–5 | Notes |
|---|---|---|---|---|---|---|---|---|
| Plank floors (tavern) | Old Wood Floor (`old_wood_floor`) | <https://polyhaven.com/a/old_wood_floor> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/old_wood_floor/` (8.8 MB) | 4 |  |
| Plank floors (tavern) | Old Wooden Floor 01 (`old_wooden_floor_01`) | <https://polyhaven.com/a/old_wooden_floor_01> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/old_wooden_floor_01/` (8.8 MB) | 4 |  |
| Plank floors (tavern) | Old Wooden Floor 02 (`old_wooden_floor_02`) | <https://polyhaven.com/a/old_wooden_floor_02> | CC0 † | n/a | 2K JPG (source up to 16K) | `ArtSource/raw/cc0/polyhaven/old_wooden_floor_02/` (7.8 MB) | 4 | Source 16K |
| Plank floors (tavern) | Worn Planks (`worn_planks`) | <https://polyhaven.com/a/worn_planks> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/worn_planks/` (9.7 MB) | 4 |  |
| Plank floors (tavern) | Wood Floor Worn (`wood_floor_worn`) | <https://polyhaven.com/a/wood_floor_worn> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wood_floor_worn/` (8.4 MB) | 3 |  |
| Plank floors (tavern) | Dark Wooden Planks (`dark_wooden_planks`) | <https://polyhaven.com/a/dark_wooden_planks> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/dark_wooden_planks/` (9.0 MB) | 3 | Name suggests dark planks; not inspected |
| Plank floors / wood walls (back room, barracks) | Wooden Rough Planks (`wooden_rough_planks`) | <https://polyhaven.com/a/wooden_rough_planks> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wooden_rough_planks/` (5.0 MB) | 3 |  |
| Plank floors / wood walls (back room, barracks) | Medieval Wood (`medieval_wood`) | <https://polyhaven.com/a/medieval_wood> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/medieval_wood/` (6.7 MB) | 4 | Tagged medieval in the asset name |
| Dock wood (G10.3) | Weathered Planks (`weathered_planks`) | <https://polyhaven.com/a/weathered_planks> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/weathered_planks/` (7.9 MB) | 4 |  |
| Dock wood (G10.3) | Weathered Brown Planks (`weathered_brown_planks`) | <https://polyhaven.com/a/weathered_brown_planks> | CC0 † | n/a | 2K JPG (source up to 16K) | `ArtSource/raw/cc0/polyhaven/weathered_brown_planks/` (2.8 MB) | 4 | Source 16K |
| Dock wood (G10.3) | Wood Floor Deck (`wood_floor_deck`) | <https://polyhaven.com/a/wood_floor_deck> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wood_floor_deck/` (10.1 MB) | 3 |  |
| Dock wood (G10.3) | Wood Planks Grey (`wood_planks_grey`) | <https://polyhaven.com/a/wood_planks_grey> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/wood_planks_grey/` (2.3 MB) | 3 |  |
| Dock wood (G10.3) | Brown Planks 03 (`brown_planks_03`) | <https://polyhaven.com/a/brown_planks_03> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/brown_planks_03/` (5.4 MB) | 4 | Tags: boat, coastal, old |
| Stone walls (barracks, market) | Medieval Blocks 02 (`medieval_blocks_02`) | <https://polyhaven.com/a/medieval_blocks_02> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/medieval_blocks_02/` (7.6 MB) | 4 |  |
| Stone walls (barracks, market) | Medieval Blocks 03 (`medieval_blocks_03`) | <https://polyhaven.com/a/medieval_blocks_03> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/medieval_blocks_03/` (11.2 MB) | 4 |  |
| Stone walls (barracks, market) | Medieval Blocks 05 (`medieval_blocks_05`) | <https://polyhaven.com/a/medieval_blocks_05> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/medieval_blocks_05/` (7.0 MB) | 4 |  |
| Stone walls (barracks, market) | Medieval Blocks 06 (`medieval_blocks_06`) | <https://polyhaven.com/a/medieval_blocks_06> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/medieval_blocks_06/` (6.7 MB) | 4 |  |
| Stone walls (barracks, market) | Medieval Wall 01 (`medieval_wall_01`) | <https://polyhaven.com/a/medieval_wall_01> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/medieval_wall_01/` (5.5 MB) | 4 |  |
| Stone walls (barracks, market) | Medieval Wall 02 (`medieval_wall_02`) | <https://polyhaven.com/a/medieval_wall_02> | CC0 † | n/a | 2K JPG (source up to 16K) | `ArtSource/raw/cc0/polyhaven/medieval_wall_02/` (10.6 MB) | 4 | Source 16K |
| Stone walls (barracks, market) | Castle Brick 07 (`castle_brick_07`) | <https://polyhaven.com/a/castle_brick_07> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/castle_brick_07/` (7.4 MB) | 4 |  |
| Stone walls (barracks, market) | Castle Wall Slates (`castle_wall_slates`) | <https://polyhaven.com/a/castle_wall_slates> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/castle_wall_slates/` (7.6 MB) | 4 |  |
| Stone walls (barracks, market) | Rustic Stone Wall (`rustic_stone_wall`) | <https://polyhaven.com/a/rustic_stone_wall> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/rustic_stone_wall/` (11.4 MB) | 3 |  |
| Stone walls (barracks, market) | Old Stone Wall (`old_stone_wall`) | <https://polyhaven.com/a/old_stone_wall> | CC0 † | n/a | 2K JPG (source up to 16K) | `ArtSource/raw/cc0/polyhaven/old_stone_wall/` (9.9 MB) | 3 | Source 16K |
| Stone walls (barracks, market) | Castle Brick 01 (`castle_brick_01`) | <https://polyhaven.com/a/castle_brick_01> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/castle_brick_01/` (7.5 MB) | 3 | Tags: moss, sewer, damp: wet and dark |
| Plaster walls (tavern, market) | White Plaster Rough 01 (`white_plaster_rough_01`) | <https://polyhaven.com/a/white_plaster_rough_01> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/white_plaster_rough_01/` (5.6 MB) | 4 |  |
| Plaster walls (tavern, market) | Rough Plaster Brick (`rough_plaster_brick`) | <https://polyhaven.com/a/rough_plaster_brick> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/rough_plaster_brick/` (6.9 MB) | 4 |  |
| Plaster walls (tavern, market) | Plastered Wall 02 (`plastered_wall_02`) | <https://polyhaven.com/a/plastered_wall_02> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/plastered_wall_02/` (7.8 MB) | 3 |  |
| Plaster walls (tavern, market) | Worn Cracked Plaster (`worn_cracked_plaster`) | <https://polyhaven.com/a/worn_cracked_plaster> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/worn_cracked_plaster/` (9.5 MB) | 3 |  |
| Plaster walls (tavern, market) | Patterned Clay Plaster (`patterned_clay_plaster`) | <https://polyhaven.com/a/patterned_clay_plaster> | CC0 † | n/a | 2K JPG (source up to 16K) | `ArtSource/raw/cc0/polyhaven/patterned_clay_plaster/` (8.1 MB) | 3 | Source 16K; patterned |
| Roofs (market, tavern) | Roof Slates 02 (`roof_slates_02`) | <https://polyhaven.com/a/roof_slates_02> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/roof_slates_02/` (5.5 MB) | 4 |  |
| Roofs (market, tavern) | Red Slate Roof Tiles 01 (`red_slate_roof_tiles_01`) | <https://polyhaven.com/a/red_slate_roof_tiles_01> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/red_slate_roof_tiles_01/` (4.3 MB) | 4 |  |
| Roofs (market, tavern) | Clay Roof Tiles (`clay_roof_tiles`) | <https://polyhaven.com/a/clay_roof_tiles> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/clay_roof_tiles/` (9.4 MB) | 3 |  |
| Roofs (market, tavern) | Thatch Roof Angled (`thatch_roof_angled`) | <https://polyhaven.com/a/thatch_roof_angled> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/thatch_roof_angled/` (11.5 MB) | 4 | Thatch |
| Roofs (market, tavern) | Reed Roof 03 (`reed_roof_03`) | <https://polyhaven.com/a/reed_roof_03> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/reed_roof_03/` (8.4 MB) | 3 | Reed |
| Roofs (market, tavern) | Roof Planks (`roof_planks`) | <https://polyhaven.com/a/roof_planks> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/roof_planks/` (5.8 MB) | 3 | Wood plank roofing |
| Roofs (market, tavern) | Grey Roof Tiles (`grey_roof_tiles`) | <https://polyhaven.com/a/grey_roof_tiles> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/grey_roof_tiles/` (4.1 MB) | 3 |  |
| Cobbles (market square) | Cobblestone Floor 001 (`cobblestone_floor_001`) | <https://polyhaven.com/a/cobblestone_floor_001> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/cobblestone_floor_001/` (6.8 MB) | 4 | Tags include medieval, mud |
| Cobbles (market square) | Cobblestone Floor 05 (`cobblestone_floor_05`) | <https://polyhaven.com/a/cobblestone_floor_05> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/cobblestone_floor_05/` (3.5 MB) | 3 |  |
| Cobbles (market square) | Cobblestone Large 01 (`cobblestone_large_01`) | <https://polyhaven.com/a/cobblestone_large_01> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/cobblestone_large_01/` (7.8 MB) | 4 |  |
| Cobbles (market square) | Mossy Cobblestone (`mossy_cobblestone`) | <https://polyhaven.com/a/mossy_cobblestone> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/mossy_cobblestone/` (11.9 MB) | 3 |  |
| Cobbles (market square) | Patterned Cobblestone (`patterned_cobblestone`) | <https://polyhaven.com/a/patterned_cobblestone> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/patterned_cobblestone/` (11.4 MB) | 3 |  |
| Cobbles (market square) | Square Cobblestone (`square_cobblestone`) | <https://polyhaven.com/a/square_cobblestone> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/square_cobblestone/` (12.0 MB) | 3 |  |
| Gravel / dirt (barracks yard, market edges) | Gravel Floor 02 (`gravel_floor_02`) | <https://polyhaven.com/a/gravel_floor_02> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/gravel_floor_02/` (14.8 MB) | 3 |  |
| Gravel / dirt (barracks yard, market edges) | Rocky Trail (`rocky_trail`) | <https://polyhaven.com/a/rocky_trail> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/rocky_trail/` (13.7 MB) | 3 |  |
| Gravel / dirt (barracks yard, market edges) | Brown Mud Dry (`brown_mud_dry`) | <https://polyhaven.com/a/brown_mud_dry> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/brown_mud_dry/` (9.6 MB) | 3 |  |
| Gravel / dirt (barracks yard, market edges) | Raked Dirt (`raked_dirt`) | <https://polyhaven.com/a/raked_dirt> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/raked_dirt/` (11.9 MB) | 3 |  |
| Gravel / dirt (barracks yard, market edges) | Dirt Floor (`dirt_floor`) | <https://polyhaven.com/a/dirt_floor> | CC0 † | n/a | 2K JPG (source up to 8K) | `ArtSource/raw/cc0/polyhaven/dirt_floor/` (11.6 MB) | 3 |  |
| Gravel / dirt (barracks yard, market edges) | Gravel Road (`gravel_road`) | <https://polyhaven.com/a/gravel_road> | CC0 † | n/a | 2K JPG (source up to 16K) | `ArtSource/raw/cc0/polyhaven/gravel_road/` (7.7 MB) | 3 | Source 16K |
| Awnings / sacks (market) | Hessian 230 (`hessian_230`) | <https://polyhaven.com/a/hessian_230> | CC0 † | n/a | 2K JPG (source up to 7K) | `ArtSource/raw/cc0/polyhaven/hessian_230/` (12.3 MB) | 3 | Coarse cloth for awnings and sacks |

### 3b. ambientCG

| Need (room / use) | Asset | Source URL | Licence (verified) | Tris | Texture size | Downloaded to | Fit 1–5 | Notes |
|---|---|---|---|---|---|---|---|---|
| Plank floors (tavern) | Planks039 | <https://ambientcg.com/view?id=Planks039> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Planks039/` (11.0 MB) | 4 | Tags: medieval, old, rough. Creation: photogrammetry. Physical size 150x75 cm. |
| Plank floors (tavern) | Planks040 | <https://ambientcg.com/view?id=Planks040> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Planks040/` (25.8 MB) | 3 | Boards with bolts and screws; 27 MB zip. Creation: photogrammetry. Physical size 120x120 cm. |
| Plank floors (tavern) | Planks009 | <https://ambientcg.com/view?id=Planks009> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Planks009/` (21.2 MB) | 3 | Tags: vintage, clean. Creation: photogrammetry. |
| Plank floors (tavern) | Wood080 | <https://ambientcg.com/view?id=Wood080> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Wood080/` (25.1 MB) | 3 | Creation: photogrammetry. |
| Plank floors (tavern) | Planks037A | <https://ambientcg.com/view?id=Planks037A> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Planks037A/` (19.5 MB) | 2 | Procedural. Creation: procedural. |
| Plank floors (tavern) | WoodFloor065B | <https://ambientcg.com/view?id=WoodFloor065B> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/WoodFloor065B/` (25.8 MB) | 2 | Procedural; tags: classic, damaged, dirty (parquet family). Creation: procedural. |
| Stone / brick walls (barracks) | Bricks089 | <https://ambientcg.com/view?id=Bricks089> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Bricks089/` (15.3 MB) | 4 | Tags: medieval, stone, random. Creation: photogrammetry. Physical size 220x110 cm. |
| Stone / brick walls (barracks) | Bricks094 | <https://ambientcg.com/view?id=Bricks094> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Bricks094/` (14.7 MB) | 3 | Creation: photogrammetry. Physical size 180x90 cm. |
| Stone / brick walls (barracks) | Bricks096 | <https://ambientcg.com/view?id=Bricks096> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Bricks096/` (13.1 MB) | 4 | Tags: medieval, dark grey stone. Creation: photogrammetry. |
| Stone / brick walls (barracks) | Bricks099 | <https://ambientcg.com/view?id=Bricks099> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Bricks099/` (27.3 MB) | 4 | Tags: medieval, sandstone. Creation: photogrammetry. |
| Stone / brick walls (barracks) | Bricks100 | <https://ambientcg.com/view?id=Bricks100> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Bricks100/` (13.3 MB) | 4 | Tags: medieval, beige stone. Creation: photogrammetry. |
| Plaster walls (tavern, market) | Plaster007 | <https://ambientcg.com/view?id=Plaster007> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Plaster007/` (26.7 MB) | 3 | Broken old white plaster. Creation: photogrammetry. |
| Plaster walls (tavern, market) | PaintedPlaster017 | <https://ambientcg.com/view?id=PaintedPlaster017> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PaintedPlaster017/` (13.8 MB) | 3 | Creation: photogrammetry. |
| Plaster walls (tavern, market) | PaintedPlaster016 | <https://ambientcg.com/view?id=PaintedPlaster016> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PaintedPlaster016/` (30.9 MB) | 2 | Procedural; broken plaster over bricks. Creation: procedural. |
| Roofs (market, tavern) | RoofingTiles001 | <https://ambientcg.com/view?id=RoofingTiles001> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/RoofingTiles001/` (23.4 MB) | 3 | Procedural; slate/stone tiles. Creation: procedural. |
| Roofs (market, tavern) | RoofingTiles014B | <https://ambientcg.com/view?id=RoofingTiles014B> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/RoofingTiles014B/` (19.4 MB) | 3 | Procedural; old dirty clay. Creation: procedural. Physical size 290x290 cm. |
| Roofs (market, tavern) | RoofingTiles013A | <https://ambientcg.com/view?id=RoofingTiles013A> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/RoofingTiles013A/` (10.8 MB) | 2 | Procedural; clean clay. Creation: procedural. Physical size 290x290 cm. |
| Roofs (market, tavern) | ThatchedRoof001A | <https://ambientcg.com/view?id=ThatchedRoof001A> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/ThatchedRoof001A/` (31.4 MB) | 3 | Procedural thatch, tagged medieval. Creation: procedural. |
| Cobbles (market square) | PavingStones153 | <https://ambientcg.com/view?id=PavingStones153> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PavingStones153/` (12.9 MB) | 4 | Tags: medieval, small stones. Creation: photogrammetry. |
| Cobbles (market square) | PavingStones141 | <https://ambientcg.com/view?id=PavingStones141> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PavingStones141/` (31.0 MB) | 4 | Tags: cobblestone, old. Creation: photogrammetry. |
| Cobbles (market square) | PavingStones138 | <https://ambientcg.com/view?id=PavingStones138> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PavingStones138/` (14.1 MB) | 3 | Tags: medieval, moss, clean. Creation: photogrammetry. Physical size 125x250 cm. |
| Cobbles (market square) | PavingStones142 | <https://ambientcg.com/view?id=PavingStones142> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PavingStones142/` (27.8 MB) | 4 | Tags: medieval, dark, city. Creation: photogrammetry. |
| Cobbles (market square) | PavingStones046 | <https://ambientcg.com/view?id=PavingStones046> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PavingStones046/` (27.7 MB) | 4 | Tags: cobble, medieval. Creation: photogrammetry. |
| Cobbles (market square) | PavingStones070 | <https://ambientcg.com/view?id=PavingStones070> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PavingStones070/` (30.1 MB) | 3 | Creation: photogrammetry. Physical size 115x115 cm. |
| Cobbles (market square) | PavingStones150 | <https://ambientcg.com/view?id=PavingStones150> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/PavingStones150/` (15.0 MB) | 3 | Tags: historic, arches pattern. Creation: photogrammetry. Physical size 90x90 cm. |
| Gravel / dirt (barracks yard) | Ground081 | <https://ambientcg.com/view?id=Ground081> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Ground081/` (17.1 MB) | 3 | Creation: photogrammetry. |
| Gravel / dirt (barracks yard) | Ground110 | <https://ambientcg.com/view?id=Ground110> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Ground110/` (33.8 MB) | 3 | Creation: photogrammetry. Physical size 210x210 cm. |
| Gravel / dirt (barracks yard) | Ground069 | <https://ambientcg.com/view?id=Ground069> | CC0 1.0 ‡ | n/a | 2K JPG | `ArtSource/raw/cc0/ambientcg/Ground069/` (31.8 MB) | 3 | Creation: photogrammetry. |

**Gaps in materials:** no market-awning cloth beyond `hessian_230`; ambientCG has no non-procedural roof or thatch (its thatch is procedural); the dock wood rows are all Poly Haven.

---
## 4. HDRIs for sky and ambient light

All CC0 † (checked per asset page). 2K `.hdr` downloaded (4 to 7 MB each). Interiors are lit by the hearth and lanterns; their HDRI supplies only window fill. For outdoor scenes the *puresky* variants hold no buildings, so nothing modern is in frame. Design phase 8 asks for a low warm sun (15 to 25 deg) in the market and a colder, later light in the barracks.

| Need (room / use) | Asset | Source URL | Licence (verified) | Tris | Texture size | Downloaded to | Fit 1–5 | Notes |
|---|---|---|---|---|---|---|---|---|
| Tavern interior, day (window light) | old_room | <https://polyhaven.com/a/old_room> | CC0 † | n/a | 2K HDR (source 16K) | `ArtSource/raw/cc0/polyhaven/old_room/` (6.3 MB) | 3 | Old urban room, arched windows, fireplaces, soft morning light. Interior of an old house; period not stated. |
| Tavern interior, night | warm_bar | <https://polyhaven.com/a/warm_bar> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/warm_bar/` (5.8 MB) | 3 | Cozy pub, warm amber lighting, timber vault (thumbnail checked). Modern fixtures visible. |
| Tavern back room (hard lantern key; HDRI is fill only) | hayloft | <https://polyhaven.com/a/hayloft> | CC0 † | n/a | 2K HDR (source 16K) | `ArtSource/raw/cc0/polyhaven/hayloft/` (7.0 MB) | 2 | Slatted barn wall, midday shafts. Not eyeballed. |
| Market square, morning | qwantani_mid_morning_puresky | <https://polyhaven.com/a/qwantani_mid_morning_puresky> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/qwantani_mid_morning_puresky/` (4.4 MB) | 4 | Pure sky: no buildings, so nothing modern in frame. |
| Market square, midday | qwantani_noon_puresky | <https://polyhaven.com/a/qwantani_noon_puresky> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/qwantani_noon_puresky/` (4.2 MB) | 4 | Pure sky. |
| Market square, late afternoon (design: sun 15-25 deg, warm) | qwantani_late_afternoon_puresky | <https://polyhaven.com/a/qwantani_late_afternoon_puresky> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/qwantani_late_afternoon_puresky/` (4.4 MB) | 4 | Pure sky, low sun, warm horizon. |
| Market square, dusk | qwantani_dusk_2_puresky | <https://polyhaven.com/a/qwantani_dusk_2_puresky> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/qwantani_dusk_2_puresky/` (4.6 MB) | 4 | Pure sky, soft sunset. |
| Market square / barracks, night | qwantani_night_puresky | <https://polyhaven.com/a/qwantani_night_puresky> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/qwantani_night_puresky/` (5.5 MB) | 4 | Pure sky with Milky Way, cool. |
| Barracks courtyard (colder, later than market): overcast | kloofendal_overcast_puresky | <https://polyhaven.com/a/kloofendal_overcast_puresky> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/kloofendal_overcast_puresky/` (4.3 MB) | 4 | Pure sky, cool diffuse light. Gives the colder feel the design asks for. |
| Barracks courtyard: misty morning | kloofendal_misty_morning_puresky | <https://polyhaven.com/a/kloofendal_misty_morning_puresky> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/kloofendal_misty_morning_puresky/` (3.0 MB) | 3 | Pure sky, misty, cool. |
| Barracks courtyard: stone reflections | monkstown_castle | <https://polyhaven.com/a/monkstown_castle> | CC0 † | n/a | 2K HDR (source 20K) | `ArtSource/raw/cc0/polyhaven/monkstown_castle/` (7.2 MB) | 3 | Real castle arches and tunnel, partly cloudy (thumbnail checked). Use for reflections, not as the visible sky. |
| Market square: cobbled street reflections | stone_alley_02 | <https://polyhaven.com/a/stone_alley_02> | CC0 † | n/a | 2K HDR (source 19K) | `ArtSource/raw/cc0/polyhaven/stone_alley_02/` (7.0 MB) | 2 | European cobbled alley with brick walls; modern content not checked. |
| Market square, night: lamp-lit street | cobblestone_street_night | <https://polyhaven.com/a/cobblestone_street_night> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/cobblestone_street_night/` (7.1 MB) | 2 | Description mentions a car: modern content in frame. Reflections only. |
| Docks (G10.3), sunset | small_harbour_sunset | <https://polyhaven.com/a/small_harbour_sunset> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/small_harbour_sunset/` (6.1 MB) | 3 | Lake harbour, low sun. Modern content not checked. |
| Docks (G10.3), morning | small_harbour_morning | <https://polyhaven.com/a/small_harbour_morning> | CC0 † | n/a | 2K HDR (source 24K) | `ArtSource/raw/cc0/polyhaven/small_harbour_morning/` (6.1 MB) | 3 | Dock and boats, high contrast. Modern content not checked. |

**Gap:** no candidate for a tavern back room with a hard lantern key; use a dark ambient plus a placed light instead.

---
## 5. Character add-ons for MPFB2 (MakeHuman community assets)

Source: the official pack listing on static.makehumancommunity.org (each pack page lists asset, author and licence). **Verification caveat:** the per-asset pages those packs link to (`makehumancommunity.org/node/N`) return 404 today, so each licence below is read from the official pack page, not from a page of the asset itself. Packs are zip downloads from files.makehumancommunity.org (owner action; none downloaded). Triangle counts and texture sizes are not listed anywhere I could read: "unknown".

**CC-BY attribution:** the packs say "CC-BY" with no version number (version unknown). Credit as: *"<asset name>" by <author>, CC BY, MakeHuman Community asset library.* CC0 assets need no credit. `hair01` is described by its pack page as "mostly low-poly and stylized" (scored low against the realism rule); `hair02` as "mostly high-poly".

| Need (room / use) | Asset | Source URL | Licence (verified) | Tris | Texture size | Downloaded to | Fit 1–5 | Notes |
|---|---|---|---|---|---|---|---|---|
| Mira: dress | `toigo_bodice_dress_with_lace_ruffle_skirt` (clothes, by MargaretToigo) | <https://static.makehumancommunity.org/assets/assetpacks/dress01.html> (pack `dress01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `dress01`) | 3 | Bodice and full skirt. |
| Mira: dress | `punkduck_medieval_dress` (clothes, by punkduck) | <https://static.makehumancommunity.org/assets/assetpacks/dress03.html> (pack `dress03`) | CC-BY (version not stated); credit: "punkduck_medieval_dress" by punkduck; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `dress03`) | 3 | Named medieval dress; not inspected. |
| Mira: apron | `elvs_ladies_apron` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/dress02.html> (pack `dress02`) | CC-BY (version not stated); credit: "elvs_ladies_apron" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `dress02`) | 4 | Apron over the dress for an innkeeper. |
| Mira / women: blouse | `elvs_ruffle_sleeve_peasant_blouse_1` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/shirts03.html> (pack `shirts03`) | CC-BY (version not stated); credit: "elvs_ruffle_sleeve_peasant_blouse_1" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shirts03`) | 3 |  |
| Mira / women: blouse | `punkduck_lace_up_blouse` (clothes, by punkduck) | <https://static.makehumancommunity.org/assets/assetpacks/shirts02.html> (pack `shirts02`) | CC-BY (version not stated); credit: "punkduck_lace_up_blouse" by punkduck; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shirts02`) | 3 |  |
| Women: bodice | `toigo_bodice-style_top` (clothes, by MargaretToigo) | <https://static.makehumancommunity.org/assets/assetpacks/shirts01.html> (pack `shirts01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shirts01`) | 3 |  |
| Men / Sorn / Aldric: tunic | `drednicolson_asymmetric_tunic_and_sash` (clothes, by DredNicolson) | <https://static.makehumancommunity.org/assets/assetpacks/shirts03.html> (pack `shirts03`) | CC-BY (version not stated); credit: "drednicolson_asymmetric_tunic_and_sash" by DredNicolson; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shirts03`) | 3 | Tunic with sash. |
| Men / docks: knit | `toigo_fisherman_sweater` (clothes, by MargaretToigo) | <https://static.makehumancommunity.org/assets/assetpacks/shirts01.html> (pack `shirts01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shirts01`) | 3 | Knitted sweater; fits dockhands (G10.3). |
| Men: trousers | `toigo_wool_pants` (clothes, by MargaretToigo) | <https://static.makehumancommunity.org/assets/assetpacks/pants01.html> (pack `pants01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `pants01`) | 3 |  |
| Men: trousers | `elvs_male_trouser` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/pants02.html> (pack `pants02`) | CC-BY (version not stated); credit: "elvs_male_trouser" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `pants02`) | 3 |  |
| Sorn / guards: helmet | `javherre_casco_caballero_templario_templar_knight_helmet` (clothes, by javherre) | <https://static.makehumancommunity.org/assets/assetpacks/hats02.html> (pack `hats02`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hats02`) | 4 | Templar knight helmet. |
| Sorn / guards: helmet | `culturalibre_warrior_helmet` (clothes, by culturalibre) | <https://static.makehumancommunity.org/assets/assetpacks/hats02.html> (pack `hats02`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hats02`) | 3 | Fantasy styling likely: not inspected. |
| Guards: helmet | `maciekg_leather_helmet` (clothes, by MaciekG) | <https://static.makehumancommunity.org/assets/assetpacks/hats04.html> (pack `hats04`) | CC-BY (version not stated); credit: "maciekg_leather_helmet" by MaciekG; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hats04`) | 3 |  |
| Aldric: cap | `elvs_male_flat_cap1` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/hats03.html> (pack `hats03`) | CC-BY (version not stated); credit: "elvs_male_flat_cap1" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hats03`) | 3 |  |
| Mira / maids: bonnet | `elvs_dirty_lil_maid_bonnet` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/hats03.html> (pack `hats03`) | CC-BY (version not stated); credit: "elvs_dirty_lil_maid_bonnet" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hats03`) | 3 |  |
| Docks: hat | `mindfront_fishing_hat_01` (clothes, by Mindfront) | <https://static.makehumancommunity.org/assets/assetpacks/hats03.html> (pack `hats03`) | CC-BY (version not stated); credit: "mindfront_fishing_hat_01" by Mindfront; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hats03`) | 2 | G10.3 only. |
| Boots | `punkduck_medieval_boots` (clothes, by punkduck) | <https://static.makehumancommunity.org/assets/assetpacks/shoes03.html> (pack `shoes03`) | CC-BY (version not stated); credit: "punkduck_medieval_boots" by punkduck; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shoes03`) | 4 | Named medieval boots. |
| Boots (men) | `culturalibre_male_boots` (clothes, by culturalibre) | <https://static.makehumancommunity.org/assets/assetpacks/shoes01.html> (pack `shoes01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shoes01`) | 3 |  |
| Boots (women) | `culturalibre_heroine_boots_1` (clothes, by culturalibre) | <https://static.makehumancommunity.org/assets/assetpacks/shoes01.html> (pack `shoes01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shoes01`) | 3 | Four heroine and five hero variants in the pack, same author. |
| Boots (men) | `toigo_ankle_boots_male` (clothes, by MargaretToigo) | <https://static.makehumancommunity.org/assets/assetpacks/shoes01.html> (pack `shoes01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `shoes01`) | 3 |  |
| Gloves | `culturalibre_hero-heroine_gloves_1` (clothes, by culturalibre) | <https://static.makehumancommunity.org/assets/assetpacks/gloves01.html> (pack `gloves01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `gloves01`) | 3 | Five variants; plus toigo_gloves_short/medium/long. |
| Sorn: weapon | `joepal_crude_sword` (clothes, by Joel Palmius) | <https://static.makehumancommunity.org/assets/assetpacks/equipment01.html> (pack `equipment01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `equipment01`) | 3 | "Crude" sword: rough style. |
| Sorn / guards: weapon | `o4saken_dagger` (clothes, by o4saken) | <https://static.makehumancommunity.org/assets/assetpacks/equipment01.html> (pack `equipment01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `equipment01`) | 3 |  |
| Bren the smith: tool (G10.3) | `culturalibre_war_hammer` (clothes, by culturalibre) | <https://static.makehumancommunity.org/assets/assetpacks/equipment01.html> (pack `equipment01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `equipment01`) | 2 | A war hammer, not a smith's hammer. |
| Aldric: purse | `elvs_sling_purse1` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/equipment03.html> (pack `equipment03`) | CC-BY (version not stated); credit: "elvs_sling_purse1" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `equipment03`) | 3 | Merchant purse. |
| Women: hair | `elvs_braid_bun` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/hair02.html> (pack `hair02`) | CC-BY (version not stated); credit: "elvs_braid_bun" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hair02`) | 3 | High-poly pack hair02. |
| Women: hair | `elvs_braided_rows` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/hair02.html> (pack `hair02`) | CC-BY (version not stated); credit: "elvs_braided_rows" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hair02`) | 3 | High-poly pack hair02. |
| Women: hair | `elvs_french_braid_variation` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/hair01.html> (pack `hair01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hair01`) | 2 | hair01: stylized low-poly pack. |
| Women: hair | `elvs_reverse_french_braid_bun` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/hair01.html> (pack `hair01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hair01`) | 2 | hair01: stylized low-poly pack. |
| Men: hair | `elvs_maxwell_hair` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/hair02.html> (pack `hair02`) | CC-BY (version not stated); credit: "elvs_maxwell_hair" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hair02`) | 3 | hair02; style known only by name. |
| Men: hair | `elvs_grump_hair` (clothes, by Elvaerwyn) | <https://static.makehumancommunity.org/assets/assetpacks/hair02.html> (pack `hair02`) | CC-BY (version not stated); credit: "elvs_grump_hair" by Elvaerwyn; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hair02`) | 3 | hair02; style known only by name. |
| Men: hair | `o4saken_long01` (clothes, by punkduck) | <https://static.makehumancommunity.org/assets/assetpacks/hair01.html> (pack `hair01`) | CC0; read from the official pack page, per-asset page is 404 | unknown | unknown | not downloaded (owner: pack `hair01`) | 2 | hair01: stylized low-poly pack. |

**Gaps:** no hooded cloak or hood (Lira is "hood up"), no old-man hair for Henryk by name, no smith's apron, no tabard or surcoat, no banners. D-006 sends these to Hunyuan meshes weighted to the MPFB body. Not recommended: `wdg_mycenaean_tunic` (Bronze Age Greek), `maciekg_horned_helmet` (horned helmets are a Viking myth), `grinsegold_corinthian_helmet` (ancient Greek).

---
## 6. CC0 audio (design phase 9; lower priority)

Not downloaded: downloads were allowed only from Poly Haven and ambientCG. Licences read from each OpenGameArt asset page ("CC0") and the Kenney pages ("CC0 License"). **Loopability, duration and sample rate are unknown** for every ambience row: I could not open the files. Freesound was not used (downloads need a login).

| Need (room / use) | Asset | Source URL | Licence (verified) | Tris | Texture size | Downloaded to | Fit 1–5 | Notes |
|---|---|---|---|---|---|---|---|---|
| Tavern: hearth crackle (loop) | Fireplace Sound loop | <https://opengameart.org/content/fireplace-sound-loop> | CC0 | n/a | n/a | not downloaded | 3 | Single `fire.wav`; titled "loop", loop point unverified. |
| Tavern: low murmur | none found | <https://opengameart.org/art-search-advanced?keys=crowd&field_art_type_tid%5B%5D=13&field_art_licenses_tid%5B%5D=4> | n/a | n/a | n/a | not downloaded | 1 | No CC0 crowd-murmur loop found. "Crowded Pub" on OGA is **music**, not ambience. |
| Market: crowd bustle | Crowd Shouting/Speaking Ambience | <https://opengameart.org/content/crowd-shoutingspeaking-ambience> | CC0 | n/a | n/a | not downloaded | 3 | One `.ogg`. "Shouting" may be too loud for a bustle bed: unknown. |
| Market / barracks: wind | Mild Wind Background Noise | <https://opengameart.org/content/mild-wind-background-noise> | CC0 | n/a | n/a | not downloaded | 3 | One `.wav`. |
| Market / barracks: outdoor wind | Park ambiences | <https://opengameart.org/content/park-ambiences> | CC0 | n/a | n/a | not downloaded | 2 | Birds, river, wind `.wav`s; a park, not a town. |
| Tavern: wood creak, barracks: metal | 100 CC0 metal and wood SFX | <https://opengameart.org/content/100-cc0-metal-and-wood-sfx> | CC0 | n/a | n/a | not downloaded | 3 | Zip of one-shots; a creak loop would be built from them. |
| Barracks: metal clank | Hammer on Anvil | <https://opengameart.org/content/hammer-on-anvil> | CC0 | n/a | n/a | not downloaded | 3 | One `.ogg`. |
| Barracks: metal clank / drills | 20 Sword Sound Effects (Attacks and Clashes) | <https://opengameart.org/content/20-sword-sound-effects-attacks-and-clashes> | CC0 | n/a | n/a | not downloaded | 3 | Two zips. No "distant drill" loop exists: build from one-shots. |
| Market: cart sounds | none found | n/a | n/a | n/a | n/a | not downloaded | 1 | No CC0 cart or wheel sound found. |
| UI: quest accept chime | Bell dings/chimes | <https://opengameart.org/content/bell-dingschimes> | CC0 | n/a | n/a | not downloaded | 3 | Four `.wav` dings. |
| UI: quest chime / trust ping / faction tone | Kenney Interface Sounds (100 files) | <https://kenney.nl/assets/interface-sounds> | CC0 License (Kenney page) | n/a | n/a | not downloaded | 4 | 100 OGG files per OGA/search listing; one pack could cover three UI sounds. I did not open the file list on Kenney's page. |
| UI: journal open/close rustle | 10 Book Page Flips | <https://opengameart.org/content/10-book-page-flips> | CC0 | n/a | n/a | not downloaded | 4 | Zip of page flips. |
| UI: journal open/close rustle | Opening and Closing a Map Sounds | <https://opengameart.org/content/opening-and-closing-a-map-sounds> | CC0 | n/a | n/a | not downloaded | 3 | Open and close `.wav`: matches the open/close pair. |
| UI: trust ping | Chimey UI Sounds | <https://opengameart.org/content/chimey-ui-sounds> | CC0 | n/a | n/a | not downloaded | 3 | `.7z` archive. |
| UI: faction confirm (weighted tone) | Menu Choice | <https://opengameart.org/content/menu-choice> | CC0 | n/a | n/a | not downloaded | 2 | One `.mp3`. |

**Rejected:** *Completion sound* (<https://opengameart.org/content/completion-sound>) is **OGA-BY 3.0**, not CC0. Medieval music tracks on OGA are music, not the ambience loops G9.2 asks for.

---
## Recommendations

**Top pick per need**

| Need | Top pick | Why |
|---|---|---|
| Idle, walk, talk, sit, carry-walk | UAL1 Standard + UAL2 Standard | Covered; owner downloads both (actions 1, 2) |
| Tavern plank floor | Poly Haven `old_wood_floor` (alt `old_wooden_floor_01`, ambientCG `Planks039`) | Old worn planks |
| Stone walls | Poly Haven `medieval_blocks_02` or `medieval_wall_01`; ambientCG `Bricks089` | Medieval stone blocks |
| Plaster | Poly Haven `white_plaster_rough_01` | Rough white plaster |
| Roofs | Poly Haven `roof_slates_02`, `thatch_roof_angled` | Slate and thatch |
| Market cobbles | Poly Haven `cobblestone_floor_001` or `cobblestone_large_01`; ambientCG `PavingStones153` | Tagged medieval |
| Barracks yard | Poly Haven `gravel_floor_02` | Gravel |
| Dock wood (G10.3) | Poly Haven `weathered_planks`, `brown_planks_03` | Coastal weathered planks |
| Market and barracks sky | Poly Haven `qwantani_late_afternoon_puresky` (market), `kloofendal_overcast_puresky` (barracks), `qwantani_night_puresky` | Pure skies matching the design's light |
| Tavern interior HDRI | `old_room` (day), `warm_bar` (night) | Closest interiors |
| Tableware | `carved_wooden_plate`, `wooden_bowl_02` | Best budget and period fit |
| Crates, barrels, buckets | `wooden_crate_01/02`, `wine_barrel_01`, `wooden_bucket_01/02` | Period fit; barrel slightly over budget |
| Lanterns | `wooden_lantern_01` | Candle lantern |
| Barracks gate and arms | `large_castle_door`, `kite_shield`, `ornate_war_hammer`, `wooden_axe_02` | Period fit |
| Armour and clothing for MPFB | Templar helmet (CC0), `elvs_ladies_apron` (CC-BY), `punkduck_medieval_boots` (CC-BY) | Named medieval; see section 5 caveats |
| Audio | Kenney Interface Sounds (UI), OGA Fireplace loop, Mild Wind, Crowd Ambience | Only CC0 ambience found |

**Needs no free source covers** (go to the Blender modular kit or generation, per the A5.2 order):
- **Animation:** wipe counter, hammer, pour or serve, sweep, think pose, hand gestures. Even the paid Source pack lacks them: use GVHMR or HY-Motion (D-009).
- **Tavern:** bar counter, wall hearth with chimney, ceiling beams, signage. Blender modular kit for beams and bar; Hy3D 3.6 for the hearth hero piece.
- **Market:** stalls, awnings, notice board, hand cart, stocked produce crates, banners. Poly Haven has none: kit plus Hy3D.
- **Barracks:** weapon racks, training dummies, banners, a gate arch on the 2 m grid (`modular_fort_01` is one monolithic piece).
- **Building shells:** no free modular medieval building kit found on Poly Haven; the Asset Store search was shallow.
- **Characters:** hooded cloak, tabard, old-man hair, smith apron: D-006 route (Hunyuan clothing weighted to the MPFB body).
- **Audio:** tavern murmur loop, distant drill loop, cart sounds.

**Licences not verified at the asset's own page:** the MakeHuman assets (section 5), read from the official pack page because the per-asset pages are 404; UAL2, where CC0 is stated in the description and on quaternius.com but the itch.io page lacks the licence metadata line. No row is marked UNVERIFIED, and none was dropped for licence reasons.
