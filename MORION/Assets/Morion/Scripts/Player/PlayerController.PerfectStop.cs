using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // COMBAT_PERFECTSTOP: when a perfect release (PlayerController.ChargePerfect) actually strikes something, the
    // moment freezes a little longer than any other hit, the camera jolts forward along the blow, and "완벽!"
    // rises over her, so the timing feels earned. A perfect release that hits nothing gets none of it.
    // Numbers: HeroineMotionProfile.PerfectStop*.
    public partial class PlayerController
    {
        public int PerfectStops { get; private set; }

        // Rule: whether the moment freezes.
        public static bool PerfectStopDue(bool perfect, int hits, bool enabled) => enabled && perfect && hits > 0;

        partial void ChargeAfterHit(int hits)
        {
            var P = MP;
            if (!PerfectStopDue(LastChargePerfect, hits, P.PerfectStopEnabled)) return;
            PerfectStops++;
            try
            {
                var hf = HitFeedback.Instance;
                if (hf != null)
                {
                    if (P.PerfectStopSeconds > 0f) hf.HitStop(P.PerfectStopSeconds);
                    if (P.PerfectStopKick > 0f) hf.KickCamera(transform.forward, P.PerfectStopKick);
                }
                if (!string.IsNullOrEmpty(P.PerfectStopText))
                    DamageNumber.Show(transform.position + Vector3.up * P.PerfectStopTextHeight, P.PerfectStopText, DamageNumber.NumberKind.Crit);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop play
        }

        // self-test: as if a charged slash, perfect or not, had just struck `hits` creatures
        internal void ChargeAfterHitForTest(int hits, bool perfect)
        {
            bool was = LastChargePerfect;
            LastChargePerfect = perfect;
            try { ChargeAfterHit(hits); }
            finally { LastChargePerfect = was; }
        }
    }
}
