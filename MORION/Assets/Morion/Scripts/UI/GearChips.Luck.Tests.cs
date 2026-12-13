using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // UI_LUCKCHIP self-test: rules (the luck share is 0 before the first blow and right after a lucky one, rises each
    // landed swing and is full when the next one is lucky; the luck chip fills by it; the older calls never show it;
    // the road chip still reads its own share). Live (pretending the wooden sword, a stand-in creature): one landed
    // swing shows the luck chip within half a second, the swing before a lucky one fills it, and the lucky swing
    // empties it again. No heroine, no chip row yet, or the chips or the luck off: reported, not judged.
    public static class GearChipsLuckTests
    {
        [AddonSelfTest]
        static IEnumerator LuckChipTest(List<string> results)
        {
            bool share = PlayerController.LuckShare(0, 5) == 0f && Mathf.Abs(PlayerController.LuckShare(1, 5) - 0.25f) < 1e-4f
                         && Mathf.Abs(PlayerController.LuckShare(4, 5) - 1f) < 1e-4f && PlayerController.LuckShare(5, 5) == 0f && PlayerController.LuckShare(3, 1) == 0f;
            bool fill = Mathf.Abs(GearChips.FillFor(GearChips.Kind.Luck, 0f, 0f, false, 0f, 0f, 0f, 0f, 0f, 0.5f) - 0.5f) < 1e-4f
                        && GearChips.FillFor(GearChips.Kind.Luck, 1f, 1f, true, 1f, 1f, 1f, 1f, 1f) == 0f
                        && Mathf.Abs(GearChips.FillFor(GearChips.Kind.Road, 0f, 0f, false, 0f, 0f, 0f, 0f, 0.6f, 1f) - 0.6f) < 1e-4f;
            bool rule = share && fill;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var ui = GearChips.Instance;
            float r0 = Time.realtimeSinceStartup;
            while (ctl != null && ui != null && !ui.Attached && Time.realtimeSinceStartup - r0 < 2.5f) yield return null;
            if (ctl != null && (ui == null || !ui.Attached || !UiSkin.Look.GearChipsEnabled || MenuState.AnyOpen)) live = "(not judged: chip row not built yet, off, or a menu open)";
            else if (ctl != null && (!ctl.NoviceEnabledForTest || ctl.NoviceEveryForTest < 2)) live = "(not judged: novice luck off)";
            else if (ctl != null)
            {
                var woodD = ScriptableObject.CreateInstance<ItemData>(); woodD.Id = "novice_sword"; woodD.Rarity = Rarity.Common; woodD.Slot = ItemSlot.Weapon;
                var dummy = new GameObject("LuckChipDummy"); dummy.transform.position = new Vector3(-900f, -480f, 900f);
                var dc = dummy.AddComponent<Combatant>(); dc.Init(1000f, 0f);
                bool on = false, full = false, empty = false;
                int every = ctl.NoviceEveryForTest;
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(woodD, 50, 0);
                    ctl.NoviceClearForTest();
                    ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(dc, 10f);
                    float t0 = Time.realtimeSinceStartup;
                    while (!ui.Shown(GearChips.Kind.Luck) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    on = ui.Shown(GearChips.Kind.Luck);
                    for (int i = 1; i < every - 1; i++) { ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(dc, 10f); }
                    yield return null; yield return null;
                    full = ui.FillOf(GearChips.Kind.Luck) > 0.99f || Time.timeScale <= 0f;
                    ctl.NoviceRawForTest(100f); ctl.NoviceHitForTest(dc, 10f);   // the lucky one
                    t0 = Time.realtimeSinceStartup;
                    while (ui.Shown(GearChips.Kind.Luck) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    empty = !ui.Shown(GearChips.Kind.Luck);
                }
                finally
                {
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    if (ctl != null) ctl.NoviceClearForTest();
                    Object.Destroy(dummy); Object.Destroy(woodD);
                }
                liveOk = on && full && empty;
                live = $"on={on} full={full} empty={empty}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"UI_LUCKCHIP rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
