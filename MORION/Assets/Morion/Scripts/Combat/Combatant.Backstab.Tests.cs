using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // COMBAT_BACKSTAB self-test: rules (a blow travelling the way it faces is from behind, one within the angle too,
    // one from the side or front is not, no direction never; the factor is 1 from the front, mul from behind, the
    // unaware mul if it had not noticed anyone). Live on a creature (its blow worked out, no real damage): with the test
    // flag on a blow from behind comes back multiplied by the rule (aware or not, whichever it is now) and counted, one
    // from the front unchanged, a direction-less tick unchanged; with the flag off from behind it is unchanged but
    // still counted (the sparks and words show). No live creature or the feature off: reported, not judged.
    public static class BackstabTests
    {
        [AddonSelfTest]
        static IEnumerator BackstabTest(List<string> results)
        {
            Vector3 f = Vector3.forward;
            bool angle = Combatant.StruckFromBehind(f, f, 55f) && Combatant.StruckFromBehind(f, Quaternion.Euler(0f, 40f, 0f) * f, 55f)
                         && !Combatant.StruckFromBehind(f, Vector3.right, 55f) && !Combatant.StruckFromBehind(f, -f, 55f)
                         && !Combatant.StruckFromBehind(f, Vector3.zero, 55f);
            bool factor = Combatant.BackstabFactor(false, true, 1.3f, 1.6f) == 1f && Mathf.Abs(Combatant.BackstabFactor(true, false, 1.3f, 1.6f) - 1.3f) < 1e-4f
                          && Mathf.Abs(Combatant.BackstabFactor(true, true, 1.3f, 1.6f) - 1.6f) < 1e-4f && Combatant.BackstabFactor(true, false, 0.5f, 1.6f) == 1f;
            bool rules = angle && factor;

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var c = a.GetComponent<Combatant>();
                if (c == null || c.IsDead || a.Motion == null || !a.Motion.BackstabEnabled || a.Vanished) continue;
                pick = a; break;
            }
            if (pick != null)
            {
                var c = pick.GetComponent<Combatant>();
                var M = pick.Motion;
                bool back = false, front = false, tick = false, off = false;
                Quaternion rot0 = pick.transform.rotation;
                float cd0 = pick.AttackCdForTest;
                try
                {
                    Vector3 face = pick.FacingDir();
                    Combatant.BackstabLiveForTest = true;
                    int n0 = c.BackstabsTaken;
                    float want = 50f * Combatant.BackstabFactor(true, !pick.HasTarget, M.BackstabMul, M.BackstabUnawareMul);
                    back = Mathf.Abs(c.BackstabRawForTest(50f, face) - want) < 1e-3f && c.BackstabsTaken == n0 + 1;
                    pick.transform.rotation = rot0;   // COMBAT_BACKTURN turned it round: put it back for the next blows
                    front = Mathf.Abs(c.BackstabRawForTest(50f, -face) - 50f) < 1e-4f && c.BackstabsTaken == n0 + 1;
                    tick = Mathf.Abs(c.BackstabRawForTest(50f, Vector3.zero) - 50f) < 1e-4f;
                    Combatant.BackstabLiveForTest = false;
                    off = Mathf.Abs(c.BackstabRawForTest(50f, face) - 50f) < 1e-4f && c.BackstabsTaken == n0 + 2;
                }
                finally
                {
                    Combatant.BackstabLiveForTest = false;
                    if (pick != null) { pick.transform.rotation = rot0; pick.AttackCdSetForTest(cd0); }
                }
                liveOk = back && front && tick && off;
                live = $"back={back} front={front} tick={tick} off={off} unaware={!pick.HasTarget}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"COMBAT_BACKSTAB angle={angle} factor={factor} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
