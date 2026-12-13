using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ParryChainTests
    {
        // COMBAT_PARRYCHAIN: rules (link inside the gap, restart past it; growth capped; word counts from the 2nd
        // link and survives a bad pattern). Live on her: two quick catches make a chain of 2 with "x2" in the word;
        // a catch after a long pause starts over at 1 with the plain word. Her facing and parry state go back after.
        [AddonSelfTest]
        static IEnumerator ParryChainTest(List<string> results)
        {
            bool rule = PlayerController.ParryChainNext(2, 1f, 2f) == 3 && PlayerController.ParryChainNext(5, 3f, 2f) == 1
                && Mathf.Approximately(PlayerController.ParryChainScale(1, 0.25f, 2f), 1f)
                && Mathf.Approximately(PlayerController.ParryChainScale(3, 0.25f, 2f), 1.5f)
                && Mathf.Approximately(PlayerController.ParryChainScale(9, 0.25f, 2f), 2f)
                && PlayerController.ParryChainText("팅!", 1, 2, "{0} x{1}") == "팅!"
                && PlayerController.ParryChainText("팅!", 3, 2, "{0} x{1}") == "팅! x3"
                && PlayerController.ParryChainText("팅!", 3, 2, "{0} x{5}") == "팅!";

            string live = "(not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            var her = ctl != null ? ctl.GetComponent<Combatant>() : null;
            if (ctl != null && P != null && P.ParryEnabled && P.ParryChainEnabled && !string.IsNullOrEmpty(P.ParryText) && P.ParryChainGap > 0.2f
                && her != null && !her.IsDead && Time.timeScale >= 0.05f && !Morion.PauseMenu.IsOpen)
            {
                Quaternion rot = ctl.transform.rotation;
                float ult0 = UltimateStrike.Instance != null ? UltimateStrike.Instance.Gauge : -1f;   // PlayerController.ParryGain feeds it
                Vector3 front = ctl.transform.position + ctl.transform.forward * 1.5f;
                try
                {
                    ctl.ParryChainResetForTest();
                    ctl.ParryLanded(front);
                    bool first = ctl.ParryChain == 1 && ctl.LastParryWord == P.ParryText;
                    ctl.ParryLanded(front);
                    bool linked = ctl.ParryChain == 2 && (P.ParryChainFrom > 2 || (ctl.LastParryWord != P.ParryText && ctl.LastParryWord.Contains("2")));
                    ctl.ParryChainAgeForTest(P.ParryChainGap + 0.5f);
                    ctl.ParryLanded(front);
                    bool restart = ctl.ParryChain == 1 && ctl.LastParryWord == P.ParryText && ctl.ParryChainBest >= 2;
                    liveOk = first && linked && restart;
                    live = $"first={first} linked={linked}({ctl.LastParryWord}) restart={restart}";
                }
                finally
                {
                    ctl.ParryChainResetForTest();
                    ctl.ParryResetForTest();
                    ctl.transform.rotation = rot;
                    if (ult0 >= 0f && UltimateStrike.Instance != null) UltimateStrike.Instance.SetGaugeForTest(ult0);
                }
            }
            bool ok = rule && liveOk;
            results.Add($"COMBAT_PARRYCHAIN rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
