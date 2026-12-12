using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterTurnStepTests
    {
        // MMOTION_TURNSTEP: turning on the spot adds one hop (π of gait phase) per TurnStepDegPerHop degrees, either
        // way round; a slow turn, a moving creature or a disabled profile adds none; live: a creature told it turns
        // on the spot at 90 deg/s steps round at that rate with at least the step energy, and stops when told 10.
        [AddonSelfTest]
        static IEnumerator TurnStepTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float hop = MonsterBounce.TurnStepAdvance(P.TurnStepDegPerHop, 0f, 1f, P);
            float left = MonsterBounce.TurnStepAdvance(-P.TurnStepDegPerHop, 0f, 1f, P);
            float slow = MonsterBounce.TurnStepAdvance(P.TurnStepMinDegS * 0.5f, 0f, 1f, P);
            float moving = MonsterBounce.TurnStepAdvance(90f, P.TurnStepMaxSpeed + 0.5f, 1f, P);
            P.TurnStepEnabled = false;
            float off = MonsterBounce.TurnStepAdvance(90f, 0f, 1f, P);
            Object.DestroyImmediate(P);
            bool rule = Mathf.Abs(hop - Mathf.PI) < 1e-4f && Mathf.Abs(left - Mathf.PI) < 1e-4f && slow == 0f && moving == 0f && off == 0f;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (!b.isActiveAndEnabled || b.Visual == null || b.Profile == null || !b.Profile.TurnStepEnabled || (c != null && c.IsDead) || (ai != null && ai.Vanished)) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }
                }
            if (pick != null)
            {
                var Q = pick.Profile;
                var body = pick.GetComponent<Combatant>();
                var mai = pick.GetComponent<MonsterAI>();
                float worst = 0f, total = 0f, lowEnergy = 1f, slowMax = 0f, secs = 0f; int frames = 0, gone = 0;
                try
                {
                    foreach (float rate in new[] { 90f, 10f })
                    {
                        pick.TurnYawRateOverride = rate;
                        float len = rate > 50f ? 0.6f : 0.25f, g = Time.time, r = Time.realtimeSinceStartup;
                        while (Time.time - g < len && Time.realtimeSinceStartup - r < len + 5f)
                        {
                            yield return null;
                            if (Time.deltaTime <= 0f) continue;
                            if (pick == null || !pick.isActiveAndEnabled || (body != null && body.IsDead) || (mai != null && mai.Vanished)) { gone++; if (pick == null) break; continue; }
                            if (rate > 50f)
                            {
                                float want = MonsterBounce.TurnStepAdvance(rate, 0f, Time.deltaTime, Q);
                                worst = Mathf.Max(worst, Mathf.Abs(pick.TurnStepAdvanceNow - want));
                                total += pick.TurnStepAdvanceNow; secs += Time.deltaTime;
                                lowEnergy = Mathf.Min(lowEnergy, pick.Energy);
                                frames++;
                            }
                            else slowMax = Mathf.Max(slowMax, pick.TurnStepAdvanceNow);
                        }
                        if (pick == null) break;
                    }
                }
                finally { if (pick != null) pick.TurnYawRateOverride = null; }
                float hops = total / Mathf.PI, wantHops = secs * 90f / Mathf.Max(1f, Q.TurnStepDegPerHop);
                bool notJudged = pick == null || gone > 0 || frames < 8;
                liveOk = notJudged || (worst < 1e-5f && Mathf.Abs(hops - wantHops) < 0.01f && lowEnergy >= Q.TurnStepEnergy - 0.02f && slowMax == 0f);
                live = (notJudged ? "died, hidden or paused (not judged) " : "") + $"{(pick != null ? pick.SpeciesId : "gone")} track={worst:0.00000} hops={hops:0.00}/{wantHops:0.00} energy={lowEnergy:0.00} slow={slowMax:0.000} frames={frames}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_TURNSTEP rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
