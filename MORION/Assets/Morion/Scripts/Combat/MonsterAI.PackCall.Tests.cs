using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class MonsterPackCallTests
    {
        // MMOTION_PACKCALL: the join delay is 0 right next to the one hit and ProvokeAllyDelay at the edge of the
        // radius. Live: two calm slimes 2 m apart; the first is hit once and the second, untouched, is provoked a
        // moment later (counted as called by the pack). Both are sent home after.
        [AddonSelfTest]
        static IEnumerator PackCallTest(List<string> results)
        {
            var why = new List<string>();
            if (MonsterAI.PackDelay(0f, 4f, 0.4f) > 1e-4f || Mathf.Abs(MonsterAI.PackDelay(4f, 4f, 0.4f) - 0.4f) > 1e-4f
                || Mathf.Abs(MonsterAI.PackDelay(2f, 4f, 0.4f) - 0.2f) > 1e-4f || MonsterAI.PackDelay(9f, 4f, 0.4f) > 0.4f + 1e-4f) why.Add("delay");

            string live = "fewer than two live slimes (skipped)";
            var slimes = new List<MonsterAI>();
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                if (ai.Data != null && ai.Data.Id == "slime" && ai.HasTarget && !ai.Vanished && !ai.GetComponent<Combatant>().IsDead) slimes.Add(ai);
            var M = slimes.Count > 0 ? slimes[0].Motion : null;
            if (M != null && (M.ProvokeAllyRadius <= 0f || M.ProvokeSeconds <= 0f)) live = "pack call off in the profile (skipped)";
            else if (slimes.Count >= 2 && !Morion.MenuState.AnyOpen)
            {
                var a = slimes[0]; var b = slimes[1];
                Vector3 side = a.transform.right; side.y = 0f; side = side.sqrMagnitude > 1e-4f ? side.normalized : Vector3.right;
                float gap = Mathf.Min(2f, M.ProvokeAllyRadius * 0.6f);
                var cc = b.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                b.transform.position = a.transform.position + side * gap;
                if (cc != null) cc.enabled = true;
                a.EndProvokeForTest(); b.EndProvokeForTest();
                yield return null;
                int called0 = b.CalledByPack;
                bool calmBefore = !b.Provoked;
                a.GetComponent<Combatant>().TakeDamage(1f, a.transform.forward, 0f);
                float wait = MonsterAI.PackDelay(gap, M.ProvokeAllyRadius, M.ProvokeAllyDelay) + 0.15f;
                float t0 = Time.time, r0 = Time.realtimeSinceStartup;
                while (Time.time - t0 < wait && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                yield return null;
                bool joined = b.Provoked && b.CalledByPack == called0 + 1;
                if (!calmBefore) why.Add("second slime already provoked");
                if (!joined) why.Add($"packmate not roused (provoked={b.Provoked} called={b.CalledByPack - called0})");
                live = $"gap {gap:0.0}m joined after ~{wait - 0.15f:0.00}s provoked={b.Provoked}";
                a.Respawn(); b.Respawn();
            }
            bool ok = why.Count == 0;
            results.Add($"MMOTION_PACKCALL {live} radius={(M != null ? M.ProvokeAllyRadius : 0f):0.0} {(ok ? "PASS" : string.Join(",", why) + " FAIL")}");
        }
    }
}
