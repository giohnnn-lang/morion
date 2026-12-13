using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    public static class ParryGaugeTests
    {
        // UI_PARRYGAUGE: rules (slot sits left of the row; ready share 1 when ready, 0 right after a press, 1 with
        // no cooldown). Live, once the hotbar exists: the slot shows full when ready, drops on a press and is full
        // again after the cooldown, and pops on a caught bite. Her parry and facing go back after.
        [AddonSelfTest]
        static IEnumerator ParryGaugeTest(List<string> results)
        {
            bool rule = Mathf.Abs(ParryGauge.SlotX(400f, 16f, 46f) + 239f) < 1e-3f
                        && PlayerController.ParryReadyAt(0f, 0.9f) == 1f && PlayerController.ParryReadyAt(0.9f, 0.9f) == 0f
                        && Mathf.Abs(PlayerController.ParryReadyAt(0.45f, 0.9f) - 0.5f) < 1e-4f && PlayerController.ParryReadyAt(0.3f, 0f) == 1f;

            string live = "(not judged)"; bool liveOk = true;
            var g = ParryGauge.Instance;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (g == null || ctl == null || P == null || !P.ParryEnabled || !UiSkin.Look.ParryHudEnabled) live = "(not judged: no gauge or heroine)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen || MenuState.AnyOpen) live = "paused (not judged)";
            else
            {
                float r0 = Time.realtimeSinceStartup;
                while (!g.Attached && Time.realtimeSinceStartup - r0 < 2.5f) yield return null;
                if (!g.Attached) live = "(not judged: no hotbar)";
                else
                {
                    Quaternion rot = ctl.transform.rotation;
                    float ult0 = UltimateStrike.Instance != null ? UltimateStrike.Instance.Gauge : -1f;
                    try
                    {
                        ctl.ParryResetForTest();
                        r0 = Time.realtimeSinceStartup;
                        while (g.FillShown < 0.999f && Time.realtimeSinceStartup - r0 < 0.5f) yield return null;
                        bool full = g.FillShown >= 0.999f;
                        ctl.ParryPressForTest();
                        r0 = Time.realtimeSinceStartup;
                        while (g.FillShown >= 0.9f && Time.realtimeSinceStartup - r0 < 0.3f) yield return null;
                        bool dropped = P.ParryCooldown <= 0f || g.FillShown < 0.9f;
                        float g0 = Time.time; r0 = Time.realtimeSinceStartup;
                        while (g.FillShown < 0.999f && Time.time - g0 < P.ParryCooldown + 0.4f && Time.realtimeSinceStartup - r0 < P.ParryCooldown + 4f) yield return null;
                        bool refilled = g.FillShown >= 0.999f;
                        int p0 = g.Pops;
                        ctl.ParryLanded(ctl.transform.position + ctl.transform.forward * 1.5f);
                        r0 = Time.realtimeSinceStartup;
                        while (g.Pops == p0 && Time.realtimeSinceStartup - r0 < 1f) yield return null;
                        bool popped = g.Pops == p0 + 1;
                        liveOk = full && dropped && refilled && popped;
                        live = $"full={full} dropped={dropped} refilled={refilled} popped={popped}";
                    }
                    finally
                    {
                        ctl.ParryResetForTest();
                        ctl.ParryChainResetForTest();
                        ctl.transform.rotation = rot;
                        if (ult0 >= 0f && UltimateStrike.Instance != null) UltimateStrike.Instance.SetGaugeForTest(ult0);
                    }
                }
            }
            bool ok = rule && liveOk;
            results.Add($"UI_PARRYGAUGE rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
