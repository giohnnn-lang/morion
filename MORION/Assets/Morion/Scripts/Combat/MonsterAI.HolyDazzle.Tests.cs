using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterHolyDazzleTests
    {
        // MMOTION_HOLYDAZZLE: rules (only alive, not attacking, not heavy, in reach; the pose rears back and settles to
        // rest at the end). Live, on a real light creature dazzled by the test from a point beside it: it rears back and
        // turns its face away from the light, stops shielding its eyes when the time is up and is still slowed after;
        // its slow, facing and pose go back after.
        [AddonSelfTest]
        static IEnumerator MonsterHolyDazzleTest(List<string> results)
        {
            var M0 = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool due = MonsterAI.DazzleDue(true, true, false, false, 3f, 5f) && !MonsterAI.DazzleDue(true, true, true, false, 3f, 5f)
                       && !MonsterAI.DazzleDue(true, true, false, true, 3f, 5f) && !MonsterAI.DazzleDue(true, true, false, false, 6f, 5f)
                       && !MonsterAI.DazzleDue(false, true, false, false, 1f, 5f) && !MonsterAI.DazzleDue(true, false, false, false, 1f, 5f);
            MonsterAI.DazzlePose(M0, 0.5f, 0f, out var sMid, out var tMid);
            MonsterAI.DazzlePose(M0, 1f, 0f, out var sEnd, out var tEnd);
            bool pose = tMid < -M0.HolyDazzleTiltDeg * 0.8f && sMid.y < 1f && Mathf.Abs(tEnd) < 1e-3f && Mathf.Abs(sEnd.y - 1f) < 1e-3f;
            Object.Destroy(M0);
            bool rules = due && pose;

            string live = "no creature (not judged)"; bool liveOk = true;
            float wait0 = Time.realtimeSinceStartup;
            while ((Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) && Time.realtimeSinceStartup - wait0 < 3f) yield return null;
            if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                MonsterAI pick = null;
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
                {
                    if (!ai.RunsForTest || ai.Heavy || ai.Attacking || ai.FrozenNow || ai.FreezeBusy || ai.Launching || ai.Dreading || ai.Motion == null
                        || !ai.Motion.HolyDazzleEnabled || ai.Motion.HolyDazzleSeconds < 0.3f) continue;
                    pick = ai; break;
                }
                if (pick != null)
                {
                    var M = pick.Motion;
                    Quaternion rot = pick.transform.rotation;
                    float sf0 = pick.SlowFactor, su0 = pick.SlowUntil;
                    int d0 = pick.Dazzles;
                    try
                    {
                        pick.ParryClearForTest();
                        Vector3 from = pick.transform.position - pick.transform.right * 2f;   // the light off to its left
                        pick.DazzleForTest(from);
                        bool began = pick.Dazzled && pick.Dazzles == d0 + 1;
                        float minTilt = 0f, bestAway = -1f;
                        float g0 = Time.time, r0 = Time.realtimeSinceStartup, len = M.HolyDazzleSeconds;
                        while (pick.Dazzled && Time.time - g0 < len * 0.7f && Time.realtimeSinceStartup - r0 < len + 3f && pick.RunsForTest)
                        {
                            yield return null;
                            minTilt = Mathf.Min(minTilt, pick.PoseTilt);
                            Vector3 away = pick.transform.position - from; away.y = 0f;
                            if (away.sqrMagnitude > 1e-4f) bestAway = Mathf.Max(bestAway, Vector3.Dot(pick.transform.forward, away.normalized));
                        }
                        g0 = Time.time; r0 = Time.realtimeSinceStartup;
                        while (pick.Dazzled && Time.time - g0 < len + 0.3f && Time.realtimeSinceStartup - r0 < len + 3f) yield return null;
                        if (!pick.RunsForTest) live = "interrupted (not judged)";
                        else
                        {
                            bool reared = minTilt < -M.HolyDazzleTiltDeg * 0.4f;
                            bool turned = bestAway > 0.6f;
                            bool over = !pick.Dazzled;
                            bool slowed = M.HolyDazzleSlow >= 1f || M.HolyDazzleSlowSeconds <= 0.05f || (pick.SlowFactor < 1f && Time.time < pick.SlowUntil);
                            liveOk = began && reared && turned && over && slowed;
                            live = $"began={began} reared={reared}({minTilt:0}) turned={turned}({bestAway:0.00}) over={over} slowed={slowed}";
                        }
                    }
                    finally
                    {
                        pick.DazzleClearForTest();
                        pick.SlowFactor = sf0; pick.SlowUntil = su0;
                        pick.ResetForTest(pick.transform.position, pick.AwareForTest);
                        pick.transform.rotation = rot;
                    }
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_HOLYDAZZLE due={due} pose={pose} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
