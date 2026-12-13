using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_BACKJOLT self-test: rules (the jump's arc and the glance's twist are 0 at the start and the end, the arc
    // peaks at 1 halfway, the twist goes both ways). Live on a creature (the one furthest from her): a jolt lifts it
    // and twists it both ways, within the profile's sizes (bigger for a sneak attack), and it is over by its length.
    // No live creature or the feature off: reported, not judged.
    public static class BackJoltTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterBackJoltTest(List<string> results)
        {
            bool ends = MonsterBounce.BackJoltArc(0f) == 0f && MonsterBounce.BackJoltArc(1f) == 0f && Mathf.Abs(MonsterBounce.BackJoltArc(0.5f) - 1f) < 1e-4f
                        && MonsterBounce.BackJoltTwist(0f, 1.5f) == 0f && MonsterBounce.BackJoltTwist(1f, 1.5f) == 0f;
            float lo = 0f, hi = 0f;
            for (int i = 1; i < 200; i++) { float t = MonsterBounce.BackJoltTwist(i / 200f, 1.5f); lo = Mathf.Min(lo, t); hi = Mathf.Max(hi, t); }
            bool rule = ends && lo < -0.05f && hi > 0.05f && hi <= 1f + 1e-4f && lo >= -1f - 1e-4f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>(); var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.BackJoltEnabled || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                var P = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                float lift = 0f, yLo = 0f, yHi = 0f; bool over = false, within = true;
                try
                {
                    pick.BackJoltClearForTest();
                    int n0 = pick.BackJolts;
                    pick.BackJolt(true);
                    bool counted = pick.BackJolts == n0 + 1;
                    float mul = Mathf.Max(1f, P.BackJoltUnawareMul);
                    float g = Time.time, r = Time.realtimeSinceStartup, len = Mathf.Max(0.05f, P.BackJoltSeconds);
                    while (pick != null && pick.BackJolting && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                    {
                        yield return null;
                        if (pick == null) break;
                        lift = Mathf.Max(lift, pick.BackJoltLiftNow);
                        yLo = Mathf.Min(yLo, pick.BackJoltYawNow); yHi = Mathf.Max(yHi, pick.BackJoltYawNow);
                        within &= pick.BackJoltLiftNow <= P.BackJoltHop * mul + 1e-4f && Mathf.Abs(pick.BackJoltYawNow) <= P.BackJoltGlanceDeg * mul + 1e-3f;
                    }
                    over = pick != null && !pick.BackJolting && Time.time - g <= len + 0.2f;
                    within &= counted;
                }
                finally { if (pick != null) pick.BackJoltClearForTest(); }
                if (pick == null || (body != null && body.IsDead)) live = "creature gone mid-test (not judged)";
                else
                {
                    bool lifted = lift > P.BackJoltHop * 0.5f, twisted = yLo < -0.5f && yHi > 0.5f;
                    liveOk = lifted && twisted && over && within;
                    live = $"lift={lift:0.00} yaw={yLo:0}..{yHi:0} over={over} within={within}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_BACKJOLT rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
