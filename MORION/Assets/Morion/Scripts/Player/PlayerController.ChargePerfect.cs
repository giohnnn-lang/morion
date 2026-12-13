using UnityEngine;
using Morion.Combat;

namespace Morion.Player
{
    // COMBAT_CHARGEPERFECT: letting the charged slash go within a short window right after it fills is a perfect
    // release: the blow is sure to be critical, and a bright white-gold flash and a second, tighter ring mark it, so
    // timing the release pays more than simply holding. Holding past the window gives the plain charged slash.
    // Numbers: HeroineMotionProfile.ChargePerfect*.
    public partial class PlayerController
    {
        float _chFullAt = -99f;
        public int ChargePerfects { get; private set; }
        public bool LastChargePerfect { get; private set; }
        internal float? ChargeFullAgoForTest;   // self-test: as if the charge had filled this many seconds ago

        // Rule: a perfect release, `sinceFull` seconds after the charge filled.
        public static bool ChargePerfectDue(float sinceFull, float window) => window > 0f && sinceFull >= 0f && sinceFull <= window;

        partial void ChargePerfect(ref bool crit)
        {
            var P = MP;
            float since = ChargeFullAgoForTest ?? (Time.time - _chFullAt);
            LastChargePerfect = P.ChargePerfectEnabled && ChargePerfectDue(since, P.ChargePerfectWindow);
            _chFullAt = -99f;
            if (!LastChargePerfect) return;
            crit = true;
            ChargePerfects++;
            try
            {
                Vector3 ground = transform.position;
                if (P.ChargePerfectRing > 0f) CombatFx.Ring(ground, P.ChargePerfectColor, P.ChargePerfectRing);
                var hf = HitFeedback.Instance;
                if (hf != null && P.ChargePerfectSparks > 0) hf.Burst(BladeTip(), P.ChargePerfectSparks, P.ChargePerfectColor);
                if (P.ChargePerfectLight > 0f) CombatFx.ImpactLight(BladeTip(), P.ChargePerfectColor, P.ChargePerfectLight);
            }
            catch (System.Exception e) { Debug.LogException(e); }   // a look must never stop the blow
        }
    }
}
