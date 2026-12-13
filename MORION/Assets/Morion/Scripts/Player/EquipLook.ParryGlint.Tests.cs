using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ParryGlintTests
    {
        // GEAR_PARRYGLINT: live on her, when she holds a blade: a parry press starts one shine up the blade and it
        // runs (its progress moves on from the start). With no blade in hand it is reported, not judged.
        [AddonSelfTest]
        static IEnumerator ParryGlintTest(List<string> results)
        {
            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var look = ctl != null ? ctl.GetComponent<EquipLook>() : null;
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (ctl == null || look == null || P == null || !P.ParryEnabled || !P.ParryGlintEnabled) live = "(not judged: no heroine look)";
            else if (!look.HasBladeForTest) live = "(not judged: no blade in hand)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "paused (not judged)";
            else
            {
                try
                {
                    ctl.ParryResetForTest();
                    int g0 = look.ParryGlints, r0 = look.GlintRuns;
                    ctl.ParryPressForTest();
                    bool started = look.ParryGlints == g0 + 1 && look.GlintRuns == r0 + 1 && look.GlintProgress >= 0f;
                    float t0 = Time.time, w0 = Time.realtimeSinceStartup;
                    bool ran = false;
                    while (Time.time - t0 < 0.6f && Time.realtimeSinceStartup - w0 < 3f) { if (look.GlintProgress > 0.05f) { ran = true; break; } yield return null; }
                    liveOk = started && ran;
                    live = $"started={started} ran={ran}";
                }
                finally { ctl.ParryResetForTest(); }
            }
            results.Add($"GEAR_PARRYGLINT {live} {(liveOk ? "PASS" : "FAIL")}");
        }
    }
}
