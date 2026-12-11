using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class NoticeTests
    {
        // MMOTION_NOTICE: the startle is due only when she comes into sight of a calm, unprovoked monster outside
        // its cooldown; the pose starts and ends at rest with a hop in the middle; live: a slime that has her in
        // sight, made to forget her, startles once (it hops) and then goes on.
        [AddonSelfTest]
        static IEnumerator NoticeTest(List<string> results)
        {
            bool rule = MonsterAI.NoticeDue(false, true, false, 10f, 4f) && !MonsterAI.NoticeDue(true, true, false, 10f, 4f)
                && !MonsterAI.NoticeDue(false, false, false, 10f, 4f) && !MonsterAI.NoticeDue(false, true, true, 10f, 4f)
                && !MonsterAI.NoticeDue(false, true, false, 1f, 4f);
            var M = ScriptableObject.CreateInstance<Data.CreatureMotionProfile>();
            MonsterAI.NoticePose(M, 0f, out var o0, out var s0, out var t0p);
            MonsterAI.NoticePose(M, 0.6f, out var om, out _, out var tm);
            MonsterAI.NoticePose(M, 1f, out var o1, out var s1, out var t1p);
            bool pose = o0.magnitude < 1e-4f && (s0 - Vector3.one).magnitude < 1e-4f && Mathf.Abs(t0p) < 1e-3f
                && om.y > M.NoticeHop * 0.8f && tm < -M.NoticeTiltDeg * 0.5f
                && o1.magnitude < 1e-3f && (s1 - Vector3.one).magnitude < 1e-3f && Mathf.Abs(t1p) < 1e-2f;
            Object.Destroy(M);

            string live = "no slime with her in sight (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            MonsterAI slime = null;
            if (ctl != null)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Data.Id != "slime" || !ai.HasTarget || ai.Vanished || ai.GetComponent<Combatant>().IsDead) continue;
                    Vector3 g = ctl.transform.position - ai.transform.position; g.y = 0f;
                    if (g.magnitude <= ai.Data.SightRange && g.magnitude > ai.Data.AttackRange + 0.5f) { slime = ai; break; }
                }
            if (slime != null && slime.Motion != null && slime.Motion.NoticeEnabled && Time.timeScale >= 0.05f)
            {
                slime.EndProvokeForTest();
                slime.ForgetForTest();
                int n0 = slime.Notices;
                float hop = 0f, g0 = Time.time, r0 = Time.realtimeSinceStartup;
                float dur = slime.Motion.NoticeSeconds;
                while (Time.time - g0 < dur + 0.2f && Time.realtimeSinceStartup - r0 < 3f)
                {
                    hop = Mathf.Max(hop, slime.PoseOffset.y);
                    yield return null;
                }
                var body = slime.GetComponent<Combatant>();
                bool interrupted = body.IsDead || slime.Attacking || slime.Provoked;
                int got = slime.Notices - n0;
                liveOk = interrupted || (got == 1 && hop > slime.Motion.NoticeHop * 0.5f && !slime.Noticing);
                live = interrupted ? "interrupted (not judged)" : $"notices={got} hop={hop:0.00}m over={!slime.Noticing}";
            }
            bool ok = rule && pose && liveOk;
            results.Add($"MMOTION_NOTICE rule={rule} pose={pose} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
