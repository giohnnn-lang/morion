using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MorionEditor
{
    // Game meshes for oversized Tripo models (originals preserved on disk).
    // 1) LODBuilder.Export  2) blender -b --python Tools/decimate_obj.py -- Library/MorionLOD  3) LODBuilder.Import
    // Vertex clustering was dropped: it merged across UV seams and cracked the textures.
    public static class LODBuilder
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string OutFolder = "Assets/Morion/Art/Decimated";

        // label, source FBX, output asset name (existing names are kept so GUIDs stay valid), target triangles
        static readonly (string label, string fbx, string asset, int tris)[] Targets = {
            ("Heroine", "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx", "tripo_node_01a25e04_lod80k", 80000),
            ("Boss", "Assets/Morion/Art/Boss/MorionBossSlimeKing_HD_v1.fbx", "tripo_node_01a25e3a_lod80k", 75000),
            ("Fox", "Assets/Morion/Art/Monsters/MorionFox_HD_v1.fbx", "Fox_lod", 40000),
            ("Shroom", "Assets/Morion/Art/Monsters/MorionShroom_HD_v1.fbx", "Shroom_lod", 40000),
            ("House", "Assets/Morion/Art/Village/MorionVillageHouse_HD_v1.fbx", "House_lod", 60000),
        };

        public static string WorkDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "MorionLOD"));

        static Mesh SourceMesh(string fbx)
        {
            var mesh = AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>()
                .OrderByDescending(m => m.triangles.Length).FirstOrDefault();
            if (mesh == null) throw new System.Exception($"[LOD] no mesh in {fbx}");
            if (mesh.subMeshCount != 1) throw new System.Exception($"[LOD] {fbx}: expected 1 submesh, got {mesh.subMeshCount}");
            return mesh;
        }

        public static void Export()
        {
            Directory.CreateDirectory(WorkDir);
            var inv = CultureInfo.InvariantCulture;
            foreach (var t in Targets)
            {
                var mesh = SourceMesh(t.fbx);
                var verts = mesh.vertices;
                var uvs = mesh.uv;
                var tris = mesh.triangles;
                using (var w = new StreamWriter(Path.Combine(WorkDir, t.label + ".obj"), false, new UTF8Encoding(false)))
                {
                    foreach (var v in verts) w.WriteLine(string.Format(inv, "v {0:R} {1:R} {2:R}", v.x, v.y, v.z));
                    foreach (var u in uvs) w.WriteLine(string.Format(inv, "vt {0:R} {1:R}", u.x, u.y));
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int a = tris[i] + 1, b = tris[i + 1] + 1, c = tris[i + 2] + 1;
                        w.WriteLine($"f {a}/{a} {b}/{b} {c}/{c}");
                    }
                }
                File.WriteAllText(Path.Combine(WorkDir, t.label + ".target"), t.tris.ToString());
                Debug.Log($"[LOD] export {t.label}: {tris.Length / 3} tris skinned={mesh.boneWeights.Length > 0}");
            }
        }

        public static void Import()
        {
            URPSetup.ConvertMaterials();
            // Open the scene BEFORE loading meshes (OpenScene can unload previously loaded objects).
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            Vector3 camPos = camGo.transform.position;
            Quaternion camRot = camGo.transform.rotation;

            foreach (var t in Targets)
            {
                var src = SourceMesh(t.fbx);
                string path = $"{OutFolder}/{t.asset}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                var users = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include)
                    .Where(r => MeshOf(r) != null && (MeshOf(r) == src || MeshOf(r) == existing)).ToList();
                if (users.Count == 0) throw new System.Exception($"[LOD] {t.label}: no scene renderer uses it");

                var dec = ReadObj(Path.Combine(WorkDir, t.label + "_lod.obj"));
                TransferSkin(src, dec);
                dec.name = t.asset;
                int decTris = dec.triangles.Length / 3;

                foreach (var r in users) SetMesh(r, src);
                Capture(cam, users[0], $"Preview_lod_{t.label}_before.png");

                if (existing != null)
                {
                    EditorUtility.CopySerialized(dec, existing);
                    EditorUtility.SetDirty(existing);
                    Object.DestroyImmediate(dec);
                    dec = existing;
                }
                else AssetDatabase.CreateAsset(dec, path);

                foreach (var r in users) SetMesh(r, dec);
                foreach (var mc in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include))
                    if (mc.sharedMesh == src) { mc.sharedMesh = dec; PrefabUtility.RecordPrefabInstancePropertyModifications(mc); }
                Capture(cam, users[0], $"Preview_lod_{t.label}_after.png");

                var smrDbg = users[0] as SkinnedMeshRenderer;
                if (smrDbg != null)
                    Debug.Log($"[LOD] {t.label} skin: srcBind={src.bindposes.Length} decBind={dec.bindposes.Length} srcW={src.boneWeights.Length} decW={dec.boneWeights.Length} verts={dec.vertexCount} bones={smrDbg.bones.Length} srcBounds={src.bounds} decBounds={dec.bounds} rendererBounds={smrDbg.bounds} root={(smrDbg.rootBone ? smrDbg.rootBone.name : "null")}");
                Debug.Log($"[LOD] {t.label}: {src.triangles.Length / 3} -> {decTris} tris renderers={users.Count}");
            }

            camGo.transform.SetPositionAndRotation(camPos, camRot);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[LOD] import done");
        }

        // Fresh-session capture: skinned meshes swapped in the same session are not re-skinned before Render().
        public static void CaptureAfter()
        {
            URPSetup.ConvertMaterials();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            foreach (var t in Targets)
            {
                var dec = AssetDatabase.LoadAssetAtPath<Mesh>($"{OutFolder}/{t.asset}.asset");
                var r = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include).First(x => MeshOf(x) == dec);
                Capture(cam, r, $"Preview_lod_{t.label}_after.png");
                Debug.Log($"[LOD] captured {t.label}");
            }
        }

        // Pose check for the decimated skinned heroine (bone-weight transfer must hold up in motion). Scene is not saved.
        public static void CapturePoses()
        {
            URPSetup.ConvertMaterials();
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var heroine = GameObject.Find("Player").transform.Find("Visual/HeroineHD").gameObject;
            var smr = heroine.GetComponentInChildren<SkinnedMeshRenderer>(true);
            var expected = AssetDatabase.LoadAssetAtPath<Mesh>($"{OutFolder}/{Targets[0].asset}.asset");
            if (smr.sharedMesh != expected) throw new System.Exception($"[LOD] heroine uses {smr.sharedMesh.name}, not the decimated mesh");

            var clips = AssetDatabase.LoadAllAssetsAtPath(Targets[0].fbx).OfType<AnimationClip>().ToList();
            foreach (var (clipName, time) in new[] { ("walk", 0.3f), ("walk", 0.9f), ("slash", 0.5f), ("slash", 1.1f) })
            {
                var clip = clips.FirstOrDefault(c => c.name == clipName);
                if (clip == null) throw new System.Exception("[LOD] missing clip " + clipName);
                clip.SampleAnimation(heroine, time);
                // Batchmode Render() does not re-skin after SampleAnimation, so render a baked copy of the pose.
                var baked = new Mesh();
                smr.BakeMesh(baked, true);
                var proxy = new GameObject("PosedProxy");
                proxy.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation);
                proxy.AddComponent<MeshFilter>().sharedMesh = baked;
                var pr = proxy.AddComponent<MeshRenderer>();
                pr.sharedMaterials = smr.sharedMaterials;
                smr.enabled = false;
                Capture(cam, pr, $"Preview_pose_{clipName}_{time:F1}.png");
                Capture(cam, pr, $"Preview_pose_{clipName}_{time:F1}_side.png", new Vector3(-1f, 0.4f, 0.2f));
                Debug.Log($"[LOD] pose {clipName}@{time:F1} bakedBounds={pr.bounds.size}");
                smr.enabled = true;
                Object.DestroyImmediate(proxy); Object.DestroyImmediate(baked);
            }
        }

        public static Mesh ReadObj(string file)
        {
            var inv = CultureInfo.InvariantCulture;
            var v = new List<Vector3>(); var vt = new List<Vector2>(); var vn = new List<Vector3>();
            var outV = new List<Vector3>(); var outT = new List<Vector2>(); var outN = new List<Vector3>();
            var tris = new List<int>();
            var map = new Dictionary<string, int>();
            foreach (var line in File.ReadLines(file))
            {
                var p = line.Split(' ');
                if (p[0] == "v") v.Add(new Vector3(float.Parse(p[1], inv), float.Parse(p[2], inv), float.Parse(p[3], inv)));
                else if (p[0] == "vt") vt.Add(new Vector2(float.Parse(p[1], inv), float.Parse(p[2], inv)));
                else if (p[0] == "vn") vn.Add(new Vector3(float.Parse(p[1], inv), float.Parse(p[2], inv), float.Parse(p[3], inv)));
                else if (p[0] == "f")
                {
                    if (p.Length != 4) throw new System.Exception("[LOD] non-triangle face in " + file);
                    for (int k = 1; k <= 3; k++)
                    {
                        if (!map.TryGetValue(p[k], out int id))
                        {
                            var idx = p[k].Split('/');
                            id = outV.Count;
                            map[p[k]] = id;
                            outV.Add(v[int.Parse(idx[0]) - 1]);
                            outT.Add(vt[int.Parse(idx[1]) - 1]);
                            outN.Add(vn[int.Parse(idx[2]) - 1]);
                        }
                        tris.Add(id);
                    }
                }
            }
            var mesh = new Mesh { indexFormat = outV.Count > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(outV);
            mesh.SetUVs(0, outT);
            mesh.SetNormals(outN);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();
            return mesh;
        }

        // Copy bone weights from the nearest source vertex.
        static void TransferSkin(Mesh src, Mesh dst)
        {
            var weights = src.boneWeights;
            if (weights.Length == 0) return;
            var sv = src.vertices;
            float cell = src.bounds.size.magnitude / 100f;
            var grid = new Dictionary<Vector3Int, List<int>>();
            for (int i = 0; i < sv.Length; i++)
            {
                var key = Vector3Int.FloorToInt(sv[i] / cell);
                if (!grid.TryGetValue(key, out var list)) grid[key] = list = new List<int>();
                list.Add(i);
            }
            var dv = dst.vertices;
            var result = new BoneWeight[dv.Length];
            for (int i = 0; i < dv.Length; i++)
            {
                var c = Vector3Int.FloorToInt(dv[i] / cell);
                int best = -1; float bestD = float.MaxValue;
                for (int ring = 1; best < 0 && ring <= 16; ring *= 2)
                    for (int x = -ring; x <= ring; x++)
                    for (int y = -ring; y <= ring; y++)
                    for (int z = -ring; z <= ring; z++)
                    {
                        if (!grid.TryGetValue(c + new Vector3Int(x, y, z), out var list)) continue;
                        foreach (int j in list)
                        {
                            float d = (sv[j] - dv[i]).sqrMagnitude;
                            if (d < bestD) { bestD = d; best = j; }
                        }
                    }
                if (best < 0) throw new System.Exception("[LOD] no source vertex near decimated vertex");
                result[i] = weights[best];
            }
            dst.boneWeights = result;
            dst.bindposes = src.bindposes;
        }

        static Mesh MeshOf(Renderer r)
        {
            var smr = r as SkinnedMeshRenderer;
            if (smr != null) return smr.sharedMesh;
            var mf = r.GetComponent<MeshFilter>();
            return mf != null ? mf.sharedMesh : null;
        }

        static void SetMesh(Renderer r, Mesh m)
        {
            var smr = r as SkinnedMeshRenderer;
            Object holder;
            if (smr != null) { smr.sharedMesh = m; holder = smr; }
            else { var mf = r.GetComponent<MeshFilter>(); mf.sharedMesh = m; holder = mf; }
            PrefabUtility.RecordPrefabInstancePropertyModifications(holder);
        }

        public static void Capture(Camera cam, Renderer target, string file, Vector3? viewDir = null)
        {
            var b = target.bounds;
            var dir = (viewDir ?? new Vector3(1f, 0.55f, 1f)).normalized;
            cam.transform.position = b.center + dir * b.extents.magnitude * 2.4f;
            cam.transform.LookAt(b.center);
            var rt = new RenderTexture(960, 720, 24);
            cam.targetTexture = rt;
            for (int w = 0; w < 4; w++) cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(960, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 960, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", file)), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }
    }
}
