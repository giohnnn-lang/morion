using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterShroomDuckTests
    {
        // MMOTION_SHROOMDUCK: rules (only its species, not the boss or elites, only at low health, after the cooldown
        // and under the chance; the phases run down, hold, up and end; the duck goes low and wide, the pop goes taller
        // than rest and settles back; a blow on the cap is softened by the damage share). Live on a mushroom: a forced
        // duck shows pose 23 squashed low, softens a blow while down, then pops back to normal. Its state is put back
        // afterwards. Interference is not judged.
        [AddonSelfTest]
        static IEnumerator MonsterShroomDuckTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool species = MonsterAI.DuckSpeciesOf(M, "shroom") && !MonsterAI.DuckSpeciesOf(M, "slime") && !MonsterAI.DuckSpeciesOf(M, null);
            float low = M.ShroomDuckHpShare * 0.5f;
            bool due = MonsterAI.DuckDue(M, true, false, false, low, 0f, 0f)
                       && !MonsterAI.DuckDue(M, false, false, false, low, 0f, 0f)
                       && !MonsterAI.DuckDue(M, true, true, false, low, 0f, 0f)
                       && !MonsterAI.DuckDue(M, true, false, true, low, 0f, 0f)
                       && !MonsterAI.DuckDue(M, true, false, false, M.ShroomDuckHpShare + 0.1f, 0f, 0f)
                       && !MonsterAI.DuckDue(M, true, false, false, low, 1f, 0f)
                       && !MonsterAI.DuckDue(M, true, false, false, low, 0f, 0.999f)
                       && !MonsterAI.DuckDue(M, true, false, false, 0f, 0f, 0f);
            float d = M.ShroomDuckDown, h = M.ShroomDuckHold, u = M.ShroomDuckUp;
            bool phases = MonsterAI.DuckPhaseAt(M, d * 0.5f, out _) == MonsterAI.DuckPhase.Down
                          && MonsterAI.DuckPhaseAt(M, d + h * 0.5f, out _) == MonsterAI.DuckPhase.Hold
                          && MonsterAI.DuckPhaseAt(M, d + h + u * 0.5f, out _) == MonsterAI.DuckPhase.Up
                          && MonsterAI.DuckPhaseAt(M, d + h + u + 0.05f, out _) == MonsterAI.DuckPhase.None
                          && MonsterAI.DuckPhaseAt(M, -1f, out _) == MonsterAI.DuckPhase.None;
            MonsterAI.DuckPose(M, MonsterAI.DuckPhase.Down, 0f, 0f, out _, out var s0, out _);
            MonsterAI.DuckPose(M, MonsterAI.DuckPhase.Down, 1f, 0f, out _, out var s1, out _);
            MonsterAI.DuckPose(M, MonsterAI.DuckPhase.Up, 0.5f, 0f, out _, out var sp, out _);
            MonsterAI.DuckPose(M, MonsterAI.DuckPhase.Up, 1f, 0f, out _, out var se, out _);
            bool pose = (s0 - Vector3.one).magnitude < 1e-3f && Mathf.Abs(s1.y - M.ShroomDuckHeight) < 1e-3f && s1.x > 1f + M.ShroomDuckWiden * 0.9f
                        && sp.y > 1.05f && (se - Vector3.one).magnitude < 1e-3f;
            bool soft = Mathf.Abs(MonsterAI.DuckDamage(M, 10f) - 10f * M.ShroomDuckDamageMul) < 1e-4f && MonsterAI.DuckDamage(null, 10f) == 10f;
            bool rules = species && due && phases && pose && soft;
            string ruleText = $"species={species} due={due} phases={phases} pose={pose} soft={soft}";

            string live = "no mushroom (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            if (Time.timeScale >= 0.05f)
                foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    if (ai.Data == null || ai.Motion == null || !MonsterAI.DuckSpeciesOf(ai.Motion, ai.Data.Id) || ai.Vanished || ai.IsElite
                        || ai.GetComponent<Combatant>().IsDead || ai.Attacking || ai.Fleeing || ai.Lurking || ai.Springing
                        || ai.Sidestepping || ai.Noticing || ai.SporeNow != MonsterAI.SporePhase.None
                        || ai.DuckNow != MonsterAI.DuckPhase.None || ai.Launching || ai.KnockedDown || ai.FrozenNow) continue;
                    pick = ai; break;
                }
            if (pick != null)
            {
                var body = pick.GetComponent<Combatant>();
                var PM = pick.Motion;
                int n0 = pick.Ducks;
                bool started = false, low2 = false, guarded = false, ended = false;
                float softened = -1f;
                try
                {
                    started = pick.ForceDuckForTest() && pick.DuckNow == MonsterAI.DuckPhase.Down;
                    float dur = PM.ShroomDuckDown + PM.ShroomDuckHold + PM.ShroomDuckUp;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (Time.time - g0 < dur + 0.6f && Time.realtimeSinceStartup - r0 < 6f)
                    {
                        if (pick.PoseSource == 23 && pick.PoseScale.y < Mathf.Lerp(PM.ShroomDuckHeight, 1f, 0.35f)) low2 = true;
                        if (!guarded && pick.DuckNow == MonsterAI.DuckPhase.Hold && pick.DuckGuarding)
                        {
                            float raw = 10f;
                            MonsterAI.ShroomDuckLiveForTest = true;
                            try { pick.DuckIncoming(ref raw); } finally { MonsterAI.ShroomDuckLiveForTest = false; }
                            softened = raw;
                            guarded = true;
                        }
                        if (pick.DuckNow == MonsterAI.DuckPhase.None && Time.time - g0 > 0.05f) { ended = true; break; }
                        yield return null;
                    }
                    bool interrupted = body.IsDead || pick.Vanished || (!guarded && ended);
                    bool softOk = guarded && Mathf.Abs(softened - 10f * Mathf.Clamp(PM.ShroomDuckDamageMul, 0.1f, 1f)) < 1e-3f;
                    bool rest = ended && pick.PoseSource != 23;
                    liveOk = interrupted || (started && low2 && softOk && rest && pick.Ducks == n0 + 1);
                    live = interrupted ? "interrupted (not judged)" : $"started={started} low={low2} soft={softOk} ended={rest}";
                }
                finally
                {
                    MonsterAI.ShroomDuckLiveForTest = false;
                    pick.EndDuckForTest();
                    pick.ReadyDuckForTest();
                }
            }
            Object.Destroy(M);
            bool ok = rules && liveOk;
            results.Add($"MMOTION_SHROOMDUCK {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
