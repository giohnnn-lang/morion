using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Systems;

namespace Morion.Player
{
    public static class ShieldParryTests
    {
        // GEAR_SHIELDPARRY: rules (no shield nothing; more for a finer shield; capped). Live on her: raising the parry with
        // the effect off gives the plain window, with it on the plain window plus her worn shield's bonus (0 with none);
        // then the parry state is cleared.
        [AddonSelfTest]
        static IEnumerator ShieldParryTest(List<string> results)
        {
            bool rule = PlayerController.ShieldParryBonus(true, -1, 0.04f, 0.015f, 0.1f) == 0f
                        && Mathf.Abs(PlayerController.ShieldParryBonus(true, 0, 0.04f, 0.015f, 0.1f) - 0.04f) < 1e-5f
                        && Mathf.Abs(PlayerController.ShieldParryBonus(true, 2, 0.04f, 0.015f, 0.1f) - 0.07f) < 1e-5f
                        && Mathf.Abs(PlayerController.ShieldParryBonus(true, 9, 0.04f, 0.015f, 0.1f) - 0.1f) < 1e-5f
                        && PlayerController.ShieldParryBonus(false, 2, 0.04f, 0.015f, 0.1f) == 0f;

            string live = "no heroine (not judged)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var P = ctl != null ? ctl.ChargeProfileForTest : null;
            if (ctl != null && P != null && P.ParryEnabled)
            {
                bool was = PlayerController.ShieldParryLiveForTest;
                try
                {
                    int rarity = ctl.ShieldRarityForTest;
                    float bonus = PlayerController.ShieldParryBonus(P.ShieldParryEnabled, rarity, P.ShieldParryBase, P.ShieldParryPerRarity, P.ShieldParryMax);
                    bool auto = MonsterAI.AutoRuns;
                    ctl.ParryResetForTest();
                    PlayerController.ShieldParryLiveForTest = false;
                    ctl.OpenParryForTest();
                    float plainWin = ctl.LastParryWindow;
                    ctl.ParryResetForTest();
                    PlayerController.ShieldParryLiveForTest = true;
                    ctl.OpenParryForTest();
                    float shieldWin = ctl.LastParryWindow;
                    float wantPlain = Mathf.Max(0.02f, P.ParryWindow);
                    bool plain = auto || Mathf.Abs(plainWin - wantPlain) < 1e-4f;   // in play the bonus is always on
                    bool widened = Mathf.Abs(shieldWin - (wantPlain + bonus)) < 1e-4f;
                    liveOk = plain && widened;
                    live = $"shield={rarity} plain={plain}({plainWin:0.000}) widened={widened}({shieldWin:0.000}/+{bonus:0.000})";
                }
                finally
                {
                    PlayerController.ShieldParryLiveForTest = was;
                    ctl.ParryResetForTest();
                }
            }
            bool ok = rule && liveOk;
            results.Add($"GEAR_SHIELDPARRY rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
            yield break;
        }
    }
}
