using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterFleeTests
    {
        // MMOTION_FLEE: rules (only an ordinary creature at low health flees, on its roll; it glances back now and
        // then but not at first; it runs straight away from her; low hopping pose, rearing back while it glances).
        // Live: an ordinary creature made to flee ends up farther from her, shows the flee pose, glances back at
        // least once, and stops fleeing after its time (or is cornered, which also ends it). Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterFleeTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            float h = M.FleeHpShare * 0.5f;
            bool due = MonsterAI.FleeDue(M, false, false, h, 0f) && !MonsterAI.FleeDue(M, true, false, h, 0f)
                       && !MonsterAI.FleeDue(M, false, true, h, 0f) && !MonsterAI.FleeDue(M, false, false, M.FleeHpShare + 0.1f, 0f)
                       && !MonsterAI.FleeDue(M, false, false, h, 0.99f) && !MonsterAI.FleeDue(M, false, false, 0f, 0f);
            float ev = M.FleeLookBackEvery;
            bool glance = !MonsterAI.LookingBack(M, ev * 0.5f) && MonsterAI.LookingBack(M, ev + 0.01f)
                          && !MonsterAI.LookingBack(M, ev + M.FleeLookBackSeconds + 0.05f);
            Vector3 d = MonsterAI.FleeDir(new Vector3(3f, 5f, 0f), Vector3.zero, Vector3.forward);
            bool dir = Mathf.Abs(d.x - 1f) < 1e-4f && Mathf.Abs(d.y) < 1e-6f
                       && (MonsterAI.FleeDir(Vector3.zero, Vector3.zero, Vector3.back) - Vector3.back).sqrMagnitude < 1e-6f;
            MonsterAI.FleePose(M, 0.5f / Mathf.Max(0.01f, M.FleeHopRate), false, out var oUp, out var sUp, out var tRun);
            MonsterAI.FleePose(M, 0f, true, out var oBack, out _, out var tBack);
            bool pose = oUp.y > M.FleeHopHeight * 0.9f && sUp.y < 1f && tRun > 0f && oBack.y < 1e-4f && tBack < 0f;
            Object.Destroy(M);
            bool rules = due && glance && dir && pose;
            string ruleText = $"due={due} glance={glance} dir={dir} pose={pose}";

            string live = "no ordinary creature near her (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            MonsterAI pick = null;
            if (ctl != null && Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.FleeEnabled || !ai.HasTarget || ai.Vanished || ai.IsElite
                        || ai.GetComponent<BossPulse>() != null || ai.Data.XPReward >= 100 || ai.GetComponent<Combatant>().IsDead || ai.Attacking) continue;
                    pick = ai; break;
                }
            if (pick != null)
            {
                Vector3 her = ctl.transform.position;
                float d0 = Flat(pick.transform.position - her);
                int f0 = pick.Flees, e0 = pick.FleeEnds, c0 = pick.Cornered;
                pick.ForceFleeForTest();
                bool sawPose = false, sawBack = false;
                float far = d0, g0 = Time.time, r0 = Time.realtimeSinceStartup, dur = pick.Motion.FleeSeconds;
                while (Time.time - g0 < dur + 0.4f && Time.realtimeSinceStartup - r0 < 6f)
                {
                    if (pick.Fleeing && pick.PoseSource == 10) sawPose = true;
                    if (pick.FleeLookingBack) sawBack = true;
                    far = Mathf.Max(far, Flat(pick.transform.position - ctl.transform.position));
                    if (!pick.Fleeing && pick.FleeEnds > e0) break;
                    yield return null;
                }
                var body = pick.GetComponent<Combatant>();
                bool interrupted = body == null || body.IsDead || pick.Vanished;
                bool corner = pick.Cornered > c0;
                bool ended = !pick.Fleeing && pick.FleeEnds == e0 + 1;
                bool started = pick.Flees == f0 + 1;
                liveOk = interrupted || (started && sawPose && ended && (corner || (far > d0 + 1f && sawBack)));
                live = interrupted ? "interrupted (not judged)"
                    : $"{pick.Data.Id} started={started} pose={sawPose} away={far - d0:0.0}m glance={sawBack} ended={ended} cornered={corner}";
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_FLEE {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }

        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
    }
}
