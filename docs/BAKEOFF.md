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
