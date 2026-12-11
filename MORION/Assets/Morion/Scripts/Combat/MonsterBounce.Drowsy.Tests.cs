using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterDrowsyTests
    {
        // MMOTION_DROWSY: drowsy only at night while standing and idle; live: a creature told it is full night
        // settles toward its drowsy target, and wakes when told it is day.
        [AddonSelfTest]
        static IEnumerator DrowsyTest(List<string> results)
        {
            bool rule = Mathf.Approximately(MonsterBounce.DrowsyTarget(true, 1f, 0f, false), 1f) && MonsterBounce.DrowsyTarget(false, 1f, 0f, false) == 0f
                && MonsterBounce.DrowsyTarget(true, 0f, 0f, false) == 0f && MonsterBounce.DrowsyTarget(true, 1f, 0f, true) == 0f
                && MonsterBounce.DrowsyTarget(true, 1f, 0.6f, false) == 0f && Mathf.Approximately(MonsterBounce.DrowsyTarget(true, 0.5f, 0f, false), 0.5f);

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.DrowsyEnabled || (c != null && c.IsDead) || (ai != null && (ai.Vanished || ai.Attacking))) continue;
                    if (pick == null || b.Energy < pick.Energy) pick = b;   // the stillest one
                }
            if (pick != null)
            {
                float nightW = 0f, nightT = 0f, dayW = 1f;
                try
                {
                    pick.NightOverride = 1f;
                    float rate = Mathf.Max(0.05f, pick.Profile.DrowsyRate);
                    float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                    while (Time.time - g1 < 1f / rate + 0.5f && Time.realtimeSinceStartup - r1 < 6f) yield return null;
                    nightW = pick.DrowsyWeight; nightT = pick.DrowsyTargetNow;
                    pick.NightOverride = 0f;
                    float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                    while (Time.time - g2 < 1f / (rate * 4f) + 0.3f && Time.realtimeSinceStartup - r2 < 4f) yield return null;
                    dayW = pick.DrowsyWeight;
                }
                finally { pick.NightOverride = null; }
                var body = pick.GetComponent<Combatant>();
                bool notJudged = (body != null && body.IsDead) || nightT < 0.3f;   // it moved or got busy at the end
                liveOk = notJudged || (Mathf.Abs(nightW - nightT) < 0.2f && nightW > 0.25f && dayW < 0.05f);
                live = (notJudged ? "busy or moving (not judged) " : "") + $"{pick.SpeciesId} night={nightW:0.00}/{nightT:0.00} day={dayW:0.00}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_DROWSY rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
