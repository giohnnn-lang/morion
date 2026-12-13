using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // GEAR_JELLYVEST: body gear made of slime jelly (the jelly vest, the slime king's mantle) answers a blow that
    // gets through to her: her body wobbles like jelly (a kick of the landing squash spring), green droplets spray
    // from her chest, and the jelly soaks up a share of the knockback so she is pushed back less. Softer knockback
    // is gameplay, so it is off in automated runs unless a test turns it on; the wobble and droplets always play.
    // Numbers: HeroineMotionProfile.JellyVest*.
    public partial class PlayerController
    {
        internal static bool JellyLiveForTest;
        internal static bool JellyLive => MonsterAI.AutoRuns || JellyLiveForTest;
        internal static string TorsoOverrideForTest;   // self-tests: pretend she wears this body gear (null: her own)
        public int JellyWobbles { get; private set; }
        public int JellyCushions { get; private set; }

        public static bool IsJellyGear(HeroineMotionProfile P, string id)
        {
            if (P == null || P.JellyVestItems == null || string.IsNullOrEmpty(id)) return false;
            foreach (var j in P.JellyVestItems) if (j == id) return true;
            return false;
        }

        // Rule: the knockback left after the jelly soaks up its share.
        public static float JellyKnockback(float knockback, float cushion) => Mathf.Max(0f, knockback) * (1f - Mathf.Clamp01(cushion));

        string WornTorsoId()
        {
            if (TorsoOverrideForTest != null) return TorsoOverrideForTest;
            var it = State != null ? State.GetEquipped(ItemSlot.Torso) : null;
            return it != null && it.Data != null ? it.Data.Id : null;
        }

        internal void JellyCushion(ref float knockback)
        {
            var P = MP;
            if (P == null || !P.JellyVestEnabled || !IsJellyGear(P, WornTorsoId())) return;
            if (P.JellyVestWobble > 0f) ApplyLandingSquash(P.JellyVestWobble);
            var hf = HitFeedback.Instance;
            if (hf != null && P.JellyVestDrops > 0) hf.Burst(transform.position + Vector3.up * 0.9f, P.JellyVestDrops, P.JellyVestColor);
            JellyWobbles++;
            if (!JellyLive || knockback <= 0f) return;
            float k = JellyKnockback(knockback, P.JellyVestCushion);
            if (k < knockback) { knockback = k; JellyCushions++; }
        }

        internal float JellyCushionForTest(float knockback) { JellyCushion(ref knockback); return knockback; }
        internal float JellyCushionShareForTest => MP.JellyVestCushion;
        internal bool JellyEnabledForTest => MP.JellyVestEnabled;
    }
}
