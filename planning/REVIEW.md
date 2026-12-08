# Morning review

The overnight loop (D-017) cannot judge art or feel. Each task with a visual result renders stills into
`docs/review/<id>/` and adds one line below. In the morning, open each folder, then either tick the line or write
what to redo next to it (`→ redo: <what>`); a redo becomes a small task in `planning/ROADMAP.md`.

Format: `- [ ] <id>: <what to look at> → docs/review/<id>/`

## Open
- [ ] G7.2a: lira_fence through the production NpcBody/NpcAnimator, idle/walk/talk/think strips plus look_at. Every state now plays a UAL clip and the soles stand on the floor; the walk strip is five moments of one stride cycle, played in place (nothing in the game moves the body yet). Questionable: Think has no true thinking clip, it is the folded-arms idle and barely moves; idle, talk and think share a wide, tense stance; the walk is a plain stride with stiff arms; skin shows through the hoodie at the folded arms and, in the walk, at the armpit → docs/review/G7.2a/ → redo: the hand goes through the hoodie fabric and back out (clipping) in the animations
- [x] A6.8b: reopened for review, the owner has not approved the art yet. Look at the new stills: the row (`vegetation_gallery`), trees and shrubs apart (`vegetation_group_1/2`) and one close view per plant (`vegetation_close_*`). The meshes now come from the FBX files with LODs, not billboards. Questionable: quiver trees are a southern African desert species and may not suit a medieval village; the shrubs are thin (0.37 m and 1.22 m) → docs/review/A6.8b/ → owner 2026-12-08: trees and shrubs good
- [ ] A6.8a: the grass tile is now Poly Haven's `leafy_grass`, after the owner's note that the old one was too muddy brown. Look at the row (`ground_gallery`) and the close view (`ground_close_leafy_grass`), then compare `option_leafy_grass_green_tint`: the same tile with a green tint (base colour 0.72, 1.0, 0.6), a proposal that is not in the game. Questionable: greener from a distance, but up close brown leaves still dominate; thin white lines show around the leaves in the close view. Cobble, mud and dirt are unchanged → docs/review/A6.8a/
- [ ] mkv_corner_exterior_wood: modular review stills (0 images) → docs/review/mkv_corner_exterior_wood/
- [x] A6.6b: reopened for review, the owner has not approved the art yet. Look at the textured pieces from the exterior front: the whole row (`modular_gallery`), three close groups (`modular_group_1..3`: walls, windows with corners and roof, gable), the floor on its own (`modular_close_mkv_floor_brick`) and the back of the walls (`modular_interior`) → docs/review/A6.6b/ → owner 2026-12-08: good; the grey plaster and wood of the gable piece is as mapped; a scene-level review comes in A6.9
- [ ] mkv_roof_front_brick4: modular review stills (0 images) → docs/review/mkv_roof_front_brick4/
- [ ] mkv_roof_2x4_roundtile: modular review stills (0 images) → docs/review/mkv_roof_2x4_roundtile/
- [ ] mkv_floor_brick: modular review stills (0 images) → docs/review/mkv_floor_brick/
- [ ] mkv_corner_interior_small: modular review stills (0 images) → docs/review/mkv_corner_interior_small/
- [ ] mkv_corner_exterior_brick: modular review stills (0 images) → docs/review/mkv_corner_exterior_brick/
- [ ] mkv_wall_plaster_window_thin_round: modular review stills (0 images) → docs/review/mkv_wall_plaster_window_thin_round/
- [ ] mkv_wall_plaster_window_wide_flat: modular review stills (0 images) → docs/review/mkv_wall_plaster_window_wide_flat/
- [ ] mkv_wall_plaster_door_flat: modular review stills (0 images) → docs/review/mkv_wall_plaster_door_flat/
- [ ] mkv_wall_plaster_straight_base: modular review stills (0 images) → docs/review/mkv_wall_plaster_straight_base/
- [ ] mkv_wall_plaster_straight: modular review stills (0 images) → docs/review/mkv_wall_plaster_straight/
- [x] G7.3a: redone after the owner's note that the eye corners did not move. The smile now lifts the cheeks and narrows the eyes as well as the mouth (weights in `Assets/Game/Data/facial_expressions.json`). Compare `closeup_smile_face` with `closeup_neutral_face` (tight, from her visible side), then the dialogue framing: `closeup_smile` and `closeup_blink_smile`. Questionable: in the dialogue framing the face is small and the fringe hides one eye, so the change is subtle; jagged black hoodie pieces still show at the neckline → docs/review/G7.3a/ → owner 2026-12-08: smiles are much better
- [ ] lira_fence: character review stills (68 images) → docs/review/lira_fence/
- [ ] A6.3: lira_fence outfit renders — hooded jacket, cargo trousers, leather boots; check silhouette fits a street fence; idle and walk pose → docs/review/A6.3/
- [ ] A6.3: propose deleting `../AssetLab/scratch/UnityHumanoidCheck` — superseded by G7.1's CharacterImportCheck in this repo; run_check.py now targets NpcDemoUnity
- [ ] G8.0: gallery scene with WoodenChair_01 placeholder (actual FBX not yet imported) — check the grid layout, label format and camera framing → docs/review/G8.0/
- [ ] G9.1a: the UI style kit (subtitle, body, panel frame, portrait card, two buttons, badge, focus outline) — check the look and colours; subtitle font is sans until a serif is added (ISSUE-004) → docs/review/G9.1a/
- [ ] G10.1: the 9 authored notice-board texts (3 boards × 3 rumor tiers) — read them for voice, the Thornfield name, and that tier 2 reads as a recognisable distortion of the watch's (Sorn's) tier-1 truth → `Assets/Game/Data/notice_boards.json`

  **board_tavern — The Broken Flagon notice board** (`loc_tavern`)
  - PreWar: THE BROKEN FLAGON — Thornfield's own house since the old bridge. Mira's stew tonight, two coppers a bowl. Lost: a grey cat answering to Sixpence. Rooms above — ask at the bar. Mind the step.
  - Spreading: Note from Mira — if you're drinking to forget bad news off the north road, do it quietly. A guardsman came asking after a traveller who passed through Thornfield weeks back. I keep no man's secrets and no man's debts. Tabs settled by week's end, if you please.
  - Distorted: Scrawled over Mira's note — ask about the amulet and the deserter if you want the truth they won't pin up in the square. Old Henryk swears the whole northern army turned and ran, and the cursed thing one of them left behind is still in Thornfield. (Mira has crossed most of this out.)

  **board_market — Market Square notice board** (`loc_market_square`)
  - PreWar: THORNFIELD MARKET — Autumn levy on cloth and salt due by the full moon. Stalls cleared by the dusk bell. The well on Cooper's Row is mended; draw freely. Aldric the wine merchant trading again by the south arch.
  - Spreading: NOTICE — Carters report the Riverwheel road closed; northern wool and salt may dear by a tenth. Travellers are delayed. The Thornfield watch asks that any stranger of a soldier's bearing be named to the barracks.
  - Distorted: By order of no one in particular — they say a whole garrison burned in the north and the king's men march on every town that sheltered a deserter. Bar your doors, Thornfield. Trust no stranger with a soldier's walk. (The sheet is torn, re-pinned, half the hand gone to the rain.)

  **board_barracks — Guard Barracks notice board** (`loc_guard_barracks`)
  - PreWar: THORNFIELD WATCH — Patrol roster posted within. Recruits drill at first light. Captain Sorn reminds all that the gate bell is not a plaything. Report lost or found property to the duty sergeant.
  - Spreading: WATCH ORDER, by Captain Sorn — all persons who travelled the northern road this past month are to present themselves for questioning. A skirmish was reported near the northern garrison; one post was abandoned before the alarm was raised. Any man of Thornfield found sheltering a deserter answers to the watch.
  - Distorted: Posted, then half torn down — the tale in the square has it a hundred dead and the north in open revolt. That is not the watch's word. One soldier left his post early; one skirmish, since contained. Spread the larger lie in Thornfield and you will share his cell. — Sorn
