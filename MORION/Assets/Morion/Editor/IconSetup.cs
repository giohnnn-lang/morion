using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Morion;
using Morion.Data;
using Morion.Systems;

namespace MorionEditor
{
    // Item/skill icons (Gemini sheets sliced by Tools/slice_icons.py into Resources/MorionIcons):
    // import settings, Icon fields on the SO assets, inventory UI rebuild, hotbar capture.
    public static class IconSetup
    {
        const string IconRoot = "Assets/Morion/Resources/MorionIcons";
        const string SkillFolder = "Assets/Morion/Resources/MorionSkills";
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        public static Texture2D LoadIcon(string kind, string id)
        {
            var t = AssetDatabase.LoadAssetAtPath<Texture2D>($"{IconRoot}/{kind}/{id}.png");
            if (t == null) Debug.LogWarning($"[ICONS] missing {kind}/{id}");
            return t;
        }

        public static void Run()
        {
            int imported = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { IconRoot }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var ti = (TextureImporter)AssetImporter.GetAtPath(path);
                ti.textureType = TextureImporterType.Default;
                ti.alphaIsTransparency = true;
                ti.mipmapEnabled = true;
                ti.wrapMode = TextureWrapMode.Clamp;
                ti.maxTextureSize = 256;
                ti.textureCompression = TextureImporterCompression.CompressedHQ;
                ti.SaveAndReimport();
                imported++;
            }

            int skills = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:SkillData", new[] { SkillFolder }))
            {
                var s = AssetDatabase.LoadAssetAtPath<SkillData>(AssetDatabase.GUIDToAssetPath(guid));
                s.Icon = LoadIcon("Skills", s.Id);
                if (s.Icon != null) skills++;
                EditorUtility.SetDirty(s);
            }
            AssetDatabase.SaveAssets();
            Debug.Log($"[ICONS] imported={imported} skillIcons={skills}");

            ItemSetup.Run(); // item assets get Icon, inventory UI rebuilt, Preview_inventory.png
            CaptureHotbar();
        }

        static void CaptureHotbar()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var caster = Object.FindAnyObjectByType<SkillCaster>();
            var canvas = GameObject.Find("HUDCanvas").GetComponent<Canvas>();
            var st = new GameState { Level = 3, CurrentMP = 14f };
            st.EnsureDefaultJob(JobDefinitions.CreateAll());
            caster.PreviewHotbar(st, "power_slash", 3.2f);

            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam;
            canvas.planeDistance = 1f;
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            Canvas.ForceUpdateCanvases();
            for (int w = 0; w < 4; w++) cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Preview_hotbar.png"));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Debug.Log($"[ICONS] hotbar slots={caster.HotbarSlotCount} capture {png}");
            // not saved: the hotbar row is built at runtime
        }
    }
}
