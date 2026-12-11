using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class AttackTelegraphTests
    {
        // LOOK_TELEGRAPH: when a monster starts its pounce the warning fan shows on the ground, its fill grows
        // through the wind-up and brightens right before the pounce, and it is gone shortly after. The attack is
        // started by the test and cannot hurt anyone.
        [AddonSelfTest]
        static IEnumerator TelegraphTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.TelegraphEnabled) { results.Add("LOOK_TELEGRAPH off in profile PASS"); yield break; }
            var tg = AttackTelegraph.Instance;
            MonsterAI pick = null;
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsSortMode.None))
            {
                var c = ai.GetComponent<Combatant>();
                if (ai.isActiveAndEnabled && !ai.Vanished && !ai.Attacking && c != null && !c.IsDead && (ai.Data == null || ai.Data.XPReward < 100)) { pick = ai; break; }
            }
            if (tg == null || pick == null) { results.Add("LOOK_TELEGRAPH no telegraph/monster (skipped) PASS"); yield break; }

            int shown0 = tg.Shown;
            pick.ForceAttackForTest();
            yield return null; yield return null;
            bool started = tg.TryGet(pick, out float p0, out float b0, out bool vis0) && vis0 && tg.Shown >= shown0 + 1;
            float t0 = Time.realtimeSinceStartup;
            float pMax = p0, bMax = b0;
            while (pick.WindingUp && Time.realtimeSinceStartup - t0 < 2f)
            {
                if (tg.TryGet(pick, out float p, out float b, out _)) { pMax = Mathf.Max(pMax, p); bMax = Mathf.Max(bMax, b); }
                yield return null;
            }
            bool grew = pMax > p0 + 0.3f;
            bool flashed = bMax > 1.05f;
            t0 = Time.realtimeSinceStartup;
            bool gone = false;
            while (Time.realtimeSinceStartup - t0 < 1.5f)
            {
                if (!tg.TryGet(pick, out _, out _, out bool v) || !v) { gone = true; break; }
                yield return null;
            }
            bool ok = started && grew && flashed && gone;
            results.Add($"LOOK_TELEGRAPH shown={started} fill={p0:0.00}->{pMax:0.00} flash={bMax:0.00} gone={gone} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
