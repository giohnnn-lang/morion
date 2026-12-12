using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterWindedTests
    {
        // MMOTION_WINDED: moving above the chase share counts as chasing; the weight gains while chasing and recovers
        // otherwise, inside 0..1; live: a creature told it chases gets winded at the profile's rate and breathes that
        // much faster, then gets its breath back when told it stopped.
        [AddonSelfTest]
        static IEnumerator WindedTest(List<string> results)
        {
            bool rule = MonsterBounce.WindedChasing(2.5f, 3f, 0.7f) && !MonsterBounce.WindedChasing(1f, 3f, 0.7f) && !MonsterBounce.WindedChasing(2f, 0f, 0.7f)
                && Mathf.Approximately(MonsterBounce.WindedStep(0f, true, 1f, 0.25f, 0.12f), 0.25f)
                && Mathf.Approximately(MonsterBounce.WindedStep(0.5f, false, 1f, 0.25f, 0.12f), 0.38f)
                && MonsterBounce.WindedStep(0.9f, true, 1f, 0.25f, 0.12f) == 1f && MonsterBounce.WindedStep(0.05f, false, 1f, 0.25f, 0.12f) == 0f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.WindedEnabled || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }   // the one farthest from her is the least likely to be hit meanwhile
                }
            if (pick != null)
            {
                // judged frame by frame: each frame the weight must take one WindedStep from the last, and the breath
                // rate must be the calm rate times the drowsy and winded multipliers of that frame
                var P = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                var mai = pick.GetComponent<MonsterAI>();
                float worstW = 0f, worstRate = 0f, peak = 0f, after = 1f, w0 = pick.WindedWeight, chaseT = 0f; int frames = 0, gone = 0;
                try
                {
                    foreach (bool chase in new[] { true, false })
                    {
                        pick.WindedChasingOverride = chase;
                        float prev = pick.WindedWeight;
                        // it may already be winded from a real chase when the test starts: recover from wherever it got to
                        float secs = chase ? 1.5f : pick.WindedWeight / Mathf.Max(0.01f, P.WindedRecoverPerSecond) + 0.3f;
                        float g = Time.time, r = Time.realtimeSinceStartup;
                        while (Time.time - g < secs && Time.realtimeSinceStartup - r < secs + 5f)
                        {
                            yield return null;
                            if (Time.deltaTime <= 0f) continue;
                            // another self-test may kill, hide or disable it meanwhile: its Update skips those frames
                            if (pick == null || !pick.isActiveAndEnabled || (body != null && body.IsDead) || (mai != null && mai.Vanished))
                            { gone++; if (pick == null) break; prev = pick.WindedWeight; continue; }
                            float want = MonsterBounce.WindedStep(prev, chase, Time.deltaTime, P.WindedGainPerSecond, P.WindedRecoverPerSecond);
                            worstW = Mathf.Max(worstW, Mathf.Abs(pick.WindedWeight - want));
                            float rate = P.BreathRate * Mathf.Lerp(1f, P.DrowsyBreathRateMul, pick.DrowsyWeight) * Mathf.Lerp(1f, P.WindedBreathRateMul, pick.WindedWeight);
                            worstRate = Mathf.Max(worstRate, Mathf.Abs(pick.BreathRateNow - rate));
                            prev = pick.WindedWeight;
                            if (chase) chaseT += Time.deltaTime;
                            frames++;
                        }
                        if (pick == null) break;
                        if (chase) peak = pick.WindedWeight; else after = pick.WindedWeight;
                    }
                }
                finally { if (pick != null) pick.WindedChasingOverride = null; }
                bool notJudged = pick == null || gone > 0 || frames < 10;
                float wantPeak = Mathf.Min(1f, w0 + chaseT * P.WindedGainPerSecond);
                liveOk = notJudged || (worstW < 1e-3f && worstRate < 1e-3f && Mathf.Abs(peak - wantPeak) < 0.02f && after < 0.02f);
                live = (notJudged ? "died, hidden or paused (not judged) " : "") + $"{(pick != null ? pick.SpeciesId : "gone")} gone={gone} track={worstW:0.0000} rate={worstRate:0.0000} frames={frames} start={w0:0.00} peak={peak:0.00}/{wantPeak:0.00} after={after:0.00}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_WINDED rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
