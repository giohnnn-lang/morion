"""Merge copies of a wall-segment prop into one perimeter mesh (dungeon square, single draw call).
Usage: blender -b --factory-startup --python wall_merge.py -- <in.fbx> <out.fbx> <height> <half> <gapHalf>
Authored in Blender local coords centered at origin. The gap is on the Blender +Y edge
(Unity -Z side = dungeon entrance). Segment length axis (longest horizontal) is auto-detected
and rotated to align with each edge; copies are scaled to <height> and sunk 0.05.
"""
import sys

import bpy

src, dst, height, half, gap_half = sys.argv[sys.argv.index("--") + 1:]
height, half, gap_half = float(height), float(half), float(gap_half)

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

xs = [v.co.x for v in proto.data.vertices]
ys = [v.co.y for v in proto.data.vertices]
zs = [v.co.z for v in proto.data.vertices]
sx, sy, sz = max(xs) - min(xs), max(ys) - min(ys), max(zs) - min(zs)
s = height / sz
len_x, len_y = sx * s, sy * s
along_x = len_x >= len_y
seg_len = max(len_x, len_y)
step = seg_len * 0.92
print(f"[WALLMERGE] size=({sx:.2f},{sy:.2f},{sz:.2f}) scale={s:.3f} segLen={seg_len:.2f} alongX={along_x}", flush=True)

copies = []


def place(x, y, along_edge_x):
    ob = proto.copy()
    ob.data = proto.data.copy()
    bpy.context.collection.objects.link(ob)
    ob.scale = (s, s, s)
    # proto length axis -> edge direction
    yaw = 0.0 if (along_x == along_edge_x) else 1.5708
    ob.rotation_euler = (0, 0, yaw)
    ob.location = (x, y, -min(zs) * s - 0.05)
    copies.append(ob)


def edge_positions(a0, a1):
    out = []
    v = a0
    while v <= a1 + 1e-4:
        out.append(min(v, a1))
        v += step
    return out


# edges along X: Blender y=-half (back) full; y=+half (entrance) with center gap
for x in edge_positions(-half, half):
    place(x, -half, True)
    if abs(x) >= gap_half:
        place(x, half, True)
# edges along Y: x=+-half
for y in edge_positions(-half, half):
    place(-half, y, False)
    place(half, y, False)

print(f"[WALLMERGE] placed={len(copies)}", flush=True)
bpy.data.objects.remove(proto, do_unlink=True)
bpy.ops.object.select_all(action="DESELECT")
for ob in copies:
    ob.select_set(True)
bpy.context.view_layer.objects.active = copies[0]
bpy.ops.object.join()
merged = bpy.context.view_layer.objects.active
merged.name = "DungeonWalls"
print(f"[WALLMERGE] tris={len(merged.data.polygons)}", flush=True)
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, path_mode="STRIP", embed_textures=False,
                         mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print(f"[WALLMERGE] out={dst}", flush=True)
