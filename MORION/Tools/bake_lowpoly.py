"""Low-poly copy of a dense Tripo model with a freshly unwrapped UV and the base colour re-baked from the
original (for meshes whose UV atlas is too fragmented to survive plain decimation).
Usage: blender -b --factory-startup --python bake_lowpoly.py -- <in.fbx> <out.fbx> <out_basecolor.jpg> <target_tris> <preview.png>"""
import math
import os
import sys

import bpy
import mathutils

src, dst, tex_out, target, preview = sys.argv[sys.argv.index("--") + 1:]
src, dst, tex_out, preview = map(os.path.abspath, (src, dst, tex_out, preview))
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
high = bpy.context.view_layer.objects.active

low = high.copy()
low.data = high.data.copy()
bpy.context.collection.objects.link(low)
bpy.ops.object.select_all(action="DESELECT")
low.select_set(True)
bpy.context.view_layer.objects.active = low
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.mesh.remove_doubles(threshold=1e-6)
bpy.ops.object.mode_set(mode="OBJECT")
before = sum(len(p.vertices) - 2 for p in low.data.polygons)
mod = low.modifiers.new("dec", "DECIMATE")
mod.ratio = min(1.0, target / before)
mod.use_collapse_triangulate = True
bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.shade_smooth()

while low.data.uv_layers:
    low.data.uv_layers.remove(low.data.uv_layers[0])
low.data.uv_layers.new(name="UVMap")
bpy.ops.object.mode_set(mode="EDIT")
bpy.ops.mesh.select_all(action="SELECT")
bpy.ops.uv.smart_project(angle_limit=math.radians(66), island_margin=0.004)
bpy.ops.object.mode_set(mode="OBJECT")

# base colour only: emission bake of the source texture, free of lighting
image = bpy.data.images.new("bake", 2048, 2048)
mat = bpy.data.materials.new("low")
mat.use_nodes = True
node = mat.node_tree.nodes.new("ShaderNodeTexImage")
node.image = image
mat.node_tree.nodes.active = node
low.data.materials.clear()
low.data.materials.append(mat)

for m in high.data.materials:
    nodes, links = m.node_tree.nodes, m.node_tree.links
    bsdf = next(n for n in nodes if n.type == "BSDF_PRINCIPLED")
    color = bsdf.inputs["Base Color"]
    assert color.is_linked, "source material has no base colour texture"
    emit = nodes.new("ShaderNodeEmission")
    links.new(color.links[0].from_socket, emit.inputs["Color"])
    out = next(n for n in nodes if n.type == "OUTPUT_MATERIAL")
    links.new(emit.outputs["Emission"], out.inputs["Surface"])

scene = bpy.context.scene
scene.render.engine = "CYCLES"
scene.cycles.samples = 4
size = max(low.dimensions)
bpy.ops.object.select_all(action="DESELECT")
high.select_set(True)
low.select_set(True)
bpy.context.view_layer.objects.active = low
bpy.ops.object.bake(type="EMIT", use_selected_to_active=True, cage_extrusion=size * 0.06,
                    max_ray_distance=size * 0.15, margin=8)
image.filepath_raw = tex_out
image.file_format = "JPEG"
image.save()

bsdf = mat.node_tree.nodes["Principled BSDF"]
mat.node_tree.links.new(node.outputs["Color"], bsdf.inputs["Base Color"])
bpy.ops.object.select_all(action="DESELECT")
low.select_set(True)
bpy.ops.export_scene.fbx(filepath=dst, use_selection=True, path_mode="STRIP", embed_textures=False,
                         mesh_smooth_type="FACE", add_leaf_bones=False, bake_anim=False)
print(f"[BAKE] {before} -> {len(low.data.polygons)} tris", flush=True)

# four-side preview (-Y, +X, +Y, -X) to check colour and which way the model faces
bpy.data.objects.remove(high)
corners = [low.matrix_world @ mathutils.Vector(c) for c in low.bound_box]
center = sum(corners, mathutils.Vector()) / 8
width = max(low.dimensions)
copies = [low]
for i in range(1, 4):
    c = low.copy()
    scene.collection.objects.link(c)
    copies.append(c)
for i, c in enumerate(copies):
    turn = mathutils.Matrix.Rotation(-i * math.pi / 2, 4, "Z")
    base = low.matrix_world.copy() if i == 0 else copies[0].matrix_world.copy()
    c.matrix_world = mathutils.Matrix.Translation(center + mathutils.Vector(((i - 1.5) * width * 1.15, 0, 0))) @ turn @ mathutils.Matrix.Translation(-center) @ c.matrix_world
cam_data = bpy.data.cameras.new("c")
cam_data.type = "ORTHO"
cam_data.ortho_scale = width * 4.7
cam = bpy.data.objects.new("c", cam_data)
scene.collection.objects.link(cam)
cam.location = center + mathutils.Vector((0, -width * 8, 0))
cam.rotation_euler = (math.pi / 2, 0, 0)
scene.camera = cam
scene.render.engine = "BLENDER_WORKBENCH"
scene.display.shading.light = "STUDIO"
scene.display.shading.color_type = "TEXTURE"
scene.view_settings.view_transform = "Standard"
scene.render.resolution_x, scene.render.resolution_y = 1600, 460
scene.render.filepath = preview
bpy.ops.render.render(write_still=True)
