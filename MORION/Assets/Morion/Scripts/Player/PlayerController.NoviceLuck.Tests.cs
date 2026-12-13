using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_NOVICELUCK self-test: rules (the wooden sword is training gear, others are not; with every 5 the 5th, 10th
    // swing is lucky and the 1st-4th are not). Live on her with the wooden sword pretended into her hand and a stand-in
    // creature: four landed swings are plain, the fifth is lucky (bites the multiplier harder with the test flag on,
    // counted once even if it lands on two creatures), the sixth is plain again; a missed swing does not count;
    // with another weapon nothing counts. No heroine or the feature off: reported, not judged.
    public static class NoviceLuckTests
    {
        [AddonSelfTest]
        static IEnumerator GearNoviceLuckTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsNoviceGear(P, "novice_sword") && !PlayerController.IsNoviceGear(P, "iron_longsword") && !PlayerController.IsNoviceGear(P, null);
            Object.Destroy(P);
            bool rule = !PlayerController.LuckyNext(0, 5) && !PlayerController.LuckyNext(3, 5) && PlayerController.LuckyNext(4, 5)
                        && !PlayerController.LuckyNext(5, 5) && PlayerController.LuckyNext(9, 5) && !PlayerController.LuckyNext(4, 0);
            bool rules = who && rule;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && (!ctl.NoviceEnabledForTest || ctl.NoviceEveryForTest < 2 || ctl.NoviceMulForTest <= 1.001f)) live = "(not judged: novice luck off in profile)";
            else if (ctl != null)
            {
                var woodD = ScriptableObject.CreateInstance<ItemData>(); woodD.Id = "novice_sword"; woodD.Rarity = Rarity.Common; woodD.Slot = ItemSlot.Weapon;
                var ironD = ScriptableObject.CreateInstance<ItemData>(); ironD.Id = "iron_longsword"; ironD.Rarity = Rarity.Fine; ironD.Slot = ItemSlot.Weapon;
                var dummy = new GameObject("LuckDummy"); dummy.transform.position = new Vector3(-890f, -480f, 890f);
                var dc = dummy.AddComponent<Combatant>(); dc.Init(1000f, 0f);
                bool plain = true, lucky = false, once = false, after = false, miss = false, other = false;
                int every = ctl.NoviceEveryForTest; float mul = ctl.NoviceMulForTest;
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(woodD, 50, 0);
                    PlayerController.NoviceLuckLiveForTest = true;
                    ctl.NoviceClearForTest();
                    for (int i = 0; i < every - 1; i++)
                    {
                        if (Mathf.Abs(ctl.NoviceRawForTest(100f) - 100f) > 1e-3f) plain = false;
                        ctl.NoviceHitForTest(dc, 10f);
                    }
                    plain &= ctl.NoviceLandedForTest == every - 1;
                    ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(dc, 0f);   // a swing that misses: not counted
                    miss = ctl.NoviceLandedForTest == every - 1;
                    int h0 = ctl.LuckyHits, s0 = ctl.LuckySwings;
                    lucky = Mathf.Abs(ctl.NoviceRawForTest(100f) - 100f * mul) < 1e-2f;
                    ctl.NoviceHitForTest(dc, 10f); ctl.NoviceHitForTest(dc, 10f);   // lands on two creatures
                    once = ctl.NoviceLandedForTest == every && ctl.LuckySwings == s0 + 1 && ctl.LuckyHits == h0 + 2;
                    after = Mathf.Abs(ctl.NoviceRawForTest(100f) - 100f) < 1e-3f;
                    ctl.NoviceHitForTest(dc, 10f);
                    WeaponSlash.OverrideForTest = new ItemInstance(ironD, 50, 0);
                    int l1 = ctl.NoviceLandedForTest;
                    ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(dc, 10f);
                    other = ctl.NoviceLandedForTest == l1;
                }
                finally
                {
                    PlayerController.NoviceLuckLiveForTest = false;
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    if (ctl != null) ctl.NoviceClearForTest();
                    Object.Destroy(dummy); Object.Destroy(woodD); Object.Destroy(ironD);
                }
                liveOk = plain && miss && lucky && once && after && other;
                live = $"plain={plain} miss={miss} lucky={lucky} once={once} after={after} other={other}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"GEAR_NOVICELUCK who={who} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
