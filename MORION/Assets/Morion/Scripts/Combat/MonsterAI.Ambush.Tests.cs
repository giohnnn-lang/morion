using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterAmbushTests
    {
        // MMOTION_AMBUSH: rules (only listed species, never the boss or an elite, on its roll; it springs when she is
        // close, or it is provoked or hurt; lying in wait is low, wide and sunk; the spring starts flat, rises
        // stretched and ends at rest). Live on a slime (or any ordinary creature): made to lie in wait it shows the flat
        // pose and stays put while she is away; made to spring it leaps toward her (pose 13), counts as noticing her
        // (her startle) without a separate notice, and ends. Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterAmbushTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool species = MonsterAI.AmbushSpeciesOf(M, "slime") && !MonsterAI.AmbushSpeciesOf(M, "fox");
            bool roll = MonsterAI.AmbushRoll(M, true, false, false, 0f) && !MonsterAI.AmbushRoll(M, false, false, false, 0f)
                        && !MonsterAI.AmbushRoll(M, true, true, false, 0f) && !MonsterAI.AmbushRoll(M, true, false, true, 0f)
                        && !MonsterAI.AmbushRoll(M, true, false, false, 0.99f);
            bool due = MonsterAI.SpringDue(M, M.AmbushRange - 0.1f, false, false) && !MonsterAI.SpringDue(M, M.AmbushRange + 1f, false, false)
                       && MonsterAI.SpringDue(M, 99f, true, false) && MonsterAI.SpringDue(M, 99f, false, true);
            MonsterAI.LurkPose(M, 0f, out var lo, out var ls, out _);
            MonsterAI.SpringPose(M, 0f, out _, out var s0, out _, out float a0);
            MonsterAI.SpringPose(M, 0.5f, out var om, out var sm, out _, out float am);
            MonsterAI.SpringPose(M, 1f, out var o1, out var s1, out _, out float a1);
            bool pose = ls.y < 0.5f && ls.x > 1.1f && lo.y < 0f
                        && s0.y < 0.5f && a0 == 0f && om.y > M.AmbushPopHeight * 0.9f && sm.y > 1f && am > 0.5f
                        && o1.magnitude < 1e-3f && (s1 - Vector3.one).magnitude < 1e-3f && a1 == 1f;
            Object.Destroy(M);
            bool rules = species && roll && due && pose;
            string ruleText = $"species={species} roll={roll} due={due} pose={pose}";

            string live = "no ordinary creature away from her (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            MonsterAI pick = null;
            if (ctl != null && Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.AmbushEnabled || !ai.HasTarget || ai.Vanished || ai.IsElite
                        || ai.GetComponent<BossPulse>() != null || ai.Data.XPReward >= 100 || ai.GetComponent<Combatant>().IsDead
                        || ai.Attacking || ai.Provoked || ai.Lurking) continue;
                    var hb = ai.GetComponent<Combatant>();
                    if (hb.HP < hb.MaxHP - 0.01f) continue;   // a hurt one would spring at once
                    Vector3 g = ai.transform.position - ctl.transform.position; g.y = 0f;
                    if (g.magnitude <= ai.Motion.AmbushRange + 1f) continue;
                    if (pick == null || ai.Data.Id == "slime") pick = ai;
                    if (ai.Data.Id == "slime") break;
                }
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                Vector3 start = pick.transform.position;
                bool wasAware = pick.AwareForTest;
                pick.LurkForTest();
                bool flat = false;
                float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (Time.time - g0 < 0.3f && Time.realtimeSinceStartup - r0 < 2f)
                {
                    if (pick.Lurking && pick.PoseSource == 13 && pick.PoseScale.y < 0.6f) flat = true;
                    yield return null;
                }
                Vector3 still = pick.transform.position - start; still.y = 0f;
                bool stayed = pick.Lurking && still.magnitude < 0.05f;
                int notices = pick.Notices, any = MonsterAI.AnyNotices, s0n = pick.Springs;
                float d0 = Vector3.Distance(Flat(pick.transform.position), Flat(ctl.transform.position));
                pick.SpringForTest();
                bool sprang = pick.Springing && pick.Springs == s0n + 1 && !pick.Lurking && MonsterAI.AnyNotices == any + 1;
                bool rose = false;
                g0 = Time.time; r0 = Time.realtimeSinceStartup;
                float dur = pick.Motion.AmbushPopSeconds;
                while (pick.Springing && Time.time - g0 < dur + 0.4f && Time.realtimeSinceStartup - r0 < 3f)
                {
                    if (pick.PoseSource == 13 && pick.PoseOffset.y > pick.Motion.AmbushPopHeight * 0.5f) rose = true;
                    yield return null;
                }
                float d1 = Vector3.Distance(Flat(pick.transform.position), Flat(ctl.transform.position));
                bool interrupted = body.IsDead || pick.Vanished;
                bool closer = d1 < d0 - 0.2f;
                bool noNotice = pick.Notices == notices;
                bool ended = !pick.Springing;
                liveOk = interrupted || (flat && stayed && sprang && rose && closer && noNotice && ended);
                live = interrupted ? "interrupted (not judged)"
                    : $"{pick.Data.Id} flat={flat} stayed={stayed} sprang={sprang} rose={rose} closer={closer}({d0:0.0}->{d1:0.0}m) noNotice={noNotice} ended={ended}";
                pick.ResetForTest(start, wasAware);   // back as it was, so later tests pick the same creatures as before
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_AMBUSH {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }
    }
}
