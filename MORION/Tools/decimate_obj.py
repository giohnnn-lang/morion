"""UV-preserving decimation. Usage: blender -b --factory-startup --python decimate_obj.py -- <workdir>
Reads <label>.obj + <label>.target, writes <label>_lod.obj in the same coordinates."""
import glob
import os
import sys

import bmesh
import bpy

work = sys.argv[sys.argv.index("--") + 1]
targets = sorted(glob.glob(os.path.join(work, "*.target")))
assert targets, "no .target files in " + work

for target_file in targets:
    label = os.path.splitext(os.path.basename(target_file))[0]
    target = int(open(target_file).read())

    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.wm.obj_import(filepath=os.path.join(work, label + ".obj"), forward_axis="Y", up_axis="Z")
    obj = bpy.context.selected_objects[0]
    bpy.context.view_layer.objects.active = obj

    # Unity splits vertices at UV seams; weld them so collapsing cannot open cracks (UVs stay per face corner).
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=1e-6)
    # Find UV-seam vertices (an edge whose two faces disagree on UVs) and shield them from collapse.
    uv = bm.loops.layers.uv.active
    seam = set()
    for e in bm.edges:
        if len(e.link_loops) != 2:
            seam.update(v.index for v in e.verts)
            continue
        l1, l2 = e.link_loops
        # adjacent faces wind the shared edge in opposite directions
        if (l1[uv].uv - l2.link_loop_next[uv].uv).length > 1e-5 or (l1.link_loop_next[uv].uv - l2[uv].uv).length > 1e-5:
            seam.update(v.index for v in e.verts)
    bm.verts.ensure_lookup_table()
    bm.to_mesh(obj.data)
    bm.free()

    group = obj.vertex_groups.new(name="free")
    free = [v.index for v in obj.data.vertices if v.index not in seam]
    group.add(free, 1.0, "REPLACE")
    if seam:
        group.add(list(seam), 0.0, "REPLACE")

    before = len(obj.data.polygons)
    mod = obj.modifiers.new("dec", "DECIMATE")
    mod.ratio = min(1.0, target / before)
    mod.use_collapse_triangulate = True
    mod.vertex_group = group.name
    mod.vertex_group_factor = 1000.0
    # Densely seamed meshes (e.g. fur) cannot reach the target with seams shielded; drop the shield there.
    depsgraph = bpy.context.evaluated_depsgraph_get()
    if len(obj.evaluated_get(depsgraph).data.polygons) > target * 1.1:
        mod.vertex_group = ""
        seam = set()
    bpy.ops.object.modifier_apply(modifier=mod.name)
    bpy.ops.object.shade_smooth()

    after = len(obj.data.polygons)
    assert 0 < after <= target * 1.1, f"{label}: {after} tris, target {target}"
    bpy.ops.wm.obj_export(
        filepath=os.path.join(work, label + "_lod.obj"),
        forward_axis="Y", up_axis="Z",
        export_selected_objects=True, export_materials=False,
        export_uv=True, export_normals=True, export_triangulated_mesh=True,
    )
    print(f"[DEC] {label}: {before} -> {after} seamVerts={len(seam)}/{len(obj.data.vertices)}", flush=True)
