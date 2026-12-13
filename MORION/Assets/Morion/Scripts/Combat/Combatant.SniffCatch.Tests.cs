using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // COMBAT_SNIFFCATCH self-test: rules (caught only while sniffing, unaware, not from behind, not already napping
    // and with a direction; the feature off never). Live on a creature that just caught the smell at its own spot (its
    // blow worked out, no real damage; nap catch held off for the run): with the test flag on a blow from the front
    // comes back multiplied when it had not noticed anyone (unchanged if it had), is counted and ends the sniffing, and
    // a second blow is plain; from behind it is left to the back stab; a direction-less tick is unchanged; with the flag
    // off it is unchanged but still counted; while the smell is still on its way it is not caught. No live creature or
    // the feature off: reported, not judged.
    public static class SniffCatchTests
    {
        [AddonSelfTest]
        static IEnumerator SniffCatchTest(List<string> results)
        {
            bool rule = Combatant.SniffCaught(true, true, true, false, false, true) && !Combatant.SniffCaught(true, false, true, false, false, true)
                        && !Combatant.SniffCaught(true, true, false, false, false, true) && !Combatant.SniffCaught(true, true, true, true, false, true)
                        && !Combatant.SniffCaught(true, true, true, false, true, true) && !Combatant.SniffCaught(true, true, true, false, false, false)
                        && !Combatant.SniffCaught(false, true, true, false, false, true);

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                if (c == null || c.IsDead || b == null || b.Profile == null || a.Motion == null || !a.Motion.SniffCatchEnabled
                    || !b.Profile.PotionSniffEnabled || b.Profile.PotionSniffRadius < 2f || a.Vanished || a.FrozenNow) continue;
                pick = a; break;
            }
            if (pick != null)
            {
                var c = pick.GetComponent<Combatant>();
                var mb = pick.GetComponent<MonsterBounce>();
                var M = pick.Motion;
                bool front = false, stopped = false, once = false, back = true, tick = false, off = false, waiting = false;
                bool nap0 = M.NapCatchEnabled;
                bool unaware = !pick.HasTarget;
                try
                {
                    M.NapCatchEnabled = false;
                    var t = pick.transform;
                    Vector3 face = pick.FacingDir();
                    float mul = Mathf.Max(1f, M.SniffCatchMul);

                    mb.PotionSniffClearForTest();
                    bool smelled = mb.PotionSniff(t.position) && mb.PotionSniffNow && !mb.PotionSniffWaitingNow;
                    Combatant.SniffCatchLiveForTest = true;
                    int n0 = c.SniffsCaught;
                    front = smelled && Mathf.Abs(c.SniffCatchRawForTest(50f, -face) - (unaware ? 50f * mul : 50f)) < 1e-3f && c.SniffsCaught == n0 + (unaware ? 1 : 0);
                    stopped = !unaware || !mb.PotionSniffNow;
                    once = !unaware || (Mathf.Abs(c.SniffCatchRawForTest(50f, -face) - 50f) < 1e-4f && c.SniffsCaught == n0 + 1);

                    mb.PotionSniffClearForTest(); mb.PotionSniff(t.position);
                    if (M.BackstabEnabled) back = Mathf.Abs(c.SniffCatchRawForTest(50f, face) - 50f) < 1e-4f && mb.PotionSniffNow;
                    tick = Mathf.Abs(c.SniffCatchRawForTest(50f, Vector3.zero) - 50f) < 1e-4f && mb.PotionSniffNow;

                    Combatant.SniffCatchLiveForTest = false;
                    int n1 = c.SniffsCaught;
                    off = Mathf.Abs(c.SniffCatchRawForTest(50f, -face) - 50f) < 1e-4f && c.SniffsCaught == n1 + (unaware ? 1 : 0);

                    Combatant.SniffCatchLiveForTest = true;
                    mb.PotionSniffClearForTest();
                    Vector3 side = Vector3.Cross(Vector3.up, face); if (side.sqrMagnitude < 1e-6f) side = Vector3.right;
                    mb.PotionSniff(t.position + side.normalized * Mathf.Max(1f, mb.Profile.PotionSniffRadius * 0.9f));
                    int n2 = c.SniffsCaught;
                    waiting = !mb.PotionSniffWaitingNow || (Mathf.Abs(c.SniffCatchRawForTest(50f, -face) - 50f) < 1e-4f && c.SniffsCaught == n2);
                }
                finally
                {
                    Combatant.SniffCatchLiveForTest = false;
                    M.NapCatchEnabled = nap0;
                    if (mb != null) { mb.PotionSniffClearForTest(); mb.BackJoltClearForTest(); }
                }
                liveOk = front && stopped && once && back && tick && off && waiting;
                live = $"front={front} stopped={stopped} once={once} back={back} tick={tick} off={off} waiting={waiting} unaware={unaware}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"COMBAT_SNIFFCATCH rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
