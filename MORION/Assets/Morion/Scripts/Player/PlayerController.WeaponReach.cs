using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // WEAPON_REACH: her sword swing hits as far as the weapon's slash arc shows. The arc already takes on the
    // weapon (WeaponSlash: the steel longsword's arc reaches 15% further, the practice sword's 8% shorter); now the
    // blade's hit sphere follows, so a creature the arc visibly passes through is hit and one beyond it is not.
    // A wider sweep also catches a little wider. Off in the automated runs (tests turn it on), since it moves
    // where swings land. Numbers: HeroineMotionProfile.WeaponReach* and WeaponSlashStyle.OuterMul/SweepMul.
    public partial class PlayerController
    {
        internal static bool WeaponReachLiveForTest;
        internal static bool WeaponReachLive => MonsterAI.AutoRuns || WeaponReachLiveForTest;

        public float LastReachMul { get; private set; } = 1f;
        public float LastRadiusMul { get; private set; } = 1f;

        // Pure rule: the reach and radius multipliers for a weapon's slash look (null: 1, 1).
        public static void ReachMuls(HeroineMotionProfile P, WeaponSlashStyle s, out float reachMul, out float radiusMul)
        {
            reachMul = radiusMul = 1f;
            if (P == null || !P.WeaponReachEnabled || s == null) return;
            float lo = Mathf.Min(P.WeaponReachMin, P.WeaponReachMax), hi = Mathf.Max(P.WeaponReachMin, P.WeaponReachMax);
            reachMul = Mathf.Clamp(1f + (Mathf.Max(0.1f, s.OuterMul) - 1f) * Mathf.Clamp01(P.WeaponReachShare), lo, hi);
            radiusMul = Mathf.Clamp(1f + (Mathf.Max(0.1f, s.SweepMul) - 1f) * Mathf.Clamp01(P.WeaponRadiusShare), lo, hi);
        }

        // From Strike, right after StrikeShape: reshape the swing for the weapon in her hand.
        void WeaponReach(ref float reach, ref float radius)
        {
            LastReachMul = LastRadiusMul = 1f;
            if (!WeaponReachLive) return;
            var w = WeaponSlash.WeaponOf(transform);
            var s = w != null && w.Data != null ? WeaponSlash.Find(Morion.UiSkin.Look, w.Data.Id) : null;
            ReachMuls(MP, s, out float rm, out float dm);
            reach *= rm; radius *= dm;
            LastReachMul = rm; LastRadiusMul = dm;
        }

        internal HeroineMotionProfile WeaponReachProfileForTest => MP;

        // Self-test: the reshaped swing for `swing` with whatever is in her hand now.
        internal void WeaponReachForTest(int swing, out float reach, out float radius)
        {
            StrikeShape(MP, swing, out reach, out radius, out _);
            WeaponReach(ref reach, ref radius);
        }
    }
}
