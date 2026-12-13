using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class JustTwirlTests
    {
        // HMOTION_JUSTTWIRL: live on her, with a just parry made by the test: within a few frames she starts one sword
        // spin (counted as a just twirl) and the blade turns away from rest; a plain parry starts none. Her parry state,
        // facing, gauge and blade go back after.
        [AddonSelfTest]
        static IEnumerator JustTwirlTest(List<string> results)
        {
            string live = "(not judged)"; bool liveOk = true;
            var hm = Object.FindAnyObjectByType<HeroineMotion>();
            var ctl = hm != null ? hm.GetComponent<PlayerController>() : null;
            var P = hm != null ? hm.Profile : null;
            var CP = ctl != null ? ctl.ChargeProfileForTest : null;
            var her = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (hm == null || !hm.BonesFound || ctl == null || P == null || CP == null || her == null || her.IsDead) live = "(not judged: no heroine)";
            else if (!P.Enabled || !P.JustTwirlEnabled || !P.TwirlEnabled || !CP.ParryEnabled || !CP.JustParryEnabled) live = "(not judged: off in profile)";
            else if (hm.TwirlBladeForTest == null || !hm.TwirlBladeForTest.gameObject.activeInHierarchy) live = "(not judged: no sword in hand)";
            else if (Time.timeScale < 0.05f || Morion.PauseMenu.IsOpen) live = "(not judged: paused)";
            else
            {
                var ult = UltimateStrike.Instance;
                float g0 = ult != null ? ult.Gauge : -1f;
                Quaternion rot = ctl.transform.rotation;
                Vector3 front = ctl.transform.position + ctl.transform.forward * 1.5f;
                var blade = hm.TwirlBladeForTest;
                try
                {
                    hm.TwirlStopForTest();
                    yield return null;
                    ctl.ParryChainResetForTest(); ctl.ParryResetForTest();
                    int t0 = hm.JustTwirls;
                    ctl.JustParryRaiseForTest(CP.JustParrySeconds + 0.08f);
                    ctl.ParryLanded(front);   // plain
                    yield return null; yield return null;
                    bool quiet = hm.JustTwirls == t0;
                    ctl.ParryChainResetForTest(); ctl.ParryResetForTest();
                    ctl.JustParryRaiseForTest(0f);
                    ctl.ParryLanded(front);   // just
                    float peak = 0f;
                    float r0 = Time.realtimeSinceStartup, gs = Time.time;
                    float span = Mathf.Max(0.05f, P.TwirlDelay) + Mathf.Max(0.15f, P.TwirlSeconds) * 0.5f;
                    while (Time.time - gs < span && Time.realtimeSinceStartup - r0 < span + 3f)
                    {
                        peak = Mathf.Max(peak, Quaternion.Angle(blade.localRotation, hm.TwirlRestForTest));
                        yield return null;
                    }
                    bool spun = hm.JustTwirls == t0 + 1 && peak > 20f;
                    liveOk = quiet && spun;
                    live = $"quiet={quiet} spun={spun}({peak:0}deg)";
                }
                finally
                {
                    hm.TwirlStopForTest();
                    ctl.ParryChainResetForTest(); ctl.ParryResetForTest();
                    ctl.transform.rotation = rot;
                    if (g0 >= 0f && ult != null) ult.SetGaugeForTest(g0);
                }
            }
            results.Add($"HMOTION_JUSTTWIRL live[{live}] {(liveOk ? "PASS" : "FAIL")}");
        }
    }
}
