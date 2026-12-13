using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChargeSlashTests
    {
        // COMBAT_CHARGESLASH: rules (nothing before the hold start, fills over ChargeSeconds, stays full). Live, with
        // the held button set by the test and the blow kept from landing: a short hold lets go with nothing; a full
        // hold says it is ready, and letting go swings the charged slash, harder than a finisher and wider. Her
        // facing is put back after.
        [AddonSelfTest]
        static IEnumerator ChargeSlashTest(List<string> results)
        {
            bool fill = PlayerController.ChargeLevelAt(0.2f, 0.35f, 0.85f) == 0f
                        && Mathf.Abs(PlayerController.ChargeLevelAt(0.35f + 0.425f, 0.35f, 0.85f) - 0.5f) < 1e-4f
                        && PlayerController.ChargeLevelAt(5f, 0.35f, 0.85f) == 1f && PlayerController.ChargeLevelAt(0.5f, 0.35f, 0f) == 1f;

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (ctl != null && ctl.State != null && P != null && P.ChargeEnabled && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                Quaternion rot = ctl.transform.rotation;
                try
                {
                    ctl.ChargeNoHitForTest = true;
                    int f0 = ctl.ChargeFizzles, r0 = ctl.ChargeReleases, rd0 = ctl.ChargeReadies;
                    // short hold: fizzles
                    ctl.ChargeHoldForTest = true;
                    float g0 = Time.time, t0 = Time.realtimeSinceStartup;
                    float shortHold = P.ChargeHoldStart + Mathf.Max(0.05f, P.ChargeSeconds * 0.3f);
                    while (Time.time - g0 < shortHold && Time.realtimeSinceStartup - t0 < shortHold + 3f) yield return null;
                    bool partial = ctl.ChargeLevel > 0f && ctl.ChargeLevel < 1f;
                    ctl.ChargeHoldForTest = false;
                    yield return null; yield return null;
                    bool fizzled = ctl.ChargeFizzles == f0 + 1 && ctl.ChargeReleases == r0 && ctl.ChargeLevel == 0f;

                    // full hold: ready, then the slash
                    ctl.ChargeHoldForTest = true;
                    g0 = Time.time; t0 = Time.realtimeSinceStartup;
                    float fullHold = P.ChargeHoldStart + P.ChargeSeconds + 0.15f;
                    while (Time.time - g0 < fullHold && Time.realtimeSinceStartup - t0 < fullHold + 3f) yield return null;
                    bool ready = ctl.ChargeReady && ctl.ChargeReadies == rd0 + 1;
                    ctl.ChargeHoldForTest = false;
                    yield return null; yield return null;
                    var stats = ctl.State.ComputeStats();
                    PlayerController.StrikeShape(P, 2, out _, out float finRadius, out _);
                    bool released = ctl.ChargeReleases == r0 + 1;
                    bool harder = ctl.LastChargeRaw >= stats.Attack * P.ChargeDamageMul * 0.99f * (ctl.State.CurrentJob?.BasicAttackMultiplier ?? 1f);
                    bool wider = ctl.LastChargeRadius >= finRadius;
                    liveOk = partial && fizzled && ready && released && harder && wider;
                    live = $"partial={partial} fizzled={fizzled} ready={ready} released={released} harder={harder} wider={wider}";
                    float w0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - w0 < PlayerController.StrikeDelay + 0.1f) yield return null;   // let the (no-hit) strike finish
                }
                finally
                {
                    ctl.ChargeResetForTest();
                    ctl.transform.rotation = rot;
                }
            }
            bool ok = fill && liveOk;
            results.Add($"COMBAT_CHARGESLASH fill={fill} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
