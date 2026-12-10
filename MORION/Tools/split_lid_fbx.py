"""Split a chest FBX into base + lid objects at a rim height (Blender Z-up).
Usage: blender -b --factory-startup --python split_lid_fbx.py -- <in.fbx> <out.fbx> <rim_fraction>
Faces whose centroid Z is above minZ + rim_fraction * height go to ChestLid; the rest stay in ChestBase.
Object origins are left at the world origin so Unity can pivot the lid around a hinge it computes.
"""
import sys

import bmesh
import bpy

src, dst, frac = sys.argv[sys.argv.index("--") + 1:]
frac = float(frac)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
assert meshes, "no meshes"
bpy.ops.object.select_all(action="DESELECT")
for o in meshes:
    o.select_set(True)
bpy.context.view_layer.objects.active = meshes[0]
if len(meshes) > 1:
    bpy.ops.object.join()
base = bpy.context.view_layer.objects.active
base.name = "ChestBase"

zs = [v.co.z for v in base.data.vertices]
zmin, zmax = min(zs), max(zs)
thr = zmin + frac * (zmax - zmin)
print(f"[SPLITLID] z {zmin:.3f}..{zmax:.3f} thr={thr:.3f} frac={frac}", flush=True)

lid = base.copy()
lid.data = base.data.copy()
lid.name = "ChestLid"
bpy.context.collection.objects.link(lid)


def delete_faces(obj, keep_above):
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bm.faces.ensure_lookup_table()
    kill = [f for f in bm.faces if (f.calc_center_median().z > thr) != keep_above]
    bmesh.ops.delete(bm, geom=kill, context="FACES_ONLY")
    bm.to_mesh(obj.data)
    bm.free()
    # drop loose verts
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    loose = [v for v in bm.verts if len(v.link_faces) == 0]
    if loose:
        bmesh.ops.delete(bm, geom=loose, context="VERTS")
    bm.to_mesh(obj.data)
    bm.free()


delete_faces(base, keep_above=False)
delete_faces(lid, keep_above=True)
print(f"[SPLITLID] base tris={len(base.data.polygons)} lid tris={len(lid.data.polygons)}", flush=True)

bpy.ops.object.select_all(action="DESELECT")
base.select_set(True)
lid.select_set(True)
bpy.context.view_layer.objects.active = base
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, path_mode="STRIP", embed_textures=False,
                         mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print(f"[SPLITLID] out={dst}", flush=True)
