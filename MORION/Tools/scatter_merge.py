"""Scatter copies of a prop across the field, merged into ONE mesh object (single draw call).
Usage: blender -b --factory-startup --python scatter_merge.py -- <in.fbx> <out.fbx> <count> <seed> <hMin> <hMax>
Positions are authored in Unity coords and converted to Blender (x, -z). Exclusion zones match the
field layout (path, houses, dungeon, shop, chest, villager, monster spawns). Copies are scaled so their
height lands in [hMin, hMax], yaw-randomized, sunk 0.03 into the ground, then joined and exported.
"""
import random
import sys

import bpy

args = sys.argv[sys.argv.index("--") + 1:]
src, dst, count, seed, hmin, hmax = args[:6]
count, seed = int(count), int(seed)
hmin, hmax = float(hmin), float(hmax)
# optional range: <xMin> <xMax> <zMin> <zMax> (Unity coords, defaults to the village field)
x_lo, x_hi, z_lo, z_hi = (-19.0, 19.0, -19.0, 19.0)
if len(args) >= 10:
    x_lo, x_hi, z_lo, z_hi = (float(args[6]), float(args[7]), float(args[8]), float(args[9]))
rng = random.Random(seed)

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
proto = bpy.context.view_layer.objects.active

zs = [v.co.z for v in proto.data.vertices]
proto_h = max(zs) - min(zs)
assert proto_h > 1e-4

# Unity-space exclusion zones: (cx, cz, r) circles + rects (x0, z0, x1, z1)
CIRCLES = [
    (-11, -13, 4.4), (11, -15, 4.4), (-14, 4, 4.4),      # houses
    (6.5, -3.5, 3.2),                                     # shop stall
    (3, -3, 1.7), (-3, -2, 1.7),                          # chest, villager
    (3, 2, 1.6), (-4, 6, 1.6), (6, 9, 1.6),               # monster spawns
    (12, 10, 4.0),                                        # cave entrance
]
RECTS = [
    (-2.4, -15.5, 2.4, 15.5),                             # central path
    (11.5, 5.5, 33, 27),                                  # dungeon arena
]


if x_lo < -19.5:
    RECTS.append((-34.0, -3.9, -1.5, -0.1))  # west path strip


def excluded(ux, uz):
    if ux < x_lo - 0.5 or ux > x_hi + 0.5 or uz < z_lo - 0.5 or uz > z_hi + 0.5:
        return True
    for x0, z0, x1, z1 in RECTS:
        if x0 <= ux <= x1 and z0 <= uz <= z1:
            return True
    for cx, cz, r in CIRCLES:
        if (ux - cx) ** 2 + (uz - cz) ** 2 < r * r:
            return True
    return False


placed = []
copies = []
tries = 0
while len(copies) < count and tries < count * 60:
    tries += 1
    ux, uz = rng.uniform(x_lo, x_hi), rng.uniform(z_lo, z_hi)
    if excluded(ux, uz):
        continue
    if any((ux - px) ** 2 + (uz - pz) ** 2 < 1.1 ** 2 for px, pz in placed):
        continue
    placed.append((ux, uz))
    ob = proto.copy()
    ob.data = proto.data.copy()
    bpy.context.collection.objects.link(ob)
    h = rng.uniform(hmin, hmax)
    s = h / proto_h
    ob.scale = (s, s, s)
    ob.rotation_euler = (0, 0, rng.uniform(0, 6.28318))
    # Blender placement: FBX round-trip mirrors X in Unity (Blender +X -> Unity -X), Y -> Unity -Z.
    # Negate both so authored Unity coords land correctly; sink so the base sits 0.03 below ground.
    ob.location = (-ux, -uz, -min(zs) * s - 0.03)
    copies.append(ob)

print(f"[SCATTER] placed={len(copies)} of {count} tries={tries} proto_h={proto_h:.3f}", flush=True)

bpy.data.objects.remove(proto, do_unlink=True)
bpy.ops.object.select_all(action="DESELECT")
for ob in copies:
    ob.select_set(True)
bpy.context.view_layer.objects.active = copies[0]
if len(copies) > 1:
    bpy.ops.object.join()
merged = bpy.context.view_layer.objects.active
merged.name = "FieldScatter"
print(f"[SCATTER] tris={len(merged.data.polygons)}", flush=True)
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, path_mode="STRIP", embed_textures=False,
                         mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print(f"[SCATTER] out={dst}", flush=True)
