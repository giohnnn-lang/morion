using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChargeImpactTests
    {
        // COMBAT_CHARGEIMPACT: rule (crack reach is a share of the slash radius). Live, with the held button set by
        // the test and the blow kept from landing: a full hold let go sends one crescent and tries one set of cracks
        // (made on ground, refused on water: either counts, but one of them must happen).
        [AddonSelfTest]
        static IEnumerator ChargeImpactTest(List<string> results)
        {
            bool rule = Mathf.Abs(PlayerController.ChargeCrackRadius(2.3f, 0.7f) - 1.61f) < 1e-4f && PlayerController.ChargeCrackRadius(2f, 0f) == 0f
                        && PlayerController.ChargeCrackRadius(-1f, 0.7f) == 0f;

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (ctl != null && P != null && P.ChargeEnabled && P.ChargeWaveEnabled && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                Quaternion rot = ctl.transform.rotation;
                try
                {
                    ctl.ChargeNoHitForTest = true;
                    int r0 = ctl.ChargeReleases, wv0 = ctl.ChargeWaves, c0 = ctl.ChargeCracks + ctl.ChargeCracksRefused;
                    ctl.ChargeHoldForTest = true;
                    float g0 = Time.time, t0 = Time.realtimeSinceStartup;
                    float fullHold = P.ChargeHoldStart + P.ChargeSeconds + 0.15f;
                    while (Time.time - g0 < fullHold && Time.realtimeSinceStartup - t0 < fullHold + 3f) yield return null;
                    bool ready = ctl.ChargeReady;
                    ctl.ChargeHoldForTest = false;
                    g0 = Time.time; t0 = Time.realtimeSinceStartup;
                    while (ctl.ChargeWaves == wv0 && Time.time - g0 < PlayerController.StrikeDelay + 0.5f && Time.realtimeSinceStartup - t0 < PlayerController.StrikeDelay + 3f) yield return null;
                    if (!ready) live = "(not judged: charge did not fill)";
                    else
                    {
                        bool released = ctl.ChargeReleases == r0 + 1;
                        bool wave = ctl.ChargeWaves == wv0 + 1;
                        bool crack = P.ChargeCrackShare <= 0f || ctl.ChargeCracks + ctl.ChargeCracksRefused == c0 + 1;
                        liveOk = released && wave && crack;
                        live = $"released={released} wave={wave} crack={crack}(made {ctl.ChargeCracks})";
                    }
                }
                finally
                {
                    ctl.ChargeResetForTest();
                    ctl.transform.rotation = rot;
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_CHARGEIMPACT rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
