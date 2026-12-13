using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class AirJuggleTests
    {
        // COMBAT_AIRJUGGLE: rules (an air hit lands harder by the set share, none when off; a lift moves it back toward
        // the top of its arc and never forward; only so many lifts). Live on a creature that can be launched: a hit
        // while it is up in the air lands harder and lifts it back up; after the set number of lifts, air hits still
        // land harder but no longer lift; a hit once it is down again is plain.
        [AddonSelfTest]
        static IEnumerator AirJuggleTest(List<string> results)
        {
            var M = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool mul = Mathf.Abs(MonsterAI.AirHitMul(M) - (1f + M.AirJuggleBonus)) < 1e-4f;
            M.AirJuggleEnabled = false; mul &= MonsterAI.AirHitMul(M) == 1f; M.AirJuggleEnabled = true;
            bool lift = MonsterAI.LiftTo(M, 0.3f) == 0.3f && MonsterAI.LiftTo(M, 0.9f) < 0.9f && MonsterAI.LiftTo(M, 0.9f) >= 0.5f;
            bool cap = MonsterAI.CanLift(M, 0) && !MonsterAI.CanLift(M, Mathf.Max(0, M.AirJuggleMax));
            Object.Destroy(M);
            bool rules = mul && lift && cap;
            string ruleText = $"mul={mul} lift={lift} cap={cap}";

            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Data == null || ai.Motion == null || !ai.Motion.LaunchEnabled || !ai.Motion.AirJuggleEnabled || ai.Vanished || ai.Heavy
                    || ai.IsElite || ai.GetComponent<BossPulse>() != null || ai.FrozenNow || ai.FreezeBusy) continue;   // an elite's traits change the damage
                var b = ai.GetComponent<Combatant>();
                if (b == null || b.IsDead) continue;
                pick = ai; break;
            }
            if (pick == null) { results.Add($"COMBAT_AIRJUGGLE {ruleText} no creature to launch (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            var body = pick.GetComponent<Combatant>();
            var PM = pick.Motion;
            float hp0 = body.HP, max0 = body.MaxHP;
            bool was = MonsterAI.AirJuggleLiveForTest;
            bool harder = false, lifted = false, capped = false, plain = false;
            float got = 0f, want = 0f, kBefore = 0f, kAfter = 0f;
            try
            {
                MonsterAI.AirJuggleLiveForTest = true;
                body.SetHealth(99999f, 99999f);
                pick.ClearLaunchForTest();
                if (pick.TryLaunch())
                {
                    pick.AgeLaunchForTest(0.85f);
                    kBefore = pick.LaunchKForTest;
                    int lifts0 = pick.AirLifts, hits0 = pick.AirHits;
                    float before = body.HP;
                    body.TakeDamage(20f, Vector3.forward, 0f, false);
                    got = before - body.HP;
                    want = Mathf.Max(1f, 20f * Combatant.LastComboMul * MonsterAI.AirHitMul(PM) - body.DefenseStat);
                    harder = Mathf.Abs(got - want) < 1e-2f && pick.AirHits == hits0 + 1;
                    kAfter = pick.LaunchKForTest;
                    lifted = pick.AirLifts == lifts0 + 1 && kAfter < kBefore - 0.05f && kAfter >= 0.5f - 1e-3f;
                    for (int i = 0; i < PM.AirJuggleMax + 1; i++) { pick.AgeLaunchForTest(0.85f); body.TakeDamage(5f, Vector3.forward, 0f, false); }
                    capped = pick.AirLifts - lifts0 == Mathf.Max(0, PM.AirJuggleMax) && pick.AirHits == hits0 + PM.AirJuggleMax + 2;
                }
                pick.ClearLaunchForTest();
                int h1 = pick.AirHits;
                float b2 = body.HP;
                body.TakeDamage(20f, Vector3.forward, 0f, false);
                float plainWant = Mathf.Max(1f, 20f * Combatant.LastComboMul - body.DefenseStat);
                plain = pick.AirHits == h1 && Mathf.Abs((b2 - body.HP) - plainWant) < 1e-2f;
            }
            finally
            {
                MonsterAI.AirJuggleLiveForTest = was;
                pick.ClearLaunchForTest();
                body.SetHealth(hp0, max0);
            }
            yield return null;
            bool ok = rules && harder && lifted && capped && plain;
            results.Add($"COMBAT_AIRJUGGLE {ruleText} on={pick.Data.Id} harder={harder}({got:0.0}/{want:0.0}) lifted={lifted}({kBefore:0.00}->{kAfter:0.00}) capped={capped} plain={plain} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
