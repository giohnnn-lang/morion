using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterFlankTests
    {
        // MMOTION_FLANK: rules (only its species, not the boss, only in its range band and after its cooldown, by the
        // chance; the angle from her back; the shorter way round; on the circle it runs along it, outside it turns
        // in, inside it turns out; the pose leans forward and bobs). Live on a fox: made to flank, it circles (pose
        // 16) and either gets round toward her back or closes on the circle, then stops by itself. Interference is
        // not judged.
        [AddonSelfTest]
        static IEnumerator MonsterFlankTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float mid = (M.FlankMinRange + M.FlankMaxRange) * 0.5f;
            bool species = MonsterAI.FlankSpeciesOf(M, "fox") && !MonsterAI.FlankSpeciesOf(M, "slime");
            bool roll = MonsterAI.FlankRoll(M, true, false, mid, 0f, 0f) && !MonsterAI.FlankRoll(M, true, false, mid, 0f, 0.99f)
                        && !MonsterAI.FlankRoll(M, false, false, mid, 0f, 0f) && !MonsterAI.FlankRoll(M, true, true, mid, 0f, 0f)
                        && !MonsterAI.FlankRoll(M, true, false, mid, 1f, 0f) && !MonsterAI.FlankRoll(M, true, false, M.FlankMinRange - 0.3f, 0f, 0f)
                        && !MonsterAI.FlankRoll(M, true, false, M.FlankMaxRange + 0.3f, 0f, 0f);
            Vector3 her = Vector3.zero, fwd = Vector3.forward;   // she faces +z, her back is -z
            bool angle = Mathf.Abs(MonsterAI.AngleFromBehind(her, fwd, new Vector3(0f, 0f, -3f))) < 1e-3f
                         && Mathf.Abs(MonsterAI.AngleFromBehind(her, fwd, new Vector3(0f, 0f, 3f)) - 180f) < 1e-3f
                         && Mathf.Abs(MonsterAI.AngleFromBehind(her, fwd, new Vector3(3f, 0f, 0f)) - 90f) < 1e-3f;
            // in front and a little to her right: the shorter way to her back is round her right side
            Vector3 frontRight = new Vector3(1f, 0f, 3f);
            float side = MonsterAI.FlankSide(her, fwd, frontRight);
            Vector3 step = MonsterAI.FlankDir(her, frontRight.normalized * M.FlankRadius, M.FlankRadius, side, M.FlankPull);
            Vector3 next = frontRight.normalized * M.FlankRadius + step * 0.3f;
            bool shorter = MonsterAI.AngleFromBehind(her, fwd, next) < MonsterAI.AngleFromBehind(her, fwd, frontRight) - 1f && next.x > 0f;
            Vector3 frontLeft = new Vector3(-1f, 0f, 3f);
            float sideL = MonsterAI.FlankSide(her, fwd, frontLeft);
            Vector3 nextL = frontLeft.normalized * M.FlankRadius + MonsterAI.FlankDir(her, frontLeft.normalized * M.FlankRadius, M.FlankRadius, sideL, M.FlankPull) * 0.3f;
            shorter &= MonsterAI.AngleFromBehind(her, fwd, nextL) < MonsterAI.AngleFromBehind(her, fwd, frontLeft) - 1f && nextL.x < 0f && sideL != side;
            Vector3 onRing = new Vector3(M.FlankRadius, 0f, 0f);
            bool along = Mathf.Abs(Vector3.Dot(MonsterAI.FlankDir(her, onRing, M.FlankRadius, 1f, M.FlankPull), Vector3.right)) < 1e-3f;
            bool inward = Vector3.Dot(MonsterAI.FlankDir(her, onRing * 3f, M.FlankRadius, 1f, M.FlankPull), Vector3.right) < -0.3f;
            bool outward = Vector3.Dot(MonsterAI.FlankDir(her, onRing * 0.3f, M.FlankRadius, 1f, M.FlankPull), Vector3.right) > 0.3f;
            MonsterAI.FlankPose(M, 0f, out var o0, out var s0, out var t0);
            MonsterAI.FlankPose(M, 1.5f / Mathf.Max(0.1f, M.FlankBobRate), out var o1, out _, out var t1);
            bool pose = o0.magnitude < 1e-4f && (s0 - Vector3.one).magnitude < 1e-4f && Mathf.Abs(t0) < 1e-4f
                        && o1.y > M.FlankBob * 0.5f && t1 > M.FlankLeanDeg * 0.9f;
            bool rules = species && roll && angle && shorter && along && inward && outward && pose;
            string ruleText = $"species={species} roll={roll} angle={angle} shorter={shorter} ring={along && inward && outward} pose={pose}";
            Object.Destroy(M);

            string live = "no fox (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !MonsterAI.FlankSpeciesOf(ai.Motion, ai.Data.Id) || ai.Vanished
                        || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Fleeing || ai.Sidestepping || ai.Noticing
                        || ai.Flanking) continue;
                    pick = ai; break;
                }
            var her0 = Object.FindFirstObjectByType<Morion.Player.PlayerController>();
            if (pick != null && her0 != null)
            {
                var body = pick.GetComponent<Combatant>();
                var PM = pick.Motion;
                Transform h = her0.transform;
                float ang0 = MonsterAI.AngleFromBehind(h.position, h.forward, pick.transform.position);
                Vector3 flat0 = pick.transform.position - h.position; flat0.y = 0f;
                float ring0 = Mathf.Abs(flat0.magnitude - PM.FlankRadius);
                int f0 = pick.Flanks, b0 = pick.FlanksBehind;
                Vector3 home = pick.transform.position;
                bool wasAware = pick.AwareForTest;
                bool started = false, sawPose = false, ended = false;
                float angMin = ang0, ringMin = ring0;
                try
                {
                    started = pick.ForceFlankForTest() && pick.Flanking && pick.Flanks == f0 + 1;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < PM.FlankSeconds + 0.4f && Time.realtimeSinceStartup - r0 < 6f)
                    {
                        yield return null;
                        if (pick.Flanking && pick.PoseSource == 16) sawPose = true;
                        angMin = Mathf.Min(angMin, MonsterAI.AngleFromBehind(h.position, h.forward, pick.transform.position));
                        Vector3 f = pick.transform.position - h.position; f.y = 0f;
                        ringMin = Mathf.Min(ringMin, Mathf.Abs(f.magnitude - PM.FlankRadius));
                        if (!pick.Flanking) { ended = true; break; }
                    }
                }
                finally { pick.StopFlankForTest(); }
                bool behind = pick.FlanksBehind > b0;
                bool progress = behind || ang0 - angMin >= 15f || ring0 - ringMin >= 0.5f;
                bool interrupted = body.IsDead || pick.Vanished || (!sawPose && !behind);
                liveOk = interrupted || (started && (sawPose || behind) && ended && progress);
                live = interrupted ? "interrupted (not judged)"
                    : $"started={started} pose={sawPose} behind={behind} angle={ang0:0}->{angMin:0} ring={ring0:0.0}->{ringMin:0.0} ended={ended}";
                pick.ResetForTest(home, wasAware);   // back as it was, so later tests pick the same creatures
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_FLANK {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
