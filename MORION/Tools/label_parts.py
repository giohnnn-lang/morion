"""Label each face of the decimated heroine OBJ (Unity mesh space) with an equipment group, using the
Tripo segmented model (same source geometry, different axes/scale). Blender: -b --python label_parts.py -- <seg.fbx> <lod.obj> <out.txt>
Groups: 0 body, 1 cape, 2 hair clip, 3 belt pouch."""
import bpy, sys, itertools, mathutils
from mathutils import Vector
from mathutils.kdtree import KDTree
args = sys.argv[sys.argv.index("--") + 1:]
seg_fbx, lod_obj, out_txt = args
GROUPS = {1: {2, 10, 11, 17, 19, 27}, 2: {46, 48, 52}, 3: {43, 45, 64}}
part_group = {p: g for g, ps in GROUPS.items() for p in ps}

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=seg_fbx)
pts, labels = [], []
for o in bpy.context.scene.objects:
    if o.type != 'MESH': continue
    pid = int(o.name.split('_')[-1].split('.')[0])
    g = part_group.get(pid, 0)
    mw = o.matrix_world
    vs = o.data.vertices
    for i in range(0, len(vs), 4):
        pts.append(mw @ vs[i].co); labels.append(g)
kd = KDTree(len(pts))
for i, p in enumerate(pts): kd.insert(p, i)
kd.balance()
smin = Vector([min(p[k] for p in pts) for k in range(3)]); smax = Vector([max(p[k] for p in pts) for k in range(3)])

verts, faces = [], []
for line in open(lod_obj):
    if line.startswith('v '): verts.append(Vector(map(float, line.split()[1:4])))
    elif line.startswith('f '): faces.append([int(t.split('/')[0]) - 1 for t in line.split()[1:4]])
umin = Vector([min(v[k] for v in verts) for k in range(3)]); umax = Vector([max(v[k] for v in verts) for k in range(3)])

# Try all 48 axis permutations/sign flips; map Unity bbox onto segmented bbox and keep the best fit.
sample = verts[::max(1, len(verts) // 3000)]
best = None
for perm in itertools.permutations(range(3)):
    for signs in itertools.product((1, -1), repeat=3):
        def tf(v, perm=perm, signs=signs):
            out = Vector((0, 0, 0))
            for k in range(3):
                a = perm[k]
                t = (v[a] - umin[a]) / max(1e-9, umax[a] - umin[a])
                if signs[k] < 0: t = 1 - t
                out[k] = smin[k] + t * (smax[k] - smin[k])
            return out
        err = sum(kd.find(tf(v))[2] for v in sample) / len(sample)
        if best is None or err < best[0]: best = (err, tf, perm, signs)
err, tf, perm, signs = best
diag = (smax - smin).length
print(f"[LABEL] best perm={perm} signs={signs} meanErr={err:.5f} ({err / diag * 100:.2f}% of diag)", flush=True)
assert err / diag < 0.01, "alignment failed"

counts = [0, 0, 0, 0]
with open(out_txt, 'w') as f:
    for fc in faces:
        c = sum((verts[i] for i in fc), Vector()) / 3
        votes = [labels[kd.find(tf(c))[1]]] + [labels[kd.find(tf(verts[i]))[1]] for i in fc]
        g = max(set(votes), key=votes.count)
        counts[g] += 1
        f.write(f"{g}\n")
print(f"[LABEL] faces={len(faces)} body={counts[0]} cape={counts[1]} clip={counts[2]} pouch={counts[3]}", flush=True)
