using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Morion;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace MorionEditor
{
    // GOAL 4: village shop (ShopData SO, HD stall + Shopkeeper in the scene) and drop presentation
    // materials (Resources/MorionLoot). Captures the shop window and a loot beam.
    public static class ShopSetup
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string ShopFolder = "Assets/Morion/Resources/MorionShops";
        const string LootFolder = "Assets/Morion/Resources/MorionLoot";
        const string StallFbx = "Assets/Morion/Art/Village/MorionShopStall_HD_v1.fbx";
        static readonly Vector3 StallPos = new Vector3(6.5f, 0f, -3.5f); // clear of the tree row (z≈-10..-8) and rocks
        const float StallYaw = -90f;   // counter faces -z, toward the quarter-view camera (verified in Preview_shop_stall*.png)
        const float StallHeight = 3.2f;

        static Material Transparent(string path, bool additive, Color c)
        {
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            var sh = Shader.Find("Universal Render Pipeline/Unlit");
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            m.shader = sh;
            m.SetFloat("_Surface", 1f);
            m.SetFloat("_Blend", additive ? 2f : 0f);
            m.SetFloat("_SrcBlend", (float)(additive ? BlendMode.One : BlendMode.SrcAlpha));
            m.SetFloat("_DstBlend", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            m.SetFloat("_DstBlendAlpha", (float)(additive ? BlendMode.One : BlendMode.OneMinusSrcAlpha));
            m.SetFloat("_ZWrite", 0f);
            m.SetFloat("_Cull", 0f);
            m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            m.renderQueue = (int)RenderQueue.Transparent;
            m.SetColor("_BaseColor", c);
            EditorUtility.SetDirty(m);
            return m;
        }

        // Vertical soft-edged gradient for the beam (bright core, fades at the sides and the top).
        static Texture2D BeamTexture(string path)
        {
            const int W = 64, H = 128;
            var tex = new Texture2D(W, H, TextureFormat.RGBA32, false);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float u = Mathf.Abs(x / (W - 1f) * 2f - 1f);
                    float v = y / (H - 1f);
                    float side = Mathf.Pow(1f - u, 2.2f);
                    float top = Mathf.SmoothStep(1f, 0f, v);
                    float a = side * top;
                    tex.SetPixel(x, y, new Color(a, a, a, a));
                }
            tex.Apply();
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", path)), tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(path);
            var ti = (TextureImporter)AssetImporter.GetAtPath(path);
            ti.wrapMode = TextureWrapMode.Clamp; ti.mipmapEnabled = false; ti.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        public static void Run()
        {
            URPSetup.ConvertMaterials();
            // 1) Loot presentation materials
            if (!AssetDatabase.IsValidFolder(LootFolder)) AssetDatabase.CreateFolder("Assets/Morion/Resources", "MorionLoot");
            Transparent($"{LootFolder}/LootIcon.mat", false, Color.white);
            var beam = Transparent($"{LootFolder}/LootBeam.mat", true, Color.white);
            beam.SetTexture("_BaseMap", BeamTexture($"{LootFolder}/LootBeam.png"));

            // 2) Shop data
            if (!AssetDatabase.IsValidFolder(ShopFolder)) AssetDatabase.CreateFolder("Assets/Morion/Resources", "MorionShops");
            string shopPath = $"{ShopFolder}/village_shop.asset";
            var shop = AssetDatabase.LoadAssetAtPath<ShopData>(shopPath);
            if (shop == null) { shop = ScriptableObject.CreateInstance<ShopData>(); AssetDatabase.CreateAsset(shop, shopPath); }
            shop.Id = "village_shop";
            shop.DisplayName = "모리온 잡화점";
            shop.MerchantName = "상인 포포";
            shop.Greeting = "어서 와요! 모험에 필요한 건 다 있어요.";
            shop.Entries = new[]
            {
                new ShopEntry { ItemId = "traveler_tunic", Quality = 75, Price = 60 },
                new ShopEntry { ItemId = "leaf_circlet", Quality = 70, Price = 90 },
                new ShopEntry { ItemId = "iron_longsword", Quality = 70, Price = 120 },
                new ShopEntry { ItemId = "fox_charm", Quality = 70, Price = 110 },
                new ShopEntry { ItemId = "mushroom_ring", Quality = 70, Price = 110 },
                new ShopEntry { ItemId = "slime_jelly_vest", Quality = 70, Price = 160 },
                new ShopEntry { ItemId = "star_staff", Quality = 70, Price = 190 },
                new ShopEntry { ItemId = "guardian_shield", Quality = 65, Price = 230 },
            };
            var catalog = ItemCatalog.Load();
            foreach (var e in shop.Entries)
                if (AssetDatabase.LoadAssetAtPath<ItemData>($"Assets/Morion/Resources/MorionItems/{e.ItemId}.asset") == null)
                    throw new System.Exception($"[SHOP] unknown item {e.ItemId}");
            EditorUtility.SetDirty(shop);
            AssetDatabase.SaveAssets();

            // 3) Stall + shopkeeper in the scene
            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            shop = AssetDatabase.LoadAssetAtPath<ShopData>(shopPath);
            var old = GameObject.Find("ShopStall");
            if (old != null) Object.DestroyImmediate(old);
            var root = new GameObject("ShopStall");
            root.transform.position = StallPos;
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(StallFbx);
            if (prefab == null) throw new System.Exception($"[SHOP] stall model missing: {StallFbx}");
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, root.transform);
            inst.name = "StallHD";
            inst.transform.localPosition = Vector3.zero;
            inst.transform.rotation = Quaternion.Euler(0, StallYaw, 0) * inst.transform.localRotation;
            var b0 = Measure(inst);
            float s = b0.size.y > 0.01f ? StallHeight / b0.size.y : 1f;
            inst.transform.localScale *= s;
            var b1 = Measure(inst);
            inst.transform.position += new Vector3(StallPos.x - b1.center.x, -b1.min.y, StallPos.z - b1.center.z);
            var b2 = Measure(inst);
            var box = root.AddComponent<BoxCollider>();
            box.center = root.transform.InverseTransformPoint(b2.center);
            box.size = b2.size * 0.9f;
            var keeper = root.AddComponent<Shopkeeper>();
            keeper.Shop = shop;
            EditorUtility.SetDirty(keeper);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log($"[SHOP] stall at {StallPos} scale={s:F3} size={b2.size} entries={shop.Entries.Length}");

            Capture(shop, catalog, inst);
        }

        static Bounds Measure(GameObject go)
        {
            var rs = go.GetComponentsInChildren<Renderer>();
            var b = rs[0].bounds;
            foreach (var r in rs) b.Encapsulate(r.bounds);
            return b;
        }

        static void Capture(ShopData shop, ItemCatalog unused, GameObject stall)
        {
            // OpenScene unloaded item assets loaded earlier; load the catalog again.
            var catalog = ItemCatalog.Load();
            var cam = GameObject.Find("Main Camera").GetComponent<Camera>();
            // captures only (scene already saved): keep wandering monsters out of the frame
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None)) ai.gameObject.SetActive(false);
            // a) stall in the village (gameplay-ish quarter view)
            var b = Measure(stall);
            cam.transform.position = b.center + new Vector3(-7.5f, 5.5f, -6.5f);
            cam.transform.LookAt(b.center);
            Shot(cam, "Preview_shop_stall.png");
            cam.transform.position = b.center + new Vector3(-3.2f, 1.8f, -2.4f);
            cam.transform.LookAt(b.center + Vector3.down * 0.3f);
            Shot(cam, "Preview_shop_stall_close.png");
            cam.transform.position = b.center + new Vector3(0f, 1.2f, -5.5f);   // straight at the counter
            cam.transform.LookAt(b.center);
            Shot(cam, "Preview_shop_stall_front.png");

            // b) loot beam + icon mid-flight next to the player
            var player = GameObject.Find("Player").transform;
            var fxPos = player.position + new Vector3(2.2f, 0f, 1.2f);
            var fx1 = LootFx.Spawn(fxPos, catalog.Create("kings_mantle", 90), player);
            var fx2 = LootFx.Spawn(fxPos + new Vector3(1.6f, 0f, 0.6f), catalog.Create("moonlit_blade", 80), player);
            cam.transform.position = player.position + new Vector3(-1.5f, 3.6f, -6.5f);
            cam.transform.LookAt(fxPos + Vector3.up * 1.2f);
            fx1.Step(0.6f); fx2.Step(0.6f);
            Shot(cam, "Preview_loot_beam.png");
            Object.DestroyImmediate(fx1.gameObject); Object.DestroyImmediate(fx2.gameObject);

            // c) shop window
            var canvas = GameObject.Find("HUDCanvas").GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceCamera;
            canvas.worldCamera = cam; canvas.planeDistance = cam.nearClipPlane + 0.02f;
            var st = new GameState { Level = 3, Gold = 245 };
            st.Equip(catalog.Create("novice_sword", 55), out _);
            st.Equip(catalog.Create("novice_shield", 55), out _);
            var ui = ShopUI.Ensure();
            ui.Open(shop, catalog, st);
            ui.Select(2);
            Canvas.ForceUpdateCanvases();
            Shot(cam, "Preview_shop_ui.png", 1280, 720);
            Debug.Log($"[SHOP] captures done wares={ui.WareCount}");
        }

        static void Shot(Camera cam, string file, int w = 1280, int h = 720)
        {
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            for (int i = 0; i < 4; i++) cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            File.WriteAllBytes(Path.GetFullPath(Path.Combine(Application.dataPath, "..", file)), tex.EncodeToPNG());
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }
    }
}
