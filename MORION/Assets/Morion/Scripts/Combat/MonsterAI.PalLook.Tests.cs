using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Combat
{
    public static class PalLookTests
    {
        // MMOTION_PALLOOK: the nearest point within range is picked on the ground plane, nothing past the range or on
        // top of itself; a packmate already in front is not worth a turn; live: every live monster's nearest calm
        // packmate is within its range, living, calm and not itself.
        [AddonSelfTest]
        static IEnumerator PalLookTest(List<string> results)
        {
            var pts = new List<Vector3> { new Vector3(3f, 0f, 0f), new Vector3(0f, 5f, 1f), new Vector3(0f, 0f, 0f), new Vector3(9f, 0f, 0f) };
            bool rule = MonsterAI.NearestWithin(Vector3.zero, pts, 3.5f) == 1
                && MonsterAI.NearestWithin(Vector3.zero, pts, 0.5f) == -1
                && MonsterAI.NearestWithin(Vector3.zero, new List<Vector3>(), 3.5f) == -1
                && !MonsterAI.PalWorthTurning(Vector3.forward, new Vector3(0.1f, 0f, 1f), 30f)
                && MonsterAI.PalWorthTurning(Vector3.forward, Vector3.right, 30f)
                && !MonsterAI.PalWorthTurning(Vector3.forward, Vector3.zero, 30f);

            yield return null;
            int n = 0, withPal = 0; bool live = true; string bad = "";
            foreach (var ai in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                if (ai.Motion == null || ai.Vanished) continue;
                n++;
                float r = Mathf.Max(0f, ai.Motion.PalLookRange);
                var pal = ai.NearestPal(r);
                if (pal == null) continue;
                withPal++;
                Vector3 d = pal.transform.position - ai.transform.position; d.y = 0f;
                var pb = pal.GetComponent<Combatant>();
                if (pal == ai || d.magnitude > r + 1e-3f || pal.Vanished || pal.Attacking || (pb != null && pb.IsDead))
                { live = false; bad = $" bad={ai.name}->{pal.name}"; }
            }
            bool ok = rule && live;
            results.Add($"MMOTION_PALLOOK rule={rule} monsters={n} withPal={withPal}{bad} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
