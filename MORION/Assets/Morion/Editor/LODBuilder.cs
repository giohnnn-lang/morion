using System.Collections.Generic;
using System.Linq;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace MorionEditor
{
    // Vertex-clustering decimation for oversized Tripo meshes -> game meshes (originals preserved on disk).
    public static class LODBuilder
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string OutFolder = "Assets/Morion/Art/Decimated";
        const int TargetTris = 90000;
        const int ThresholdTris = 900000;

        public static void DecimateSceneMeshes()
        {
            if (!AssetDatabase.IsValidFolder(OutFolder))
                AssetDatabase.CreateFolder("Assets/Morion/Art", "Decimated");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var byMesh = new Dictionary<Mesh, List<Renderer>>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                Mesh m = null;
                var smr = r as SkinnedMeshRenderer;
                var mf = r.GetComponent<MeshFilter>();
                if (smr != null) m = smr.sharedMesh;
                else if (mf != null) m = mf.sharedMesh;
                if (m == null) continue;
                if (!byMesh.ContainsKey(m)) byMesh[m] = new List<Renderer>();
                byMesh[m].Add(r);
            }

            int replaced = 0;
            foreach (var kv in byMesh)
            {
                var src = kv.Key;
                int srcTris = src.triangles.Length / 3;
                if (srcTris <= ThresholdTris) continue;

                var dec = Decimate(src, TargetTris, out int decTris, out int decVerts);
                string safe = Sanitize(src.name);
                string path = $"{OutFolder}/{safe}_lod80k.asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(path) != null) AssetDatabase.DeleteAsset(path);
                dec.name = safe + "_lod80k";
                AssetDatabase.CreateAsset(dec, path);

                foreach (var r in kv.Value)
                {
                    var smr = r as SkinnedMeshRenderer;
                    if (smr != null) smr.sharedMesh = dec;
                    else { var mf = r.GetComponent<MeshFilter>(); if (mf != null) mf.sharedMesh = dec; }
                }
                replaced++;
                Debug.Log($"[LOD] {src.name}: {srcTris} tris/{src.vertexCount} verts -> {decTris} tris/{decVerts} verts (renderers={kv.Value.Count}) asset={path}");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[LOD] done replacedMeshes={replaced} targetTris<={TargetTris}");

            // Preview heroine close-up with warm-up renders
            try
            {
                var camGo = GameObject.Find("Main Camera");
                var cam = camGo.GetComponent<Camera>();
                var qcam = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();
                var player = GameObject.Find("Player");
                Vector3 p = player.transform.position;
                camGo.transform.position = p + new Vector3(1.3f, 1.15f, 1.9f);
                camGo.transform.LookAt(p + Vector3.up * 1.0f);
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                for (int w = 0; w < 3; w++) cam.Render();
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Preview_decimated.png"));
                File.WriteAllBytes(png, tex.EncodeToPNG());
                Debug.Log($"[LOD] preview {png}");
                qcam.Snap();
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            }
            catch (System.Exception e) { Debug.LogWarning($"[LOD] preview skipped: {e.Message}"); }
        }

        // Decimate directly from source FBX meshes (scene may already reference previous decimated assets).
        public static void DecimateFromSource()
        {
            if (!AssetDatabase.IsValidFolder(OutFolder))
                AssetDatabase.CreateFolder("Assets/Morion/Art", "Decimated");

            string[] sources = {
                "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx",
                "Assets/Morion/Art/Boss/MorionBossSlimeKing_HD_v1.fbx",
            };
            var replacements = new Dictionary<Mesh, Mesh>();
            var finals = new List<Mesh>();
            foreach (var fbx in sources)
            {
                Mesh orig = null; int bestTris = 0;
                foreach (var m in AssetDatabase.LoadAllAssetsAtPath(fbx).OfType<Mesh>())
                {
                    int t = m.triangles.Length / 3;
                    if (t > bestTris) { bestTris = t; orig = m; }
                }
                if (orig == null) { Debug.LogWarning($"[LOD] no mesh in {fbx}"); continue; }

                string safe = Sanitize(orig.name);
                string path = $"{OutFolder}/{safe}_lod80k.asset";
                var oldDec = AssetDatabase.LoadAssetAtPath<Mesh>(path);
                var dec = Decimate(orig, TargetTris, out int decTris, out int decVerts);
                dec.name = safe + "_lod80k";
                Mesh finalMesh;
                if (oldDec != null)
                {
                    // Overwrite in place to preserve asset GUID (scene references stay valid)
                    EditorUtility.CopySerialized(dec, oldDec);
                    EditorUtility.SetDirty(oldDec);
                    Object.DestroyImmediate(dec);
                    finalMesh = oldDec;
                }
                else
                {
                    AssetDatabase.CreateAsset(dec, path);
                    finalMesh = dec;
                }
                replacements[orig] = finalMesh;
                finals.Add(finalMesh);
                Debug.Log($"[LOD] source {orig.name}: {bestTris} tris/{orig.vertexCount} verts -> {decTris} tris/{decVerts} verts asset={path}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            int count = 0;
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var smr = r as SkinnedMeshRenderer;
                var mf = r.GetComponent<MeshFilter>();
                Mesh cur = smr != null ? smr.sharedMesh : (mf != null ? mf.sharedMesh : null);
                if (cur != null && replacements.TryGetValue(cur, out var nm))
                {
                    if (smr != null) smr.sharedMesh = nm; else mf.sharedMesh = nm;
                    count++;
                }
            }
            // Explicit assignment (previous run deleted+recreated assets, breaking old GUID refs in saved scene)
            var playerGo = GameObject.Find("Player");
            var heroineT = playerGo != null ? playerGo.transform.Find("Visual/HeroineHD") : null;
            var heroSmr = heroineT != null ? heroineT.GetComponentInChildren<SkinnedMeshRenderer>(true) : null;
            if (heroSmr != null && finals.Count > 0) { heroSmr.sharedMesh = finals[0]; count++; Debug.Log("[LOD] heroine mesh assigned explicitly"); }
            var bossGo = GameObject.Find("BossSlimeKing");
            if (bossGo != null && finals.Count > 1)
            {
                var bSmr = bossGo.GetComponentInChildren<SkinnedMeshRenderer>(true);
                var bMf = bossGo.GetComponentInChildren<MeshFilter>(true);
                if (bSmr != null) { bSmr.sharedMesh = finals[1]; count++; }
                else if (bMf != null) { bMf.sharedMesh = finals[1]; count++; }
                Debug.Log("[LOD] boss mesh assigned explicitly");
            }
            Debug.Log($"[LOD] scene renderers replaced={count}");
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            try
            {
                var camGo = GameObject.Find("Main Camera");
                var cam = camGo.GetComponent<Camera>();
                var qcam = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();
                var player = GameObject.Find("Player");
                Vector3 p = player.transform.position;
                camGo.transform.position = p + new Vector3(1.3f, 1.15f, 1.9f);
                camGo.transform.LookAt(p + Vector3.up * 1.0f);
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt;
                for (int w = 0; w < 3; w++) cam.Render();
                cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Preview_decimated.png"));
                File.WriteAllBytes(png, tex.EncodeToPNG());
                Debug.Log($"[LOD] preview {png}");
                qcam.Snap();
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            }
            catch (System.Exception e) { Debug.LogWarning($"[LOD] preview skipped: {e.Message}"); }
            Debug.Log("[LOD] source decimation done");
        }

        static string Sanitize(string s)
        {
            var chars = new List<char>();
            foreach (char c in s) chars.Add(char.IsLetterOrDigit(c) || c == '_' || c == '-' ? c : '_');
            return new string(chars.ToArray());
        }

        static Mesh Decimate(Mesh src, int targetTris, out int outTris, out int outVerts)
        {
            var verts = src.vertices;
            var tris = src.triangles;
            var bounds = src.bounds;
            float diag = bounds.size.magnitude;
            if (diag <= 0.0001f) diag = 1f;

            // Calibrated from coarse run: cell=diag/55 gave ~11k tris; tris ~ 1/cell^2, so diag/150 targets ~80k in one pass.
            float cell = diag / 150f;
            Mesh best = null;
            int bestTris = int.MaxValue;
            for (int iter = 0; iter < 3; iter++)
            {
                best = Cluster(src, verts, tris, cell, out outTris, out outVerts);
                bestTris = outTris;
                Debug.Log($"[LOD] pass iter={iter} cell={cell:F5} tris={bestTris} verts={outVerts} target={targetTris}");
                if (bestTris <= targetTris * 1.6f) break;
                cell *= 1.4f;
            }
            outTris = bestTris;
            outVerts = best.vertexCount;
            return best;
        }

        static Mesh Cluster(Mesh src, Vector3[] verts, int[] tris, float cell, out int outTris, out int outVerts)
        {
            var map = new Dictionary<long, int>(verts.Length);
            var remap = new int[verts.Length];
            var reps = new List<int>(verts.Length);
            for (int i = 0; i < verts.Length; i++)
            {
                Vector3 v = verts[i];
                long key = ((long)(Mathf.FloorToInt(v.x / cell) + 4096) << 42) ^ ((long)(Mathf.FloorToInt(v.y / cell) + 4096) << 21) ^ (Mathf.FloorToInt(v.z / cell) + 4096);
                if (!map.TryGetValue(key, out int id))
                {
                    id = reps.Count;
                    map[key] = id;
                    reps.Add(i);
                }
                remap[i] = id;
            }

            int m = reps.Count;
            var nVerts = new Vector3[m];
            var nNorms = src.normals != null && src.normals.Length == verts.Length ? new Vector3[m] : null;
            var nUvs = src.uv != null && src.uv.Length == verts.Length ? new Vector2[m] : null;
            var nTans = src.tangents != null && src.tangents.Length == verts.Length ? new Vector4[m] : null;
            var nWeights = src.boneWeights != null && src.boneWeights.Length == verts.Length ? new BoneWeight[m] : null;
            for (int i = 0; i < m; i++)
            {
                int r = reps[i];
                nVerts[i] = verts[r];
                if (nNorms != null) nNorms[i] = src.normals[r];
                if (nUvs != null) nUvs[i] = src.uv[r];
                if (nTans != null) nTans[i] = src.tangents[r];
                if (nWeights != null) nWeights[i] = src.boneWeights[r];
            }

            var nTris = new List<int>(tris.Length);
            for (int t = 0; t < tris.Length; t += 3)
            {
                int a = remap[tris[t]], b = remap[tris[t + 1]], c = remap[tris[t + 2]];
                if (a == b || b == c || a == c) continue;
                nTris.Add(a); nTris.Add(b); nTris.Add(c);
            }

            var mesh = new Mesh();
            mesh.indexFormat = m > 65000 ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.vertices = nVerts;
            if (nNorms != null) mesh.normals = nNorms;
            if (nUvs != null) mesh.uv = nUvs;
            if (nTans != null) mesh.tangents = nTans;
            if (nWeights != null)
            {
                mesh.boneWeights = nWeights;
                if (src.bindposes != null && src.bindposes.Length > 0) mesh.bindposes = src.bindposes;
            }
            mesh.triangles = nTris.ToArray();
            mesh.RecalculateBounds();
            outTris = nTris.Count / 3;
            outVerts = m;
            return mesh;
        }
    }
}
