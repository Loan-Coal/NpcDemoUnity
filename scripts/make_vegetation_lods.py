"""Derives the LOD meshes of the vegetation prefabs from each plant's own Poly Haven FBX.

Run headless from the repo root:
  blender -b --python scripts/make_vegetation_lods.py [-- <plant id> ...]

Reads Assets/Game/Data/vegetation_build.json (variant object, triangle target per LOD) and writes
Assets/Art/Vegetation/<id>/<id>_lods.fbx holding <id>_LOD0, <id>_LOD1, ...: the chosen variant, upright, in
metres, standing on z=0 with its base centre at the origin, collapse-decimated per material slot. The Unity
builder (VegetationPrefabBuilder) turns that FBX into the prefab.
"""
import json
import sys
import bpy
import bmesh

DATA = "Assets/Game/Data/vegetation_build.json"
ART = "Assets/Art/Vegetation"
BASE_BAND = 0.05        # lowest share of the height used to find the base centre
MIN_SLOT_SHARE = 0.15   # every material slot keeps at least this share of a LOD's triangles
FIT_PASSES = 4          # decimation retries to land close to the triangle target
FIT_TOLERANCE = 0.03


def load_variant(plant):
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=f"{ART}/{plant['id']}/{plant['id']}_2k.fbx")
    source = bpy.data.objects[plant["sourceObject"]]
    for obj in list(bpy.data.objects):
        if obj is not source:
            bpy.data.objects.remove(obj, do_unlink=True)
    bpy.context.view_layer.objects.active = source
    source.select_set(True)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    source.name = "source"          # frees "<id>_LOD0" for the LOD object of the same name
    source.data.name = "source"
    return source


def ground_and_centre(obj):
    """Moves the mesh so the base centre is at the origin and the lowest vertex sits on z=0."""
    verts = obj.data.vertices
    zs = [v.co.z for v in verts]
    z_min, z_max = min(zs), max(zs)
    band = [v.co for v in verts if v.co.z <= z_min + BASE_BAND * (z_max - z_min)]
    cx = sum(c.x for c in band) / len(band)
    cy = sum(c.y for c in band) / len(band)
    for v in verts:
        v.co.x -= cx
        v.co.y -= cy
        v.co.z -= z_min


def triangulate(mesh):
    bm = bmesh.new()
    bm.from_mesh(mesh)
    bmesh.ops.triangulate(bm, faces=bm.faces[:])
    bm.to_mesh(mesh)
    bm.free()


def slot_meshes(source):
    """One triangulated mesh per material slot, each carrying only that slot's faces."""
    parts = []
    for index in range(len(source.material_slots)):
        part = source.data.copy()
        bm = bmesh.new()
        bm.from_mesh(part)
        bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != index], context="FACES")
        bm.to_mesh(part)
        bm.free()
        triangulate(part)
        parts.append(part)
    return parts


def decimate(mesh, target):
    """Collapse-decimates mesh to about target triangles; returns the new mesh."""
    obj = bpy.data.objects.new("tmp", mesh)
    bpy.context.collection.objects.link(obj)
    count = len(mesh.polygons)
    ratio = min(1.0, target / max(count, 1))
    result = mesh
    for _ in range(FIT_PASSES):
        for mod in list(obj.modifiers):
            obj.modifiers.remove(mod)
        mod = obj.modifiers.new("d", "DECIMATE")
        mod.decimate_type = "COLLAPSE"
        mod.ratio = ratio
        mod.use_collapse_triangulate = True
        result = bpy.data.meshes.new_from_object(obj.evaluated_get(bpy.context.evaluated_depsgraph_get()))
        got = len(result.polygons)
        if abs(got - target) <= FIT_TOLERANCE * target or ratio >= 1.0:
            break
        ratio = min(1.0, ratio * target / max(got, 1))
    bpy.data.objects.remove(obj, do_unlink=True)
    return result


def build_lod(source, parts, name, target, total):
    """Joins the per-slot parts, each decimated to its share of target triangles."""
    shares = [max(len(p.polygons) / total, MIN_SLOT_SHARE) for p in parts]
    norm = sum(shares)
    out = bmesh.new()
    for part, share in zip(parts, shares):
        if len(part.polygons) == 0:
            continue
        small = decimate(part, int(target * share / norm)) if len(part.polygons) > target * share / norm else part
        out.from_mesh(small)
    mesh = bpy.data.meshes.new(name)
    out.to_mesh(mesh)
    out.free()
    for slot in source.material_slots:
        mesh.materials.append(slot.material)
    for poly in mesh.polygons:
        poly.use_smooth = True
    obj = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(obj)
    return obj


def write_fbx(plant, objs):
    bpy.ops.object.select_all(action="DESELECT")
    for o in objs:
        o.select_set(True)
    bpy.ops.export_scene.fbx(
        filepath=f"{ART}/{plant['id']}/{plant['id']}_lods.fbx", use_selection=True, global_scale=1.0,
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True,
        axis_forward="-Z", axis_up="Y", object_types={"MESH"}, mesh_smooth_type="OFF",
        add_leaf_bones=False, bake_anim=False)


def make(plant):
    source = load_variant(plant)
    ground_and_centre(source)
    source.data.update()
    parts = slot_meshes(source)
    total = sum(len(p.polygons) for p in parts)
    print(f"[lods] {plant['id']}: source {total} tris, slots {[len(p.polygons) for p in parts]}")
    objs = []
    for i, target in enumerate(plant["lodTriangles"]):
        objs.append(build_lod(source, parts, f"{plant['id']}_LOD{i}", target, total))
        print(f"[lods] {plant['id']} LOD{i}: {len(objs[-1].data.polygons)} tris (target {target})")
    source.hide_set(True)
    write_fbx(plant, objs)


def main():
    only = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    with open(DATA) as f:
        data = json.load(f)
    for plant in data["plants"]:
        if not only or plant["id"] in only:
            make(plant)


main()
