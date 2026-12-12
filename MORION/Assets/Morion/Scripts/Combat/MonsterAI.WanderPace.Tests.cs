using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class WanderPaceTests
    {
        // MMOTION_WANDERPACE: the pace is picked inside its range; far from the spot the walk keeps full speed and it
        // eases down to the minimum share at the stop distance, never below; live: every live monster's pace is in
        // its range (or the untouched 1 before its first walk).
        [AddonSelfTest]
        static IEnumerator WanderPaceTest(List<string> results)
        {
            bool rule = Mathf.Approximately(MonsterAI.WanderPaceFor(0f, 0.8f, 1.2f), 0.8f)
                && Mathf.Approximately(MonsterAI.WanderPaceFor(1f, 0.8f, 1.2f), 1.2f)
                && Mathf.Approximately(MonsterAI.ArriveShare(5f, 0.5f, 1.3f, 0.35f), 1f)
                && Mathf.Approximately(MonsterAI.ArriveShare(0.5f, 0.5f, 1.3f, 0.35f), 0.35f)
                && Mathf.Approximately(MonsterAI.ArriveShare(0.2f, 0.5f, 1.3f, 0.35f), 0.35f)
                && MonsterAI.ArriveShare(0.9f, 0.5f, 1.3f, 0.35f) > 0.35f && MonsterAI.ArriveShare(0.9f, 0.5f, 1.3f, 0.35f) < 1f
                && Mathf.Approximately(MonsterAI.ArriveShare(0.6f, 0.5f, 0.4f, 0.35f), 1f);

            yield return null;
            int n = 0; bool live = true; string bad = "";
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var M = ai.Motion;
                if (M == null) continue;
                n++;
                float lo = Mathf.Max(0.05f, M.WanderPaceMin), hi = Mathf.Max(lo, M.WanderPaceMax);
                bool okPace = Mathf.Approximately(ai.WanderPace, 1f) || (ai.WanderPace >= lo - 1e-4f && ai.WanderPace <= hi + 1e-4f);
                if (!okPace) { live = false; bad = $" bad={ai.name}:{ai.WanderPace:0.00}"; }
            }
            bool ok = rule && live;
            results.Add($"MMOTION_WANDERPACE rule={rule} monsters={n}{bad} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
