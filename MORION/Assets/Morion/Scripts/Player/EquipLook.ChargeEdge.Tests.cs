using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChargeEdgeTests
    {
        // GEAR_CHARGEEDGE: rule (sheds only when on, full and held). Live on her with a blade in hand: holding until
        // the charge is full starts the sheds; letting the wind-up drop (no slash) stops them. No blade in hand, or
        // a charge that never fills, is reported, not judged.
        [AddonSelfTest]
        static IEnumerator ChargeEdgeTest(List<string> results)
        {
            bool rule = EquipLook.ChargeEdgeOn(true, true, true) && !EquipLook.ChargeEdgeOn(false, true, true)
                        && !EquipLook.ChargeEdgeOn(true, false, true) && !EquipLook.ChargeEdgeOn(true, true, false);

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var look = ctl != null ? ctl.GetComponent<EquipLook>() : null;
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (ctl == null || look == null || P == null || !P.ChargeEnabled || !P.ChargeEdgeEnabled || P.ChargeEdgeSparks <= 0) live = "(not judged: no heroine look)";
            else if (!look.HasBladeForTest || !look.isActiveAndEnabled) live = "(not judged: no blade in hand)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                try
                {
                    ctl.ChargeNoHitForTest = true;
                    int s0 = look.ChargeEdgeSheds;
                    ctl.ChargeHoldForTest = true;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    float full = P.ChargeHoldStart + P.ChargeSeconds + 0.4f;
                    while (Time.time - g0 < full && Time.realtimeSinceStartup - r0 < full + 3f)
                    {
                        if (ctl.ChargeReady && look.ChargeEdgeSheds > s0) break;
                        yield return null;
                    }
                    if (!ctl.ChargeReady) live = "(not judged: charge did not fill)";
                    else
                    {
                        bool shed = look.ChargeEdgeSheds > s0;
                        ctl.ChargeResetForTest();   // drop the wind-up without a slash
                        float t1 = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - t1 < 0.05f) yield return null;
                        int s1 = look.ChargeEdgeSheds;
                        float g1 = Time.time; t1 = Time.realtimeSinceStartup;
                        while (Time.time - g1 < P.ChargeEdgeEvery * 4f + 0.1f && Time.realtimeSinceStartup - t1 < 3f) yield return null;
                        bool stopped = look.ChargeEdgeSheds == s1;
                        liveOk = shed && stopped;
                        live = $"shed={shed} stopped={stopped}";
                    }
                }
                finally { ctl.ChargeResetForTest(); }
            }
            bool ok = rule && liveOk;
            results.Add($"GEAR_CHARGEEDGE rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
