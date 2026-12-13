using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // COMBAT_RAINQUENCH self-test: rules (no quench below the threshold, full at the heaviest rain, half way between;
    // the hold is unchanged dry and cut to the profile's share in the heaviest rain). Live with the heroine and the
    // iron longsword pretended into her hand: dry, her hold is the usual one; in heavy rain it is shorter, and a blade
    // left alone just past the rainy hold has cooled in the rain but is still hot when dry. No heroine: not judged.
    public static class RainQuenchTests
    {
        [AddonSelfTest]
        static IEnumerator CombatRainQuenchTest(List<string> results)
        {
            bool share = PlayerController.QuenchShare(0.1f, 0.15f) == 0f && Mathf.Abs(PlayerController.QuenchShare(1f, 0.15f) - 1f) < 1e-4f
                         && Mathf.Abs(PlayerController.QuenchShare(0.575f, 0.15f) - 0.5f) < 1e-3f && PlayerController.QuenchShare(1f, 1f) == 0f;
            bool hold = Mathf.Abs(PlayerController.QuenchHold(2f, 0f, 0.5f) - 2f) < 1e-4f && Mathf.Abs(PlayerController.QuenchHold(2f, 1f, 0.5f) - 1f) < 1e-4f
                        && Mathf.Abs(PlayerController.QuenchHold(2f, 0.5f, 0.5f) - 1.5f) < 1e-4f && PlayerController.QuenchHold(-1f, 1f, 0.5f) == 0f;
            bool rules = share && hold;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && !ctl.TemperEnabledForTest) live = "(not judged: iron temper off)";
            else if (ctl != null)
            {
                var P = ctl.MotionProfileForLook;
                var ironD = ScriptableObject.CreateInstance<ItemData>(); ironD.Id = "iron_longsword"; ironD.Rarity = Rarity.Fine; ironD.Slot = ItemSlot.Weapon;
                var dummy = new GameObject("QuenchDummy"); dummy.transform.position = new Vector3(-880f, -480f, 880f);
                var dc = dummy.AddComponent<Combatant>(); dc.Init(1000f, 0f);
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(ironD, 50, 0);
                    PlayerController.QuenchWetForTest = 0f;
                    float dry = ctl.TemperHoldNowForTest;
                    PlayerController.QuenchWetForTest = 1f;
                    float wet = ctl.TemperHoldNowForTest;
                    if (P == null || !P.RainQuenchEnabled || P.RainQuenchHoldShare >= 0.95f || ctl.TemperHoldForTest < 0.3f)
                        live = "(not judged: quench off or hold too short in profile)";
                    else
                    {
                        bool holds = Mathf.Abs(dry - ctl.TemperHoldForTest) < 1e-4f && Mathf.Abs(wet - ctl.TemperHoldForTest * P.RainQuenchHoldShare) < 1e-3f;
                        float past = wet + (dry - wet) * 0.3f;   // past the rainy hold, well inside the dry one
                        ctl.TemperClearForTest();
                        ctl.TemperRawForTest(100f); ctl.TemperHitForTest(dc, 10f);
                        ctl.TemperAgeForTest(past);
                        PlayerController.QuenchWetForTest = 0f;
                        bool dryHot = ctl.TemperSteps > 0;
                        PlayerController.QuenchWetForTest = 1f;
                        bool rainCold = ctl.TemperSteps == 0;
                        liveOk = holds && dryHot && rainCold;
                        live = $"holds={holds}({dry:0.##}/{wet:0.##}) dryHot={dryHot} rainCold={rainCold}";
                    }
                }
                finally
                {
                    PlayerController.QuenchWetForTest = null;
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    ctl.TemperClearForTest();
                    Object.Destroy(dummy); Object.Destroy(ironD);
                }
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"COMBAT_RAINQUENCH share={share} hold={hold} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
