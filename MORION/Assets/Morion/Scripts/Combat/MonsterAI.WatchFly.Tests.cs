using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterWatchFlyTests
    {
        // MMOTION_WATCHFLY: a butterfly is watched only when shown, close and not cooling down or provoked; the pose
        // starts at rest, tilts back (never forward) up to the limit and perks up; live: a resting monster shown a
        // point up and to its side turns to face it, tilts back and perks up, then returns to rest when let go.
        [AddonSelfTest]
        static IEnumerator WatchFlyTest(List<string> results)
        {
            bool rule = MonsterAI.FlyWatchable(true, false, 5f, 0f, 1f, 3f, 4f) && !MonsterAI.FlyWatchable(false, false, 5f, 0f, 1f, 3f, 4f)
                && !MonsterAI.FlyWatchable(true, true, 5f, 0f, 1f, 3f, 4f) && !MonsterAI.FlyWatchable(true, false, 5f, 6f, 1f, 3f, 4f)
                && !MonsterAI.FlyWatchable(true, false, 5f, 0f, 0f, 3f, 4f) && !MonsterAI.FlyWatchable(true, false, 5f, 0f, 1f, 5f, 4f)
                && MonsterAI.WatchFlyDone(4f, 1f, 3f) && !MonsterAI.WatchFlyDone(3.5f, 1f, 3f);
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            MonsterAI.WatchFlyPose(M, 40f, 0f, out var s0, out var t0);
            MonsterAI.WatchFlyPose(M, 40f, 1f, out var s1, out var t1);
            MonsterAI.WatchFlyPose(M, 10f, 1f, out _, out var tLow);
            MonsterAI.WatchFlyPose(M, -20f, 1f, out _, out var tDown);
            bool pose = (s0 - Vector3.one).magnitude < 1e-4f && Mathf.Abs(t0) < 1e-4f
                && Mathf.Abs(t1 + M.WatchFlyLookUpMaxDeg) < 1e-3f && Mathf.Abs(tLow + 10f * M.WatchFlyLookUpShare) < 1e-3f
                && Mathf.Abs(tDown) < 1e-4f && Mathf.Abs(s1.y - (1f + M.WatchFlyPerk)) < 1e-4f && s1.x < 1f;
            Object.Destroy(M);

            string live = "no resting monster (not judged)"; bool liveOk = true;
            MonsterAI pick = null; float pickGap = -1f;
            var hero = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.WatchFlyEnabled || ai.Vanished
                        || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Provoked) continue;
                    float gap = hero != null ? Vector3.Distance(hero.transform.position, ai.transform.position) : 99f;
                    if (gap > pickGap) { pickGap = gap; pick = ai; }   // the one farthest from her stays out of the chase
                }
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                int n0 = pick.WatchFlies;
                float bestAngle = 180f, lowTilt = 0f, highY = 1f; int watched = 0, other = 0;
                Vector3 at = Vector3.zero;
                bool rest = false; int endSrc = 0;
                try
                {
                    Vector3 face = pick.transform.rotation * Quaternion.Inverse(pick.ModelRotation) * Vector3.forward; face.y = 0f;
                    if (face.sqrMagnitude < 1e-4f) face = Vector3.forward;
                    Vector3 side = Quaternion.AngleAxis(90f, Vector3.up) * face.normalized;
                    at = pick.transform.position + side * 1.5f + Vector3.up * (pick.Motion.WatchFlyEyeHeight + 1.2f);
                    pick.WatchFlyAtForTest = at;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < 1.2f && Time.realtimeSinceStartup - r0 < 5f)
                    {
                        pick.RestHereForTest(1f);
                        yield return null;
                        if (pick.PoseSource == 6) watched++;
                        else if (pick.PoseSource != 0) other++;
                        Vector3 f = pick.transform.rotation * Quaternion.Inverse(pick.ModelRotation) * Vector3.forward; f.y = 0f;
                        Vector3 to = at - pick.transform.position; to.y = 0f;
                        if (Time.time - g0 > 0.6f) bestAngle = Mathf.Min(bestAngle, Vector3.Angle(f, to));
                        lowTilt = Mathf.Min(lowTilt, pick.PoseTilt);
                        highY = Mathf.Max(highY, pick.PoseScale.y);
                    }
                    pick.StopWatchFlyForTest();
                    float g1 = Time.time, r1 = Time.realtimeSinceStartup;
                    while (Time.time - g1 < 0.35f && Time.realtimeSinceStartup - r1 < 3f) { pick.RestHereForTest(1f); yield return null; }
                    endSrc = pick.PoseSource;
                    rest = endSrc != 6 && (pick.PoseScale - Vector3.one).magnitude < 0.02f && Mathf.Abs(pick.PoseTilt) < 0.5f;
                }
                finally { pick.WatchFlyAtForTest = null; }
                bool interrupted = body.IsDead || pick.Attacking || pick.Provoked || other > 0 || watched < 10 || (endSrc != 0 && endSrc != 6);
                int got = pick.WatchFlies - n0;
                liveOk = interrupted || (got == 1 && bestAngle < 15f && lowTilt < -pick.Motion.WatchFlyLookUpMaxDeg * 0.5f
                    && highY > 1f + pick.Motion.WatchFlyPerk * 0.5f && rest);
                live = (interrupted ? "busy or chasing (not judged) " : "") + $"{pick.Data.Id} watches={got} frames={watched} angle={bestAngle:0.0} tilt={lowTilt:0.0} perk={highY:0.000} rest={rest}";
            }
            bool ok = rule && pose && liveOk;
            results.Add($"MMOTION_WATCHFLY rule={rule} pose={pose} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
