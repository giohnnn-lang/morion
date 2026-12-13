using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_EMBERSTING self-test: rules (the sting's size runs from the low share at no heat to full at full heat;
    // the pop-up and the shake are 0 at the start and the end, the shake goes both ways). Live on a creature (the one
    // furthest from her): no heat starts nothing; a full-heat sting pops it up and rolls it both ways, within the
    // profile's sizes, and it is over by its length. No live creature or the feature off: reported, not judged.
    public static class EmberStingTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterEmberStingTest(List<string> results)
        {
            bool size = Mathf.Abs(MonsterBounce.EmberStingSize(0f, 0.45f) - 0.45f) < 1e-4f && MonsterBounce.EmberStingSize(1f, 0.45f) == 1f
                        && MonsterBounce.EmberStingSize(0.5f, 0.45f) < 1f && MonsterBounce.EmberStingSize(0.5f, 0.45f) > 0.45f;
            bool ends = MonsterBounce.EmberStingPop(0f) == 0f && MonsterBounce.EmberStingPop(1f) == 0f && MonsterBounce.EmberStingPop(0.2f) > 0.9f
                        && MonsterBounce.EmberStingShake(0f, 4f) == 0f && MonsterBounce.EmberStingShake(1f, 4f) == 0f;
            float lo = 0f, hi = 0f;
            for (int i = 1; i < 200; i++) { float t = MonsterBounce.EmberStingShake(i / 200f, 4f); lo = Mathf.Min(lo, t); hi = Mathf.Max(hi, t); }
            bool rule = size && ends && lo < -0.1f && hi > 0.1f && hi <= 1f + 1e-4f && lo >= -1f - 1e-4f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>(); var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.EmberStingEnabled || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                var P = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                float lift = 0f, rLo = 0f, rHi = 0f; bool over = false, within = true, cold = false;
                try
                {
                    pick.EmberStingClearForTest();
                    int n0 = pick.EmberStings;
                    pick.EmberSting(0f);
                    cold = pick.EmberStings == n0 && !pick.EmberStinging;
                    pick.EmberSting(1f);
                    within &= pick.EmberStings == n0 + 1;
                    float g = Time.time, r = Time.realtimeSinceStartup, len = Mathf.Max(0.05f, P.EmberStingSeconds);
                    while (pick != null && pick.EmberStinging && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                    {
                        yield return null;
                        if (pick == null) break;
                        lift = Mathf.Max(lift, pick.EmberStingLiftNow);
                        rLo = Mathf.Min(rLo, pick.EmberStingRollNow); rHi = Mathf.Max(rHi, pick.EmberStingRollNow);
                        within &= pick.EmberStingLiftNow <= P.EmberStingHop + 1e-4f && Mathf.Abs(pick.EmberStingRollNow) <= P.EmberStingShakeDeg + 1e-3f;
                    }
                    over = pick != null && !pick.EmberStinging && Time.time - g <= len + 0.2f;
                }
                finally { if (pick != null) pick.EmberStingClearForTest(); }
                if (pick == null || (body != null && body.IsDead)) live = "creature gone mid-test (not judged)";
                else
                {
                    bool popped = lift > P.EmberStingHop * 0.3f, shook = rLo < -0.5f && rHi > 0.5f;
                    liveOk = cold && popped && shook && over && within;
                    live = $"cold={cold} lift={lift:0.00} roll={rLo:0}..{rHi:0} over={over} within={within}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_EMBERSTING rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
