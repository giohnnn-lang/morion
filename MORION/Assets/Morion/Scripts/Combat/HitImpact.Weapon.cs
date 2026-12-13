using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // WEAPON_IMPACT: a hit that lands right after her swing takes her weapon's spark look: the weapon's colour mixed
    // into the sparks and star, more or fewer sparks, extra points and a bigger or smaller star (the longsword
    // throws a wide spray of cold sparks, the star staff a big many-pointed golden star). Burns, globs and other
    // hits are unchanged. Numbers: LookProfile.ImpactWeapon*, WeaponSlashStyle.Impact*.
    public partial class HitImpact
    {
        public string LastWeaponImpactId { get; private set; } = "";
        public int WeaponImpacts { get; private set; }

        // Pure rule: shape a hit of `tier` for weapon style `s` (null: unchanged).
        public static void WeaponLook(LookProfile L, WeaponSlashStyle s, int tier, ref Color col, ref int addPoints, ref float sizeMul, ref float sprayMul)
        {
            if (L == null || s == null || !L.ImpactWeaponEnabled) return;
            float tint = tier == 2 ? L.ImpactWeaponKillTint : L.ImpactWeaponTint;
            var c = Color.Lerp(col, s.Color, Mathf.Clamp01(tint)); c.a = col.a;
            col = c;
            addPoints += s.ImpactPointsAdd;
            sizeMul *= Mathf.Max(0.1f, s.ImpactStarMul);
            sprayMul *= Mathf.Max(0f, s.ImpactSprayMul);
        }

        // Pure rule: does a hit at `now` belong to the swing made at `swingAt`?
        public static bool FromSwing(float now, float swingAt, float window) => swingAt > -1f && now >= swingAt && now - swingAt <= Mathf.Max(0f, window);

        partial void WeaponTouch(int tier, ref Color col, ref int addPoints, ref float sizeMul, ref float sprayMul)
        {
            var L = Look;
            LastWeaponImpactId = "";
            if (!L.ImpactWeaponEnabled || !FromSwing(Time.time, WeaponSlash.LastSwingTime, L.ImpactWeaponWindow)) return;
            var s = WeaponSlash.Find(L, WeaponSlash.LastStyleId);
            if (s == null) return;
            WeaponLook(L, s, tier, ref col, ref addPoints, ref sizeMul, ref sprayMul);
            LastWeaponImpactId = s.WeaponId; WeaponImpacts++;
        }
    }
}
