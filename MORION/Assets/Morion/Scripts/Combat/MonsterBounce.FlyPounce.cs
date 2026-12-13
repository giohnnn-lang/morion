using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_FLYPOUNCE: a creature following a butterfly with its eyes (MonsterAI.WatchFly) can't resist when the
    // butterfly drifts right over its head: it springs up at it, stretching tall with a little snap of its face at the
    // top, and lands; then it waits a while before trying again. Position and facing are the AI's; pure look.
    // Numbers: CreatureMotionProfile.FlyPounce*.
    public partial class MonsterBounce
    {
        float _fpT = -1f, _fpNext;
        public int FlyPounces { get; private set; }
        public bool FlyPouncing => _fpT >= 0f;
        public float FlyPounceLiftNow { get; private set; }   // m
        public float FlyPounceSnapNow { get; private set; }   // + face forward (deg)
        [System.NonSerialized] public Vector3? FlyPounceSpotForTest;   // self-tests: pretend it watches a butterfly here

        // Rules: does it spring now? (on, watching one, the butterfly close along the ground and above its eyes,
        // standing about, alive, past the wait); the hop's share over its progress k (0 at both ends, 1 halfway); the
        // snap's share (a bump around the top, 0..1..0 over 0.35..0.65).
        public static bool FlyPounceDue(bool enabled, bool watching, float flat, float range, float above, float energy, float maxEnergy, bool dead, float now, float next)
            => enabled && watching && !dead && flat <= range && above > 0f && energy <= maxEnergy && now >= next;
        public static float FlyPounceHop(float k) => k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * k);
        public static float FlyPounceSnap(float k) => k <= 0.35f || k >= 0.65f ? 0f : Mathf.Sin(Mathf.PI * (k - 0.35f) / 0.3f);

        partial void StepFlyPounce(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (P == null) return;
            bool dead = _body != null && _body.IsDead;
            if (_fpT < 0f)
            {
                FlyPounceLiftNow = 0f; FlyPounceSnapNow = 0f;
                Vector3 at;
                if (FlyPounceSpotForTest.HasValue) at = FlyPounceSpotForTest.Value;
                else if (_ai == null || !_ai.WatchedFlySpot(out at)) return;
                Vector3 d = at - transform.position;
                float above = d.y - P.FlyPounceEyeHeight;
                d.y = 0f;
                if (!FlyPounceDue(P.FlyPounceEnabled, true, d.magnitude, P.FlyPounceRange, above, _energy, P.FlyPounceMaxEnergy, dead, Time.time, _fpNext)) return;
                _fpT = 0f;
                FlyPounces++;
                var fly = !FlyPounceSpotForTest.HasValue && _ai != null ? _ai.WatchedFly : null;   // FX_BUTTERFLYDART: it darts off
                if (fly != null && Morion.Systems.Butterflies.Instance != null) Morion.Systems.Butterflies.Instance.Dart(fly, transform.position);
                _fpNext = Time.time + Mathf.Max(0f, P.FlyPounceCooldown);
            }
            _fpT += dt;
            float k = _fpT / Mathf.Max(0.05f, P.FlyPounceSeconds);
            if (k >= 1f || dead || !P.FlyPounceEnabled) { _fpT = -1f; FlyPounceLiftNow = 0f; FlyPounceSnapNow = 0f; return; }
            float h = FlyPounceHop(k);
            FlyPounceLiftNow = Mathf.Max(0f, P.FlyPounceHeight) * h;
            FlyPounceSnapNow = P.FlyPounceSnapDeg * FlyPounceSnap(k);
            pos.y += FlyPounceLiftNow;
            euler.x += FlyPounceSnapNow;   // a positive pitch tips the face forward: the snap at the butterfly
            float st = Mathf.Max(0f, P.FlyPounceStretch) * h;
            scale.y *= 1f + st;
            float w = 1f / Mathf.Sqrt(1f + st);   // keep its volume
            scale.x *= w; scale.z *= w;
        }

        internal void FlyPounceClearForTest() { _fpT = -1f; _fpNext = 0f; FlyPounceLiftNow = 0f; FlyPounceSnapNow = 0f; FlyPounceSpotForTest = null; }
    }
}
