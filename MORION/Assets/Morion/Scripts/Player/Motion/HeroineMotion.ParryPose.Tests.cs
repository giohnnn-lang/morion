using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion.Player
{
    public static class ParryPoseTests
    {
        // HMOTION_PARRYPOSE: rule (jolt full at once, eased away, gone by its length). Live on her, with the blade
        // held up by the test: she sets herself behind it; a caught bite (counted by the test as one parry) jolts
        // her once; with the blade let down the pose eases out.
        [AddonSelfTest]
        static IEnumerator ParryPoseTest(List<string> results)
        {
            bool rule = HeroineMotion.ParryJoltAt(0f, 0.3f) == 1f && HeroineMotion.ParryJoltAt(0.3f, 0.3f) == 0f
                        && Mathf.Abs(HeroineMotion.ParryJoltAt(0.15f, 0.3f) - 0.25f) < 1e-4f && HeroineMotion.ParryJoltAt(0.1f, 0f) == 0f;

            string live = "(not judged)"; bool liveOk = true;
            var hm = Object.FindAnyObjectByType<HeroineMotion>();
            var ctl = hm != null ? hm.GetComponentInParent<PlayerController>() : null;
            if (ctl == null && hm != null) ctl = Object.FindAnyObjectByType<PlayerController>();
            if (hm != null && hm.BonesFound && hm.Profile != null && hm.Profile.ParryPoseEnabled && ctl != null && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                Quaternion rot = ctl.transform.rotation;
                float ult0 = UltimateStrike.Instance != null ? UltimateStrike.Instance.Gauge : -1f;   // PlayerController.ParryGain feeds it
                try
                {
                    ctl.ParryResetForTest();
                    ctl.ParryHoldForTest = true;
                    float g0 = Time.time, r0 = Time.realtimeSinceStartup;
                    while (hm.ParryPoseAmount < 0.99f && Time.time - g0 < 0.6f && Time.realtimeSinceStartup - r0 < 3f) yield return null;
                    bool raised = hm.ParryPoseAmount > 0.95f;
                    int j0 = hm.ParryJolts;
                    ctl.ParryLanded(ctl.transform.position + ctl.transform.forward * 1.2f);   // as if a bite had been caught in front
                    ctl.ParryHoldForTest = true;   // keep the blade up through the jolt
                    yield return null; yield return null;
                    bool jolted = hm.ParryJolts == j0 + 1 && hm.ParryJoltNow > 0f;
                    ctl.ParryResetForTest();
                    g0 = Time.time; r0 = Time.realtimeSinceStartup;
                    float span = 1f / Mathf.Max(1f, hm.Profile.ParryPoseOutRate) + hm.Profile.ParryJoltSeconds + 0.3f;
                    while ((hm.ParryPoseAmount > 0f || hm.ParryJoltNow > 0f) && Time.time - g0 < span && Time.realtimeSinceStartup - r0 < span + 3f) yield return null;
                    bool eased = hm.ParryPoseAmount <= 0.001f && hm.ParryJoltNow <= 0.001f;
                    liveOk = raised && jolted && eased;
                    live = $"raised={raised} jolted={jolted} eased={eased}";
                }
                finally { ctl.ParryResetForTest(); ctl.transform.rotation = rot; if (ult0 >= 0f && UltimateStrike.Instance != null) UltimateStrike.Instance.SetGaugeForTest(ult0); }
            }
            bool ok = rule && liveOk;
            results.Add($"HMOTION_PARRYPOSE rule={rule} live[{live}] {(ok ? "PASS" : "FAIL")}");
        }
    }
}
