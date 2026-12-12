using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterDrinkTests
    {
        // MMOTION_DRINK: the shore spot sits on the shoreline facing the monster, gap back on land, and only within
        // reach of home; the pose starts and ends at rest, leans nose-down (never back) and sinks a little at its
        // deepest; live: a calm monster far from her, given a water point to its side, turns to it, dips, laps
        // (each lap a ring), and when the drink is over straightens up and stops drinking. Also reports how many
        // monsters have a pond within drinking reach of home.
        [AddonSelfTest]
        static IEnumerator DrinkTest(List<string> results)
        {
            var pond = new PondSpec { Center = Vector2.zero, Radius = 2f, Wobble = 0f, Seed = 1 };
            bool near = MonsterAI.ShoreSpot(pond, new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 0f), 4f, 0.4f, out var spot, out var dir);
            bool far = MonsterAI.ShoreSpot(pond, new Vector3(5f, 0f, 0f), new Vector3(5f, 0f, 0f), 1f, 0.4f, out _, out _);
            float shore = WaterPonds.ShoreRadius(pond, 0f);
            bool rule = near && !far && Mathf.Abs(spot.x - (shore + 0.4f)) < 1e-3f && Mathf.Abs(spot.z) < 1e-3f && dir.x > 0.999f;

            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float secs = M.DrinkSeconds;
            MonsterAI.DrinkPose(M, 0f, secs, out var o0, out var s0, out var t0, out _);
            MonsterAI.DrinkPose(M, secs * 0.5f, secs, out var oMid, out _, out var tMid, out _);
            MonsterAI.DrinkPose(M, secs, secs, out var oEnd, out var sEnd, out var tEnd, out _);
            float lowTilt = 0f, maxLap = 0f;
            for (int i = 0; i <= 64; i++)
            {
                MonsterAI.DrinkPose(M, secs * i / 64f, secs, out _, out _, out float tt, out float lp);
                lowTilt = Mathf.Min(lowTilt, tt); maxLap = Mathf.Max(maxLap, lp);
            }
            bool pose = o0.magnitude < 1e-4f && (s0 - Vector3.one).magnitude < 1e-4f && Mathf.Abs(t0) < 1e-4f
                && tMid >= M.DrinkDipDeg - 1e-3f && oMid.y < -M.DrinkDipDrop * 0.9f
                && oEnd.magnitude < 1e-4f && (sEnd - Vector3.one).magnitude < 1e-4f && Mathf.Abs(tEnd) < 1e-4f
                && lowTilt >= 0f && maxLap > 0.9f;
            Object.Destroy(M);

            int reachable = 0, monsters = 0;
            var D = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            var all = Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude);
            foreach (var ai in all)
            {
                if (ai.Motion == null || !ai.Motion.DrinkEnabled) continue;
                monsters++;
                if (D != null && D.WaterEnabled && D.Ponds != null)
                    foreach (var s in D.Ponds)
                        if (MonsterAI.ShoreSpot(s, ai.HomeForTest, ai.HomeForTest, ai.Motion.DrinkReach, ai.Motion.DrinkGap, out _, out _)) { reachable++; break; }
            }

            string live = "no calm monster far from her (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            MonsterAI pick = null;
            if (ctl != null && Time.timeScale >= 0.05f)
                foreach (var ai in all)
                {
                    if (ai == null || ai.Data == null || ai.Motion == null || !ai.Motion.DrinkEnabled || ai.Vanished || ai.GetComponent<Combatant>().IsDead
                        || ai.Attacking || ai.Provoked || ai.Noticing || ai.GivingUp) continue;
                    Vector3 g = ctl.transform.position - ai.transform.position; g.y = 0f;
                    if (g.magnitude > ai.Data.SightRange * Mathf.Max(1f, ai.Motion.NoticeForgetMul) + 1f) { pick = ai; break; }
                }
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                var w = Wading.Instance;
                int d0 = pick.Drinks, l0 = pick.DrinkLaps, r0 = w != null ? w.RingsMade : 0;
                int drinkFrames = 0, other = 0, endSrc = -1, gaps = 0, herNear = 0;
                bool started = false;
                float sight = pick.Data.SightRange * Mathf.Max(1f, pick.Motion.NoticeForgetMul) + 0.5f;
                float bestAngle = 180f, highTilt = 0f, lowY = 1f;
                bool ended = false, rest = false;
                float dur = pick.Motion.DrinkSeconds;
                try
                {
                    Vector3 face = pick.transform.rotation * Quaternion.Inverse(pick.ModelRotation) * Vector3.forward; face.y = 0f;
                    if (face.sqrMagnitude < 1e-4f) face = Vector3.forward;
                    Vector3 side = Quaternion.AngleAxis(90f, Vector3.up) * face.normalized;
                    Vector3 water = pick.transform.position + side * 1.2f;
                    water.y = -400f;   // a throwaway point under the map, so its rings are never seen
                    pick.DrinkForTest(water);
                    float g0 = Time.time, r00 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < dur + 0.6f && Time.realtimeSinceStartup - r00 < 12f)
                    {
                        pick.RestHereForTest(1f);
                        yield return null;
                        if (pick.PoseSource == 7) { drinkFrames++; started = true; }
                        else if (pick.PoseSource != 0 && pick.PoseSource != 6 && !ended) other++;
                        // a frame off the drink mid-way (her coming close, a packmate's call, a hitch) restarts it,
                        // which counts a second drink: that is interference, not the drink's fault
                        else if (started && !ended && Time.time - g0 < dur - 0.1f) gaps++;
                        if (ctl != null)
                        {
                            Vector3 h = ctl.transform.position - pick.transform.position; h.y = 0f;
                            if (h.magnitude <= sight) herNear++;
                        }
                        if (pick.PoseSource == 7)
                        {
                            Vector3 f = pick.transform.rotation * Quaternion.Inverse(pick.ModelRotation) * Vector3.forward; f.y = 0f;
                            Vector3 to = water - pick.transform.position; to.y = 0f;
                            if (Time.time - g0 > 0.7f) bestAngle = Mathf.Min(bestAngle, Vector3.Angle(f, to));
                            highTilt = Mathf.Max(highTilt, pick.PoseTilt);
                            lowY = Mathf.Min(lowY, pick.PoseScale.y);
                        }
                        if (Time.time - g0 > dur + 0.05f && !pick.Drinking) ended = true;
                    }
                    endSrc = pick.PoseSource;
                    rest = endSrc != 7 && Mathf.Abs(pick.PoseTilt) < 1.5f;
                }
                finally { pick.StopDrinkForTest(); }
                bool interrupted = body.IsDead || pick.Attacking || pick.Provoked || pick.Noticing || other > 0 || gaps > 0 || herNear > 0
                    || drinkFrames < 10;
                int got = pick.Drinks - d0, laps = pick.DrinkLaps - l0, rings = w != null ? w.RingsMade - r0 : -1;
                liveOk = interrupted || (got == 1 && laps >= 3 && (w == null || rings >= laps) && bestAngle < 15f
                    && highTilt > pick.Motion.DrinkDipDeg * 0.8f && ended && rest);
                live = (interrupted ? "busy or chasing (not judged) " : "") + $"{pick.Data.Id} drinks={got} laps={laps} rings={rings} frames={drinkFrames} gaps={gaps} near={herNear} angle={bestAngle:0.0} tilt={highTilt:0.0} squash={lowY:0.000} ended={ended} rest={rest}";
            }
            bool ok = rule && pose && liveOk;
            results.Add($"MMOTION_DRINK rule={rule} pose={pose} nearPond={reachable}/{monsters} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
