using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace MorionEditor
{
    // GOAL 14 playtest round 1 HUD fixes (from Builds/play1 captures):
    // - StatsText first line clipped at top -> explicit rect + backing panel + outline
    // - HelpText wrapped to a clipped 3rd line -> explicit 2-line stretch rect
    // - Minimap fixed 256px square dominates at 720p -> 176px, margin 14
    // - CanvasScaler ConstantPixelSize -> ScaleWithScreenSize (1920x1080 ref) for consistent layout
    // - Camera follow distance 9 -> 6.5 for tighter framing at the new walk speed
    public static class HudFix
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        public static void Apply()
        {
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var canvasGo = GameObject.Find("HUDCanvas");
            if (canvasGo == null) { Debug.LogError("[HUDFIX] HUDCanvas missing"); return; }
            var scaler = canvasGo.GetComponent<CanvasScaler>();
            if (scaler != null)
            {
                scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                scaler.referenceResolution = new Vector2(1920, 1080);
                scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
                scaler.matchWidthOrHeight = 0.5f;
                EditorUtility.SetDirty(scaler);
            }

            var hud = Object.FindAnyObjectByType<Morion.HudController>();
            if (hud != null)
            {
                StyleRect(hud.StatsText, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -14), new Vector2(470, 156), TextAnchor.UpperLeft);
                AddOutline(hud.StatsText);
                AddStatsBackground(hud.StatsText);
                StyleRect(hud.LogText, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 132), new Vector2(900, 34), TextAnchor.LowerCenter);
                AddOutline(hud.LogText);
                StyleRect(hud.HelpText, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -12), new Vector2(1040, 44), TextAnchor.UpperCenter); // round 6: top center, hotbar owns the bottom edge
                AddOutline(hud.HelpText);
                if (hud.HelpText != null) hud.HelpText.fontSize = 13;
            }

            // Inventory detail: taller rect + smaller font so the enhance line/footer are not clipped.
            var inv = Object.FindAnyObjectByType<Morion.InventoryUI>();
            if (inv != null && inv.DetailText != null)
            {
                var rt = inv.DetailText.rectTransform;
                rt.anchoredPosition = new Vector2(166, -415);
                rt.sizeDelta = new Vector2(810, 175);
                inv.DetailText.fontSize = 15;
                EditorUtility.SetDirty(rt);
                Debug.Log("[HUDFIX] inventory detail rect resized");
            }

            var minimap = GameObject.Find("HUDCanvas/MinimapFrame");
            if (minimap != null)
            {
                var rt = minimap.GetComponent<RectTransform>();
                rt.anchorMin = rt.anchorMax = new Vector2(1, 1);
                rt.pivot = new Vector2(1, 1);
                rt.anchoredPosition = new Vector2(-14, -14);
                rt.sizeDelta = new Vector2(176, 176);
                EditorUtility.SetDirty(rt);
                Debug.Log("[HUDFIX] minimap 176px");
            }

            var follow = Object.FindAnyObjectByType<Morion.Camera.QuarterViewCamera>();
            if (follow != null)
            {
                follow.Distance = 6.5f;
                EditorUtility.SetDirty(follow);
                Debug.Log($"[HUDFIX] camera distance -> 6.5 (was set in scene)");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[HUDFIX] scene saved");
        }

        static void StyleRect(Text t, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 pos, Vector2 size, TextAnchor align)
        {
            if (t == null) return;
            var rt = t.rectTransform;
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax; rt.pivot = pivot;
            rt.anchoredPosition = pos; rt.sizeDelta = size;
            t.alignment = align;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            t.verticalOverflow = VerticalWrapMode.Truncate;
            EditorUtility.SetDirty(rt);
            Debug.Log($"[HUDFIX] {t.gameObject.name} rect anchor={anchorMin} pos={pos} size={size}");
        }

        static void AddOutline(Text t)
        {
            if (t == null) return;
            var o = t.GetComponent<Outline>();
            if (o == null) o = t.gameObject.AddComponent<Outline>();
            o.effectColor = new Color(0f, 0f, 0f, 0.55f);
            o.effectDistance = new Vector2(1.2f, 1.2f);
            EditorUtility.SetDirty(o);
        }

        static void AddStatsBackground(Text stats)
        {
            if (stats == null) return;
            var parent = stats.transform.parent;
            var existing = parent != null ? parent.Find("StatsBg") : null;
            if (existing != null) Object.DestroyImmediate(existing.gameObject);
            var go = new GameObject("StatsBg", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(parent, false);
            go.transform.SetSiblingIndex(stats.transform.GetSiblingIndex());
            var bg = go.GetComponent<Image>();
            bg.color = new Color(0.04f, 0.05f, 0.10f, 0.55f);
            bg.raycastTarget = false;
            var rt = (RectTransform)go.transform;
            var srt = stats.rectTransform;
            rt.anchorMin = new Vector2(0, 1); rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
            rt.anchoredPosition = srt.anchoredPosition + new Vector2(-8, 8);
            rt.sizeDelta = srt.sizeDelta + new Vector2(16, 16);
            EditorUtility.SetDirty(rt);
            Debug.Log("[HUDFIX] stats background added");
        }
    }
}
