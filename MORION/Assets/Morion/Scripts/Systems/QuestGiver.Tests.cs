using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;

namespace Morion.Systems
{
    public static class QuestGiverTests
    {
        // QUESTCHAIN_CORE: on a throw-away NPC with two runtime quests: accepting starts counting from zero
        // (earlier kills of that monster do not count), kills move it to Ready, turning in pays the reward and
        // the NPC offers the next quest of the line; Restore puts it back on a saved quest/state.
        // The player's gold and kill counts are put back afterwards.
        [AddonSelfTest]
        static IEnumerator QuestChainCoreTest(List<string> results)
        {
            var pc = Object.FindAnyObjectByType<PlayerController>();
            var loop = pc != null ? pc.GetComponent<GameLoop>() : null;
            if (pc == null || loop == null || pc.State == null) { results.Add("QUESTCHAIN_CORE no player FAIL"); yield break; }
            var st = pc.State;
            int gold0 = st.Gold;
            var kills0 = new Dictionary<string, int>(st.KillCounts);

            QuestData Make(string id, string next)
            {
                var q = ScriptableObject.CreateInstance<QuestData>();
                q.Id = id; q.Title = id; q.TargetMonsterId = "fox"; q.TargetName = "여우"; q.RequiredKills = 2;
                q.RewardGold = 7; q.RewardItemId = ""; q.CountFromAccept = true; q.NextQuestId = next;
                q.BeforeLines = new[] { "before" }; q.DuringLines = new[] { "during" };
                q.ReadyLines = new[] { "ready" }; q.DoneLines = new[] { "done" };
                QuestCatalog.Register(q);
                return q;
            }
            var qa = Make("selftest_qa", "selftest_qb");
            var qb = Make("selftest_qb", "");

            st.RecordKill("fox");   // a kill before accepting must not count
            var go = new GameObject("QuestGiverSelfTest");
            go.transform.position = new Vector3(0f, -300f, 0f);
            var giver = go.AddComponent<QuestGiver>();
            giver.Quest = qa;
            giver.NpcName = "테스트";
            yield return null;

            giver.Talk();
            bool accepted = giver.QuestState == "Active" && giver.Progress == 0;
            st.RecordKill("fox"); st.RecordKill("fox");
            yield return null;
            bool ready = giver.QuestState == "Ready";
            giver.Talk();
            bool paid = st.Gold == gold0 + 7;
            bool next = giver.CurrentQuestId == "selftest_qb" && giver.QuestState == "NotAccepted";
            bool restore = giver.Restore("selftest_qa", "Active", 1) && giver.QuestState == "Active" && giver.Baseline == 1;

            Object.Destroy(go);
            QuestCatalog.Unregister(qa.Id); QuestCatalog.Unregister(qb.Id);
            st.Gold = gold0;
            st.KillCounts.Clear();
            foreach (var kv in kills0) st.KillCounts[kv.Key] = kv.Value;

            bool ok = accepted && ready && paid && next && restore;
            results.Add($"QUESTCHAIN_CORE accepted={accepted} ready={ready} paid={paid} next={next} restore={restore} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
