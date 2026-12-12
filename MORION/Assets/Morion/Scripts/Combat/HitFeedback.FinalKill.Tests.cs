using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class FinalKillTests
    {
        // HITFEEL_FINALKILL: only a kill with no other live monster near counts; live: for a live monster the count of
        // others near it never includes itself and matches a plain scan of the scene.
        [AddonSelfTest]
        static IEnumerator FinalKillTest(List<string> results)
        {
            bool rule = HitFeedback.IsFinalKill(true, true, 0) && !HitFeedback.IsFinalKill(true, true, 1)
                && !HitFeedback.IsFinalKill(true, false, 0) && !HitFeedback.IsFinalKill(false, true, 0);
            var hf = HitFeedback.Instance;
            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                if (!ai.Vanished && ai.GetComponent<Combatant>() != null && !ai.GetComponent<Combatant>().IsDead) { pick = ai; break; }
            if (hf == null || hf.Data == null || pick == null)
            {
                results.Add($"HITFEEL_FINALKILL no feedback or monster (live skipped) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            float r = hf.Data.FinalKillRadius;
            var body = pick.GetComponent<Combatant>();
            int got = HitFeedback.OthersNear(body, r), want = 0, wide = HitFeedback.OthersNear(body, 1e4f), all = 0;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai == pick || ai.Vanished) continue;
                var b = ai.GetComponent<Combatant>();
                if (b != null && b.IsDead) continue;
                all++;
                if (Vector3.Distance(ai.transform.position, pick.transform.position) <= r) want++;
            }
            bool live = got == want && wide == all;
            bool ok = rule && live;
            results.Add($"HITFEEL_FINALKILL near={got}/{want} all={wide}/{all} finals={hf.FinalKills} rule={rule} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
