using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Morion.Systems;

namespace MorionEditor
{
    // GOAL 14 sky: assign the Morion/GradientSky material as the scene skybox; DayNightCycle
    // drives its colors every frame at runtime. Captures render noon/dusk/night (scene not saved).
    public static class SkySetup
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string MatPath = "Assets/Morion/Materials/MorionSky.mat";

        public static void ApplySky()
        {
            var shader = Shader.Find("Morion/GradientSky");
            if (shader == null) { Debug.LogError("[SKY] Morion/GradientSky shader not found"); return; }
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                mat = new Material(shader) { name = "MorionSky" };
                AssetDatabase.CreateAsset(mat, MatPath);
            }
            else if (mat.shader != shader) mat.shader = shader;
            RenderSettings.skybox = mat;
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[SKY] skybox assigned {MatPath}");
        }

        public static void CaptureSky()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var cam = GameObject.Find("Main Camera")?.GetComponent<Camera>();
            var cycle = Object.FindAnyObjectByType<DayNightCycle>();
            if (cam == null || cycle == null) { Debug.LogError("[SKY] camera/cycle missing"); return; }
            var player = GameObject.Find("Player");
            var sun = GameObject.Find("Sun")?.transform;
            var basePos = player != null ? player.transform.position : Vector3.zero;
            foreach (var (label, t) in new[] { ("noon", 0.25f), ("dusk", 0.5f), ("night", 0.75f) })
            {
                cycle.Apply(t);
                if (sun != null)
                {
                    Vector3 sunDir = -sun.forward; sunDir.y = 0f; sunDir.Normalize();
                    cam.transform.position = basePos + Vector3.up * 1.7f - sunDir * 7f;
                    cam.transform.LookAt(basePos + Vector3.up * 1.1f + sunDir * 18f);
                }
                Render(cam, $"Preview_sky_{label}.png");
            }
            cycle.Apply(0.08f);
            Debug.Log("[SKY] captures done (scene not saved)");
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
            Debug.Log($"[SKY] capture {png}");
        }
    }
}
