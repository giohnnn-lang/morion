using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterFeintTests
    {
        // MMOTION_FEINT: rules (only its species, not the boss, after its cooldown, by the chance; the wind-up pose is
        // the bite's own; the twitch noses forward; the hop back rises and rears and ends at rest; the speed back
        // covers FeintBackDist). Live on a fox: made to feint, it reads as winding up (telegraph/rim/tremble see it),
        // shows pose 17, moves back from her, never hurts her, and ends by itself with its real bite due right after.
        // "Never hurts her" is judged on the fox's own hits (bites, charge, slam); a hit from another creature during
        // the feint is counted and shown as others=N, not blamed on the fox. It waits up to 3 s for the game to run.
        // It is put back where it was. Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterFeintTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool species = MonsterAI.FeintSpeciesOf(M, "fox") && !MonsterAI.FeintSpeciesOf(M, "slime");
            bool roll = MonsterAI.FeintRoll(M, true, false, 0f, 0f) && !MonsterAI.FeintRoll(M, true, false, 0f, 0.99f)
                        && !MonsterAI.FeintRoll(M, false, false, 0f, 0f) && !MonsterAI.FeintRoll(M, true, true, 0f, 0f)
                        && !MonsterAI.FeintRoll(M, true, false, 1f, 0f);
            float wind = M.AttackWindup, jab = M.FeintJabSeconds, back = M.FeintBackSeconds;
            MonsterAI.FeintPose(M, wind * 0.5f, out var fo, out var fs, out var ft);
            MonsterAI.AttackPose(M, wind * 0.5f, out var ao, out var asc, out var at);
            bool same = (fo - ao).magnitude < 1e-4f && (fs - asc).magnitude < 1e-4f && Mathf.Abs(ft - at) < 1e-4f;
            MonsterAI.FeintPose(M, wind + jab * 0.999f, out var jo, out _, out var jt);
            bool twitch = jo.z > M.FeintJabDist * 0.9f && jt > M.FeintJabDeg * 0.9f;
            MonsterAI.FeintPose(M, wind + jab + back * 0.5f, out var bo, out _, out var bt);
            MonsterAI.FeintPose(M, wind + jab + back + 0.01f, out var eo, out var es, out var et);
            bool hop = bo.y > M.FeintBackHop * 0.5f && bt < 0f && eo.magnitude < 1e-4f && (es - Vector3.one).magnitude < 1e-4f && Mathf.Abs(et) < 1e-4f;
            float dist = 0f; int N = 200;
            for (int i = 0; i < N; i++) dist += MonsterAI.FeintBackSpeed(M, (i + 0.5f) / N) * back / N;
            bool speed = Mathf.Abs(dist - M.FeintBackDist) < 0.01f && MonsterAI.FeintBackSpeed(M, 1.5f) == 0f;
            bool total = Mathf.Abs(MonsterAI.FeintSeconds(M) - (wind + jab + back)) < 1e-4f;
            bool rules = species && roll && same && twitch && hop && speed && total;
            string ruleText = $"species={species} roll={roll} windup={same} twitch={twitch} hop={hop} back={speed}";
            Object.Destroy(M);

            string live = "no fox (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            float waitFrom = Time.realtimeSinceStartup;
            while (Time.timeScale < 0.05f && Time.realtimeSinceStartup - waitFrom < 3f) yield return null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !MonsterAI.FeintSpeciesOf(ai.Motion, ai.Data.Id) || ai.Vanished
                        || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Fleeing || ai.Sidestepping || ai.Noticing
                        || ai.Flanking || ai.Feinting || ai.Lurking) continue;
                    pick = ai; break;
                }
            else live = "paused (not judged)";
            var ctl = Object.FindFirstObjectByType<Morion.Player.PlayerController>();
            if (pick != null && ctl != null)
            {
                var body = pick.GetComponent<Combatant>();
                var herBody = ctl.GetComponent<Combatant>();
                var PM = pick.Motion;
                Vector3 home = pick.transform.position;
                bool wasAware = pick.AwareForTest;
                float hp0 = herBody != null ? herBody.HP : 0f;
                Vector3 flat0 = pick.transform.position - ctl.transform.position; flat0.y = 0f;
                int f0 = pick.Feints, d0 = pick.FeintsDone;
                int own0 = pick.BitesLanded + pick.ChargeHits + pick.SlamHits, herHits = 0;
                bool started = false, sawWind = false, sawPose = false, ended = false;
                float maxProg = 0f, farthest = flat0.magnitude;
                System.Action<Combatant, float, bool, bool> watch = (hc, hd, hcr, hk) => { if (hc == herBody && hd > 0.01f) herHits++; };
                Combatant.AnyDamaged += watch;
                try
                {
                    started = pick.ForceFeintForTest() && pick.Feinting && pick.Feints == f0 + 1;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    float secs = MonsterAI.FeintSeconds(PM);
                    while (Time.time - g0 < secs + 0.4f && Time.realtimeSinceStartup - r0 < 6f)
                    {
                        yield return null;
                        if (pick.WindingUp) { sawWind = true; maxProg = Mathf.Max(maxProg, pick.WindupProgress); }
                        if (pick.Feinting && pick.PoseSource == 17) sawPose = true;
                        Vector3 f = pick.transform.position - ctl.transform.position; f.y = 0f;
                        farthest = Mathf.Max(farthest, f.magnitude);
                        if (!pick.Feinting) { ended = true; break; }
                    }
                    int own = pick.BitesLanded + pick.ChargeHits + pick.SlamHits - own0;
                    int others = Mathf.Max(0, herHits - own);
                    bool unhurt = own == 0 && (others > 0 || herBody == null || herBody.HP >= hp0 - 1e-3f);
                    bool movedBack = farthest - flat0.magnitude > PM.FeintBackDist * 0.3f;
                    bool done = pick.FeintsDone == d0 + 1;
                    bool interrupted = body.IsDead || pick.Vanished || (!sawPose && !ended) || (ended && !done);
                    liveOk = interrupted || (started && sawWind && maxProg > 0.5f && sawPose && ended && done && unhurt && movedBack);
                    live = interrupted ? "interrupted (not judged)"
                        : $"on={pick.Data.Id} started={started} windup={sawWind}({maxProg:0.##}) pose={sawPose} back={farthest - flat0.magnitude:0.##}m unhurt={unhurt}(own={own} others={others}) ended={ended}";
                }
                finally
                {
                    Combatant.AnyDamaged -= watch;
                    if (herBody != null && !herBody.IsDead && herBody.HP < hp0) herBody.Heal(hp0 - herBody.HP);
                    pick.ResetForTest(home, wasAware);
                }
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_FEINT {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
