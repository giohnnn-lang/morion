using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // COMBAT_SNIFFCATCH: a creature busy sniffing the smell of her potion (MonsterBounce.PotionSniff, once the smell
    // has reached it) that had not noticed anyone is caught off guard from any side: her blow lands SniffCatchMul
    // harder, "킁킁… 방심!" and a few sparks in the potion's sweet colour pop over it, it gives a start
    // (MonsterBounce.BackJolt) and stops sniffing. So a potion drunk near an unaware pack sets up an opening. A blow
    // from behind gets the back-stab bonus instead, and a creature already caught napping in the sun (NapCatch) is not
    // caught twice. The extra damage is gameplay, so it is off in automated runs unless a test turns it on; the sparks,
    // word and start always show. Ticks with no direction (burns) never count. Numbers: CreatureMotionProfile.SniffCatch*.
    public partial class Combatant
    {
        internal static bool SniffCatchLiveForTest;
        internal static bool SniffCatchLive => MonsterAI.AutoRuns || SniffCatchLiveForTest;
        public int SniffsCaught { get; private set; }

        // Rule: does a blow catch it sniffing? Sniffing (the smell arrived), unaware, not from behind (a back stab),
        // not already caught napping, and a blow with a direction.
        public static bool SniffCaught(bool enabled, bool sniffing, bool unaware, bool behind, bool napped, bool hasDir)
            => enabled && hasDir && sniffing && unaware && !behind && !napped;

        partial void SniffCatch(ref float raw, Vector3 from)
        {
            if (IsPlayer) return;
            var ai = GetComponent<MonsterAI>();
            var M = ai != null ? ai.Motion : null;
            if (M == null || !TryGetComponent<MonsterBounce>(out var mb)) return;
            Vector3 flat = from; flat.y = 0f;
            bool hasDir = flat.sqrMagnitude > 1e-6f;
            bool unaware = !ai.HasTarget;
            bool behind = M.BackstabEnabled && StruckFromBehind(ai.FacingDir(), from, M.BackstabDeg);
            bool napped = NapCaught(M.NapCatchEnabled, mb.SunBaskWeight, M.NapCatchMinBask, unaware, behind, hasDir);
            bool sniffing = mb.PotionSniffNow && !mb.PotionSniffWaitingNow;
            if (!SniffCaught(M.SniffCatchEnabled, sniffing, unaware, behind, napped, hasDir)) return;
            SniffsCaught++;
            mb.PotionSniffStop();   // the smell is forgotten
            mb.BackJolt(true);      // it gives a start
            try
            {
                Vector3 at = transform.position + Vector3.up * 1f;
                var hf = HitFeedback.Instance;
                if (hf != null && M.SniffCatchSparks > 0) hf.Burst(at, M.SniffCatchSparks, M.SniffCatchColor);
                if (!string.IsNullOrEmpty(M.SniffCatchText) && Time.time - _backstabShown >= Mathf.Max(0f, M.BackstabTextGap))
                {
                    _backstabShown = Time.time;   // shares the back stab's word gap, so a whirl does not spam words
                    DamageNumber.Show(at + Vector3.up * 1.3f, M.SniffCatchText, DamageNumber.NumberKind.Crit);
                }
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the blow
            if (!SniffCatchLive) return;
            raw *= Mathf.Max(1f, M.SniffCatchMul);
        }

        internal float SniffCatchRawForTest(float raw, Vector3 from) { SniffCatch(ref raw, from); return raw; }
    }
}
