# Bake-off (tasks A4.1–A4.2)

Same post-chain for every route: remesh/decimate → re-unwrap → re-bake → metres + orientation → rig → URP test room.

| Subject | Route | Wall time | Peak VRAM | Tris raw → clean | UV/seams | Deform (walk+talk) | Blendshapes | Screenshot | Score 1–5 |
|---|---|---|---|---|---|---|---|---|---|
| mira_innkeeper | extracted | | | | | | | | |
| mira_innkeeper | hybrid: MPFB2 body + Hunyuan3D-2.1 clothing/hair (D-006) | | | | | | | | |
| old_henryk | MPFB2 alone | | | | | | | | |
| old_henryk | hybrid: MPFB2 body + Hunyuan3D-2.1 clothing/hair (D-006) | | | | | | | | |
| wall piece | Blender MCP + Poly Haven / ambientCG tileables | | | | | | | | |
| wall piece | Hy3D 3.6 façade (hosted, owner-run) | | | | | | | | |
| hero prop | Hunyuan3D-2.1 (local) | | | | | | | | |
| hero prop | Hy3D 3.6 (hosted, owner-run, own concept sheet only) | | | | | | | | |

Rigging comparison (on the winning Henryk body, D-008): MPFB2 game rig vs Rigify, each mapped to a Unity Humanoid
avatar; clothing weighted from the body via Blender Data Transfer. Deformation test clips: Quaternius UAL (D-009).
Hosted Hy3D 3.6 rows have no local VRAM figure; record generations used against the ~20/day free tier instead.

## Slice (A6.9)

The village street corner (`village_slice`): every asset placed there, with its AssetLab run and cost. Wall time sums `result.json` minus `job.json` mtimes of each approved step attempt that still has both files (the character runs lost some files, so their time is a lower bound). Tris are the imported LOD0 meshes in Unity. Ground and vegetation are CC0 assets used as-is: no run, hand-work 0. Owner score is for the owner to fill in (assetlab:L11.3).

| Asset id | Kind | AssetLab run | Wall time (s) | Peak VRAM | Tris | Hand-work min | Owner score 1-5 |
|---|---|---|---|---|---|---|---|
| mkv_corner_exterior_brick | modular | `corner-exterior-brick-20261207-183726` | 9 | — (no GPU step) | 7294 | owner | |
| mkv_corner_exterior_wood | modular | `corner-exterior-wood-20261207-190059` | 6 | — (no GPU step) | 108 | 0 | |
| mkv_corner_interior_small | modular | `corner-interior-small-20261207-183735` | 12 | — (no GPU step) | 108 | 0 | |
| mkv_floor_brick | modular | `floor-brick-20261207-183738` | 13 | — (no GPU step) | 4 | 0 | |
| mkv_roof_2x4_roundtile | modular | `roof-2x4-roundtile-20261207-183738` | 7 | — (no GPU step) | 3304 | owner | |
| mkv_roof_front_brick4 | modular | `roof-front-brick4-20261207-183739` | 19 | — (no GPU step) | 1004 | 0 | |
| mkv_wall_plaster_door_flat | modular | `wall-plaster-door-flat-20261207-183720` | 7 | — (no GPU step) | 236 | owner | |
| mkv_wall_plaster_straight | modular | `wall-plaster-straight-20261207-183525` | 8 | — (no GPU step) | 206 | 0 | |
| mkv_wall_plaster_straight_base | modular | `wall-plaster-straight-base-20261207-183719` | 16 | — (no GPU step) | 152 | 0 | |
| mkv_wall_plaster_window_thin_round | modular | `wall-plaster-window-thin-round-20261207-183723` | 9 | — (no GPU step) | 254 | 0 | |
| mkv_wall_plaster_window_wide_flat | modular | `wall-plaster-window-wide-flat-20261207-183720` | 11 | — (no GPU step) | 184 | 0 | |
| wine_barrel_01 | prop | `wine-barrel-01-2k-20261213-180836` | 40 | — (no GPU step) | 9496 | 0 | |
| wooden_crate_01 | prop | `wooden-crate-01-2k-20261213-181115` | 31 | — (no GPU step) | 6576 | 0 | |
| wooden_bucket_01 | prop | `wooden-bucket-01-2k-20261213-181147` | 32 | — (no GPU step) | 5116 | 0 | |
| wooden_lantern_01 | prop | `wooden-lantern-01-2k-20261213-181220` | 34 | — (no GPU step) | 8321 | 0 | |
| wooden_broom | prop | `wooden-broom-2k-20261213-181255` | 31 | — (no GPU step) | 9498 | 0 | |
| cobblestone_floor_05 | ground | — | — | — (no GPU step) | 200 | 0 | |
| leafy_grass | ground | — | — | — (no GPU step) | 200 | 0 | |
| dirt_floor | ground | — | — | — (no GPU step) | 200 | 0 | |
| quiver_tree_01 | vegetation | — | — | — (no GPU step) | 3298 | 0 | |
| quiver_tree_02 | vegetation | — | — | — (no GPU step) | 3300 | 0 | |
| shrub_01 | vegetation | — | — | — (no GPU step) | 3300 | 0 | |
| shrub_02 | vegetation | — | — | — (no GPU step) | 3299 | 0 | |
| lira_fence | character | `rino-s-swim-20261204-110122` | 74 | — (no GPU step) | 59222 | owner | |
| mira_innkeeper | character | `rosa-s-reddress-20261210-154154` | 72 | — (no GPU step) | 49820 | owner | |
