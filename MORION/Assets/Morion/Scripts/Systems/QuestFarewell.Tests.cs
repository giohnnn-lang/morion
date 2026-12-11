using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Systems
{
    public static class QuestFarewellTests
    {
        // QUESTCHAIN_FAREWELL: turning in a quest that has a next quest says its done line first (the quest's
        // own, or the NPC's own when the quest has none, like the slime quest), then offers the next quest.
        // Runs on a throw-away NPC with runtime quests; the player's gold and kills are put back afterwards.
        [AddonSelfTest]
        static IEnumerator QuestFarewellTest(List<string> results)
        {
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var loop = pc != null ? pc.GetComponent<GameLoop>() : null;
            if (pc == null || loop == null || pc.State == null) { results.Add("QUESTCHAIN_FAREWELL no player FAIL"); yield break; }
            var st = pc.State;
            int gold0 = st.Gold;
            var kills0 = new Dictionary<string, int>(st.KillCounts);

            QuestData Make(string id, string next, string[] done)
            {
                var q = ScriptableObject.CreateInstance<QuestData>();
                q.Id = id; q.Title = id; q.TargetMonsterId = "fox"; q.RequiredKills = 1;
                q.RewardGold = 1; q.RewardItemId = ""; q.CountFromAccept = true; q.NextQuestId = next;
                q.BeforeLines = new[] { "before" }; q.ReadyLines = new[] { "ready" }; q.DoneLines = done;
                QuestCatalog.Register(q);
                return q;
            }
            var q1 = Make("selftest_fw1", "selftest_fw2", null);              // no own done lines -> NPC's
            var q2 = Make("selftest_fw2", "selftest_fw3", new[] { "quest farewell" });
            var q3 = Make("selftest_fw3", "", new[] { "end" });

            var go = new GameObject("QuestFarewellSelfTest");
            go.transform.position = new Vector3(0f, -300f, 0f);
            var giver = go.AddComponent<QuestGiver>();
            giver.Quest = q1;
            giver.NpcName = "테스트";
            giver.DoneLines = new[] { "npc farewell" };
            yield return null;

            var said = new string[3]; var onId = new string[3];
            for (int i = 0; i < 3; i++)
            {
                giver.Talk();                         // accept (one before line)
                st.RecordKill("fox");
                yield return null;                    // Update -> Ready
                giver.Talk();                         // one ready line -> turn in
                said[i] = giver.LastFarewell; onId[i] = giver.CurrentQuestId;
            }
            string f1 = said[0], f2 = said[1], f3 = said[2];
            bool on2 = onId[0] == "selftest_fw2", on3 = onId[1] == "selftest_fw3";
            bool endStays = onId[2] == "selftest_fw3" && giver.QuestState == "Done";

            Object.Destroy(go);
            foreach (var q in new[] { q1, q2, q3 }) QuestCatalog.Unregister(q.Id);
            st.Gold = gold0;
            st.KillCounts.Clear();
            foreach (var kv in kills0) st.KillCounts[kv.Key] = kv.Value;

            bool ok = f1 == "npc farewell" && on2 && f2 == "quest farewell" && on3 && f3 == "quest farewell" && endStays;
            results.Add($"QUESTCHAIN_FAREWELL npcLine={f1 == "npc farewell"} questLine={f2 == "quest farewell"} next={on2 && on3} endUnchanged={f3 == "quest farewell" && endStays} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
