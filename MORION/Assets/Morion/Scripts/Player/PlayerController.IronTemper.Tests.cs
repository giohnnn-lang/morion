using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // COMBAT_IRONTEMPER self-test: rules (the iron longsword is temper gear, the moon blade is not; the multiplier is
    // 1 + steps x perStep; the next step climbs by one and stops at the max). Live on her (pretending the iron blade,
    // the swing and its landing worked out by hand, no real damage): a cold first swing is plain; each landed swing
    // heats one step, a second creature in the same swing does not; with the test flag on the next swing bites by the
    // rule, with it off it is plain; the heat stops at the max; left past the hold it cools to 0 with a puff of steam;
    // with another blade nothing heats. No heroine or the feature off: reported, not judged.
    public static class IronTemperTests
    {
        [AddonSelfTest]
        static IEnumerator IronTemperTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsTemperGear(P, "iron_longsword") && !PlayerController.IsTemperGear(P, "moonlit_blade") && !PlayerController.IsTemperGear(P, null);
            Object.Destroy(P);
            bool rule = PlayerController.TemperMul(0, 0.06f) == 1f && Mathf.Abs(PlayerController.TemperMul(2, 0.06f) - 1.12f) < 1e-4f
                        && PlayerController.TemperNext(0, 3) == 1 && PlayerController.TemperNext(3, 3) == 3 && PlayerController.TemperMul(-1, 0.06f) == 1f;
            bool rules = who && rule;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && (!ctl.TemperEnabledForTest || ctl.TemperMaxForTest < 2)) live = "(not judged: iron temper off or max under 2)";
            else if (ctl != null)
            {
                var ironD = ScriptableObject.CreateInstance<ItemData>(); ironD.Id = "iron_longsword"; ironD.Rarity = Rarity.Fine; ironD.Slot = ItemSlot.Weapon;
                var moonD = ScriptableObject.CreateInstance<ItemData>(); moonD.Id = "moonlit_blade"; moonD.Rarity = Rarity.Rare; moonD.Slot = ItemSlot.Weapon;
                var dummy = new GameObject("TemperDummy"); dummy.transform.position = new Vector3(-860f, -480f, 860f);
                var dc = dummy.AddComponent<Combatant>(); dc.Init(1000f, 0f);
                bool cold = false, once = false, hot = false, flagOff = false, capped = false, cooled = false, other = false;
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(ironD, 50, 0);
                    ctl.TemperClearForTest();
                    PlayerController.TemperLiveForTest = true;
                    cold = Mathf.Abs(ctl.TemperRawForTest(100f) - 100f) < 1e-4f;
                    ctl.TemperHitForTest(dc, 10f);
                    ctl.TemperHitForTest(dc, 10f);   // a second creature in the same swing
                    once = ctl.TemperSteps == 1;
                    hot = Mathf.Abs(ctl.TemperRawForTest(100f) - 100f * PlayerController.TemperMul(1, ctl.TemperPerStepForTest)) < 1e-3f;
                    ctl.TemperHitForTest(dc, 10f);   // that swing lands: two steps
                    PlayerController.TemperLiveForTest = false;
                    flagOff = Mathf.Abs(ctl.TemperRawForTest(100f) - 100f) < 1e-4f && ctl.TemperSteps == 2;
                    for (int i = 0; i < ctl.TemperMaxForTest + 2; i++) { ctl.TemperRawForTest(100f); ctl.TemperHitForTest(dc, 10f); }
                    capped = ctl.TemperSteps == ctl.TemperMaxForTest;
                    int cools = ctl.TemperCools;
                    ctl.TemperAgeForTest(ctl.TemperHoldForTest + 0.5f);
                    cooled = ctl.TemperSteps == 0 && ctl.TemperCools == cools + 1;
                    WeaponSlash.OverrideForTest = new ItemInstance(moonD, 50, 0);
                    ctl.TemperRawForTest(100f); ctl.TemperHitForTest(dc, 10f);
                    other = ctl.TemperSteps == 0;
                }
                finally
                {
                    PlayerController.TemperLiveForTest = false;
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    if (ctl != null) ctl.TemperClearForTest();
                    Object.Destroy(dummy); Object.Destroy(ironD); Object.Destroy(moonD);
                }
                liveOk = cold && once && hot && flagOff && capped && cooled && other;
                live = $"cold={cold} once={once} hot={hot} flagOff={flagOff} capped={capped} cooled={cooled} other={other}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"COMBAT_IRONTEMPER who={who} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
