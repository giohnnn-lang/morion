using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    // GEAR_KINGSMANTLE self-test: rules (the king's mantle is the gear, the jelly vest is not; slimes are the species,
    // foxes are not; the wait grows only for a plain slime facing the mantle, never the king or an elite, or with the
    // feature off). Live on a plain slime (pretending her body gear): in the mantle with the test flag on its bite
    // wait grows by the rule and it is counted; with the flag off it is unchanged but still counted (the motes show);
    // in the traveler's tunic nothing changes. No heroine, no plain slime or the feature off: reported, not judged.
    public static class KingsMantleTests
    {
        [AddonSelfTest]
        static IEnumerator KingsMantleTest(List<string> results)
        {
            var M0 = ScriptableObject.CreateInstance<CreatureMotionProfile>();
            bool who = MonsterAI.IsMantleGear(M0, "kings_mantle") && !MonsterAI.IsMantleGear(M0, "slime_jelly_vest") && !MonsterAI.IsMantleGear(M0, null)
                       && MonsterAI.MantleSpeciesOf(M0, "slime") && !MonsterAI.MantleSpeciesOf(M0, "fox") && !MonsterAI.MantleSpeciesOf(M0, "slime_king");
            Object.Destroy(M0);
            bool rule = Mathf.Abs(MonsterAI.MantleCdMul(true, true, true, false, false, 0.35f) - 1.35f) < 1e-4f
                        && MonsterAI.MantleCdMul(true, true, true, true, false, 0.35f) == 1f && MonsterAI.MantleCdMul(true, true, true, false, true, 0.35f) == 1f
                        && MonsterAI.MantleCdMul(true, false, true, false, false, 0.35f) == 1f && MonsterAI.MantleCdMul(true, true, false, false, false, 0.35f) == 1f
                        && MonsterAI.MantleCdMul(false, true, true, false, false, 0.35f) == 1f;
            bool rules = who && rule;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            MonsterAI pick = null;
            if (ctl != null)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>();
                    if (c == null || c.IsDead || a.Motion == null || !a.Motion.KingsMantleEnabled || a.Vanished || a.IsElite) continue;
                    if (!MonsterAI.MantleSpeciesOf(a.Motion, a.Data != null ? a.Data.Id : null) || a.GetComponent<BossPulse>() != null || a.Data.XPReward >= 100) continue;
                    pick = a; break;
                }
            if (ctl != null && pick == null) live = "(not judged: no plain slime)";
            else if (pick != null)
            {
                bool grows = false, off = false, other = false;
                try
                {
                    PlayerController.TorsoOverrideForTest = "kings_mantle";
                    MonsterAI.MantleLiveForTest = true;
                    int n0 = pick.MantleHesitations;
                    grows = Mathf.Abs(pick.MantleCdForTest(ctl) - (1f + Mathf.Max(0f, pick.Motion.KingsMantleHesitate))) < 1e-4f && pick.MantleHesitations == n0 + 1;
                    MonsterAI.MantleLiveForTest = false;
                    off = pick.MantleCdForTest(ctl) == 1f && pick.MantleHesitations == n0 + 2;
                    MonsterAI.MantleLiveForTest = true;
                    PlayerController.TorsoOverrideForTest = "traveler_tunic";
                    other = pick.MantleCdForTest(ctl) == 1f && pick.MantleHesitations == n0 + 2;
                }
                finally
                {
                    MonsterAI.MantleLiveForTest = false;
                    PlayerController.TorsoOverrideForTest = null;
                }
                liveOk = grows && off && other;
                live = $"grows={grows} off={off} other={other}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"GEAR_KINGSMANTLE who={who} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
