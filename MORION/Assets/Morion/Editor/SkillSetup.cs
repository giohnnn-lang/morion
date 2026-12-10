using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using Morion;
using Morion.Data;

namespace MorionEditor
{
    // Idempotent: creates skill SO assets under Resources, wires SkillCaster + hotbar HUD into the saved scene.
    // NOTE: do NOT rerun SceneBuilder.Build (it recreates the scene and would drop heroine/skills).
    public static class SkillSetup
    {
        const string ResFolder = "Assets/Morion/Resources/MorionSkills";
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        public static void IntegrateSkills()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Morion/Resources"))
                AssetDatabase.CreateFolder("Assets/Morion", "Resources");
            if (!AssetDatabase.IsValidFolder(ResFolder))
                AssetDatabase.CreateFolder("Assets/Morion/Resources", "MorionSkills");

            var defs = SkillDefinitions.CreateAll();
            var createdAssets = new System.Collections.Generic.List<SkillData>();
            foreach (var d in defs)
            {
                string path = $"{ResFolder}/{d.Id}.asset";
                var asset = AssetDatabase.LoadAssetAtPath<SkillData>(path);
                if (asset == null)
                {
                    asset = ScriptableObject.CreateInstance<SkillData>();
                    AssetDatabase.CreateAsset(asset, path);
                }
                asset.Id = d.Id; asset.DisplayName = d.DisplayName; asset.Kind = d.Kind; asset.Slot = d.Slot;
                asset.RequiredLevel = d.RequiredLevel; asset.DamageMultiplier = d.DamageMultiplier;
                asset.CooldownSeconds = d.CooldownSeconds; asset.MPCost = d.MPCost; asset.Radius = d.Radius;
                asset.Range = d.Range; asset.Duration = d.Duration; asset.SlowFactor = d.SlowFactor;
                asset.HealBase = d.HealBase; asset.EffectColor = d.EffectColor;
                EditorUtility.SetDirty(asset);
                createdAssets.Add(asset);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[SKILLS] assets created/updated: {defs.Length}");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("[SKILLS] Player not found"); return; }

            var caster = player.GetComponent<SkillCaster>();
            if (caster == null) caster = player.AddComponent<SkillCaster>();
            caster.Skills = createdAssets.ToArray();
            Debug.Log($"[SKILLS] caster skills assigned: {caster.Skills.Length}");

            // Hotbar HUD text (bottom-right)
            var canvasGo = GameObject.Find("HUDCanvas");
            if (canvasGo != null)
            {
                var existing = canvasGo.transform.Find("SkillHotbar");
                Text hotbar;
                if (existing != null) hotbar = existing.GetComponent<Text>();
                else
                {
                    var go = new GameObject("SkillHotbar");
                    go.transform.SetParent(canvasGo.transform);
                    var rt = go.AddComponent<RectTransform>();
                    rt.anchorMin = new Vector2(1, 0); rt.anchorMax = new Vector2(1, 0);
                    rt.anchoredPosition = new Vector2(-180, 210); rt.sizeDelta = new Vector2(340, 230);
                    hotbar = go.AddComponent<Text>();
                    try { hotbar.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
                    hotbar.fontSize = 15; hotbar.alignment = TextAnchor.UpperLeft; hotbar.color = Color.white;
                }
                caster.HotbarText = hotbar;
                EditorUtility.SetDirty(caster);
            }

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[SKILLS] scene saved with SkillCaster + hotbar");
        }

        // Fix m_Script references on SO assets created from multi-class files (player build needs guid refs).
        public static void FixScriptReferences()
        {
            void SetScript(string assetPath, string csPath)
            {
                var so = AssetDatabase.LoadAssetAtPath<ScriptableObject>(assetPath);
                var mono = AssetDatabase.LoadAssetAtPath<MonoScript>(csPath);
                if (so == null || mono == null) { Debug.LogWarning($"[FIXSCR] missing {assetPath} or {csPath}"); return; }
                var ser = new SerializedObject(so);
                var prop = ser.FindProperty("m_Script");
                if (prop == null) { Debug.LogWarning($"[FIXSCR] no m_Script on {assetPath}"); return; }
                prop.objectReferenceValue = mono;
                ser.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(so);
                Debug.Log($"[FIXSCR] {assetPath} -> {csPath} class={mono.GetClass()?.FullName}");
            }
            SetScript("Assets/Morion/Data/NoviceSword.asset", "Assets/Morion/Scripts/Data/ItemData.cs");
            SetScript("Assets/Morion/Data/Slime.asset", "Assets/Morion/Scripts/Data/MonsterData.cs");
            foreach (var d in SkillDefinitions.CreateAll())
                SetScript($"{ResFolder}/{d.Id}.asset", "Assets/Morion/Scripts/Data/SkillData.cs");
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[FIXSCR] done");
        }

        // Delete broken SO assets (m_Script=0 multi-class era) and recreate with single-file classes, rewiring scene refs.
        public static void RepairDataAssets()
        {
            var toDelete = new System.Collections.Generic.List<string> {
                "Assets/Morion/Data/NoviceSword.asset",
                "Assets/Morion/Data/Slime.asset",
            };
            foreach (var d in SkillDefinitions.CreateAll()) toDelete.Add($"{ResFolder}/{d.Id}.asset");
            foreach (var p in toDelete)
            {
                if (AssetDatabase.LoadAssetAtPath<UnityEngine.Object>(p) != null || File.Exists(Path.Combine(Directory.GetParent(Application.dataPath).FullName, p)))
                {
                    AssetDatabase.DeleteAsset(p);
                    Debug.Log($"[REPAIR] deleted {p}");
                }
            }
            AssetDatabase.Refresh();

            // Fresh sword
            var sword = ScriptableObject.CreateInstance<ItemData>();
            sword.Id = "novice_sword"; sword.DisplayName = "견습생 목검";
            sword.Slot = ItemSlot.Weapon; sword.Rarity = Rarity.Common;
            sword.BaseBonus = new Morion.Core.StatBlock { Attack = 6f, CritChance = 0.02f };
            sword.Tint = new Color(0.85f, 0.65f, 0.35f);
            AssetDatabase.CreateAsset(sword, "Assets/Morion/Data/NoviceSword.asset");

            var slime = ScriptableObject.CreateInstance<MonsterData>();
            slime.Id = "slime"; slime.DisplayName = "초록 슬라임";
            slime.MaxHP = 45f; slime.Attack = 6f; slime.MoveSpeed = 2.6f;
            slime.SightRange = 9f; slime.AttackRange = 1.9f; slime.XPReward = 18; slime.GoldReward = 6;
            AssetDatabase.CreateAsset(slime, "Assets/Morion/Data/Slime.asset");

            var skillAssets = new System.Collections.Generic.List<SkillData>();
            foreach (var d in SkillDefinitions.CreateAll())
            {
                var a = ScriptableObject.CreateInstance<SkillData>();
                a.Id = d.Id; a.DisplayName = d.DisplayName; a.Kind = d.Kind; a.Slot = d.Slot;
                a.RequiredLevel = d.RequiredLevel; a.DamageMultiplier = d.DamageMultiplier;
                a.CooldownSeconds = d.CooldownSeconds; a.MPCost = d.MPCost; a.Radius = d.Radius;
                a.Range = d.Range; a.Duration = d.Duration; a.SlowFactor = d.SlowFactor;
                a.HealBase = d.HealBase; a.EffectColor = d.EffectColor;
                AssetDatabase.CreateAsset(a, $"{ResFolder}/{d.Id}.asset");
                skillAssets.Add(a);
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[REPAIR] recreated sword/slime/skills={skillAssets.Count}");

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var loop = Object.FindAnyObjectByType<Morion.GameLoop>();
            // GameLoop no longer references the sword asset; items load from Resources/MorionItems (ItemSetup)
            int slimeCount = 0;
            foreach (var ai in Object.FindObjectsByType<Morion.Combat.MonsterAI>(FindObjectsSortMode.None))
            {
                ai.Data = slime; EditorUtility.SetDirty(ai); slimeCount++;
            }
            var caster = Object.FindAnyObjectByType<Morion.SkillCaster>();
            if (caster != null) { caster.Skills = skillAssets.ToArray(); EditorUtility.SetDirty(caster); }
            Debug.Log($"[REPAIR] rewired loop={(loop != null)} slimes={slimeCount} caster={(caster != null ? caster.Skills.Length : -1)}");

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[REPAIR] scene saved");
        }
    }
}
