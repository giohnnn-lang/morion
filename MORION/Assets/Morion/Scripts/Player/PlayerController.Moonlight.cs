using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // WEAPON_MOONLIGHT (damage): with a moon blade in her hand, her swings bite harder after dark, by
    // HeroineMotionProfile.MoonlightDamage at midnight and less toward dawn and dusk (WeaponSlash.MoonShare).
    // Damage is gameplay, so it is off in automated runs unless a test turns it on.
    public partial class PlayerController
    {
        internal static bool MoonlightLiveForTest;
        internal static bool MoonlightLive => MonsterAI.AutoRuns || MoonlightLiveForTest;
        public int MoonlightBoosts { get; private set; }
        public float LastMoonlightMul { get; private set; } = 1f;

        // Rule: the damage multiplier at moon share `share` (0..1).
        public static float MoonlightDamageMul(float share, float extra) => 1f + Mathf.Max(0f, extra) * Mathf.Clamp01(share);

        partial void MoonlightRaw(ref float raw)
        {
            LastMoonlightMul = 1f;
            if (!MoonlightLive) return;
            float share = WeaponSlash.MoonShare(Morion.UiSkin.Look, WeaponSlash.WeaponOf(transform), WeaponSlash.NightNow);
            if (share <= 0f) return;
            float mul = MoonlightDamageMul(share, MP.MoonlightDamage);
            if (mul <= 1f) return;
            raw *= mul;
            LastMoonlightMul = mul;
            MoonlightBoosts++;
        }

        internal float MoonlightDamageForTest => MP.MoonlightDamage;
        internal float MoonlightRawForTest(float raw) { MoonlightRaw(ref raw); return raw; }
    }
}
