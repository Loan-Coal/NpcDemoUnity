---
name: demo-asset-checks
description: The checkable art gate for NpcDemoUnity (Unity URP). Per-asset mode (naming, metres, transforms applied, UV0, triangle budget, named material slots, Humanoid validity for characters, location, manifest row) and per-scene mode (VRAM < 10 GB with the engine stack up, texture sizes, scene triangles). Pass/fail report, never aesthetics. Use before FBX export and after Unity import.
---

# demo-asset-checks

Machine-verifiable checks only. Taste belongs to `demo-art-review` (c). Thresholds live in `docs/ART_BIBLE.md`;
point to them, never restate them.

**Where checks run:** `[BLENDER]` via the Blender MCP (read `obj.scale`, `rotation_euler`, UV layers, triangle
counts with bpy), `[UNITY]` via `unity command script eval` or the import check in
`Assets/Game/Editor/Import/` (task G7.1). Tag every line with where it was checked.

## Mode A — per asset
- [ ] **Naming:** `SM_` static mesh, `SK_` skinned, `M_` material, `T_` texture; one name across Blender object,
      mesh data, FBX file and Unity asset. PascalCase after the prefix.
- [ ] **Transforms applied:** scale 1, rotation 0 in Blender; real metres; origin at the natural pivot.
- [ ] **Axes:** exported so the asset stands upright in Unity (Y-up) with forward = +Z, scale 1 on import.
- [ ] **UV0** present; **UV1** (lightmap) generated on import for static meshes.
- [ ] **Triangle budget** per `docs/ART_BIBLE.md` for the asset class.
- [ ] **Named material slots** only; materials are URP Lit (or the bible's shared skin/hair shader) after import.
- [ ] **Characters:** Unity Humanoid avatar valid (no missing required bones); blendshape names listed in the manifest notes.
- [ ] **Location:** source in `ArtSource/` (raw extraction in `ArtSource/raw/`, gitignored); game-ready under `Assets/Art/{Characters,Environment,Props}/`.
- [ ] **Manifest row** in `docs/ASSET_MANIFEST.md` with route, source and `Redistributable`.

## Mode B — per scene
- [ ] **VRAM < 10 GB** with the release engine stack running (12 GB card). Record in `docs/PERF.md`.
- [ ] **Textures:** none above the bible's size for its class; no 4K on small props.
- [ ] **Scene triangles** within the location budget.

## Output
```
ASSET-CHECKS <asset-or-scene> [BLENDER|UNITY]
  PASS  naming
  FAIL  transforms   (scale = 1, 1, 0.98 — apply transforms)
RESULT: FAIL (1 of N)
```
A FAIL blocks `demo-art-review` (a).
