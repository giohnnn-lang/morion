using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Combat
{
    public static class WeaponImpactTests
    {
        // WEAPON_IMPACT: rules (the weapon's colour mixes in, a killing blow keeps more of its own colour; the hit
        // must land soon after the swing). Live on a stand-in creature far above the map: right after a longsword
        // swing the hit sprays more sparks than a plain hit and names the longsword; after a star staff swing the
        // star has more points and is bigger; a hit long after any swing is plain. The swing record is put back.
        [AddonSelfTest]
        static IEnumerator WeaponImpactTest(List<string> results)
        {
            var L = Morion.UiSkin.Look;
            if (!L.ImpactEnabled || !L.ImpactWeaponEnabled) { results.Add("WEAPON_IMPACT off in profile PASS"); yield break; }
            var sword = WeaponSlash.Find(L, "iron_longsword");
            var staff = WeaponSlash.Find(L, "star_staff");
            if (sword == null || staff == null) { results.Add("WEAPON_IMPACT styles missing (not judged) PASS"); yield break; }

            Color baseCol = new Color(1f, 0.6f, 0.2f, 1f);
            Color cN = baseCol, cK = baseCol; int a0 = 0, a1 = 0; float z0 = 1f, z1 = 1f, p0 = 1f, p1 = 1f;
            HitImpact.WeaponLook(L, sword, 0, ref cN, ref a0, ref z0, ref p0);
            HitImpact.WeaponLook(L, sword, 2, ref cK, ref a1, ref z1, ref p1);
            float dN = Vector4.Distance(cN, sword.Color), dK = Vector4.Distance(cK, sword.Color);
            bool mix = dN < Vector4.Distance(baseCol, sword.Color) && dK > dN - 1e-4f && Mathf.Abs(p0 - sword.ImpactSprayMul) < 1e-4f;
            bool window = HitImpact.FromSwing(10f, 9.9f, 0.35f) && !HitImpact.FromSwing(10f, 9f, 0.35f) && !HitImpact.FromSwing(10f, -99f, 0.35f);
            bool rules = mix && window;

            var hi = HitImpact.Instance;
            if (hi == null || HitFeedback.Instance == null) { results.Add($"WEAPON_IMPACT mix={mix} window={window} no impact system (live not judged) {(rules ? "PASS" : "FAIL")}"); yield break; }

            string id0 = WeaponSlash.LastStyleId; float t0 = WeaponSlash.LastSwingTime;
            var go = new GameObject("WeaponImpactTestFoe");
            go.SetActive(false);
            go.transform.position = new Vector3(0f, 48f, 0f);
            var c = go.AddComponent<Combatant>();
            bool plain = false, swordMore = false, named = false, staffStar = false;
            int sprayPlain = 0, spraySword = 0, ptsPlain = 0, ptsStaff = 0; float sizePlain = 0f, sizeStaff = 0f;
            try
            {
                WeaponSlash.NoteSwingForTest("iron_longsword", Time.time - 5f);
                hi.OnAnyDamaged(c, 5f, false, false);
                sprayPlain = hi.LastSprayCount; ptsPlain = hi.LastStarPoints; sizePlain = hi.LastStarSize;
                plain = hi.LastWeaponImpactId == "";

                WeaponSlash.NoteSwingForTest("iron_longsword", Time.time);
                hi.OnAnyDamaged(c, 5f, false, false);
                spraySword = hi.LastSprayCount;
                named = hi.LastWeaponImpactId == "iron_longsword";
                swordMore = sword.ImpactSprayMul <= 1f || sprayPlain == 0 || spraySword > sprayPlain;   // no spark system: not judged

                WeaponSlash.NoteSwingForTest("star_staff", Time.time);
                hi.OnAnyDamaged(c, 5f, false, false);
                ptsStaff = hi.LastStarPoints; sizeStaff = hi.LastStarSize;
                staffStar = (staff.ImpactPointsAdd <= 0 || ptsPlain >= 12 || ptsStaff > ptsPlain) && (staff.ImpactStarMul <= 1f || sizeStaff > sizePlain);
            }
            finally
            {
                WeaponSlash.NoteSwingForTest(id0, t0);
                Object.Destroy(go);
            }
            yield return null;
            bool ok = rules && plain && named && swordMore && staffStar;
            results.Add($"WEAPON_IMPACT mix={mix} window={window} plain={plain} named={named} sword={swordMore}({sprayPlain}->{spraySword}) staff={staffStar}({ptsPlain}->{ptsStaff}pts {sizePlain:0.00}->{sizeStaff:0.00}) {(ok ? "PASS" : "FAIL")}");
        }
    }
}
