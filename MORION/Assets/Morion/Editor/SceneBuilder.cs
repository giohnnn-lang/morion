using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEditor.Build.Reporting;
using Morion;
using Morion.Camera;
using Morion.Combat;
using Morion.Data;
using Morion.Player;

namespace MorionEditor
{
    public static class SceneBuilder
    {
        const string Root = "Assets/Morion";
        const string ScenePath = Root + "/Scenes/MorionPrototype.unity";

        static Material MakeMat(string name, Color color, float metallic = 0f, float smooth = 0.6f)
        {
            string path = $"{Root}/Materials/{name}.mat";
            var existing = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (existing != null) return existing;
            var m = new Material(Shader.Find("Standard"));
            m.name = name; m.color = color;
            m.SetFloat("_Metallic", metallic); m.SetFloat("_Glossiness", smooth);
            AssetDatabase.CreateAsset(m, path);
            return m;
        }

        static GameObject Primitive(GameObject parent, string name, PrimitiveType type, Vector3 pos, Vector3 scale, Material mat)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent.transform);
            go.transform.localPosition = pos;
            go.transform.localScale = scale;
            if (mat != null) go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        [MenuItem("Morion/Build Prototype Scene")]
        public static void Build()
        {
            foreach (var f in new[] { Root, Root + "/Materials", Root + "/Data", Root + "/Scenes", Root + "/Editor" })
                if (!AssetDatabase.IsValidFolder(f)) AssetDatabase.CreateFolder(Path.GetDirectoryName(f).Replace('\\', '/'), Path.GetFileName(f));

            // Materials (prototype test rig only — final art comes from Tripo HD pipeline)
            var groundMat = MakeMat("Ground", new Color(0.45f, 0.75f, 0.45f));
            var pathMat   = MakeMat("Path",   new Color(0.85f, 0.75f, 0.55f));
            var woodMat   = MakeMat("Wood",   new Color(0.55f, 0.38f, 0.22f));
            var roofMat   = MakeMat("Roof",   new Color(0.85f, 0.45f, 0.30f));
            var wallMat   = MakeMat("Wall",   new Color(0.98f, 0.93f, 0.80f));
            var leafMat   = MakeMat("Leaf",   new Color(0.30f, 0.65f, 0.35f));
            var trunkMat  = MakeMat("Trunk",  new Color(0.45f, 0.30f, 0.18f));
            var slimeMat  = MakeMat("Slime",  new Color(0.45f, 0.90f, 0.55f), 0f, 0.35f);
            var skinMat   = MakeMat("Skin",   new Color(1f, 0.85f, 0.70f));
            var hairMat   = MakeMat("Hair",   new Color(0.45f, 0.28f, 0.16f));
            var tealMat   = MakeMat("Teal",   new Color(0.20f, 0.70f, 0.72f));
            var swordMat  = MakeMat("SwordWood", new Color(0.85f, 0.65f, 0.35f));
            var goldMat   = MakeMat("Gold",   new Color(1f, 0.80f, 0.25f), 0.85f, 0.4f);
            var rockMat   = MakeMat("Rock",   new Color(0.60f, 0.60f, 0.62f));

            // Data assets
            string swordPath = Root + "/Data/NoviceSword.asset";
            var sword = AssetDatabase.LoadAssetAtPath<ItemData>(swordPath);
            if (sword == null)
            {
                sword = ScriptableObject.CreateInstance<ItemData>();
                sword.Id = "novice_sword"; sword.DisplayName = "견습생 목검";
                sword.Slot = ItemSlot.Weapon; sword.Rarity = Rarity.Common;
                sword.BaseBonus = new Morion.Core.StatBlock { Attack = 6f, CritChance = 0.02f };
                sword.Tint = new Color(0.85f, 0.65f, 0.35f);
                AssetDatabase.CreateAsset(sword, swordPath);
            }
            string slimePath = Root + "/Data/Slime.asset";
            var slime = AssetDatabase.LoadAssetAtPath<MonsterData>(slimePath);
            if (slime == null)
            {
                slime = ScriptableObject.CreateInstance<MonsterData>();
                slime.Id = "slime"; slime.DisplayName = "초록 슬라임";
                slime.MaxHP = 45f; slime.Attack = 6f; slime.MoveSpeed = 2.6f;
                slime.SightRange = 9f; slime.AttackRange = 1.9f;
                slime.XPReward = 18; slime.GoldReward = 6;
                AssetDatabase.CreateAsset(slime, slimePath);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Light + sky
            RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Skybox;
            var sun = new GameObject("Sun");
            var sunLight = sun.AddComponent<Light>();
            sunLight.type = LightType.Directional;
            sunLight.color = new Color(1f, 0.95f, 0.82f); sunLight.intensity = 1.15f;
            sun.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

            // Ground + path
            var world = new GameObject("World");
            Primitive(world, "Ground", PrimitiveType.Plane, new Vector3(0, 0, 0), new Vector3(80, 1, 80), groundMat);
            Primitive(world, "Path", PrimitiveType.Plane, new Vector3(0, 0.02f, 0), new Vector3(4, 1, 30), pathMat);

            // Trees / rocks / fence (test-rig props)
            for (int i = 0; i < 10; i++)
            {
                var t = new GameObject("Tree" + i); t.transform.SetParent(world.transform);
                t.transform.position = new Vector3(-14 + i * 3f, 0, (i % 2 == 0 ? -10 : 12) + (i % 3));
                Primitive(t, "Trunk", PrimitiveType.Cylinder, new Vector3(0, 1, 0), new Vector3(0.35f, 2f, 0.35f), trunkMat);
                Primitive(t, "Canopy", PrimitiveType.Sphere, new Vector3(0, 3.0f, 0), new Vector3(2.2f, 2.4f, 2.2f), leafMat);
            }
            for (int i = 0; i < 6; i++)
            {
                var r = new GameObject("Rock" + i); r.transform.SetParent(world.transform);
                r.transform.position = new Vector3(-9 + i * 4f, 0.3f, -6 + (i % 2) * 13);
                Primitive(r, "Rock", PrimitiveType.Sphere, Vector3.zero, new Vector3(1.2f, 0.7f, 1f), rockMat);
            }

            // Houses (test props)
            foreach (var (hx, hz, ry) in new[] { (-8f, -9f, 15f), (9f, -10f, -10f) })
            {
                var h = new GameObject("House"); h.transform.SetParent(world.transform);
                h.transform.position = new Vector3(hx, 0, hz); h.transform.rotation = Quaternion.Euler(0, ry, 0);
                Primitive(h, "Walls", PrimitiveType.Cube, new Vector3(0, 1.6f, 0), new Vector3(4.5f, 3.2f, 4f), wallMat);
                var roof = Primitive(h, "Roof", PrimitiveType.Cube, new Vector3(0, 3.9f, 0), new Vector3(5.4f, 0.35f, 5f), roofMat);
                roof.transform.localRotation = Quaternion.Euler(0, 0, 0);
                Primitive(h, "Door", PrimitiveType.Cube, new Vector3(0, 1f, 2.02f), new Vector3(1.1f, 2f, 0.1f), woodMat);
            }

            // ---- Player (PROTOTYPE placeholder visual — replaced by Tripo HD hero prefab) ----
            var player = new GameObject("Player");
            player.tag = "Player";
            player.transform.position = new Vector3(0, 0.1f, -4);
            var pcc = player.AddComponent<CharacterController>();
            pcc.height = 1.6f; pcc.radius = 0.35f; pcc.center = new Vector3(0, 0.8f, 0);
            var pbody = player.AddComponent<Combatant>();
            pbody.IsPlayer = true; pbody.MaxHP = 100f; pbody.DefenseStat = 4f;
            var pctl = player.AddComponent<PlayerController>();
            player.AddComponent<GameLoop>(); // items come from Resources/MorionItems (ItemSetup)
            var autoTest = new GameObject("Systems"); autoTest.AddComponent<PrototypeAutoTest>();

            var visual = new GameObject("Visual"); visual.transform.SetParent(player.transform);
            Primitive(visual, "Body", PrimitiveType.Capsule, new Vector3(0, 0.85f, 0), new Vector3(0.75f, 0.75f, 0.75f), tealMat);
            Primitive(visual, "Head", PrimitiveType.Sphere, new Vector3(0, 1.5f, 0), new Vector3(0.62f, 0.62f, 0.62f), skinMat);
            Primitive(visual, "Hair", PrimitiveType.Sphere, new Vector3(0, 1.62f, -0.10f), new Vector3(0.68f, 0.55f, 0.68f), hairMat);
            var cape = Primitive(visual, "Cape", PrimitiveType.Cube, new Vector3(0, 0.95f, -0.28f), new Vector3(0.62f, 1.0f, 0.06f), tealMat);
            var socket = new GameObject("WeaponSocket_R"); socket.transform.SetParent(visual.transform);
            socket.transform.localPosition = new Vector3(0.45f, 0.95f, 0.15f);
            var swordMesh = Primitive(socket, "Sword", PrimitiveType.Cube, new Vector3(0, 0.15f, 0.45f), new Vector3(0.09f, 0.09f, 0.9f), swordMat);
            pctl.WeaponSocket = socket.transform;
            pctl.WeaponRenderer = swordMesh.GetComponent<Renderer>();
            pctl.CapeRenderer = cape.GetComponent<Renderer>();

            // ---- Monsters ----
            foreach (var (mx, mz) in new[] { (3f, 2f), (-4f, 6f), (6f, 9f) })
            {
                var m = new GameObject("Slime");
                m.transform.position = new Vector3(mx, 0.1f, mz);
                var mc = m.AddComponent<CharacterController>();
                mc.height = 1.0f; mc.radius = 0.55f; mc.center = new Vector3(0, 0.5f, 0);
                var mb = m.AddComponent<Combatant>(); mb.MaxHP = 45f;
                var ai = m.AddComponent<MonsterAI>(); ai.Data = slime;
                var vm = new GameObject("Visual"); vm.transform.SetParent(m.transform, false);
                Primitive(vm, "Body", PrimitiveType.Sphere, new Vector3(0, 0.55f, 0), new Vector3(1.1f, 0.85f, 1.1f), slimeMat);
                Primitive(vm, "EyeL", PrimitiveType.Sphere, new Vector3(-0.25f, 0.75f, 0.45f), new Vector3(0.16f, 0.16f, 0.10f), hairMat);
                Primitive(vm, "EyeR", PrimitiveType.Sphere, new Vector3(0.25f, 0.75f, 0.45f), new Vector3(0.16f, 0.16f, 0.10f), hairMat);
            }

            // ---- Chest + NPC ----
            var chest = new GameObject("TreasureChest"); chest.transform.position = new Vector3(3f, 0, -3f);
            Primitive(chest, "Base", PrimitiveType.Cube, new Vector3(0, 0.35f, 0), new Vector3(1.2f, 0.7f, 0.9f), woodMat);
            var lidPivot = new GameObject("Lid"); lidPivot.transform.SetParent(chest.transform); lidPivot.transform.localPosition = new Vector3(0, 0.7f, -0.45f);
            Primitive(lidPivot, "LidMesh", PrimitiveType.Cube, new Vector3(0, 0.08f, 0.45f), new Vector3(1.2f, 0.16f, 0.9f), goldMat);
            chest.AddComponent<Interactable>();

            var npc = new GameObject("Villager"); npc.transform.position = new Vector3(-3f, 0.1f, -2f);
            var ncc = npc.AddComponent<CharacterController>(); ncc.height = 1.7f; ncc.radius = 0.35f; ncc.center = new Vector3(0, 0.85f, 0);
            var nv = new GameObject("Visual"); nv.transform.SetParent(npc.transform);
            Primitive(nv, "Body", PrimitiveType.Capsule, new Vector3(0, 0.9f, 0), new Vector3(0.8f, 0.8f, 0.8f), wallMat);
            Primitive(nv, "Head", PrimitiveType.Sphere, new Vector3(0, 1.65f, 0), new Vector3(0.55f, 0.55f, 0.55f), skinMat);

            // ---- Camera ----
            var camGo = new GameObject("Main Camera"); camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox; cam.fieldOfView = 50f;
            var qcam = camGo.AddComponent<QuarterViewCamera>();
            qcam.Target = player.transform; qcam.Distance = 9f; qcam.PitchDegrees = 42f;

            // ---- HUD ----
            var canvasGo = new GameObject("HUDCanvas");
            var canvas = canvasGo.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvasGo.AddComponent<CanvasScaler>(); canvasGo.AddComponent<GraphicRaycaster>();
            var hud = canvasGo.AddComponent<HudController>();
            Font font = null;
            try { font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch { try { font = Font.CreateDynamicFontFromOSFont("Arial", 18); } catch { } }

            Text MakeText(string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, int size, TextAnchor align)
            {
                var go = new GameObject(name); go.transform.SetParent(canvasGo.transform);
                var rt = go.AddComponent<RectTransform>();
                rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
                rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(640, 160);
                var t = go.AddComponent<Text>();
                if (font != null) t.font = font;
                t.fontSize = size; t.alignment = align; t.color = Color.white;
                t.horizontalOverflow = HorizontalWrapMode.Wrap;
                return t;
            }
            hud.StatsText = MakeText("Stats", new Vector2(0, 1), new Vector2(0, 1), new Vector2(330, -60), 20, TextAnchor.UpperLeft);
            hud.LogText   = MakeText("Log",   new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 90), 22, TextAnchor.MiddleCenter);
            hud.HelpText  = MakeText("Help",  new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), 15, TextAnchor.MiddleCenter);
            var es = new GameObject("EventSystem"); es.AddComponent<UnityEngine.EventSystems.EventSystem>();

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
            AssetDatabase.SaveAssets();

            // Preview render (works in hidden batchmode as long as graphics device exists)
            try
            {
                qcam.Snap();
                var rt = new RenderTexture(1280, 720, 24);
                cam.targetTexture = rt; cam.Render();
                var prev = RenderTexture.active; RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
                RenderTexture.active = prev; cam.targetTexture = null;
                string pngPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Preview_prototype.png"));
                File.WriteAllBytes(pngPath, tex.EncodeToPNG());
                Debug.Log($"[BUILDER] Preview saved: {pngPath}");
                Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
            }
            catch (System.Exception e) { Debug.LogWarning($"[BUILDER] Preview skipped: {e.Message}"); }

            Debug.Log("[BUILDER] Scene built: " + ScenePath);
        }
    }

    public static class WindowsBuilder
    {
        public static void Build()
        {
            // FBX sub-materials regenerate as Standard on reimport; convert to URP Lit in this session before building.
            int converted = URPSetup.ConvertMaterials();
            Debug.Log($"[BUILD] URP materials converted={converted}");
            // Tuning profiles (Look, Heroine motion, hit feel...) keep most fields as C# defaults, not in their YAML. Unity
            // caches the imported object with the defaults of the code at import time and only re-imports on a field
            // layout change, so a changed default alone shipped the OLD value. Force a fresh import of the profiles.
            int reimported = 0;
            foreach (var guid in AssetDatabase.FindAssets("t:ScriptableObject", new[] { "Assets/Morion/Resources/MorionFeel", "Assets/Morion/Resources/MorionMotion" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
                reimported++;
                // A profile whose YAML holds no fields at all is "all defaults": refresh the loaded object from a fresh
                // instance of the current code (in memory only; the file is not rewritten).
                if (File.ReadAllLines(path).Length <= 16)
                {
                    var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(path);
                    if (so != null)
                    {
                        string nm = so.name;
                        var fresh = ScriptableObject.CreateInstance(so.GetType());
                        EditorUtility.CopySerialized(fresh, so);
                        so.name = nm;
                        Object.DestroyImmediate(fresh);
                        Debug.Log($"[BUILD] profile defaults refreshed: {path}");
                    }
                }
            }
            Debug.Log($"[BUILD] profiles reimported={reimported}");
            string outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "MORION.exe"));
            Directory.CreateDirectory(Path.GetDirectoryName(outPath));
            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Morion/Scenes/MorionPrototype.unity" },
                locationPathName = outPath,
                targetGroup = BuildTargetGroup.Standalone,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };
            var report = BuildPipeline.BuildPlayer(opts);
            Debug.Log($"[BUILD] result={report.summary.result} size={report.summary.totalSize} errors={report.summary.totalErrors} out={outPath}");
            if (report.summary.result != BuildResult.Succeeded) throw new System.Exception("Build failed: " + report.summary.result);
        }
    }
}
