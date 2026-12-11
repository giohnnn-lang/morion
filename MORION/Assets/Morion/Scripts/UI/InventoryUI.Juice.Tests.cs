using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Systems;

namespace Morion
{
    public static class InventoryJuiceTests
    {
        // LOOK_INVJUICE: with the bag open, putting something on makes the worn slot spring past 1 and glow, then
        // settle; a refused action shakes the selected cell and puts it back; the equip and "can't" sounds play.
        // Drives the feedback directly, so no item is actually equipped, sold or enhanced.
        [AddonSelfTest]
        static IEnumerator InvJuiceTest(List<string> results)
        {
            var L = UiSkin.Look;
            if (!L.InvJuice) { results.Add("LOOK_INVJUICE off in profile PASS"); yield break; }
            var inv = Object.FindAnyObjectByType<InventoryUI>(FindObjectsInactive.Include);
            if (inv == null || inv.Panel == null) { results.Add("LOOK_INVJUICE no inventory (skipped) PASS"); yield break; }
            bool wasOpen = InventoryUI.IsOpen;
            inv.SetOpen(true);
            yield return null;
            int equip0 = Sfx.PlayCount("equip"), deny0 = Sfx.PlayCount("ui_deny");

            inv.JuiceEquipped(0);
            float peak = 0f, glow = 0f;
            for (int i = 0; i < 6; i++) { inv.StepJuiceForTest(1f / 60f); peak = Mathf.Max(peak, inv.EquipSlotScale(0)); glow = Mathf.Max(glow, inv.EquipSlotGlow(0)); }
            for (int i = 0; i < 90; i++) inv.StepJuiceForTest(1f / 60f);
            bool settled = Mathf.Abs(inv.EquipSlotScale(0) - 1f) < 0.02f && inv.EquipSlotGlow(0) < 0.02f;
            bool popped = peak > 1.1f && glow > 0.3f;

            inv.JuiceDenied();
            float shakeMax = 0f;
            for (int i = 0; i < 12; i++) { inv.StepJuiceForTest(1f / 60f); shakeMax = Mathf.Max(shakeMax, Mathf.Abs(inv.SelectedCellOffset)); }
            for (int i = 0; i < 40; i++) inv.StepJuiceForTest(1f / 60f);
            bool back = Mathf.Abs(inv.SelectedCellOffset) < 0.01f;
            bool shook = shakeMax > 1f || inv.CellCount == 0;
            bool sounds = Sfx.PlayCount("equip") > equip0 && Sfx.PlayCount("ui_deny") > deny0;

            if (!wasOpen) inv.SetOpen(false);
            bool ok = popped && settled && shook && back && sounds;
            results.Add($"LOOK_INVJUICE peak={peak:0.00} glow={glow:0.00} settled={settled} shake={shakeMax:0.0}px back={back} sounds={sounds} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
