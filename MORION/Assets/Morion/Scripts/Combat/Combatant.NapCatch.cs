using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_NAPCATCH: a creature lazing in the sun (MonsterBounce.SunBask past NapCatchMinBask) that had not noticed
    // anyone is caught off guard from any side: her blow lands NapCatchMul harder, "방심!" and a few warm sparks pop
    // over it and it gives a start (MonsterBounce.BackJolt). A blow from behind already gets the back-stab bonus, so it
    // never gets both. The extra damage is gameplay, so it is off in automated runs unless a test turns it on; the
    // sparks, word and start always show. Ticks with no direction (burns) never count. Numbers: CreatureMotionProfile.NapCatch*.
    public partial class Combatant
    {
        internal static bool NapCatchLiveForTest;
        internal static bool NapCatchLive => MonsterAI.AutoRuns || NapCatchLiveForTest;
        public int NapsCaught { get; private set; }

        // Rule: does a blow catch it napping? Lazing enough, unaware, not from behind (that is a back stab), and a
        // blow with a direction.
        public static bool NapCaught(bool enabled, float bask, float minBask, bool unaware, bool behind, bool hasDir)
            => enabled && hasDir && unaware && !behind && bask >= Mathf.Clamp01(minBask) && bask > 0f;

        partial void NapCatch(ref float raw, Vector3 from)
        {
            if (IsPlayer) return;
            var ai = GetComponent<MonsterAI>();
            var M = ai != null ? ai.Motion : null;
            if (M == null || !TryGetComponent<MonsterBounce>(out var mb)) return;
            Vector3 flat = from; flat.y = 0f;
            bool behind = M.BackstabEnabled && StruckFromBehind(ai.FacingDir(), from, M.BackstabDeg);
            if (!NapCaught(M.NapCatchEnabled, mb.SunBaskWeight, M.NapCatchMinBask, !ai.HasTarget, behind, flat.sqrMagnitude > 1e-6f)) return;
            NapsCaught++;
            mb.BackJolt(true);   // it gives a start
            try
            {
                Vector3 at = transform.position + Vector3.up * 1f;
                var hf = HitFeedback.Instance;
                if (hf != null && M.NapCatchSparks > 0) hf.Burst(at, M.NapCatchSparks, M.NapCatchColor);
                if (!string.IsNullOrEmpty(M.NapCatchText) && Time.time - _backstabShown >= Mathf.Max(0f, M.BackstabTextGap))
                {
                    _backstabShown = Time.time;   // shares the back stab's word gap, so a whirl does not spam words
                    DamageNumber.Show(at + Vector3.up * 1.3f, M.NapCatchText, DamageNumber.NumberKind.Crit);
                }
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the blow
            if (!NapCatchLive) return;
            raw *= Mathf.Max(1f, M.NapCatchMul);
        }

        internal float NapCatchRawForTest(float raw, Vector3 from) { NapCatch(ref raw, from); return raw; }
    }
}
