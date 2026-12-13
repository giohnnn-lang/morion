using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class StarGlanceTests
    {
        // HMOTION_STARGLANCE: live on her: a cast with the star staff pretended into her hand starts one glance;
        // her face tips up close to the full angle while the dust hangs, then dips after it lands, and the glance is
        // over by the delay + settle. A cast with a sword starts nothing. Her mana goes back after.
        [AddonSelfTest]
        static IEnumerator StarGlanceTest(List<string> results)
        {
            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var m = ctl != null ? ctl.GetComponent<HeroineMotion>() : null;
            if (m == null || !m.BonesFound || !m.Profile.Enabled || !m.Profile.StarGlanceEnabled || !ctl.StarEnabledForTest || ctl.State == null || Time.timeScale < 0.05f)
            {
                results.Add("HMOTION_STARGLANCE no heroine/glance or star staff off or time paused (not judged) PASS");
                yield break;
            }
            var P = m.Profile;
            var staffD = ScriptableObject.CreateInstance<ItemData>(); staffD.Id = "star_staff"; staffD.Rarity = Rarity.Rare; staffD.Slot = ItemSlot.Weapon;
            var swordD = ScriptableObject.CreateInstance<ItemData>(); swordD.Id = "iron_longsword"; swordD.Rarity = Rarity.Fine; swordD.Slot = ItemSlot.Weapon;
            float mp0 = ctl.State.CurrentMP, hi = 0f, lo = 0f;
            bool sword = false, started = false, over = false;
            try
            {
                yield return null;
                m.StarGlanceClearForTest();
                WeaponSlash.UseOverrideForTest = true;
                WeaponSlash.OverrideForTest = new ItemInstance(swordD, 50, 0);
                int n0 = m.StarGlances;
                ctl.StarStaffCast(10f);
                yield return null;
                sword = m.StarGlances == n0;
                WeaponSlash.OverrideForTest = new ItemInstance(staffD, 50, 0);
                ctl.StarStaffCast(10f);
                yield return null;
                started = m.StarGlances == n0 + 1;
                float len = Mathf.Max(0.05f, ctl.StarDelayForTest) + Mathf.Max(0.05f, P.StarGlanceSettle), g = Time.time, r = Time.realtimeSinceStartup;
                while (m.StarGlancing && Time.time - g < len + 0.5f && Time.realtimeSinceStartup - r < len + 5f)
                {
                    yield return null;
                    hi = Mathf.Max(hi, m.StarGlanceHeadNow); lo = Mathf.Min(lo, m.StarGlanceHeadNow);
                }
                over = !m.StarGlancing && Time.time - g <= len + 0.2f;
                yield return new WaitForSeconds(0.2f);   // the dust has landed: her mana can go back
            }
            finally
            {
                WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                if (ctl != null && ctl.State != null) ctl.State.CurrentMP = mp0;
                if (m != null) m.StarGlanceClearForTest();
                Object.Destroy(staffD); Object.Destroy(swordD);
            }
            bool up = hi > P.StarGlanceUpDeg * 0.8f && hi <= P.StarGlanceUpDeg + 1e-3f;
            bool dip = P.StarGlanceDownDeg <= 0f || (lo < -P.StarGlanceDownDeg * 0.5f && lo >= -P.StarGlanceDownDeg - 1e-3f);
            bool ok = sword && started && up && dip && over;
            results.Add($"HMOTION_STARGLANCE sword={sword} started={started} up={up}({hi:0.0}) dip={dip}({lo:0.0}) over={over} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
