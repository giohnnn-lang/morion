using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Combat;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    public static class WeaponReachTests
    {
        // WEAPON_REACH: the swing's reach follows the weapon arc's reach and its radius a share of the arc's sweep,
        // within limits; no look or the switch off leaves the swing as it was. Live: holding the steel longsword the
        // heroine's swing reaches further than holding the practice sword, by exactly their arcs' ratio.
        [AddonSelfTest]
        static IEnumerator WeaponReachTest(List<string> results)
        {
            var P = ScriptableObject.CreateInstance<HeroineMotionProfile>();
            WeaponSlashStyle S(float sweep, float outer) => new WeaponSlashStyle("t", Color.white, 1f, sweep, outer, 1f, 1f, 0, Color.white);
            PlayerController.ReachMuls(P, null, out float n1, out float n2);
            PlayerController.ReachMuls(P, S(1.1f, 1.15f), out float r1, out float d1);
            PlayerController.ReachMuls(P, S(3f, 2f), out float r2, out float d2);
            PlayerController.ReachMuls(P, S(0.2f, 0.5f), out float r3, out float d3);
            P.WeaponReachEnabled = false;
            PlayerController.ReachMuls(P, S(1.1f, 1.15f), out float o1, out float o2);
            P.WeaponReachEnabled = true;
            bool rule = n1 == 1f && n2 == 1f
                && Mathf.Abs(r1 - 1.15f) < 1e-4f && Mathf.Abs(d1 - (1f + 0.1f * P.WeaponRadiusShare)) < 1e-4f
                && Mathf.Approximately(r2, P.WeaponReachMax) && Mathf.Approximately(d2, P.WeaponReachMax)
                && Mathf.Approximately(r3, P.WeaponReachMin) && Mathf.Approximately(d3, P.WeaponReachMin)
                && o1 == 1f && o2 == 1f;
            Object.Destroy(P);

            var ctl = Object.FindAnyObjectByType<PlayerController>();
            var L = Morion.UiSkin.Look;
            var gi = WeaponSlash.Find(L, "iron_longsword");
            var gw = WeaponSlash.Find(L, "novice_sword");
            if (ctl == null || gi == null || gw == null)
            {
                results.Add($"WEAPON_REACH no heroine or weapon looks (live not judged) rule={rule} {(rule ? "PASS" : "FAIL")}");
                yield break;
            }
            var iron = ScriptableObject.CreateInstance<ItemData>(); iron.Id = "iron_longsword"; iron.Slot = ItemSlot.Weapon;
            var wood = ScriptableObject.CreateInstance<ItemData>(); wood.Id = "novice_sword"; wood.Slot = ItemSlot.Weapon;
            bool liveWas = PlayerController.WeaponReachLiveForTest, ovWas = WeaponSlash.UseOverrideForTest;
            var ovPrev = WeaponSlash.OverrideForTest;
            string live = ""; bool liveOk = false;
            try
            {
                PlayerController.WeaponReachLiveForTest = true;
                WeaponSlash.UseOverrideForTest = true;
                WeaponSlash.OverrideForTest = new ItemInstance(iron, 50, 0);
                ctl.WeaponReachForTest(0, out float reachI, out float radI);
                WeaponSlash.OverrideForTest = new ItemInstance(wood, 50, 0);
                ctl.WeaponReachForTest(0, out float reachW, out float radW);
                WeaponSlash.OverrideForTest = null;
                ctl.WeaponReachForTest(0, out float reach0, out float rad0);
                PlayerController.WeaponReachLiveForTest = false;
                WeaponSlash.OverrideForTest = new ItemInstance(iron, 50, 0);
                ctl.WeaponReachForTest(0, out float reachOff, out _);
                var MP = ctl.WeaponReachProfileForTest;
                PlayerController.ReachMuls(MP, gi, out float wantI, out float wantRI);
                PlayerController.ReachMuls(MP, gw, out float wantW, out _);
                bool ratio = Mathf.Abs(reachI / Mathf.Max(1e-4f, reach0) - wantI) < 1e-3f && Mathf.Abs(reachW / Mathf.Max(1e-4f, reach0) - wantW) < 1e-3f
                             && Mathf.Abs(radI / Mathf.Max(1e-4f, rad0) - wantRI) < 1e-3f;
                bool longer = !MP.WeaponReachEnabled || (gi.OuterMul > gw.OuterMul ? reachI > reachW : reachI >= reachW);
                bool off = Mathf.Abs(reachOff - reach0) < 1e-4f;
                liveOk = ratio && longer && off;
                live = $"reach iron={reachI:0.00} wood={reachW:0.00} bare={reach0:0.00} radius iron={radI:0.00} ratio={ratio} longer={longer} off={off}";
            }
            finally
            {
                PlayerController.WeaponReachLiveForTest = liveWas;
                WeaponSlash.UseOverrideForTest = ovWas;
                WeaponSlash.OverrideForTest = ovPrev;
                Object.Destroy(iron); Object.Destroy(wood);
            }
            yield return null;
            bool ok = rule && liveOk;
            results.Add($"WEAPON_REACH {live} rule={rule} {(ok ? "PASS" : "FAIL")}");
        }
    }
}
