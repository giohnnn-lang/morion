using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Player;
using Morion.Systems;

namespace Morion
{
    // UI_HEATCHIP self-test: rules (the heat chip fills by the iron blade's heat share; the older calls never show it;
    // the glow chip still reads its own share). Live (pretending the iron longsword, its swing and landing worked out
    // by hand, no real damage): a landed swing shows the heat chip within half a second, partly full, and the blade
    // cooling takes it away. No heroine, no chip row yet, or the chips or the heat off: reported, not judged.
    public static class GearChipsHeatTests
    {
        [AddonSelfTest]
        static IEnumerator HeatChipTest(List<string> results)
        {
            bool rule = GearChips.FillFor(GearChips.Kind.Heat, 0f, 0f, false, 0f, 0f, 0f, 0.6f) == 0.6f && GearChips.FillFor(GearChips.Kind.Heat, 0f, 0f, false, 0f, 0f, 0f, -1f) == 0f
                        && GearChips.FillFor(GearChips.Kind.Heat, 1f, 1f, true, 1f, 1f, 1f) == 0f && GearChips.FillFor(GearChips.Kind.Heat, 1f, 1f, true, 1f) == 0f
                        && GearChips.FillFor(GearChips.Kind.Glow, 0f, 0f, false, 0f, 0f, 0.4f, 1f) == 0.4f;

            string live = "(not judged: no heroine)"; bool liveOk = true;
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var ui = GearChips.Instance;
            float r0 = Time.realtimeSinceStartup;
            while (ctl != null && ui != null && !ui.Attached && Time.realtimeSinceStartup - r0 < 2.5f) yield return null;
            if (ctl != null && (ui == null || !ui.Attached || !UiSkin.Look.GearChipsEnabled || MenuState.AnyOpen)) live = "(not judged: chip row not built yet, off, or a menu open)";
            else if (ctl != null && (!ctl.TemperEnabledForTest || ctl.TemperMaxForTest < 1)) live = "(not judged: iron temper off)";
            else if (ctl != null)
            {
                var ironD = ScriptableObject.CreateInstance<ItemData>(); ironD.Id = "iron_longsword"; ironD.Rarity = Rarity.Fine; ironD.Slot = ItemSlot.Weapon;
                var dummy = new GameObject("HeatChipDummy"); dummy.transform.position = new Vector3(-870f, -480f, 870f);
                var dc = dummy.AddComponent<Combatant>(); dc.Init(1000f, 0f);
                bool on = false, part = false, off = false;
                try
                {
                    WeaponSlash.UseOverrideForTest = true;
                    WeaponSlash.OverrideForTest = new ItemInstance(ironD, 50, 0);
                    ctl.TemperClearForTest();
                    ctl.TemperRawForTest(100f);
                    ctl.TemperHitForTest(dc, 10f);
                    float t0 = Time.realtimeSinceStartup;
                    while (!ui.Shown(GearChips.Kind.Heat) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    on = ui.Shown(GearChips.Kind.Heat);
                    float f = ui.FillOf(GearChips.Kind.Heat);
                    part = (f > 0.05f && f <= 1f) || Time.timeScale <= 0f;
                    ctl.TemperClearForTest();
                    t0 = Time.realtimeSinceStartup;
                    while (ui.Shown(GearChips.Kind.Heat) && Time.realtimeSinceStartup - t0 < 0.5f) yield return null;
                    off = !ui.Shown(GearChips.Kind.Heat);
                }
                finally
                {
                    WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                    if (ctl != null) ctl.TemperClearForTest();
                    Object.Destroy(dummy); Object.Destroy(ironD);
                }
                liveOk = on && part && off;
                live = $"on={on} part={part} off={off}";
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"UI_HEATCHIP rule={rule} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
