using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MorionEditor
{
    // Second part of the visual pass (called by VisualUpgrade.Apply): removes the base discs baked into tree and
    // rock models, clears the paths, smooths the bushes and grades the colours. Source models are never modified;
    // trimmed meshes are written to Art/Decimated.
    public static class VisualPolish
    {
        const string OutDir = "Assets/Morion/Art/Decimated";

        public static void Run()
        {
            TrimBases("TreeHD_", "TreeNoBase", 0.075f);
            TrimBases("RockHD_", "RockNoBase", 0.16f);
            ClearPathProps();
            CleanScatter("FieldBushHD", true);
            CleanScatter("FieldBushWestHD", true);
            CleanScatter("FieldGrassHD", true);
            CleanScatter("FieldGrassWestHD", true);
            Grade();
        }

        // Rebuilds trimmed tree/rock and cleaned scatter meshes from updated source FBXs without touching lighting or grade.
        public static void RefreshMeshes()
        {
            const string scenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
            var scene = UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            TrimBases("TreeHD_", "TreeNoBase", 0.075f);
            TrimBases("RockHD_", "RockNoBase", 0.16f);
            CleanScatter("FieldBushHD", true);
            CleanScatter("FieldBushWestHD", true);
            CleanScatter("FieldGrassHD", true);
            CleanScatter("FieldGrassWestHD", true);
            AssetDatabase.SaveAssets();
            UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(scene);
            UnityEditor.SceneManagement.EditorSceneManager.SaveScene(scene, scenePath);
            WindSetup.ApplyWind();
            Debug.Log("[POLISH] RefreshMeshes saved + wind restored");
        }

        public static void CaptureAuditCloseups()
        {
            const string scenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
            UnityEditor.SceneManagement.EditorSceneManager.OpenScene(scenePath, UnityEditor.SceneManagement.OpenSceneMode.Single);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var oldPos = camGo.transform.position; var oldRot = camGo.transform.rotation;
            var targets = new[] { "ShopStall", "Villager", "CaveHD", "Slime" };
            var rt = new RenderTexture(640, 480, 24);
            var tex = new Texture2D(640, 480, TextureFormat.RGB24, false);
            foreach (var name in targets)
            {
                var go = GameObject.Find(name);
                if (go == null) continue;
                var rs = go.GetComponentsInChildren<Renderer>();
                if (rs.Length == 0) continue;
                var b = rs[0].bounds;
                for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
                float d = Mathf.Max(b.extents.magnitude * 2.2f, 2.2f);
                camGo.transform.position = b.center + new Vector3(0.4f, 0.45f, -0.85f).normalized * d;
                camGo.transform.LookAt(b.center);
                cam.targetTexture = rt;
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, 640, 480), 0, 0); tex.Apply();
                RenderTexture.active = null; cam.targetTexture = null;
                var outPath = System.IO.Path.GetFullPath(System.IO.Path.Combine(Application.dataPath, "..", $"Preview_audit_{name}.png"));
                System.IO.File.WriteAllBytes(outPath, tex.EncodeToPNG());
                Debug.Log($"[AUDITSHOT] {name} -> {outPath}");
            }
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            camGo.transform.SetPositionAndRotation(oldPos, oldRot);
        }

        static bool OnPath(Vector3 p, float margin)
        {
            bool northSouth = Mathf.Abs(p.x) < 1.9f + margin && Mathf.Abs(p.z) < 15f + margin;
            bool eastWest = p.x > -33f - margin && p.x < -1f + margin && Mathf.Abs(p.z + 2f) < 1.6f + margin;
            return northSouth || eastWest;
        }

        static Color32[] ReadPixels(Texture tex, out int w, out int h)
        {
            w = h = 512;
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            Graphics.Blit(tex, rt);
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var copy = new Texture2D(w, h, TextureFormat.RGBA32, false);
            copy.ReadPixels(new Rect(0, 0, w, h), 0, 0); copy.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = copy.GetPixels32();
            Object.DestroyImmediate(copy);
            return px;
        }

        static Mesh SourceMesh(MeshFilter mf)
        {
            var src = PrefabUtility.GetCorrespondingObjectFromSource(mf);
            return src != null ? src.sharedMesh : null;
        }

        static Mesh SaveMesh(Mesh mesh, string name)
        {
            string path = $"{OutDir}/{name}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing == null) { AssetDatabase.CreateAsset(mesh, path); return mesh; }
            EditorUtility.CopySerialized(mesh, existing);
            EditorUtility.SetDirty(existing);
            return existing;
        }

        // The disc is the low, grass-coloured part of the model: drop triangles that are both.
        static void TrimBases(string prefix, string assetName, float maxHeight01)
        {
            var filters = Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None)
                .Where(f => Owner(f.transform, prefix) != null).ToArray();
            var done = new Dictionary<Mesh, Mesh>();
            foreach (var mf in filters)
            {
                var source = SourceMesh(mf);
                if (source == null) continue;
                if (!done.TryGetValue(source, out var trimmed))
                {
                    var mat = mf.GetComponent<MeshRenderer>().sharedMaterial;
                    var tex = mat != null ? (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") != null ? mat.GetTexture("_BaseMap") : mat.mainTexture) : null;
                    if (tex == null) { Debug.LogWarning("[POLISH] no texture on " + mf.name); continue; }
                    var px = ReadPixels(tex, out int w, out int h);
                    var verts = source.vertices;
                    var uv = source.uv;
                    var heights = verts.Select(v => mf.transform.TransformPoint(v).y).ToArray();
                    float min = heights.Min(), size = heights.Max() - min;
                    trimmed = Object.Instantiate(source);
                    int removed = 0;
                    for (int s = 0; s < source.subMeshCount; s++)
                    {
                        var tris = source.GetTriangles(s);
                        var keep = new List<int>(tris.Length);
                        for (int i = 0; i < tris.Length; i += 3)
                        {
                            int a = tris[i], b = tris[i + 1], c = tris[i + 2];
                            float height01 = ((heights[a] + heights[b] + heights[c]) / 3f - min) / size;
                            bool drop = height01 < maxHeight01 * 0.35f;
                            if (!drop && height01 < maxHeight01)
                            {
                                var t = (uv[a] + uv[b] + uv[c]) / 3f;
                                var col = px[Mathf.Clamp((int)(Mathf.Repeat(t.y, 1f) * h), 0, h - 1) * w + Mathf.Clamp((int)(Mathf.Repeat(t.x, 1f) * w), 0, w - 1)];
                                drop = col.g > col.r * 0.88f && col.g > col.b * 1.25f;
                            }
                            if (drop) { removed++; continue; }
                            keep.Add(a); keep.Add(b); keep.Add(c);
                        }
                        trimmed.SetTriangles(keep, s);
                    }
                    trimmed.name = assetName + done.Count;
                    trimmed = SaveMesh(trimmed, assetName + done.Count);
                    done[source] = trimmed;
                    Debug.Log($"[POLISH] {assetName}: removed {removed} base triangles");
                }
                mf.sharedMesh = trimmed;
                // trees sway at runtime, so they must not be baked into a static batch
                if (prefix == "TreeHD_") GameObjectUtility.SetStaticEditorFlags(mf.gameObject, 0);
            }
            if (prefix == "TreeHD_")
                foreach (var f in filters)
                {
                    var owner = Owner(f.transform, prefix);
                    GameObjectUtility.SetStaticEditorFlags(owner.gameObject, 0);
                }
        }

        static Transform Owner(Transform t, string prefix)
        {
            for (; t != null; t = t.parent) if (t.name.StartsWith(prefix)) return t;
            return null;
        }

        static void ClearPathProps()
        {
            int n = 0;
            foreach (var t in Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (!t.name.StartsWith("TreeHD_") && !t.name.StartsWith("RockHD_")) continue;
                var r = t.GetComponentInChildren<Renderer>();
                if (r != null && OnPath(r.bounds.center, 1.3f)) { t.gameObject.SetActive(false); n++; }
            }
            Debug.Log($"[POLISH] props moved off the paths={n}");
        }

        // The bushes/grass are one merged mesh each: drop the connected clumps that sit on a path.
        static void CleanScatter(string holderName, bool smooth)
        {
            var holder = GameObject.Find(holderName);
            if (holder == null) return;
            int index = 0;
            foreach (var mf in holder.GetComponentsInChildren<MeshFilter>())
            {
                var source = SourceMesh(mf);
                if (source == null) continue;
                var verts = source.vertices;
                var weld = new int[verts.Length];
                var byPos = new Dictionary<Vector3Int, int>();
                var size = source.bounds.size;
                float cell = Mathf.Max(size.x, Mathf.Max(size.y, size.z)) / 40000f;
                for (int i = 0; i < verts.Length; i++)
                {
                    var key = Vector3Int.RoundToInt(verts[i] / cell);
                    if (!byPos.TryGetValue(key, out int first)) byPos[key] = first = i;
                    weld[i] = first;
                }
                var parent = Enumerable.Range(0, verts.Length).ToArray();
                int Find(int x) { while (parent[x] != x) x = parent[x] = parent[parent[x]]; return x; }
                var all = source.triangles;
                for (int i = 0; i < all.Length; i += 3)
                {
                    int a = Find(weld[all[i]]);
                    parent[Find(weld[all[i + 1]])] = a;
                    parent[Find(weld[all[i + 2]])] = a;
                }
                var sum = new Dictionary<int, Vector3>();
                var count = new Dictionary<int, int>();
                for (int i = 0; i < verts.Length; i++)
                {
                    int root = Find(weld[i]);
                    sum.TryGetValue(root, out var s); count.TryGetValue(root, out var c);
                    sum[root] = s + mf.transform.TransformPoint(verts[i]); count[root] = c + 1;
                }
                var mesh = Object.Instantiate(source);
                int removed = 0;
                for (int sub = 0; sub < source.subMeshCount; sub++)
                {
                    var tris = source.GetTriangles(sub);
                    var keep = new List<int>(tris.Length);
                    for (int i = 0; i < tris.Length; i += 3)
                    {
                        int root = Find(weld[tris[i]]);
                        if (OnPath(sum[root] / count[root], 0.5f)) { removed++; continue; }
                        keep.Add(tris[i]); keep.Add(tris[i + 1]); keep.Add(tris[i + 2]);
                    }
                    mesh.SetTriangles(keep, sub);
                }
                if (smooth)
                {
                    // blend each normal toward "outward from the clump" so leaves read as one soft ball, not facets
                    var normals = source.normals;
                    for (int i = 0; i < verts.Length; i++)
                    {
                        int root = Find(weld[i]);
                        Vector3 outward = mf.transform.InverseTransformDirection(mf.transform.TransformPoint(verts[i]) - sum[root] / count[root]).normalized;
                        normals[i] = Vector3.Slerp(normals[i], outward, 0.75f).normalized;
                    }
                    mesh.normals = normals;
                    // the decimated UVs show up as shards: remap each clump onto a seamless leaf texture
                    var uvs = new Vector2[verts.Length];
                    for (int i = 0; i < verts.Length; i++)
                    {
                        int root = Find(weld[i]);
                        Vector3 rel = mf.transform.TransformPoint(verts[i]) - sum[root] / count[root];
                        uvs[i] = new Vector2(rel.x + rel.y * 0.6f, rel.z + rel.y * 0.6f) * 0.95f;
                    }
                    mesh.uv = uvs;
                }
                string name = $"{holderName}_clean{index++}";
                mesh.name = name;
                mf.sharedMesh = SaveMesh(mesh, name);
                if (smooth)
                {
                    var renderer = mf.GetComponent<MeshRenderer>();
                    var leaf = LeafMaterial();
                    renderer.sharedMaterials = Enumerable.Repeat(leaf, renderer.sharedMaterials.Length).ToArray();
                }
                Debug.Log($"[POLISH] {holderName}: removed {removed} triangles on paths, smoothed={smooth}");
            }
        }

        static Material LeafMaterial()
        {
            const string matPath = "Assets/Morion/Materials/BushLeaves.mat";
            const string texPath = "Assets/Morion/Art/Ground/MorionBush_leaves.png";
            var imp = (TextureImporter)AssetImporter.GetAtPath(texPath);
            if (imp.anisoLevel != 4) { imp.anisoLevel = 4; imp.wrapMode = TextureWrapMode.Repeat; imp.SaveAndReimport(); }
            var mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(mat, matPath);
            }
            mat.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(texPath));
            mat.SetFloat("_Smoothness", 0.05f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        static void Grade()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>("Assets/Morion/Art/PostProfile.asset");
            if (profile == null) throw new System.Exception("[POLISH] post profile missing");
            T Get<T>() where T : VolumeComponent
            {
                if (profile.TryGet(out T c)) return c;
                c = profile.Add<T>();
                c.name = typeof(T).Name;
                AssetDatabase.AddObjectToAsset(c, profile);
                return c;
            }
            var bloom = Get<Bloom>();
            bloom.threshold.Override(0.95f); bloom.intensity.Override(0.75f); bloom.scatter.Override(0.68f);
            bloom.tint.Override(new Color(1f, 0.93f, 0.82f));
            var color = Get<ColorAdjustments>();
            color.postExposure.Override(0.08f); color.contrast.Override(11f); color.saturation.Override(9f);
            var white = Get<WhiteBalance>();
            white.temperature.Override(7f); white.tint.Override(2f);
            var split = Get<ShadowsMidtonesHighlights>();
            split.shadows.Override(new Vector4(0.95f, 0.98f, 1.1f, 0f));      // cool shadows
            split.highlights.Override(new Vector4(1.06f, 1.02f, 0.94f, 0f));  // warm sunlight
            Get<Vignette>().intensity.Override(0.26f);
            EditorUtility.SetDirty(profile);

            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            cam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            Debug.Log($"[POLISH] colour grade applied, components={profile.components.Count}");
        }
    }
}
