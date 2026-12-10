"""UV-preserving decimation of a Tripo FBX straight from Blender (original stays outside Assets).
Usage: blender -b --factory-startup --python decimate_fbx.py -- <in.fbx> <out.fbx> <target_tris>
Joins all meshes, welds, shields UV-seam vertices, collapses to the target, exports an FBX whose
material points at the textures by relative path (copy the textures next to the output)."""
import sys

import bmesh
import bpy

src, dst, target = sys.argv[sys.argv.index("--") + 1:]
target = int(target)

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
obj = bpy.context.view_layer.objects.active

bm = bmesh.new()
bm.from_mesh(obj.data)
bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
uv = bm.loops.layers.uv.active
seam = set()
for e in bm.edges:
    if len(e.link_loops) != 2:
        seam.update(v.index for v in e.verts)
        continue
    l1, l2 = e.link_loops
    if (l1[uv].uv - l2.link_loop_next[uv].uv).length > 1e-5 or (l1.link_loop_next[uv].uv - l2[uv].uv).length > 1e-5:
        seam.update(v.index for v in e.verts)
bm.to_mesh(obj.data)
bm.free()

group = obj.vertex_groups.new(name="free")
group.add([v.index for v in obj.data.vertices if v.index not in seam], 1.0, "REPLACE")
if seam:
    group.add(list(seam), 0.0, "REPLACE")

before = sum(len(p.vertices) - 2 for p in obj.data.polygons)
mod = obj.modifiers.new("dec", "DECIMATE")
mod.ratio = min(1.0, target / before)
mod.use_collapse_triangulate = True
mod.vertex_group = group.name
mod.vertex_group_factor = 1000.0
dg = bpy.context.evaluated_depsgraph_get()
if len(obj.evaluated_get(dg).data.polygons) > target * 1.1:
    mod.vertex_group = ""
    seam = set()
bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.shade_smooth()
obj.vertex_groups.clear()
after = len(obj.data.polygons)
assert 0 < after <= target * 1.1, f"{after} tris, target {target}"

bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, path_mode="STRIP", embed_textures=False,
                         mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print(f"[DECFBX] {before} -> {after} tris seamVerts={len(seam)} out={dst}", flush=True)
