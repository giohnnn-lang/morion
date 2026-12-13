using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // COMBAT_NAPCATCH self-test: rules (caught only when lazing enough, unaware, not from behind and with a direction;
    // the feature off never). Live on a creature (told it is still on a dry bright day until it lazes; its blow worked
    // out, no real damage): with the test flag on a blow from the front comes back multiplied when it had not noticed
    // anyone (unchanged if it had) and is counted; from behind it is left to the back stab; a direction-less tick is
    // unchanged; with the flag off it is unchanged but still counted (sparks, word, start); roused at night it is not
    // caught. No live creature, the feature off or it never settled: reported, not judged.
    public static class NapCatchTests
    {
        [AddonSelfTest]
        static IEnumerator NapCatchTest(List<string> results)
        {
            bool rule = Combatant.NapCaught(true, 1f, 0.5f, true, false, true) && !Combatant.NapCaught(true, 0.3f, 0.5f, true, false, true)
                        && !Combatant.NapCaught(true, 1f, 0.5f, false, false, true) && !Combatant.NapCaught(true, 1f, 0.5f, true, true, true)
                        && !Combatant.NapCaught(true, 1f, 0.5f, true, false, false) && !Combatant.NapCaught(false, 1f, 0.5f, true, false, true);

            string live = "no live creature (not judged)"; bool liveOk = true;
            MonsterAI pick = null;
            foreach (var a in Object.FindObjectsByType<MonsterAI>(FindObjectsInactive.Exclude))
            {
                var c = a.GetComponent<Combatant>(); var b = a.GetComponent<MonsterBounce>();
                if (c == null || c.IsDead || b == null || b.Profile == null || a.Motion == null || !a.Motion.NapCatchEnabled || a.Vanished || a.FrozenNow) continue;
                pick = a; break;
            }
            if (pick != null && Time.timeScale >= 0.05f)
            {
                var c = pick.GetComponent<Combatant>();
                var mb = pick.GetComponent<MonsterBounce>();
                var M = pick.Motion;
                bool settled = false, front = false, back = true, tick = false, off = false, roused = false;
                var night0 = mb.NightOverride; var wet0 = mb.RainWetOverride;
                try
                {
                    mb.SunBaskStillForTest = true; mb.NightOverride = 0f; mb.RainWetOverride = 0f;
                    float g = Time.time, r = Time.realtimeSinceStartup, wait = 1f / Mathf.Max(0.05f, mb.Profile.SunBaskRate) + 0.3f;
                    while (pick != null && mb.SunBaskWeight < Mathf.Max(0.6f, M.NapCatchMinBask + 0.1f) && Time.time - g < wait && Time.realtimeSinceStartup - r < wait + 5f) yield return null;
                    settled = pick != null && mb.SunBaskWeight >= M.NapCatchMinBask;
                    if (settled)
                    {
                        Vector3 face = pick.FacingDir();
                        Combatant.NapCatchLiveForTest = true;
                        int n0 = c.NapsCaught;
                        bool unaware = !pick.HasTarget;
                        float want = unaware ? 50f * Mathf.Max(1f, M.NapCatchMul) : 50f;
                        front = Mathf.Abs(c.NapCatchRawForTest(50f, -face) - want) < 1e-3f && c.NapsCaught == n0 + (unaware ? 1 : 0);
                        if (M.BackstabEnabled) back = Mathf.Abs(c.NapCatchRawForTest(50f, face) - 50f) < 1e-4f;
                        tick = Mathf.Abs(c.NapCatchRawForTest(50f, Vector3.zero) - 50f) < 1e-4f;
                        Combatant.NapCatchLiveForTest = false;
                        int n1 = c.NapsCaught;
                        off = Mathf.Abs(c.NapCatchRawForTest(50f, -face) - 50f) < 1e-4f && c.NapsCaught == n1 + (unaware ? 1 : 0);
                        mb.NightOverride = 1f;
                        g = Time.time; r = Time.realtimeSinceStartup;
                        while (pick != null && mb.SunBaskWeight >= M.NapCatchMinBask && Time.time - g < 2f && Time.realtimeSinceStartup - r < 6f) yield return null;
                        Combatant.NapCatchLiveForTest = true;
                        roused = pick != null && Mathf.Abs(c.NapCatchRawForTest(50f, -face) - 50f) < 1e-4f;
                    }
                }
                finally
                {
                    Combatant.NapCatchLiveForTest = false;
                    if (mb != null) { mb.SunBaskStillForTest = false; mb.NightOverride = night0; mb.RainWetOverride = wet0; }
                }
                if (pick == null || c.IsDead) live = "creature gone mid-test (not judged)";
                else if (!settled) live = "never settled in the sun (not judged)";
                else
                {
                    liveOk = front && back && tick && off && roused;
                    live = $"front={front} back={back} tick={tick} off={off} roused={roused} unaware={!pick.HasTarget}";
                }
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"COMBAT_NAPCATCH rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
