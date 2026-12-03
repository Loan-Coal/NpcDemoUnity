---
name: demo-blender-build
description: Turn "make X" or "clean up generated mesh X" into a contract-compliant NpcDemoUnity Blender job via the Blender MCP — real metres, one object per step, screenshot-verify, named material slots, triangle budget, SM_/SK_ naming, .blend in ArtSource/blender, FBX exported with the locked Unity settings. Also runs the post-chain for generated meshes (remesh/decimate, re-unwrap, re-bake, rig hand-off).
---

# demo-blender-build

Runs in the Blender MCP (`execute_blender_code`, arbitrary bpy). Budgets and casting: `docs/ART_BIBLE.md`.
Provenance: `docs/ASSET_MANIFEST.md`.

## Before building
Do not build what exists free: Poly Haven / ambientCG (CC0) and free Asset Store packs come first
(`docs/ART_BIBLE.md` source order). Pull CC0 textures with Python/requests into `ArtSource/textures_src/`.

## Contract
- Metric units, scale 1.0, real-world metres; apply all transforms (rotation 0, scale 1); origin at the pivot
  (base-centre for floor props, bottom corner on a 2 m grid for modular pieces).
- One name everywhere: object == mesh data == FBX file == Unity asset.
- Triangle budget per class; UV0 unwrapped; normals outward; named material slots (`M_Wood`, `M_Plaster`).
- Save `ArtSource/blender/<class>/<Name>.blend`; export `ArtSource/fbx/<Name>.fbx`.

## Locked FBX export for Unity
```python
bpy.ops.export_scene.fbx(filepath=..., use_selection=True, global_scale=1.0, apply_unit_scale=True,
    apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y',
    object_types={'MESH','ARMATURE'}, mesh_smooth_type='FACE', add_leaf_bones=False,
    use_armature_deform_only=True, bake_anim=False)
```
Prove the round trip once per asset type (export → Unity import → scale 1 and upright next to a 1.8 m capsule)
before a batch.

## Post-chain for generated or extracted meshes (bake-off and production)
One step per prompt, screenshot after each:
1. Import the GLB/FBX; record raw triangle count and whether hair/clothes are fused.
2. Remesh (Quadriflow or voxel) or decimate to the class budget; keep silhouette.
3. Smart-UV or seam-based unwrap → UV0; bake the source albedo (and normal from the high-poly) onto it at the
   bible's resolution. Note baked-in lighting as a defect.
4. Metres, orientation, origin; apply transforms.
5. Characters: hand off to the rig route under test (UniRig job in AssetLab, AccuRig, or Mixamo upload);
   MPFB2 characters keep their own rig and shape keys.
6. Export with the locked settings; write the metrics into `docs/BAKEOFF.md`.

## Done
Hand off to `demo-asset-checks` (mode A); add the manifest row; record any deviation as an `ART-DEC`.
