using System;
using System.IO;
using UnityEngine;

namespace Morion.Core
{
    [Serializable]
    public class SaveData
    {
        public int Version = 1;
        public int Level = 1;
        public int XP;
        public int Gold = 50;
        public float HP = 100f;
        public float CurrentMP = 50f;
        public string JobId = "";
        public string EquippedWeaponId = "";
        public int EquippedWeaponQuality = 50;
        public string[] InventoryItemIds = Array.Empty<string>();
        public int[] InventoryItemQualities = Array.Empty<int>();
        public Vector3 PlayerPosition;
    }

    public static class SaveSystem
    {
        public static string SavePath => Path.Combine(Application.persistentDataPath, "morion_save.json");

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
                data = JsonUtility.FromJson<SaveData>(File.ReadAllText(SavePath));
                return data != null && data.Version == 1;
            }
            catch (Exception e) { Debug.LogError($"[Load] failed: {e.Message}"); return false; }
        }
    }
}
