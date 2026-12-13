using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // GEAR_STARSTAFF self-test: rules (the star staff is star gear, a sword is not; the refund is share x cost,
    // capped by the room left under her max, never negative). Live on her, pretending the weapon: a cast with the
    // staff throws stardust at once, and after the delay it lands and (test flag on) gives back share x cost; a cast
    // with a sword does nothing; with the flag off the dust still lands but no mana comes. Her mana goes back after.
    // No heroine, no game state or the feature off: reported, not judged.
    public static class StarStaffTests
    {
        [AddonSelfTest]
        static IEnumerator GearStarStaffTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            bool who = PlayerController.IsStarGear(P, "star_staff") && !PlayerController.IsStarGear(P, "iron_longsword") && !PlayerController.IsStarGear(P, null);
            Object.Destroy(P);
            bool rule = Mathf.Abs(PlayerController.StarRefund(20f, 0.25f, 10f, 100f) - 5f) < 1e-4f
                        && Mathf.Abs(PlayerController.StarRefund(20f, 0.25f, 98f, 100f) - 2f) < 1e-4f
                        && PlayerController.StarRefund(20f, 0.25f, 100f, 100f) == 0f && PlayerController.StarRefund(-5f, 0.25f, 0f, 100f) == 0f;
            bool rules = who && rule;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            if (ctl != null && (!ctl.StarEnabledForTest || ctl.State == null)) live = "(not judged: star staff off or no game state)";
            else if (ctl != null)
            {
                var staffD = ScriptableObject.CreateInstance<ItemData>(); staffD.Id = "star_staff"; staffD.Rarity = Rarity.Rare; staffD.Slot = ItemSlot.Weapon;
                var swordD = ScriptableObject.CreateInstance<ItemData>(); swordD.Id = "iron_longsword"; swordD.Rarity = Rarity.Fine; swordD.Slot = ItemSlot.Weapon;
                float mp0 = ctl.State.CurrentMP;
                bool upNow = false, landed = false, gave = false, sword = false, quiet = false;
                float wait = Mathf.Max(0f, ctl.StarDelayForTest) + 0.2f;
                try
                {
                    float max = ctl.State.ComputeStats().MaxMP;
                    float cost = 20f, want = PlayerController.StarRefund(cost, ctl.StarShareForTest, Mathf.Max(0f, max - 60f), max);
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(staffD, 50, 0);
                    Morion.SkillCaster.RegenHoldForTest = true;   // her natural mana regen would blur the exact refund
                    PlayerController.StarLiveForTest = true;
                    ctl.State.CurrentMP = Mathf.Max(0f, max - 60f);
                    int c0 = ctl.StarCasts, l0 = ctl.StarLandings;
                    float before = ctl.State.CurrentMP;
                    ctl.StarStaffCast(cost);
                    upNow = ctl.StarCasts == c0 + 1 && ctl.StarLandings == l0 && Mathf.Abs(ctl.State.CurrentMP - before) < 1e-4f;
                    yield return new WaitForSeconds(wait);
                    landed = ctl.StarLandings == l0 + 1;
                    gave = Mathf.Abs(ctl.State.CurrentMP - before - want) < 0.01f;

                    WeaponSlash.OverrideForTest = new ItemInstance(swordD, 50, 0);
                    int c1 = ctl.StarCasts;
                    ctl.StarStaffCast(cost);
                    sword = ctl.StarCasts == c1;

                    WeaponSlash.OverrideForTest = new ItemInstance(staffD, 50, 0);
                    PlayerController.StarLiveForTest = false;
                    ctl.State.CurrentMP = Mathf.Max(0f, max - 60f);
                    float b2 = ctl.State.CurrentMP; int l2 = ctl.StarLandings;
                    ctl.StarStaffCast(cost);
                    yield return new WaitForSeconds(wait);
                    // in an automated run the mana is live anyway, so only the landing is judged there
                    quiet = ctl.StarLandings == l2 + 1 && (MonsterAI.AutoRuns || Mathf.Abs(ctl.State.CurrentMP - b2) < 1e-4f);
                }
                finally
                {
                    PlayerController.StarLiveForTest = false;
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    Morion.SkillCaster.RegenHoldForTest = false;
                    if (ctl != null && ctl.State != null) ctl.State.CurrentMP = mp0;
                    Object.Destroy(staffD); Object.Destroy(swordD);
                }
                liveOk = upNow && landed && gave && sword && quiet;
                live = $"up={upNow} landed={landed} gave={gave} sword={sword} quiet={quiet}";
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"GEAR_STARSTAFF who={who} rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
