using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Morion.Combat;
using Morion.Data;

namespace MorionEditor
{
    // Hit feel: additive flash/spark materials, HitFeel.asset, HitFeedback in the scene, before/after capture.
    public static class FeelSetup
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string FeelFolder = "Assets/Morion/Resources/MorionFeel";

        static Material Additive(string shader, string path, Color c)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (m == null) { m = new Material(Shader.Find(shader)); AssetDatabase.CreateAsset(m, path); }
            m.shader = Shader.Find(shader);
            m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f);
            m.SetFloat("_SrcBlend", (float)BlendMode.One); m.SetFloat("_DstBlend", (float)BlendMode.One);
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One); m.SetFloat("_DstBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_ZWrite", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        public static void Run()
        {
            if (!AssetDatabase.IsValidFolder(FeelFolder)) AssetDatabase.CreateFolder("Assets/Morion/Resources", "MorionFeel");
            var flash = Additive("Universal Render Pipeline/Unlit", $"{FeelFolder}/HitFlashWhite.mat", new Color(0.42f, 0.42f, 0.42f, 1f));
            var flashRed = Additive("Universal Render Pipeline/Unlit", $"{FeelFolder}/HitFlashRed.mat", new Color(0.55f, 0.05f, 0.05f, 1f));
            var spark = Additive("Universal Render Pipeline/Particles/Unlit", $"{FeelFolder}/HitSpark.mat", Color.white);

            string dataPath = $"{FeelFolder}/HitFeel.asset";
            var data = AssetDatabase.LoadAssetAtPath<HitFeelData>(dataPath);
            if (data == null) { data = ScriptableObject.CreateInstance<HitFeelData>(); AssetDatabase.CreateAsset(data, dataPath); }
            data.SparkSize = 0.2f; data.SparkSpeed = 5f;
            data.FlashMaterial = flash; data.PlayerFlashMaterial = flashRed; data.SparkMaterial = spark;
            EditorUtility.SetDirty(data);
            AssetDatabase.SaveAssets();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            data = AssetDatabase.LoadAssetAtPath<HitFeelData>(dataPath);
            var sys = GameObject.Find("Systems") ?? new GameObject("Systems");
            var fb = sys.GetComponent<HitFeedback>() ?? sys.AddComponent<HitFeedback>();
            fb.Data = data;
            EditorUtility.SetDirty(fb);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[FEEL] data={dataPath} flash={flash.shader.name} spark={spark.shader.name} systems={sys.name}");

            Capture(data);
        }

        // Edit mode: no Update/coroutines, so apply flash + burst directly and simulate the sparks a few frames.
        static void Capture(HitFeelData data)
        {
            URPSetup.ConvertMaterials();
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            var target = Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude)
                .First(a => a.Data != null && a.Data.Id == "fox").GetComponent<Combatant>();
            var go = new GameObject("FeelPreview");
            var fb = go.AddComponent<HitFeedback>();
            fb.Data = data;
            var center = HitFeedback.HitPoint(target);
            cam.transform.position = center + new Vector3(1.6f, 0.9f, 2.2f);
            cam.transform.LookAt(center);

            Shot(cam, "Preview_hit_before.png");
            fb.FlashRenderers(target, data.FlashMaterial);
            fb.Burst(center, data.SparksCrit, data.CritColor);
            fb.Sparks.Simulate(0.06f, true, false, false);
            Shot(cam, "Preview_hit_after.png");
            Debug.Log($"[FEEL] capture flashes={fb.ActiveFlashes} sparks={fb.Sparks.particleCount}");
        }

        static void Shot(Camera cam, string file)
        {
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
