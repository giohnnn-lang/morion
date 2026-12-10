import bpy, sys, os

argv = sys.argv[sys.argv.index("--") + 1:]
src, dst = argv[0], argv[1]

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=src)
print("IMPORTED OBJECTS:", [o.name for o in bpy.data.objects])
print("ACTIONS:", [a.name for a in bpy.data.actions])
print("ARMATURES:", [o.name for o in bpy.data.objects if o.type == 'ARMATURE'])

# Apply transforms on meshes is intentionally NOT done (skinned mesh).
os.makedirs(os.path.dirname(dst), exist_ok=True)
bpy.ops.export_scene.fbx(
    filepath=dst,
    use_selection=False,
    bake_anim=True,
    bake_anim_use_all_bones=True,
    bake_anim_use_all_actions=True,
    bake_anim_use_nla_strips=False,
    path_mode='COPY',
    embed_textures=True,
    add_leaf_bones=False,
    mesh_smooth_type='FACE',
)
print("FBX EXPORTED:", dst, os.path.getsize(dst))
