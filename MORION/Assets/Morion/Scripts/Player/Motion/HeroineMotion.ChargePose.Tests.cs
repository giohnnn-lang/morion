using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ChargePoseTests
    {
        // HMOTION_CHARGEPOSE: rules (no pose without a charge, full at full charge, eased in between). Live on her,
        // with the held button set by the test: as the charge fills she coils into it and, once full, shivers; with
        // the wind-up dropped (no slash) she comes back out of it.
        [AddonSelfTest]
        static IEnumerator ChargePoseTest(List<string> results)
        {
            bool weight = HeroineMotion.ChargePoseWeight(0f) == 0f && HeroineMotion.ChargePoseWeight(1f) == 1f
                          && Mathf.Abs(HeroineMotion.ChargePoseWeight(0.5f) - 0.5f) < 1e-4f && HeroineMotion.ChargePoseWeight(0.2f) < 0.2f;

            string live = "(not judged)"; bool liveOk = true;
            var hm = Object.FindAnyObjectByType<HeroineMotion>();
            var ctl = hm != null ? hm.GetComponentInParent<PlayerController>() : null;
            if (ctl == null && hm != null) ctl = Object.FindAnyObjectByType<PlayerController>();
            var CP = ctl != null ? ctl.ChargeProfileForTest : null;
            if (hm != null && hm.BonesFound && hm.Profile != null && hm.Profile.ChargePoseEnabled && ctl != null && CP != null && CP.ChargeEnabled
                && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                try
                {
                    ctl.ChargeNoHitForTest = true;
                    ctl.ChargeHoldForTest = true;
                    int f0 = hm.ChargePoseFrames;
                    float g0 = Time.time, w0 = Time.realtimeSinceStartup;
                    float full = CP.ChargeHoldStart + CP.ChargeSeconds + 0.3f;
                    bool trembled = false; float maxLevel = 0f;
                    while (Time.time - g0 < full && Time.realtimeSinceStartup - w0 < full + 3f)
                    {
                        if (hm.ChargePoseTrembling) trembled = true;
                        maxLevel = Mathf.Max(maxLevel, ctl.ChargeLevel);
                        yield return null;
                    }
                    bool coiled = hm.ChargePoseAmount > 0.8f && hm.ChargePoseFrames > f0;
                    ctl.ChargeResetForTest();   // drop the wind-up without a slash
                    g0 = Time.time; w0 = Time.realtimeSinceStartup;
                    while (hm.ChargePoseAmount > 0f && Time.time - g0 < 1.5f && Time.realtimeSinceStartup - w0 < 3f) yield return null;
                    bool back = hm.ChargePoseAmount < 0.05f;
                    if (maxLevel < 1f) live = $"(not judged: charge reached {maxLevel:0.00})";
                    else
                    {
                        liveOk = coiled && trembled && back;
                        live = $"coiled={coiled} trembled={trembled} back={back}";
                    }
                }
                finally { ctl.ChargeResetForTest(); }
            }
            bool ok = weight && liveOk;
            results.Add($"HMOTION_CHARGEPOSE weight={weight} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
