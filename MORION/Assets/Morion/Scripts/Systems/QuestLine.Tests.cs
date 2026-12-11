using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;

namespace Morion.Systems
{
    public static class QuestLineTests
    {
        // QUESTCHAIN_LINE: the shipped quest line, followed by NextQuestId from the first quest in
        // Resources/Quests, is slime -> fox -> shroom -> slime_king. Every target monster exists, every reward
        // item exists in the item catalog, every quest has a title, kills > 0 and its own NPC lines, and a quest
        // on a monster that never respawns does not count from accept (it could never finish otherwise).
        [AddonSelfTest]
        static IEnumerator QuestLineDataTest(List<string> results)
        {
            yield return null;
            var firsts = Resources.LoadAll<QuestData>("Quests");
            var first = firsts.Length > 0 ? firsts[0] : null;
            var line = QuestCatalog.Line(first);

            var targets = new List<string>();
            foreach (var q in line) targets.Add(q.TargetMonsterId);
            string path = string.Join(">", targets);
            bool pathOk = path == "slime>fox>shroom>slime_king";

            var monsters = new Dictionary<string, MonsterData>();
            foreach (var m in Resources.FindObjectsOfTypeAll<MonsterData>())
                if (m != null && !string.IsNullOrEmpty(m.Id) && !monsters.ContainsKey(m.Id)) monsters[m.Id] = m;
            var catalog = ItemCatalog.Load();

            int missingMonster = 0, missingItem = 0, badData = 0, noLines = 0, stuck = 0;
            for (int i = 0; i < line.Count; i++)
            {
                var q = line[i];
                if (!monsters.TryGetValue(q.TargetMonsterId ?? "", out var md)) missingMonster++;
                if (catalog.Find(q.RewardItemId) == null) missingItem++;
                if (string.IsNullOrEmpty(q.Title) || q.RequiredKills <= 0 || q.RewardGold <= 0) badData++;
                // the first quest keeps the NPC's own lines; the rest bring their own
                if (i > 0 && (Empty(q.BeforeLines) || Empty(q.DuringLines) || Empty(q.ReadyLines))) noLines++;
                if (md != null && q.CountFromAccept && md.RespawnSeconds <= 0f) stuck++;
            }
            bool endOk = line.Count > 0 && string.IsNullOrEmpty(line[line.Count - 1].NextQuestId);

            bool ok = first != null && pathOk && endOk && missingMonster == 0 && missingItem == 0 && badData == 0
                      && noLines == 0 && stuck == 0;
            results.Add($"QUESTCHAIN_LINE path={path} end={endOk} missingMonster={missingMonster} missingItem={missingItem} " +
                        $"badData={badData} noLines={noLines} stuck={stuck} {(ok ? "PASS" : "FAIL")}");
        }

        static bool Empty(string[] a) => a == null || a.Length == 0;
    }
}
