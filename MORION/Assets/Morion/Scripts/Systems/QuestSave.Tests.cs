using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Core;

namespace Morion.Systems
{
    public static class QuestSaveTests
    {
        // QUESTCHAIN_SAVE: the quest line position survives a save round trip, and an older save without the
        // quest fields loads with an empty quest id (the NPC then keeps its scene quest).
        [AddonSelfTest]
        static IEnumerator QuestSaveTest(List<string> results)
        {
            var d = new SaveData { QuestId = "fox_trouble", QuestState = "Active", QuestBaseline = 4 };
            var back = JsonUtility.FromJson<SaveData>(JsonUtility.ToJson(d));
            bool round = back.QuestId == "fox_trouble" && back.QuestState == "Active" && back.QuestBaseline == 4;
            var old = JsonUtility.FromJson<SaveData>("{\"Version\":3,\"Level\":2,\"Gold\":10}");
            bool oldOk = string.IsNullOrEmpty(old.QuestId) && old.Level == 2;
            bool ok = round && oldOk;
            results.Add($"QUESTCHAIN_SAVE roundTrip={round} oldSave={oldOk} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
