using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion.Combat
{
    // MMOTION_MANTLEBOW self-test: rules (the dip is 0 at both ends and held full in the middle). Live on a plain
    // slime (pretending her body gear): it knows the king's mantle and not the traveler's tunic; if it is after her,
    // spotting her in the mantle starts a bow; a bow waits out its delay, dips close to its full depth and is over by
    // delay + length. No heroine, no plain slime or the feature off: reported, not judged.
    public static class MantleBowTests
    {
        [AddonSelfTest]
        static IEnumerator MonsterMantleBowTest(List<string> results)
        {
            bool rule = MonsterBounce.MantleBowDip(0f) == 0f && MonsterBounce.MantleBowDip(1f) == 0f && MonsterBounce.MantleBowDip(0.5f) == 1f
                        && MonsterBounce.MantleBowDip(0.1f) > 0f && MonsterBounce.MantleBowDip(0.1f) < 1f;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            MonsterAI pick = null; MonsterBounce mb = null;
            if (ctl != null && Time.timeScale >= 0.05f)
                foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
                {
                    var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                    if (c == null || c.IsDead || b == null || b.Profile == null || !b.Profile.MantleBowEnabled || a.Motion == null || a.Vanished || a.IsElite || a.FrozenNow) continue;
                    if (!MonsterAI.MantleSpeciesOf(a.Motion, a.Data != null ? a.Data.Id : null) || a.GetComponent<BossPulse>() != null || a.Data.XPReward >= 100) continue;
                    pick = a; mb = b; break;
                }
            if (ctl != null && pick == null) live = "(not judged: no plain slime or time paused)";
            else if (pick != null)
            {
                bool knows = false, other = false, noticed = true, dipped = false, over = false, waited = true;
                float dip = 0f;
                try
                {
                    PlayerController.TorsoOverrideForTest = "traveler_tunic";
                    other = !pick.MantleKnowsForTest(ctl);
                    PlayerController.TorsoOverrideForTest = "kings_mantle";
                    knows = pick.MantleKnowsForTest(ctl);
                    mb.MantleBowClearForTest();
                    if (pick.HasTarget)
                    {
                        int b0 = mb.MantleBows;
                        pick.MantleNoticedForTest();
                        noticed = mb.MantleBows == b0 + 1;
                        mb.MantleBowClearForTest();
                    }
                    float delay = 0.2f, len = Mathf.Max(0.1f, mb.Profile.MantleBowSeconds);
                    mb.MantleBow(delay);
                    float g = Time.time, r = Time.realtimeSinceStartup;
                    while (mb != null && mb.MantleBowing && Time.time - g < delay + len + 0.5f && Time.realtimeSinceStartup - r < delay + len + 5f)
                    {
                        yield return null;
                        if (mb == null) break;
                        if (Time.time - g < delay - 0.03f && mb.MantleBowDipNow > 1e-3f) waited = false;
                        dip = Mathf.Max(dip, mb.MantleBowDipNow);
                    }
                    over = mb != null && !mb.MantleBowing && Time.time - g <= delay + len + 0.2f;
                    dipped = mb != null && dip > mb.Profile.MantleBowDeg * 0.8f && dip <= mb.Profile.MantleBowDeg + 1e-3f;
                }
                finally
                {
                    PlayerController.TorsoOverrideForTest = null;
                    if (mb != null) mb.MantleBowClearForTest();
                }
                if (pick == null || mb == null) live = "creature gone mid-test (not judged)";
                else
                {
                    liveOk = knows && other && noticed && waited && dipped && over;
                    live = $"knows={knows} other={other} noticed={noticed} waited={waited} dip={dip:0.0} over={over}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"MMOTION_MANTLEBOW rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
