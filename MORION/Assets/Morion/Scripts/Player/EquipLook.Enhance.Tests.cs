using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class EquipEnhanceGlowTests
    {
        // GEAR_ENHANCEGLOW: the tier rule picks nothing below +3 and the highest tier reached above it; a +10
        // weapon in her hand sheds motes in the +10 colour and runs gleams; back at +0 nothing new is shed.
        // Her weapon is put back afterwards.
        [AddonSelfTest]
        static IEnumerator EnhanceGlowTest(List<string> results)
        {
            var L = LookDirector.Instance != null && LookDirector.Instance.Data != null ? LookDirector.Instance.Data : LookProfile.LoadOrDefault();
            if (!L.EquipLookEnabled || !L.EnhanceGlowEnabled) { results.Add("GEAR_ENHANCEGLOW off in profile PASS"); yield break; }
            var tiers = L.EnhanceGlowTiers;
            int top = tiers != null && tiers.Length > 0 ? tiers.Length - 1 : -1;
            bool rule = top >= 0 && EquipLook.EnhanceTierFor(tiers[0].FromLevel - 1, tiers) == -1
                     && EquipLook.EnhanceTierFor(tiers[0].FromLevel, tiers) == 0
                     && EquipLook.EnhanceTierFor(GameState.MaxEnhance, tiers) == top
                     && EquipLook.EnhanceTierFor(0, null) == -1;

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var cat = ItemCatalog.Load();
            if (ctl == null || ctl.State == null || cat == null) { results.Add($"GEAR_ENHANCEGLOW rule={rule} no heroine (live skipped) {(rule ? "PASS" : "FAIL")}"); yield break; }
            var st = ctl.State;
            var keep = st.GetEquipped(ItemSlot.Weapon);
            ctl.ApplyEquipTint();
            var look = ctl.GetComponent<EquipLook>();

            float w0 = Time.realtimeSinceStartup;
            while (Time.timeScale < 0.05f && Time.realtimeSinceStartup - w0 < 3f) yield return null;
            if (look == null || !look.HasHand || Time.timeScale < 0.05f) { results.Add($"GEAR_ENHANCEGLOW rule={rule} paused or no hand bone (live not judged) {(rule ? "PASS" : "FAIL")}"); yield break; }

            bool tierOk = false, shed = false, colour = false, gleam = false, quiet = false;
            int motes = 0, gleams = 0, after = 0;
            try
            {
                var w = cat.Create("iron_longsword", 70) ?? cat.Create("novice_sword", 70);
                if (w != null)
                {
                    w.Enhance = GameState.MaxEnhance;
                    st.Equipped[ItemSlot.Weapon] = w;
                    ctl.ApplyEquipTint();
                    int m0 = look.EnhanceMotesShown, g0 = look.GleamsShown;
                    float t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 1.6f) yield return null;
                    motes = look.EnhanceMotesShown - m0; gleams = look.GleamsShown - g0;
                    tierOk = look.EnhanceTierShown == top && look.EnhanceLevelShown == GameState.MaxEnhance;
                    shed = motes >= 3;
                    colour = look.EnhanceColorShown == tiers[top].Color;
                    gleam = !tiers[top].Gleam || gleams >= 1;

                    w.Enhance = 0;
                    yield return null;
                    int m1 = look.EnhanceMotesShown;
                    t0 = Time.realtimeSinceStartup;
                    while (Time.realtimeSinceStartup - t0 < 0.6f) yield return null;
                    after = look.EnhanceMotesShown - m1;
                    quiet = after == 0 && look.EnhanceTierShown == -1;
                }
            }
            finally
            {
                if (keep != null) st.Equipped[ItemSlot.Weapon] = keep; else st.Equipped.Remove(ItemSlot.Weapon);
                ctl.ApplyEquipTint();
            }

            bool ok = rule && tierOk && shed && colour && gleam && quiet;
            results.Add($"GEAR_ENHANCEGLOW rule={rule} tier={tierOk} shed={shed}({motes}) colour={colour} gleam={gleam}({gleams}) quiet={quiet}({after}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
