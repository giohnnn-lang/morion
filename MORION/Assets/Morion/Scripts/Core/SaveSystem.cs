using System;
using System.IO;
using UnityEngine;

namespace Morion.Core
{
    [Serializable]
    public class SaveData
    {
        public const int CurrentVersion = 4;
        public int Version = CurrentVersion;
        public int Level = 1;
        public int XP;
        public int Gold = 50;
        public int RedPotions;
        public int BluePotions;
        public float HP = 100f;
        public float CurrentMP = 50f;
        public string JobId = "";
        // v1 fields: only read when migrating an old save (v2 writes EquippedIds/EquippedQualities instead).
        public string EquippedWeaponId = "";
        public int EquippedWeaponQuality = 50;
        // v2: one entry per equipped slot
        public string[] EquippedIds = Array.Empty<string>();
        public int[] EquippedQualities = Array.Empty<int>();
        public string[] InventoryItemIds = Array.Empty<string>();
        public int[] InventoryItemQualities = Array.Empty<int>();
        // v3: enhancement level per item, parallel to the id arrays above (absent in v1/v2 saves -> 0).
        public int[] EquippedEnhances = Array.Empty<int>();
        public int[] InventoryEnhances = Array.Empty<int>();
        // v3: monster codex kill counts (parallel id/count arrays; absent in older saves -> empty).
        public string[] KillMonsterIds = Array.Empty<string>();
        public int[] KillCounts = Array.Empty<int>();
        public Vector3 PlayerPosition;
        // Quest line (absent in older saves -> empty: the NPC starts from its scene quest).
        public string QuestId = "";
        public string QuestState = "";
        public int QuestBaseline;
        // v4: learned movement abilities, active element, crystals & keys (absent in v1..v3 -> defaults).
        public string[] UnlockedAbilities = Array.Empty<string>();
        public int ActiveElement;
        public int Crystals;
        public int Keys;
    }

    public static class SaveSystem
    {
        // The self-test must never read or overwrite the player's real save: it gets its own file, wiped on first use.
        static readonly bool SelfTest = Array.IndexOf(Environment.GetCommandLineArgs(), "-morionSelfTest") >= 0;
        static bool _selfTestFileReset;

        public static string SavePath
        {
            get
            {
                if (!SelfTest) return Path.Combine(Application.persistentDataPath, "morion_save.json");
                string p = Path.Combine(Application.persistentDataPath, "morion_selftest_save.json");
                if (!_selfTestFileReset) { _selfTestFileReset = true; if (File.Exists(p)) File.Delete(p); }
                return p;
            }
        }

        public static bool Save(SaveData data)
        {
            try
            {
                File.WriteAllText(SavePath, JsonUtility.ToJson(data, true));
                return true;
            }
            catch (Exception e) { Debug.LogError($"[Save] failed: {e.Message}"); return false; }
        }

        public static bool TryLoad(out SaveData data)
        {
            data = null;
            if (!File.Exists(SavePath)) return false;
            try
            {
                data = Parse(File.ReadAllText(SavePath));
                return data != null;
            }
            catch (Exception e) { Debug.LogError($"[Load] failed: {e.Message}"); return false; }
        }

        // Accepts v1 and v2 JSON. v1 has no "Version":2 and no EquippedIds; GameState migrates its single weapon field.
        public static SaveData Parse(string json)
        {
            var data = JsonUtility.FromJson<SaveData>(json);
            if (data == null || data.Version < 1 || data.Version > SaveData.CurrentVersion) return null;
            if (!json.Contains("\"Version\"")) data.Version = 1;
            return data;
        }
    }
}
