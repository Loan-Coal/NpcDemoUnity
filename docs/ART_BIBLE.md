# Art bible — DRAFT, locked in task A2.1 (after the source inventory)

**Direction:** realistic (D-001). Character realism level, the shared skin/hair shader and palettes are decided
on the inventory evidence in A2.1.

**Starting budgets** (confirmed or changed in A2.1):
| Asset | Triangles | Textures |
|---|---|---|
| Hero NPC | 30–60k, LOD1 at ~50% | 2K body, 2K head |
| Small prop | ≤ 2k | ≤ 1K |
| Hero prop | ≤ 10k | ≤ 2K |
| Modular piece | as lean as possible, ≤ 22k (large tiled roofs; owner, 2026-12-12), 2 m grid | tiling 2K |
| Scene | VRAM < 10 GB with the engine stack running | |

**Character route (D-006):** MPFB2 body + rig (deforms); Hunyuan3D-2.1 meshes for clothing, hair and
accessories, skin-weighted from the body via Blender Data Transfer; XR 2D art as likeness and texture reference.
Pre-rigged XR meshes are used directly where they fit.

**Casting** (filled in A2.1): female → `mira_innkeeper`, `lira_fence`, `nessa_priestess`, `tilda_herbalist`;
male → `captain_sorn`, `aldric_merchant`, `old_henryk`, `bren_smith`, `dorn_dockmaster`, `vex_spymaster`,
`garrick_deserter`. Per NPC: pre-rigged XR mesh or the D-006 hybrid.

**Generators (D-007):** hosted Hy3D 3.6 (free web tier, ~20/day, owner-run) for hero props and building façades,
fed only our own concept sheets, never XR images; Hunyuan3D-2.1 for local bulk.

**Rigging (D-008):** humanoids use the MPFB2 game rig or Rigify, mapped to a Unity Humanoid avatar. UniRig and
Puppeteer only for non-humanoids.

**Animation (D-009), in priority order:** Quaternius Universal Animation Library 1+2 Standard (CC0) → GVHMR
video-to-motion from owner footage → HY-Motion 1.0 text-to-motion (local). All retargeted through Unity Humanoid.
The UAL Source pack ($14.99) only if a needed clip is missing.

**Environment sources, in order (D-010):** Poly Haven (models, HDRIs, textures) and ambientCG (tileable materials),
both CC0 → free Asset Store (Unity EULA) → Blender-MCP modular kit → generation (Hy3D 3.6 hero props and façades,
Hunyuan3D-2.1 bulk). Tileable materials on large surfaces; generated textures only on single objects.
Candidates are catalogued in `docs/FREE_ASSET_CANDIDATES.md`.
