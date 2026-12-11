using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Morion;
using Morion.Systems;

namespace MorionEditor
{
    // GOAL 13 preview captures: enhanced inventory + monster codex (editor only, scene is not saved).
    public static class Goal13Captures
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        public static void CaptureAll()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var catalog = ItemCatalog.Load();

            // Inventory with enhanced items (iron_longsword +6 selected, sword +7 worn).
            var inv = Object.FindAnyObjectByType<InventoryUI>();
            if (inv == null) { Debug.LogError("[G13] InventoryUI not found in scene"); return; }
            var st = new GameState { Level = 5, Gold = 1200 };
            st.Equip(Item(catalog, "novice_sword", 80, 7), out _);
            st.Equip(Item(catalog, "novice_shield", 55), out _);
            st.Equip(Item(catalog, "traveler_tunic", 62), out _);
            st.Inventory.Add(Item(catalog, "iron_longsword", 78, 6));
            st.Inventory.Add(Item(catalog, "fox_charm", 64));
            st.Inventory.Add(Item(catalog, "moonlit_blade", 90, 3));
            st.Inventory.Add(Item(catalog, "leaf_circlet", 88));
            inv.ShowPreview(st, 0);
            Render("Preview_inventory_enhance.png");
            inv.SetOpen(false);

            // Codex with some kills recorded (boss undiscovered).
            var codexState = new GameState();
            for (int i = 0; i < 12; i++) codexState.RecordKill("slime");
            for (int i = 0; i < 3; i++) codexState.RecordKill("fox");
            for (int i = 0; i < 5; i++) codexState.RecordKill("shroom");
            var codex = CodexUI.Ensure();
            codex.Open(codexState);
            Render("Preview_codex.png");
            codex.Close();

            Debug.Log("[G13] captures done (scene not saved)");
        }

        static ItemInstance Item(ItemCatalog catalog, string id, int quality, int enhance = 0)
        {
            var it = catalog.Create(id, quality);
            if (it != null) it.Enhance = enhance;
            return it;
        }

        static void Render(string fileName)
        {
            var canvas = GameObject.Find("HUDCanvas")?.GetComponent<Canvas>();
            var cam = GameObject.Find("Main Camera")?.GetComponent<Camera>();
            if (canvas == null || cam == null) { Debug.LogError("[G13] canvas/camera missing"); return; }
            var prevMode = canvas.renderMode;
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
            canvas.renderMode = prevMode;
            string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", fileName));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Debug.Log($"[G13] capture {png}");
        }
    }
}
