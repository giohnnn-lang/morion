using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ParryGainTests
    {
        // COMBAT_PARRYGAIN: rule (base, more per link, capped, never negative). Live on her: from an empty gauge, a
        // caught bite feeds the base amount; a second one straight after (a chain of 2) feeds a little more. Her
        // gauge, facing and parry state go back after. With the ultimate busy or missing it is reported, not judged.
        [AddonSelfTest]
        static IEnumerator ParryGainTest(List<string> results)
        {
            bool rule = Mathf.Abs(PlayerController.ParryGainAmount(0.04f, 1, 0.015f, 0.1f) - 0.04f) < 1e-5f
                        && Mathf.Abs(PlayerController.ParryGainAmount(0.04f, 3, 0.015f, 0.1f) - 0.07f) < 1e-5f
                        && Mathf.Abs(PlayerController.ParryGainAmount(0.04f, 9, 0.015f, 0.1f) - 0.1f) < 1e-5f
                        && PlayerController.ParryGainAmount(-1f, 1, -1f, 0.1f) == 0f;

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            var ult = UltimateStrike.Instance;
            var her = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (ctl == null || P == null || !P.ParryEnabled || !P.ParryGainEnabled || her == null || her.IsDead) live = "(not judged: no heroine)";
            else if (ult == null || ult.Now != UltimateStrike.Phase.Ready) live = "(not judged: ultimate busy or missing)";
            else
            {
                float g0 = ult.Gauge;
                Quaternion rot = ctl.transform.rotation;
                Vector3 front = ctl.transform.position + ctl.transform.forward * 1.5f;
                try
                {
                    ult.SetGaugeForTest(0f);
                    ctl.ParryChainResetForTest();
                    ctl.ParryLanded(front);
                    float a1 = ult.Gauge;
                    float want1 = PlayerController.ParryGainAmount(P.ParryGainBase, 1, P.ParryGainPerLink, P.ParryGainMax);
                    bool first = Mathf.Abs(a1 - want1) < 1e-4f && (ctl.LastParryFeed > 0f) == (want1 > 0f);
                    ctl.ParryLanded(front);
                    float want2 = PlayerController.ParryGainAmount(P.ParryGainBase, ctl.ParryChain, P.ParryGainPerLink, P.ParryGainMax);
                    bool more = Mathf.Abs(ult.Gauge - a1 - want2) < 1e-4f && (want2 >= want1);
                    liveOk = first && more;
                    live = $"first={first}({a1:0.000}) more={more}({ult.Gauge:0.000})";
                }
                finally
                {
                    ult.SetGaugeForTest(g0);
                    ctl.ParryChainResetForTest();
                    ctl.ParryResetForTest();
                    ctl.transform.rotation = rot;
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_PARRYGAIN rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
