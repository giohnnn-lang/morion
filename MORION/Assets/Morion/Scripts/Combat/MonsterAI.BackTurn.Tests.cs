using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // COMBAT_BACKTURN self-test: live on a creature (its blow worked out, no real damage): with the backstab live, a
    // blow from behind turns it round to face back along the blow and holds its bite at least BackTurnHold; with it
    // off the blow from behind leaves it facing as it was. Its facing and bite timer are put back. No live creature
    // or the feature off: reported, not judged.
    public static class BackTurnTests
    {
        [AddonSelfTest]
        static IEnumerator BackTurnTest(List<string> results)
        {
            string live = "no live creature (not judged)"; bool ok = true;
            MonsterAI pick = null;
            foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var c = a.GetComponent<Combatant>();
                if (c == null || c.IsDead || a.Motion == null || !a.Motion.BackTurnEnabled || !a.Motion.BackstabEnabled || a.Vanished) continue;
                pick = a; break;
            }
            if (pick != null)
            {
                var c = pick.GetComponent<Combatant>();
                Quaternion rot0 = pick.transform.rotation;
                float cd0 = pick.AttackCdForTest;
                bool turned = false, held = false, still = false;
                try
                {
                    Vector3 face = pick.FacingDir();
                    Combatant.BackstabLiveForTest = false;
                    c.BackstabRawForTest(50f, face);
                    still = Vector3.Dot(pick.FacingDir(), face) > 0.999f;
                    pick.AttackCdSetForTest(0f);
                    Combatant.BackstabLiveForTest = true;
                    int n0 = pick.BackTurns;
                    c.BackstabRawForTest(50f, face);
                    turned = pick.BackTurns == n0 + 1 && Vector3.Dot(pick.FacingDir(), -face) > 0.99f;
                    held = pick.AttackCdForTest >= pick.Motion.BackTurnHold - 1e-4f;
                }
                finally
                {
                    Combatant.BackstabLiveForTest = false;
                    if (pick != null) { pick.transform.rotation = rot0; pick.AttackCdSetForTest(cd0); }
                }
                ok = turned && held && still;
                live = $"turned={turned} held={held} still={still}";
            }
            yield return null;
            results.Add($"COMBAT_BACKTURN {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
