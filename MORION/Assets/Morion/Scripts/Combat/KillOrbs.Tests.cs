using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    public static class KillOrbsTests
    {
        // LOOK_ORBS: a burst of orbs a few metres from the heroine flies into her: every orb is absorbed
        // (none left over at the time limit; a real kill during the test may add more) and they leave the burst point first (hang) rather than snapping.
        [AddonSelfTest]
        static IEnumerator KillOrbsTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.KillOrbsEnabled) { results.Add("LOOK_ORBS off in profile PASS"); yield break; }
            var orbs = KillOrbs.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (orbs == null || ctl == null) { results.Add("LOOK_ORBS no orbs/heroine (skipped) PASS"); yield break; }

            int s0 = orbs.Spawned, a0 = orbs.Arrived, t0Out = orbs.TimedOut;
            var from = ctl.transform.position + ctl.transform.right * 3f + Vector3.up * 0.8f;
            orbs.Burst(from, 6);
            yield return null; yield return null;
            bool spawned = orbs.Spawned == s0 + 6 && orbs.Flying >= 6;
            bool hung = orbs.Arrived == a0;   // nobody arrives in the first frames: they burst out first
            float t0 = Time.realtimeSinceStartup;
            while (orbs.Arrived + orbs.TimedOut < a0 + t0Out + 6 && Time.realtimeSinceStartup - t0 < L.OrbMaxSeconds + 1f) yield return null;
            int arrived = orbs.Arrived - a0, late = orbs.TimedOut - t0Out;
            bool ok = spawned && hung && arrived >= 6 && late == 0;
            results.Add($"LOOK_ORBS spawned={spawned} hang={hung} arrived={arrived}/6 timedOut={late} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
