using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MorionEditor
{
    // GOAL 14 graphics: swap grass/bush/tree materials to Morion/WindLit (URP Lit + vertex wind sway).
    // Clones each source material (preserving texture/props/keywords), sets sway params per category,
    // and reassigns renderers in the scene. Idempotent.
    public static class WindSetup
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string MatFolder = "Assets/Morion/Materials";

        static string CategoryOf(GameObject go)
        {
            for (var t = go.transform; t != null; t = t.parent)
            {
                if (t.name.StartsWith("FieldGrass")) return "grass";
                if (t.name.StartsWith("FieldBush")) return "bush";
                if (t.name.StartsWith("TreeHD")) return "tree";
            }
            return null;
        }

        public static void ApplyWind()
        {
            var shader = Shader.Find("Morion/WindLit");
            if (shader == null) { Debug.LogError("[WIND] Morion/WindLit shader not found"); return; }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);

            var byCategory = new Dictionary<string, List<Renderer>>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var cat = CategoryOf(r.gameObject);
                if (cat == null || r.sharedMaterial == null) continue;
                if (!byCategory.TryGetValue(cat, out var list)) byCategory[cat] = list = new List<Renderer>();
                list.Add(r);
            }

            foreach (var kv in byCategory)
            {
                var cat = kv.Key;
                var renderers = kv.Value;
                var done = new Dictionary<Material, Material>();
                int replaced = 0;
                foreach (var r in renderers)
                {
                    var src = r.sharedMaterial;
                    if (src.shader != null && src.shader.name == "Morion/WindLit") continue; // already converted
                    if (!done.TryGetValue(src, out var clone))
                    {
                        clone = MakeWindClone(src, shader, cat, r);
                        done[src] = clone;
                    }
                    if (clone != null) { r.sharedMaterial = clone; replaced++; }
                }
                Debug.Log($"[WIND] {cat}: renderers={renderers.Count} materials={done.Count} reassigned={replaced}");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[WIND] scene saved");
        }

        static Material MakeWindClone(Material src, Shader windShader, string category, Renderer sample)
        {
            string path = $"{MatFolder}/Wind_{category}_{src.name}.mat";
            if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) AssetDatabase.DeleteAsset(path);
            var clone = new Material(windShader) { name = $"Wind_{category}_{src.name}" };
            clone.CopyPropertiesFromMaterial(src);
            // Standard -> URP Lit property name mapping (FBX sub-materials may be Standard).
            MapTex(src, clone, "_MainTex", "_BaseMap");
            MapTex(src, clone, "_MetallicGlossMap", "_MetallicGlossMap");
            MapTex(src, clone, "_SpecGlossMap", "_SpecGlossMap");
            MapTex(src, clone, "_EmissionMap", "_EmissionMap");
            if (src.HasProperty("_Color") && clone.HasProperty("_BaseColor")) clone.SetColor("_BaseColor", src.GetColor("_Color"));
            if (src.HasProperty("_Metallic") && clone.HasProperty("_Metallic")) clone.SetFloat("_Metallic", src.GetFloat("_Metallic"));
            if (src.HasProperty("_Glossiness") && clone.HasProperty("_Smoothness")) clone.SetFloat("_Smoothness", src.GetFloat("_Glossiness"));
            foreach (var kw in src.shaderKeywords) clone.EnableKeyword(kw);
            clone.renderQueue = src.renderQueue;

            // Sway uniforms are WORLD-space (shader displaces world position): amp in meters,
            // height = world height at which sway saturates. FBX local axes/units vary per mesh.
            float amp, localH;
            switch (category)
            {
                case "grass": amp = 0.05f; localH = 0.55f; break;
                case "bush": amp = 0.04f; localH = 1.2f; break;
                default: amp = 0.12f; localH = 5.2f; break;
            }
            clone.SetFloat("_SwayAmp", amp);
            clone.SetFloat("_SwayHeight", localH);
            AssetDatabase.CreateAsset(clone, path);
            Debug.Log($"[WIND] clone {src.name} ({src.shader?.name}) -> {path} sway amp={amp} h={localH:F2} tex={(clone.mainTexture != null)}");
            return clone;
        }

        static void MapTex(Material src, Material dst, string from, string to)
        {
            if (src.HasProperty(from) && dst.HasProperty(to))
            {
                var t = src.GetTexture(from);
                if (t != null) dst.SetTexture(to, t);
            }
        }

        // Separate-session fixup: SetFloat during ApplyWind's creation session can be dropped
        // while the custom shader is still compiling; set+verify values on the saved assets here.
        public static void FixSwayValues()
        {
            var specs = new[]
            {
                ("Wind_grass_BushLeaves", 0.05f, 0.55f),
                ("Wind_bush_BushLeaves", 0.04f, 1.2f),
                ("Wind_tree_tripo_mat_01a25f8e", 0.12f, 5.2f),
            };
            foreach (var (name, amp, h) in specs)
            {
                var m = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/{name}.mat");
                if (m == null) { Debug.LogError($"[WIND] missing {name}"); continue; }
                m.SetFloat("_SwayAmp", amp);
                m.SetFloat("_SwayHeight", h);
                EditorUtility.SetDirty(m);
                Debug.Log($"[WIND] fix {name}: readback amp={m.GetFloat("_SwayAmp")} h={m.GetFloat("_SwayHeight")}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        public static void DiagProps()
        {
            var shader = Shader.Find("Morion/WindLit");
            Debug.Log($"[WIND] shader={(shader != null)} propCount={(shader != null ? shader.GetPropertyCount().ToString() : "n/a")}");
            if (shader != null)
                for (int i = 0; i < shader.GetPropertyCount(); i++)
                {
                    string n = shader.GetPropertyName(i);
                    if (n.Contains("Sway") || n.Contains("Base")) Debug.Log($"[WIND] prop {n}");
                }
            var mat = AssetDatabase.LoadAssetAtPath<Material>($"{MatFolder}/Wind_grass_BushLeaves.mat");
            if (mat != null)
                Debug.Log($"[WIND] mat shader={mat.shader?.name} hasSway={mat.HasProperty("_SwayAmp")} amp={(mat.HasProperty("_SwayAmp") ? mat.GetFloat("_SwayAmp").ToString() : "noprop")}");
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var cat = CategoryOf(r.gameObject);
                if (cat == null) continue;
                var mf = r.GetComponent<MeshFilter>();
                string mn = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "nomesh";
                var lb = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.zero;
                Debug.Log($"[WIND] sample cat={cat} go={r.gameObject.name} mesh={mn} lossyScale={r.transform.lossyScale} localBounds={lb} worldBounds={r.bounds.size}");
                break; // first per category handled below via loop order guard
            }
            foreach (var want in new[] { "grass", "bush", "tree" })
            {
                foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
                {
                    if (CategoryOf(r.gameObject) != want) continue;
                    var mf = r.GetComponent<MeshFilter>();
                    string mn = mf != null && mf.sharedMesh != null ? mf.sharedMesh.name : "nomesh";
                    var lb = mf != null && mf.sharedMesh != null ? mf.sharedMesh.bounds.size : Vector3.zero;
                    Debug.Log($"[WIND] first-{want} go={r.gameObject.name} mesh={mn} lossyScale={r.transform.lossyScale} localBounds={lb} worldBounds={r.bounds.size}");
                    break;
                }
            }
        }

        // Static-frame A/B evidence: same camera, sway amplitude 0 vs normal (shape difference = displacement).
        public static void CaptureWind()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var cam = GameObject.Find("Main Camera")?.GetComponent<Camera>();
            if (cam == null) { Debug.LogError("[WIND] camera missing"); return; }
            var mats = new List<Material>();
            foreach (var r in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var cat = CategoryOf(r.gameObject);
                // focus on grass + trees in the opening view
                if ((cat == "grass" || cat == "tree") && r.sharedMaterial != null && r.sharedMaterial.HasProperty("_SwayAmp")
                    && !mats.Contains(r.sharedMaterial)) mats.Add(r.sharedMaterial);
            }
            var saved = new List<float>();
            foreach (var m in mats) { saved.Add(m.GetFloat("_SwayAmp")); m.SetFloat("_SwayAmp", 0f); }
            Render(cam, "Preview_wind_off.png");
            for (int i = 0; i < mats.Count; i++) mats[i].SetFloat("_SwayAmp", saved[i]);
            Render(cam, "Preview_wind_on.png");
            Debug.Log($"[WIND] captures done mats={mats.Count} (scene not saved)");
        }

        static void Render(Camera cam, string fileName)
        {
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            for (int w = 0; w < 4; w++) cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", fileName));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Debug.Log($"[WIND] capture {png}");
        }
    }
}
