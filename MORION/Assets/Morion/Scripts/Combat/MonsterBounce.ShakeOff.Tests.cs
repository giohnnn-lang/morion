using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterShakeOffTests
    {
        // MMOTION_SHAKEOFF: due only on leaving the water after long enough in it; the curve twists both ways and is 0
        // at both ends; live: a creature told it waded a while and then stepped out shakes once and stops.
        [AddonSelfTest]
        static IEnumerator ShakeOffTest(List<string> results)
        {
            bool due = MonsterBounce.ShakeOffDue(true, true, false, 1f, 0.8f) && !MonsterBounce.ShakeOffDue(false, true, false, 1f, 0.8f)
                && !MonsterBounce.ShakeOffDue(true, true, true, 1f, 0.8f) && !MonsterBounce.ShakeOffDue(true, true, false, 0.3f, 0.8f)
                && !MonsterBounce.ShakeOffDue(true, false, false, 1f, 0.8f);
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            float hi = 0f, lo = 0f;
            for (int i = 1; i < 200; i++) { float cv = MonsterBounce.ShakeOffCurve(i / 200f, M.ShakeOffHz, M.ShakeOffSeconds); hi = Mathf.Max(hi, cv); lo = Mathf.Min(lo, cv); }
            bool curve = MonsterBounce.ShakeOffCurve(0f, M.ShakeOffHz, M.ShakeOffSeconds) == 0f && MonsterBounce.ShakeOffCurve(1f, M.ShakeOffHz, M.ShakeOffSeconds) == 0f
                && hi > 0.6f && lo < -0.6f;
            Object.Destroy(M);
            bool rule = due && curve;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.ShakeOffEnabled || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    pick = b; break;
                }
            if (pick != null)
            {
                int n0 = pick.ShakeOffs;
                float peak = 0f;
                try
                {
                    pick.InWaterOverride = true;
                    float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                    while (Time.time - g1 < pick.Profile.ShakeOffMinSeconds + 0.2f && Time.realtimeSinceStartup - r1 < 4f) yield return null;
                    pick.InWaterOverride = false;
                    float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                    while (Time.time - g2 < pick.Profile.ShakeOffSeconds + 0.2f && Time.realtimeSinceStartup - r2 < 4f)
                    {
                        yield return null;
                        peak = Mathf.Max(peak, Mathf.Abs(pick.ShakeYawNow));
                    }
                }
                finally { pick.InWaterOverride = null; }
                var body = pick.GetComponent<Combatant>();
                bool interrupted = body != null && body.IsDead;
                int got = pick.ShakeOffs - n0;
                liveOk = interrupted || (got == 1 && peak > pick.Profile.ShakeOffYawDeg * 0.5f && !pick.ShakingOff);
                live = interrupted ? "died meanwhile (not judged)" : $"{pick.SpeciesId} shakes={got} twist={peak:0.0}deg over={!pick.ShakingOff}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_SHAKEOFF due={due} curve={curve} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
