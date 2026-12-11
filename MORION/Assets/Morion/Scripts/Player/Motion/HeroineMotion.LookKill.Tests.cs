using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class LookKillTests
    {
        // HMOTION_LOOKKILL: her gaze is held on a fallen target only while enabled and within the linger.
        [AddonSelfTest]
        static IEnumerator LookKillTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            float L = P.LookKillLinger;
            bool rule = HeroineMotion.KillHoldDue(true, true, 0f, L) && HeroineMotion.KillHoldDue(true, true, L * 0.9f, L)
                && !HeroineMotion.KillHoldDue(true, true, L + 0.1f, L) && !HeroineMotion.KillHoldDue(true, false, 0f, L)
                && !HeroineMotion.KillHoldDue(false, true, 0f, L);
            Object.Destroy(P);
            var m = Object.FindAnyObjectByType<HeroineMotion>();
            string seen = m != null ? $"killLooks={m.KillLooks}" : "no heroine";
            results.Add($"HMOTION_LOOKKILL rule={rule} {seen} linger={L:0.0}s {(rule ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
