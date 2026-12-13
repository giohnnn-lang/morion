using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class ShotDodgeTests
    {
        // MMOTION_SHOTDODGE: rules (a creature down the shot's line and close to it is in its path, one behind the
        // shot, too far or off to the side is not; it hops square to the line, away from the side the line passes;
        // it waits its reaction time, but never past its share of the flight). Live on a nimble creature after her:
        // a failed roll or a shot off to the side does nothing; a shot straight at it makes it hop clear, mostly
        // sideways to the shot, evading while in the air.
        [AddonSelfTest]
        static IEnumerator ShotDodgeTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float lane = M.ShotDodgeLane, range = M.ShotDodgeRange;
            bool path = MonsterAI.InShotLane(M, Vector3.zero, Vector3.forward, new Vector3(lane * 0.5f, 0f, range * 0.5f), out float al, out _) && Mathf.Abs(al - range * 0.5f) < 1e-3f
                     && !MonsterAI.InShotLane(M, Vector3.zero, Vector3.forward, new Vector3(0f, 0f, -2f), out _, out _)
                     && !MonsterAI.InShotLane(M, Vector3.zero, Vector3.forward, new Vector3(0f, 0f, range + 1f), out _, out _)
                     && !MonsterAI.InShotLane(M, Vector3.zero, Vector3.forward, new Vector3(lane + 0.5f, 0f, 3f), out _, out _);
            Vector3 dr = MonsterAI.ShotDodgeDir(Vector3.forward, Vector3.zero, new Vector3(0.4f, 0f, 4f), 1f);
            Vector3 dl = MonsterAI.ShotDodgeDir(Vector3.forward, Vector3.zero, new Vector3(-0.4f, 0f, 4f), 1f);
            bool away = dr.x > 0.99f && dl.x < -0.99f && Mathf.Abs(dr.z) < 1e-4f;
            float fast = MonsterAI.ShotDodgeDelay(M, 1f, 18f), slow = MonsterAI.ShotDodgeDelay(M, 9f, 18f);
            bool delay = fast <= (1f / 18f) * M.ShotDodgeReactShare + 1e-4f && Mathf.Abs(slow - Mathf.Min(M.ShotDodgeReact, 0.5f * M.ShotDodgeReactShare)) < 1e-4f;
            Object.Destroy(M);
            bool rules = path && away && delay;
            string ruleText = $"path={path} away={away} delay={delay}";

            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.ShotDodgeEnabled || !MonsterAI.SidestepSpecies(ai.Motion, ai.Data.Id) || !ai.HasTarget || ai.Vanished
                        || ai.GetComponent<BossPulse>() != null || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Fleeing || ai.Sidestepping) continue;
                    pick = ai; break;
                }
            if (pick == null) { results.Add($"MMOTION_SHOTDODGE {ruleText} no nimble creature after her (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var body = pick.GetComponent<Combatant>();
            bool was = MonsterAI.ShotDodgeLiveForTest;
            bool quietRoll = false, quietSide = false, takes = false, hopped = false, evaded = false, sideways = false, interrupted = false;
            Vector3 start = pick.transform.position, dir = Vector3.forward;
            try
            {
                MonsterAI.ShotDodgeLiveForTest = true;
                var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
                Vector3 her = ctl != null ? ctl.transform.position : start - Vector3.forward * 5f;
                dir = start - her; dir.y = 0f;
                if (dir.sqrMagnitude < 0.25f) dir = Vector3.forward;
                dir.Normalize();
                Vector3 origin = start - dir * 5f;
                Vector3 offside = origin + Vector3.Cross(Vector3.up, dir) * (pick.Motion.ShotDodgeLane + 1.5f);
                pick.ReadyShotDodgeForTest();   // an earlier hop's cooldown must not hide this one
                quietRoll = !pick.ConsiderShot(origin, dir, 18f, 0.999f, 0.5f) && !pick.ShotDodgePending;
                quietSide = !pick.ConsiderShot(offside, dir, 18f, 0f, 0.5f) && !pick.ShotDodgePending;
                takes = pick.ConsiderShot(origin, dir, 18f, 0f, 0.8f) && pick.ShotDodgePending;
            }
            catch (System.Exception e) { Debug.LogException(e); }
            int n0 = pick.ShotDodges;
            float r0 = Time.realtimeSinceStartup, g0 = Time.time;
            while (takes && pick.ShotDodges == n0 && Time.time - g0 < 1f && Time.realtimeSinceStartup - r0 < 2f) yield return null;
            hopped = pick.ShotDodges == n0 + 1;
            if (hopped) evaded = body.Evading && pick.Sidestepping;
            r0 = Time.realtimeSinceStartup; g0 = Time.time;
            while (pick.Sidestepping && Time.time - g0 < pick.Motion.SidestepSeconds + 0.5f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
            interrupted = body.IsDead || pick.Vanished;
            Vector3 moved = pick.transform.position - start; moved.y = 0f;
            float along = Mathf.Abs(Vector3.Dot(moved, dir));
            float across = Mathf.Sqrt(Mathf.Max(0f, moved.sqrMagnitude - along * along));
            sideways = across > pick.Motion.SidestepDistance * 0.4f && across > along;
            pick.ClearShotDodgeForTest();
            MonsterAI.ShotDodgeLiveForTest = was;
            bool live = interrupted || (quietRoll && quietSide && takes && hopped && evaded && sideways);
            bool ok = rules && live;
            results.Add($"MMOTION_SHOTDODGE {ruleText} species={pick.Data.Id} quietRoll={quietRoll} quietSide={quietSide} takes={takes} hopped={hopped} evaded={evaded} sideways={sideways}({across:0.00}/{along:0.00}){(interrupted ? " interrupted (not judged)" : "")} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
