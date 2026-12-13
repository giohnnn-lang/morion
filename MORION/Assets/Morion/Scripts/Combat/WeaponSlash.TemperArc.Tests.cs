using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    // WEAPON_TEMPERARC self-test: the tint rule (no heat changes nothing; full heat moves the colour the profile's
    // share toward ember, brighter and longer; half heat lands between; switched off changes nothing), and live:
    // with the iron longsword pretended into her hand, a cold sweep keeps the steel colour and a fully heated sweep
    // is warmer (more red than blue), brighter and counted.
    public static class WeaponSlashTemperArcTests
    {
        [AddonSelfTest]
        static IEnumerator WeaponTemperArcTest(List<string> results)
        {
            var L = ScriptableObject.CreateInstance<LookProfile>();
            var steel = new Color(0.7f, 0.85f, 1f, 0.8f);
            Color c0 = steel; float b0 = 1f, l0 = 1f; WeaponSlash.TemperArc(L, 0f, ref c0, ref b0, ref l0);
            Color c1 = steel; float b1 = 1f, l1 = 1f; WeaponSlash.TemperArc(L, 1f, ref c1, ref b1, ref l1);
            Color ch = steel; float bh = 1f, lh = 1f; WeaponSlash.TemperArc(L, 0.5f, ref ch, ref bh, ref lh);
            var want1 = Color.Lerp(steel, L.TemperArcColor, L.TemperArcTint);
            bool cold = c0 == steel && b0 == 1f && l0 == 1f;
            bool hot = Mathf.Abs(c1.r - want1.r) < 1e-4f && Mathf.Abs(c1.b - want1.b) < 1e-4f && Mathf.Abs(c1.a - steel.a) < 1e-4f
                       && Mathf.Abs(b1 - (1f + L.TemperArcBright)) < 1e-4f && Mathf.Abs(l1 - (1f + L.TemperArcLife)) < 1e-4f;
            bool half = ch.r > steel.r && ch.r < c1.r && bh > 1f && bh < b1;
            L.TemperArcEnabled = false;
            Color cOff = steel; float bOff = 1f, lOff = 1f; WeaponSlash.TemperArc(L, 1f, ref cOff, ref bOff, ref lOff);
            bool off = cOff == steel && bOff == 1f && lOff == 1f;
            bool rules = cold && hot && half && off;
            string ruleText = $"cold={cold} hot={hot}({b1:0.##}) half={half} off={off}";
            Object.Destroy(L);

            string live; bool liveOk = true;
            var G = Morion.UiSkin.Look;
            var ironD = ScriptableObject.CreateInstance<ItemData>();
            ironD.Id = "iron_longsword"; ironD.Rarity = Rarity.Fine; ironD.Slot = ItemSlot.Weapon;
            var owner = new GameObject("TemperArcTestOwner").transform;
            owner.position = new Vector3(0f, -50f, 0f);
            var made = new List<CombatFx>();
            try
            {
                WeaponSlash.UseOverrideForTest = true;
                WeaponSlash.OverrideForTest = new ItemInstance(ironD, 50, 0);
                WeaponSlash.NightForTest = 0f;
                WeaponSlash.HeatForTest = 0f;
                made.Add(CombatFx.Slash(owner, 0));
                Color colCold = WeaponSlash.LastColor; float brCold = WeaponSlash.LastBright;
                int n0 = WeaponSlash.HeatedSwings;
                WeaponSlash.HeatForTest = 1f;
                made.Add(CombatFx.Slash(owner, 0));
                Color colHot = WeaponSlash.LastColor; float brHot = WeaponSlash.LastBright;
                if (G == null || !G.SlashSweepEnabled || !G.TemperArcEnabled || G.TemperArcTint <= 0f) live = "arc look off in profile (not judged)";
                else
                {
                    bool warmer = (colHot.r - colHot.b) > (colCold.r - colCold.b) + 0.05f;
                    bool brighter = G.TemperArcBright <= 0f || brHot > brCold * 1.01f;
                    bool counted = WeaponSlash.HeatedSwings == n0 + 1 && WeaponSlash.LastHeat > 0.99f;
                    liveOk = warmer && brighter && counted;
                    live = $"warmer={warmer} brighter={brighter}({brCold:0.##}->{brHot:0.##}) counted={counted}";
                }
            }
            finally
            {
                WeaponSlash.UseOverrideForTest = false; WeaponSlash.OverrideForTest = null;
                WeaponSlash.NightForTest = null; WeaponSlash.HeatForTest = null;
                foreach (var f in made) if (f != null) Object.Destroy(f.gameObject);
                Object.Destroy(owner.gameObject);
                Object.Destroy(ironD);
            }
            yield return null;
            bool ok = rules && liveOk;
            results.Add($"WEAPON_TEMPERARC {ruleText} {live} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
