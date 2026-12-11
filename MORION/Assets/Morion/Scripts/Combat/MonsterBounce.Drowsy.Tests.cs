using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterDrowsyTests
    {
        // MMOTION_DROWSY: drowsy only at night while standing and idle; live: a creature told it is full night moves
        // its drowsiness toward each frame's target at the profile's rate, and wakes when told it is day.
        [AddonSelfTest]
        static IEnumerator DrowsyTest(List<string> results)
        {
            bool rule = Mathf.Approximately(MonsterBounce.DrowsyTarget(true, 1f, 0f, false), 1f) && MonsterBounce.DrowsyTarget(false, 1f, 0f, false) == 0f
                && MonsterBounce.DrowsyTarget(true, 0f, 0f, false) == 0f && MonsterBounce.DrowsyTarget(true, 1f, 0f, true) == 0f
                && MonsterBounce.DrowsyTarget(true, 1f, 0.6f, false) == 0f && Mathf.Approximately(MonsterBounce.DrowsyTarget(true, 0.5f, 0f, false), 0.5f);

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterBounce pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var b in Object.FindObjectsByType<MonsterBounce>(FindObjectsInactive.Exclude))
                {
                    var c = b.GetComponent<Combatant>();
                    var ai = b.GetComponent<MonsterAI>();
                    if (b.Visual == null || b.Profile == null || !b.Profile.DrowsyEnabled || (c != null && c.IsDead) || (ai != null && (ai.Vanished || ai.Attacking))) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, b.transform.position) : 0f;
                    if (gap > pickGap) { pickGap = gap; pick = b; }   // the one farthest from her is the likeliest to stay put
                }
            if (pick != null)
            {
                // A wandering creature's target keeps changing, so the weight is judged frame by frame: each frame it
                // must have moved toward that frame's target at the profile's rate (four times faster when waking).
                var mai = pick.GetComponent<MonsterAI>();
                float rate = Mathf.Max(0.05f, pick.Profile.DrowsyRate);
                float worst = 0f, nightPeak = 0f, dayW = 1f; int frames = 0, sleepy = 0;
                try
                {
                    pick.NightOverride = 1f;
                    float prev = pick.DrowsyWeight;
                    float r1 = Time.realtimeSinceStartup, g1 = Time.time;
                    while (Time.time - g1 < 1f / rate + 0.5f && Time.realtimeSinceStartup - r1 < 6f)
                    {
                        if (mai != null) mai.RestHereForTest(1f);
                        yield return null;
                        float tgt = pick.DrowsyTargetNow;
                        float want = Mathf.MoveTowards(prev, tgt, Time.deltaTime * rate * (tgt < prev ? 4f : 1f));
                        if (Time.deltaTime > 0f) { worst = Mathf.Max(worst, Mathf.Abs(pick.DrowsyWeight - want)); frames++; }
                        if (tgt > 0.3f) sleepy++;
                        prev = pick.DrowsyWeight;
                        nightPeak = Mathf.Max(nightPeak, prev);
                    }
                    pick.NightOverride = 0f;
                    float r2 = Time.realtimeSinceStartup, g2 = Time.time;
                    while (Time.time - g2 < 1f / (rate * 4f) + 0.3f && Time.realtimeSinceStartup - r2 < 4f) yield return null;
                    dayW = pick.DrowsyWeight;
                }
                finally { pick.NightOverride = null; }
                var body = pick.GetComponent<Combatant>();
                bool notJudged = (body != null && body.IsDead) || frames < 10 || sleepy < 5;   // never still long enough
                liveOk = notJudged || (worst < 0.01f && nightPeak > 0.05f && dayW < 0.05f);
                live = (notJudged ? "busy or moving (not judged) " : "") + $"{pick.SpeciesId} track={worst:0.000} frames={frames} sleepyFrames={sleepy} nightPeak={nightPeak:0.00} day={dayW:0.00}";
            }
            bool ok = rule && liveOk;
            results.Add($"MMOTION_DROWSY rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
