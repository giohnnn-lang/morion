using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class EquipSetFxTests
    {
        // GEAR_SETFX: with a test set of two pieces (leaf circlet + fox charm), one piece plays nothing, the second
        // plays the set effect once with the set's banner, and taking a piece off is quiet. Her gear and the
        // set profile are put back afterwards.
        [AddonSelfTest]
        static IEnumerator SetFxTest(List<string> results)
        {
            var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (!L.EquipLookEnabled || !L.SetFxEnabled) { results.Add("GEAR_SETFX off in profile PASS"); yield break; }
            bool rule = !EquipLook.SetFxDue(false, 0, 2) && EquipLook.SetFxDue(true, 0, 1) && EquipLook.SetFxDue(true, 1, 2)
                     && !EquipLook.SetFxDue(true, 2, 1) && !EquipLook.SetFxDue(true, 1, 1);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var cat = ItemCatalog.Load();
            if (ctl == null || ctl.State == null || cat == null) { results.Add($"GEAR_SETFX rule={rule} no heroine (live skipped) {(rule ? "PASS" : "FAIL")}"); yield break; }
            var st = ctl.State;
            var keepHead = st.GetEquipped(ItemSlot.Head); var keepAcc = st.GetEquipped(ItemSlot.Accessory);
            var keepProfile = GearSets.ProfileForTest;
            var prof = ScriptableObject.CreateInstance<GearSetProfile>();
            prof.SetsEnabled = true;
            prof.Sets = new[] { new GearSet { Id = "selftest_pair", DisplayName = "시험 세트", Pieces = new[] { "leaf_circlet", "fox_charm" }, TwoCount = 2, FullCount = 0, Color = new Color(0.5f, 0.9f, 1f) } };

            bool one = false, two = false, banner = false, quiet = false;
            int shown1 = 0, shown2 = 0, shown3 = 0;
            try
            {
                GearSets.ProfileForTest = prof;
                st.Equipped.Remove(ItemSlot.Head); st.Equipped.Remove(ItemSlot.Accessory);
                ctl.ApplyEquipTint();
                var look = ctl.GetComponent<EquipLook>();
                int s0 = look != null ? look.SetFxShown : 0;

                st.Equipped[ItemSlot.Head] = cat.Create("leaf_circlet", 70);
                ctl.ApplyEquipTint();
                shown1 = look.SetFxShown - s0;
                one = shown1 == 0;

                st.Equipped[ItemSlot.Accessory] = cat.Create("fox_charm", 70);
                ctl.ApplyEquipTint();
                shown2 = look.SetFxShown - s0;
                two = shown2 == 1 && look.LastSetFxId == "selftest_pair" && look.LastSetFxTier == 1;
                banner = look.LastSetFxText != null && look.LastSetFxText.Contains("시험 세트");

                st.Equipped.Remove(ItemSlot.Accessory);
                ctl.ApplyEquipTint();
                shown3 = look.SetFxShown - s0;
                quiet = shown3 == 1;
                yield return null;
            }
            finally
            {
                if (keepHead != null) st.Equipped[ItemSlot.Head] = keepHead; else st.Equipped.Remove(ItemSlot.Head);
                if (keepAcc != null) st.Equipped[ItemSlot.Accessory] = keepAcc; else st.Equipped.Remove(ItemSlot.Accessory);
                ctl.ApplyEquipTint();   // still on the test profile, so its pair goes quiet before the real sets return
                GearSets.ProfileForTest = keepProfile;
                ctl.ApplyEquipTint();
                Object.Destroy(prof);
            }

            bool ok = rule && one && two && banner && quiet;
            results.Add($"GEAR_SETFX rule={rule} one={one}({shown1}) two={two}({shown2}) banner={banner} quiet={quiet}({shown3}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
