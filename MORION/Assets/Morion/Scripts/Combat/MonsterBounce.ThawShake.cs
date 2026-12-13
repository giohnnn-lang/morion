using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_THAWSHAKE: when the ice melts off a frozen creature (Combat/Frozen thawing out on its own, not shattered)
    // it gives itself a hard shake, like a wet animal shaking dry: a fast side-to-side twist with a squish, strongest
    // in the middle, flinging ice chips in two little bursts. It stands where it is meanwhile (MonsterAI.StepFrozen)
    // and then takes up the chase. The boss shakes smaller. Numbers: CreatureMotionProfile.ThawShake.
    public partial class MonsterBounce
    {
        float _thT = -1f;
        public int ThawShakes { get; private set; }
        public static int ThawShakesAll { get; private set; }
        public float ThawYawNow { get; private set; }
        public int ThawChipsShown { get; private set; }
        public bool ThawShaking => _thT >= 0f;
        internal bool ThawHolds => ThawShaking && Profile != null && Profile.ThawShakeHold;

        // Chips to fling as the shake goes from u0 to u1: half of `total` when it passes at1, the rest at at2.
        public static int ThawChipsBetween(float u0, float u1, int total, float at1, float at2)
        {
            if (total <= 0 || u1 <= u0) return 0;
            int first = total / 2, n = 0;
            if (u0 < at1 && u1 >= at1) n += first;
            if (u0 < at2 && u1 >= at2) n += total - first;
            return n;
        }

        public static float ThawShare(bool heavy, float bossShare) => heavy ? Mathf.Clamp01(bossShare) : 1f;

        // Combat/Frozen calls this as its ice finishes melting.
        internal void StartThawShake()
        {
            var P = Profile;
            if (P == null || Visual == null || !P.ThawShakeEnabled || P.ThawShakeSeconds <= 0f || (_body != null && _body.IsDead)) return;
            _thT = 0f; ThawChipsShown = 0;
            ThawShakes++; ThawShakesAll++;
        }

        internal void StopThawShakeForTest() { _thT = -1f; ThawYawNow = 0f; }

        partial void StepThawShake(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            ThawYawNow = 0f;
            if (_thT < 0f) return;
            var P = Profile;
            float secs = Mathf.Max(0.1f, P.ThawShakeSeconds);
            float u0 = _thT / secs;
            _thT += dt;
            float u = _thT / secs;
            int chips = ThawChipsBetween(u0, u, Mathf.Max(0, P.ThawChips), P.ThawChipAt1, P.ThawChipAt2);
            if (chips > 0)
            {
                var hf = HitFeedback.Instance;
                if (hf != null) hf.Burst(transform.position + Vector3.up * 0.45f, chips, P.ThawChipColor);
                ThawChipsShown += chips;
            }
            if (u >= 1f) { _thT = -1f; return; }
            float share = ThawShare(_ai != null && _ai.Heavy, P.ThawShakeBossShare);
            float c = ShakeOffCurve(u, P.ThawShakeHz, secs);
            ThawYawNow = c * P.ThawShakeYawDeg * share;
            euler.y += ThawYawNow;
            float sq = Mathf.Abs(c) * P.ThawShakeSquish * share;
            scale = Vector3.Scale(scale, new Vector3(1f + sq, 1f - sq, 1f + sq));
        }
    }
}
