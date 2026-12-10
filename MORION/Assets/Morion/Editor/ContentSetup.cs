using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace MorionEditor
{
    public static class ContentSetup
    {
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";
        const string FoxFbx = "Assets/Morion/Art/Monsters/MorionFox_HD_v1.fbx";
        const string ShroomFbx = "Assets/Morion/Art/Monsters/MorionShroom_HD_v1.fbx";
        const string SwordFbx = "Assets/Morion/Art/Equipment/MorionSword_HD_v1.fbx";
        const string HeroineFbx = "Assets/Morion/Art/Heroine/MorionHeroine_HD_v1.fbx";

        static Bounds Measure(GameObject go)
        {
            var b = new Bounds(); bool first = true;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { if (first) { b = r.bounds; first = false; } else b.Encapsulate(r.bounds); }
            return b;
        }

        static GameObject FindRoot(string fbx, string contains)
        {
            var all = AssetDatabase.LoadAllAssetsAtPath(fbx);
            return all.OfType<GameObject>().FirstOrDefault(g => g.name.Contains(contains))
                ?? all.OfType<GameObject>().FirstOrDefault(g => g.GetComponentInChildren<Renderer>() != null);
        }

        static MonsterData MakeMonster(string path, string id, string name, float hp, float atk, float spd, float sight, float range, int xp, int gold)
        {
            var existing = AssetDatabase.LoadAssetAtPath<MonsterData>(path);
            if (existing != null) return existing;
            var d = ScriptableObject.CreateInstance<MonsterData>();
            d.Id = id; d.DisplayName = name; d.MaxHP = hp; d.Attack = atk; d.Defense = 1f;
            d.MoveSpeed = spd; d.SightRange = sight; d.AttackRange = range; d.XPReward = xp; d.GoldReward = gold;
            AssetDatabase.CreateAsset(d, path);
            return d;
        }

        static Transform FindDeep(Transform root, string name)
        {
            if (root.name == name) return root;
            foreach (Transform c in root)
            {
                var f = FindDeep(c, name);
                if (f != null) return f;
            }
            return null;
        }

        static void Shot(Camera cam, string file)
        {
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt; cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0); tex.Apply();
            RenderTexture.active = prev; cam.targetTexture = null;
            string png = Path.GetFullPath(Path.Combine(Application.dataPath, "..", file));
            File.WriteAllBytes(png, tex.EncodeToPNG());
            Debug.Log($"[CONTENT] preview {png}");
            Object.DestroyImmediate(tex); Object.DestroyImmediate(rt);
        }

        public static void IntegrateAll()
        {
            var foxData = MakeMonster("Assets/Morion/Data/Fox.asset", "fox", "풀숲 여우", 70f, 9f, 4.2f, 10f, 2.0f, 30, 12);
            var shroomData = MakeMonster("Assets/Morion/Data/Shroom.asset", "shroom", "버섯 도령", 55f, 7f, 2.4f, 9f, 1.9f, 24, 9);

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var camGo = GameObject.Find("Main Camera");
            var cam = camGo.GetComponent<Camera>();
            var qcam = camGo.GetComponent<Morion.Camera.QuarterViewCamera>();

            // --- Monsters ---
            PlaceMonster(FoxFbx, "Fox", foxData, new Vector3(-6f, 0, 9f), 1.15f);
            PlaceMonster(ShroomFbx, "Shroom", shroomData, new Vector3(7f, 0, -6f), 1.35f);

            // --- Sword on R_Hand bone ---
            var player = GameObject.Find("Player");
            var heroine = player.transform.Find("Visual/HeroineHD");
            GameObject swordInst = null;
            if (heroine != null)
            {
                var hand = FindDeep(heroine, "R_Hand");
                var old = hand != null ? hand.Find("EquipSwordHD") : null;
                if (old != null) Object.DestroyImmediate(old.gameObject);
                var swordPrefab = FindRoot(SwordFbx, "Sword");
                if (hand != null && swordPrefab != null)
                {
                    swordInst = (GameObject)PrefabUtility.InstantiatePrefab(swordPrefab, hand);
                    swordInst.name = "EquipSwordHD";
                    // keep FBX conversion rotation; just zero local offset, scale length to ~0.95m
                    swordInst.transform.localPosition = Vector3.zero;
                    var b0 = Measure(swordInst);
                    float longest = Mathf.Max(b0.size.x, Mathf.Max(b0.size.y, b0.size.z));
                    float s = longest > 0.001f ? 0.95f / longest : 1f;
                    swordInst.transform.localScale = Vector3.one * s;
                    foreach (var col in swordInst.GetComponentsInChildren<Collider>()) col.enabled = false;
                    SwordGrip.AlignGrip(swordInst.transform, hand); // FBX pivot is mesh center; put the grip in the hand (B-008)
                    Debug.Log($"[CONTENT] sword attached to R_Hand scale={s:F2} bounds={Measure(swordInst).size}");
                }
                else Debug.LogWarning($"[CONTENT] sword/hand missing hand={hand != null} prefab={swordPrefab != null}");
            }

            // --- Quest NPC ---
            if (!AssetDatabase.IsValidFolder("Assets/Morion/Resources/Quests"))
                AssetDatabase.CreateFolder("Assets/Morion/Resources", "Quests");
            string questPath = "Assets/Morion/Resources/Quests/SlimePest.asset";
            var quest = AssetDatabase.LoadAssetAtPath<QuestData>(questPath);
            if (quest == null)
            {
                quest = ScriptableObject.CreateInstance<QuestData>();
                quest.Id = "slime_pest"; quest.Title = "슬라임 소탕 작전";
                quest.TargetMonsterId = "slime"; quest.RequiredKills = 3; quest.RewardGold = 150; quest.RewardItemQuality = 95;
                AssetDatabase.CreateAsset(quest, questPath);
            }

            var villager = GameObject.Find("Villager");
            if (villager != null)
            {
                var giver = villager.GetComponent<QuestGiver>();
                if (giver == null) giver = villager.AddComponent<QuestGiver>();
                giver.Quest = quest;
                giver.NpcName = "이장 모리";
                giver.BeforeLines = new[]
                {
                    "어서 오렴, 모험가! 요즘 초록 슬라임들이 밭을 망가뜨리고 있어요.",
                    "슬라임을 3마리만 처치해 주면 마을 창고에서 좋은 물건을 꺼내줄게요.",
                    "슬픔은... 아니, 슬라임은 초원 쪽에 많으니 조심해서 다녀오세요!",
                };
                giver.DuringLines = new[] { "슬라임은 잡았나요? 아직이면 초원에서 찾아보세요." };
                giver.ReadyLines = new[]
                {
                    "오! 전부 처치했군요. 정말 고맙습니다!",
                    "약속한 보상입니다. 창고에서 꺼낸 최고급 목검을 받으세요.",
                };
                giver.DoneLines = new[] { "마을을 지켜줘서 고맙습니다. 동굴 쪽 슬라임킹도 조심하세요!" };

                var canvasGo = GameObject.Find("HUDCanvas");
                if (canvasGo != null && canvasGo.transform.Find("QuestText") == null)
                {
                    var go = new GameObject("QuestText");
                    go.transform.SetParent(canvasGo.transform);
                    var rt = go.AddComponent<RectTransform>();
                    rt.anchorMin = new Vector2(1, 1); rt.anchorMax = new Vector2(1, 1);
                    rt.anchoredPosition = new Vector2(-180, -40); rt.sizeDelta = new Vector2(340, 60);
                    var t = go.AddComponent<Text>();
                    try { t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    t.fontSize = 17; t.alignment = TextAnchor.UpperRight; t.color = Color.white;
                    giver.QuestText = t;
                }
                else if (canvasGo != null)
                {
                    var qt = canvasGo.transform.Find("QuestText");
                    if (qt != null) giver.QuestText = qt.GetComponent<Text>();
                }
                EditorUtility.SetDirty(giver);
                Debug.Log("[CONTENT] quest wired to Villager");
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();

            // --- Previews ---
            try
            {
                camGo.transform.position = new Vector3(-9f, 4.5f, 3f);
                camGo.transform.LookAt(new Vector3(-6f, 0.8f, 9f));
                Shot(cam, "Preview_monsters.png");
            }
            catch (System.Exception e) { Debug.LogWarning($"[CONTENT] monster preview skipped: {e.Message}"); }

            try
            {
                Vector3 p = player.transform.position;
                camGo.transform.position = p + new Vector3(2.6f, 1.9f, 3.4f);
                camGo.transform.LookAt(p + Vector3.up * 1.1f);
                Shot(cam, "Preview_sword.png");
            }
            catch (System.Exception e) { Debug.LogWarning($"[CONTENT] sword preview skipped: {e.Message}"); }

            // Animation sampling eye-check
            try
            {
                if (heroine != null)
                {
                    var all = AssetDatabase.LoadAllAssetsAtPath(HeroineFbx);
                    AnimationClip Find(string n) => all.OfType<AnimationClip>().FirstOrDefault(c => c.name == n);
                    Vector3 p = player.transform.position;
                    camGo.transform.position = p + new Vector3(2.6f, 1.9f, 3.4f);
                    camGo.transform.LookAt(p + Vector3.up * 1.0f);
                    var walk = Find("walk"); var slash = Find("slash"); var idle = Find("idle");
                    if (walk != null) { walk.SampleAnimation(heroine.gameObject, 0.9f); Shot(cam, "Preview_anim_walk.png"); }
                    if (slash != null) { slash.SampleAnimation(heroine.gameObject, 1.1f); Shot(cam, "Preview_anim_slash.png"); }
                    if (idle != null) idle.SampleAnimation(heroine.gameObject, 0.1f);
                    Debug.Log("[CONTENT] anim samples captured");
                }
            }
            catch (System.Exception e) { Debug.LogWarning($"[CONTENT] anim preview skipped: {e.Message}"); }

            qcam.Snap();
            Debug.Log("[CONTENT] integration done");
        }

        static void PlaceMonster(string fbx, string label, MonsterData data, Vector3 pos, float targetH)
        {
            var prefab = FindRoot(fbx, label);
            if (prefab == null) { Debug.LogWarning($"[CONTENT] {label} prefab not found in {fbx}"); return; }
            var root = new GameObject(label);
            root.transform.position = pos;
            var cc = root.AddComponent<CharacterController>();
            cc.height = targetH; cc.radius = targetH * 0.42f; cc.center = new Vector3(0, targetH * 0.5f, 0);
            var body = root.AddComponent<Combatant>(); body.MaxHP = data.MaxHP; body.DefenseStat = data.Defense;
            var ai = root.AddComponent<MonsterAI>(); ai.Data = data;
            var visual = new GameObject("Visual"); visual.transform.SetParent(root.transform, false);
            var bounce = root.AddComponent<MonsterBounce>(); bounce.Visual = visual.transform;
            var inst = (GameObject)PrefabUtility.InstantiatePrefab(prefab, visual.transform);
            inst.name = label + "Mesh";
            var b0 = Measure(inst);
            float s = b0.size.y > 0.01f ? targetH / b0.size.y : 1f;
            inst.transform.localScale = Vector3.one * s;
            var b1 = Measure(inst);
            inst.transform.position += new Vector3(pos.x - b1.center.x, pos.y - b1.min.y, pos.z - b1.center.z);
            foreach (var col in inst.GetComponentsInChildren<Collider>()) col.enabled = false;
            Debug.Log($"[CONTENT] {label} placed at {pos} scale={s:F2} size={Measure(inst).size}");
        }
    }
}
