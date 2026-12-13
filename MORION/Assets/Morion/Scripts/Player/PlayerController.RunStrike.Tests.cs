using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class RunStrikeTests
    {
        // RUN_STRIKE: rules (only the first swing of a chain, only at sprint speed, only in live play, not when
        // switched off). Live on her: a swing at sprint speed becomes a running strike (more damage, a longer and
        // faster step-in, pending until it lands, then it shoves harder); the same swing at walking speed, or as
        // the second swing, stays plain. Her step-in is put back afterwards.
        [AddonSelfTest]
        static IEnumerator RunStrikeTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            float run = 2.6f, fast = run * P.RunStrikeMinSpeedShare + 0.2f, slow = run * 0.8f;
            bool rules = PlayerController.IsRunStrike(P, 0, fast, run, true) && !PlayerController.IsRunStrike(P, 1, fast, run, true)
                      && !PlayerController.IsRunStrike(P, 0, slow, run, true) && !PlayerController.IsRunStrike(P, 0, fast, run, false);
            P.RunStrikeEnabled = false;
            rules &= !PlayerController.IsRunStrike(P, 0, fast, run, true);
            Object.Destroy(P);

            var pc = Object.FindAnyObjectByType<PlayerController>();
            if (pc == null) { results.Add($"RUN_STRIKE rules={rules} no heroine (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            bool harder = false, lunge = false, shove = false, plainWalk = false, plainSecond = false;
            float got = 0f, want = 0f;
            try
            {
                PlayerController.RunStrikeLiveForTest = true;
                var Q = HeroineMotionProfile.LoadOrDefault();
                const float r = 2.6f;
                int n0 = pc.RunStrikes;
                got = pc.RunStrikeForTest(0, r * Q.RunStrikeMinSpeedShare + 0.5f, r, 10f);
                want = 10f * Mathf.Max(0f, Q.RunStrikeDamageMul);
                harder = Mathf.Abs(got - want) < 1e-3f && pc.RunStrikes == n0 + 1;
                lunge = pc.RunStrikePending && Mathf.Abs(pc.LungeBoostNow - Mathf.Max(1f, Q.RunStrikeLungeMul)) < 1e-4f;
                float k = pc.RunStrikeLandForTest(5f);
                shove = Mathf.Abs(k - 5f * Mathf.Max(0f, Q.RunStrikeKnockMul)) < 1e-3f && !pc.RunStrikePending;

                float w = pc.RunStrikeForTest(0, r * 0.7f, r, 10f);
                plainWalk = Mathf.Abs(w - 10f) < 1e-4f && !pc.RunStrikePending && Mathf.Abs(pc.LungeBoostNow - 1f) < 1e-4f;
                float s2 = pc.RunStrikeForTest(1, r * Q.RunStrikeMinSpeedShare + 0.5f, r, 10f);
                plainSecond = Mathf.Abs(s2 - 10f) < 1e-4f && !pc.RunStrikePending;
            }
            finally
            {
                PlayerController.RunStrikeLiveForTest = false;
                pc.RunStrikeResetForTest();
            }
            yield return null;
            bool ok = rules && harder && lunge && shove && plainWalk && plainSecond;
            results.Add($"RUN_STRIKE rules={rules} harder={harder}({got:0.0}/{want:0.0}) lunge={lunge} shove={shove} plainWalk={plainWalk} plainSecond={plainSecond} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
