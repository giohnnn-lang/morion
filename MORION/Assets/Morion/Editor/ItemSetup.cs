using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Morion;
using Morion.Data;
using Morion.Systems;

namespace MorionEditor
{
    // GOAL 3: item catalog assets, monster loot tables, quest/chest rewards, inventory UI, capture.
    public static class ItemSetup
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string ItemFolder = "Assets/Morion/Resources/MorionItems";
        const string DataFolder = "Assets/Morion/Data";

        static LootEntry L(string id, float chance, int qMin, int qMax) =>
            new LootEntry { ItemId = id, Chance = chance, QualityMin = qMin, QualityMax = qMax };

        public static void Run()
        {
            // 1) Item assets (update in place so GUIDs stay stable)
            if (!AssetDatabase.IsValidFolder(ItemFolder)) AssetDatabase.CreateFolder("Assets/Morion/Resources", "MorionItems");
            int items = 0;
            foreach (var def in ItemDefinitions.CreateAll())
            {
                string path = $"{ItemFolder}/{def.Id}.asset";
                var existing = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                if (existing != null) { EditorUtility.CopySerialized(def, existing); existing.name = def.Id; EditorUtility.SetDirty(existing); Object.DestroyImmediate(def); }
                else AssetDatabase.CreateAsset(def, path);
                var saved = AssetDatabase.LoadAssetAtPath<ItemData>(path);
                saved.Icon = IconSetup.LoadIcon("Items", saved.Id);
                EditorUtility.SetDirty(saved);
                items++;
            }

            // 2) Loot tables on monster assets
            var loot = new (string asset, LootEntry[] entries)[]
            {
                ("Slime", new[] { L("traveler_tunic", 0.15f, 40, 80), L("novice_shield", 0.10f, 50, 90), L("iron_longsword", 0.06f, 40, 75) }),
                ("Fox", new[] { L("fox_charm", 0.20f, 45, 90), L("iron_longsword", 0.12f, 50, 85), L("leaf_circlet", 0.10f, 50, 90) }),
                ("Shroom", new[] { L("mushroom_ring", 0.20f, 45, 90), L("slime_jelly_vest", 0.10f, 50, 85), L("star_staff", 0.06f, 50, 85) }),
                ("BossSlimeKing", new[] { L("kings_mantle", 1f, 70, 100), L("moonlit_blade", 0.5f, 60, 95), L("guardian_shield", 0.5f, 60, 95) }),
            };
            var catalog = new ItemCatalog(AssetDatabase.FindAssets("t:ItemData", new[] { ItemFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(g))));
            foreach (var (asset, entries) in loot)
            {
                var m = AssetDatabase.LoadAssetAtPath<MonsterData>($"{DataFolder}/{asset}.asset");
                if (m == null) throw new System.Exception($"[ITEMS] missing monster asset {asset}");
                foreach (var e in entries)
                    if (catalog.Find(e.ItemId) == null) throw new System.Exception($"[ITEMS] {asset} loot references unknown item {e.ItemId}");
                m.Loot = entries;
                EditorUtility.SetDirty(m);
                Debug.Log($"[ITEMS] loot {m.Id}: {string.Join(", ", entries.Select(e => $"{e.ItemId}@{e.Chance:P0}"))}");
            }

            // 3) Quest reward
            var quest = AssetDatabase.LoadAssetAtPath<QuestData>("Assets/Morion/Resources/Quests/SlimePest.asset");
            if (quest != null) { quest.RewardItemId = "iron_longsword"; quest.RewardItemQuality = 95; EditorUtility.SetDirty(quest); }
            AssetDatabase.SaveAssets();

            // 4) Scene: chest reward + inventory UI
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var chest = Object.FindAnyObjectByType<Interactable>();
            if (chest != null) { chest.RewardItemId = "leaf_circlet"; chest.RewardQuality = 88; chest.RewardGold = 30; EditorUtility.SetDirty(chest); }

            var canvasGo = GameObject.Find("HUDCanvas");
            if (canvasGo == null) throw new System.Exception("[ITEMS] HUDCanvas not found");
            var old = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            if (old != null) Object.DestroyImmediate(old.gameObject);
            var ui = BuildUI(canvasGo.transform);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[ITEMS] items={items} lootTables={loot.Length} questReward={quest?.RewardItemId} chest={chest?.RewardItemId} ui={ui != null}");

            // OpenScene unloaded the item objects loaded earlier; load the catalog again for the capture.
            Capture(canvasGo.GetComponent<Canvas>(), ui, new ItemCatalog(AssetDatabase.FindAssets("t:ItemData", new[] { ItemFolder })
                .Select(g => AssetDatabase.LoadAssetAtPath<ItemData>(AssetDatabase.GUIDToAssetPath(g)))));
        }

        static InventoryUI BuildUI(Transform canvas)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            var root = new GameObject("InventoryUI", typeof(RectTransform));
            root.transform.SetParent(canvas, false);
            var ui = root.AddComponent<InventoryUI>();

            var panel = new GameObject("Panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(root.transform, false);
            var prt = (RectTransform)panel.transform;
            prt.anchorMin = prt.anchorMax = new Vector2(0.5f, 0.5f);
            prt.sizeDelta = new Vector2(1000, 600);
            panel.GetComponent<Image>().color = new Color(0.10f, 0.09f, 0.16f, 0.92f);

            Text MakeText(string name, Vector2 pos, Vector2 size, int fontSize)
            {
                var go = new GameObject(name, typeof(RectTransform), typeof(Text));
                go.transform.SetParent(panel.transform, false);
                var rt = (RectTransform)go.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(0, 1);
                rt.anchoredPosition = pos; rt.sizeDelta = size;
                var t = go.GetComponent<Text>();
                t.font = font; t.fontSize = fontSize; t.color = Color.white; t.supportRichText = true;
                t.alignment = TextAnchor.UpperLeft; t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Truncate;
                return t;
            }
            var title = MakeText("Title", new Vector2(24, -14), new Vector2(900, 36), 26);
            title.text = "<b>인벤토리</b>  <size=16><color=#BBBBBB>I/Esc 닫기 · 방향키/WASD 선택 · Enter 장착 · X 판매 · U 강화</color></size>";
            ui.EquipText = MakeText("Equipped", new Vector2(24, -58), new Vector2(330, 30), 18);
            ui.BagText = MakeText("Bag", new Vector2(370, -58), new Vector2(610, 30), 18);
            ui.DetailText = MakeText("Detail", new Vector2(166, -440), new Vector2(810, 150), 17);
            ui.Panel = panel;
            panel.SetActive(false);
            return ui;
        }

        // Render the canvas through the camera (overlay canvases are not part of Camera.Render).
        static void Capture(Canvas canvas, InventoryUI ui, ItemCatalog catalog)
        {
            var st = new GameState { Level = 3, Gold = 245 };
            st.Equip(catalog.Create("novice_sword", 55), out _);
            st.Equip(catalog.Create("novice_shield", 55), out _);
            st.Equip(catalog.Create("traveler_tunic", 62), out _);
            foreach (var (id, q) in new[] { ("iron_longsword", 78), ("fox_charm", 64), ("slime_jelly_vest", 70), ("moonlit_blade", 90), ("leaf_circlet", 88), ("mushroom_ring", 51) })
                st.Inventory.Add(catalog.Create(id, q));
            ui.ShowPreview(st, 0);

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
            string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Preview_inventory.png"));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Debug.Log($"[ITEMS] capture {png}");
            // scene was saved before the capture; these changes are not saved
        }
    }
}
