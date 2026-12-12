using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterSidestepTests
    {
        // MMOTION_SIDESTEP: rules (only listed species, never the boss, only close and in front of her, off cooldown,
        // not busy, on its roll; the side is square to her line; the hop eases out and arcs up, squashed at both ends,
        // back to rest). Live: a creature made to hop moves mostly sideways to her line by about its hop distance
        // (or the other way if blocked), evades a blow while in the air (and only then), shows the hop pose and lands.
        [AddonSelfTest]
        static IEnumerator MonsterSidestepTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            M.SidestepSpecies = "fox, wolfling";
            bool species = MonsterAI.SidestepSpecies(M, "fox") && MonsterAI.SidestepSpecies(M, "wolfling") && !MonsterAI.SidestepSpecies(M, "slime");
            float r = M.SidestepRange;
            bool want = MonsterAI.WantSidestep(M, true, false, r * 0.5f, 1f, 0f, false, 0f)
                        && !MonsterAI.WantSidestep(M, false, false, r * 0.5f, 1f, 0f, false, 0f)
                        && !MonsterAI.WantSidestep(M, true, true, r * 0.5f, 1f, 0f, false, 0f)
                        && !MonsterAI.WantSidestep(M, true, false, r + 0.5f, 1f, 0f, false, 0f)
                        && !MonsterAI.WantSidestep(M, true, false, r * 0.5f, -1f, 0f, false, 0f)
                        && !MonsterAI.WantSidestep(M, true, false, r * 0.5f, 1f, 1f, false, 0f)
                        && !MonsterAI.WantSidestep(M, true, false, r * 0.5f, 1f, 0f, true, 0f)
                        && !MonsterAI.WantSidestep(M, true, false, r * 0.5f, 1f, 0f, false, 0.99f);
            Vector3 sd = MonsterAI.SideDir(new Vector3(0f, 0f, 3f), Vector3.zero, 1f);
            bool side = Mathf.Abs(sd.z) < 1e-4f && Mathf.Abs(Mathf.Abs(sd.x) - 1f) < 1e-4f
                        && (MonsterAI.SideDir(new Vector3(0f, 0f, 3f), Vector3.zero, -1f) + sd).sqrMagnitude < 1e-6f;
            MonsterAI.HopPose(M, 0f, out var o0, out var s0, out _);
            MonsterAI.HopPose(M, 0.5f, out var om, out _, out var tm);
            MonsterAI.HopPose(M, 1f, out var o1, out var s1, out _);
            bool hop = MonsterAI.HopAlong(0f) == 0f && MonsterAI.HopAlong(0.5f) > 0.5f && MonsterAI.HopAlong(1f) == 1f
                       && o0.y < 1e-4f && s0.y < 1f && om.y > M.SidestepHeight * 0.9f && tm > 0f && o1.y < 1e-3f && s1.y < 1f;
            Object.Destroy(M);
            bool rules = species && want && side && hop;
            string ruleText = $"species={species} want={want} side={side} hop={hop}";

            string live = "no creature near her (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<Morion.Player.PlayerController>();
            MonsterAI pick = null;
            if (ctl != null && Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !ai.Motion.SidestepEnabled || !ai.HasTarget || ai.Vanished
                        || ai.GetComponent<BossPulse>() != null || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Fleeing) continue;
                    if (pick == null || ai.Data.Id == "fox") pick = ai;
                    if (ai.Data.Id == "fox") break;
                }
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                Vector3 her = ctl.transform.position;
                Vector3 start = pick.transform.position;
                Vector3 line = start - her; line.y = 0f;
                int n0 = pick.Sidesteps, e0 = body.Evaded;
                bool evadedBefore = body.Evading;
                pick.ForceSidestepForTest(1f);
                bool inAir = pick.Sidestepping && body.Evading;
                bool slipped = body.TryEvade() && body.Evaded == e0 + 1;
                bool sawPose = false;
                float g0 = Time.time, r0 = Time.realtimeSinceStartup, dur = pick.Motion.SidestepSeconds;
                while (pick.Sidestepping && Time.time - g0 < dur + 0.5f && Time.realtimeSinceStartup - r0 < 3f)
                {
                    if (pick.PoseSource == 11) sawPose = true;
                    yield return null;
                }
                bool interrupted = body.IsDead || pick.Vanished;
                Vector3 moved = pick.transform.position - start; moved.y = 0f;
                float along = line.sqrMagnitude > 1e-4f ? Mathf.Abs(Vector3.Dot(moved, line.normalized)) : 0f;
                float across = Mathf.Sqrt(Mathf.Max(0f, moved.sqrMagnitude - along * along));
                bool landed = !pick.Sidestepping && pick.Sidesteps == n0 + 1;
                yield return new WaitForSeconds(0.1f);
                bool after = !body.Evading;
                bool sideways = across > pick.Motion.SidestepDistance * 0.5f && across > along;
                liveOk = interrupted || evadedBefore || (inAir && slipped && sawPose && landed && after && sideways);
                live = interrupted || evadedBefore ? "interrupted (not judged)"
                    : $"{pick.Data.Id} inAir={inAir} slipped={slipped} pose={sawPose} landed={landed} across={across:0.00}m along={along:0.00}m after={after}";
            }
            bool ok = rules && liveOk;
            results.Add($"MMOTION_SIDESTEP {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
