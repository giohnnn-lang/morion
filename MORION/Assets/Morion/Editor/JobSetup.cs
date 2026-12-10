using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Morion;
using Morion.Data;

namespace MorionEditor
{
    // Idempotent: (re)creates job SO assets under Resources/MorionJobs and wires GameLoop.Jobs in the scene.
    public static class JobSetup
    {
        const string ResFolder = "Assets/Morion/Resources/MorionJobs";
        const string ScenePath = "Assets/Morion/Scenes/MorionPrototype.unity";

        static void CopyFields(JobData src, JobData dst)
        {
            dst.Id = src.Id; dst.DisplayName = src.DisplayName; dst.Description = src.Description;
            dst.RequiredLevel = src.RequiredLevel;
            dst.BaseStats = src.BaseStats; dst.GrowthPerLevel = src.GrowthPerLevel;
            dst.AllowedSkillIds = src.AllowedSkillIds;
            dst.BasicAttackMultiplier = src.BasicAttackMultiplier;
            dst.MeleeDamageMultiplier = src.MeleeDamageMultiplier;
            dst.MagicDamageMultiplier = src.MagicDamageMultiplier;
            dst.HealMultiplier = src.HealMultiplier;
            dst.ShieldMultiplier = src.ShieldMultiplier;
            dst.MPCostMultiplier = src.MPCostMultiplier;
            dst.CooldownMultiplier = src.CooldownMultiplier;
            dst.AccentColor = src.AccentColor;
        }

        public static void IntegrateJobs()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Morion/Resources"))
                AssetDatabase.CreateFolder("Assets/Morion", "Resources");
            if (!AssetDatabase.IsValidFolder(ResFolder))
                AssetDatabase.CreateFolder("Assets/Morion/Resources", "MorionJobs");

            var defs = JobDefinitions.CreateAll();
            var assets = new List<JobData>();
            foreach (var d in defs)
            {
                string path = $"{ResFolder}/{d.Id}.asset";
                if (AssetDatabase.LoadAssetAtPath<Object>(path) != null)
                    AssetDatabase.DeleteAsset(path);
                var asset = ScriptableObject.CreateInstance<JobData>();
                CopyFields(d, asset);
                AssetDatabase.CreateAsset(asset, path);
                assets.Add(asset);
                Debug.Log($"[JOBS] asset {path} name={asset.DisplayName} allowed={string.Join(",", asset.AllowedSkillIds)}");
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var player = GameObject.Find("Player");
            if (player == null) { Debug.LogError("[JOBS] Player not found"); return; }
            var loop = player.GetComponent<GameLoop>();
            if (loop == null) loop = player.AddComponent<GameLoop>();
            loop.Jobs = assets.ToArray();
            EditorUtility.SetDirty(loop);

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[JOBS] scene saved with Jobs={loop.Jobs.Length}");
        }
    }
}
