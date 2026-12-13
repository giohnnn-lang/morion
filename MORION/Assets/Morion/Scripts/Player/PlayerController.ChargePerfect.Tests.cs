using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChargePerfectTests
    {
        // COMBAT_CHARGEPERFECT: rule (inside the window after it fills, not before it fills, not after). Live, held by
        // the test and with no blow: a release just after it fills is perfect and critical (its raw blow carries the
        // crit multiplier); a release long after is not perfect.
        [AddonSelfTest]
        static IEnumerator ChargePerfectTest(List<string> results)
        {
            bool rule = PlayerController.ChargePerfectDue(0.1f, 0.2f) && PlayerController.ChargePerfectDue(0f, 0.2f) && !PlayerController.ChargePerfectDue(0.25f, 0.2f)
                        && !PlayerController.ChargePerfectDue(-1f, 0.2f) && !PlayerController.ChargePerfectDue(0f, 0f);

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (ctl != null && ctl.State != null && P != null && P.ChargeEnabled && P.ChargePerfectEnabled && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                Quaternion rot = ctl.transform.rotation;
                try
                {
                    ctl.ChargeNoHitForTest = true;
                    bool[] perfect = new bool[2]; bool[] released = new bool[2]; float[] raw = new float[2];
                    for (int round = 0; round < 2; round++)
                    {
                        int r0 = ctl.ChargeReleases;
                        ctl.ChargeHoldForTest = true;
                        float g0 = Time.time, t0 = Time.realtimeSinceStartup;
                        float fullHold = P.ChargeHoldStart + P.ChargeSeconds + 0.1f;
                        while (Time.time - g0 < fullHold && Time.realtimeSinceStartup - t0 < fullHold + 3f) yield return null;
                        ctl.ChargeFullAgoForTest = round == 0 ? Mathf.Min(0.02f, P.ChargePerfectWindow * 0.5f) : P.ChargePerfectWindow + 1f;
                        ctl.ChargeHoldForTest = false;
                        g0 = Time.time; t0 = Time.realtimeSinceStartup;
                        while (ctl.ChargeReleases == r0 && Time.realtimeSinceStartup - t0 < 2f) yield return null;
                        released[round] = ctl.ChargeReleases == r0 + 1;
                        perfect[round] = ctl.LastChargePerfect;
                        raw[round] = ctl.LastChargeRaw;
                        ctl.ChargeFullAgoForTest = null;
                        float w0 = Time.realtimeSinceStartup;
                        while (Time.realtimeSinceStartup - w0 < PlayerController.StrikeDelay + 0.1f) yield return null;
                        ctl.ChargeResetForTest();
                        ctl.ChargeNoHitForTest = true;
                    }
                    var stats = ctl.State.ComputeStats();
                    float critRaw = stats.Attack * P.ChargeDamageMul * 1.8f * (ctl.State.CurrentJob?.BasicAttackMultiplier ?? 1f);
                    bool sureCrit = raw[0] >= critRaw * 0.99f;
                    if (!released[0] || !released[1]) live = $"(not judged: released={released[0]}/{released[1]})";
                    else
                    {
                        liveOk = perfect[0] && sureCrit && !perfect[1];
                        live = $"perfect={perfect[0]} sureCrit={sureCrit} late={!perfect[1]}";
                    }
                }
                finally
                {
                    ctl.ChargeFullAgoForTest = null;
                    ctl.ChargeResetForTest();
                    ctl.transform.rotation = rot;
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_CHARGEPERFECT rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
