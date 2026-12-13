using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_BLOOMLULL: her heal leaves a patch of blessed ground (SkillCaster.HealBloom). A creature standing on it is
    // lulled while the patch lasts: its head droops and it sways slowly from side to side, as if drowsy in the warm
    // light; stepping off, or the patch fading, eases it back. Pure look; position and facing are the AI's.
    // Numbers: CreatureMotionProfile.BloomLull*.
    public partial class MonsterBounce
    {
        Vector3 _blAt;
        float _blRadius, _blLeft, _blAmp, _blPhase;
        public int BloomLulls { get; private set; }
        public float BloomLullAmpNow => _blAmp;
        public float BloomLullRollNow { get; private set; }
        public float BloomLullDroopNow { get; private set; }

        // Rules: is a spot `dist` (m, flat) from the patch's centre on it (with a small margin for the creature's body);
        // and one easing step of the lull toward `target` (0 or 1) over `ease` seconds.
        public static bool BloomLullOn(float dist, float radius, float margin) => radius > 0f && dist <= radius + Mathf.Max(0f, margin);
        public static float BloomLullStep(float amp, float target, float dt, float ease)
            => Mathf.MoveTowards(Mathf.Clamp01(amp), Mathf.Clamp01(target), Mathf.Max(0f, dt) / Mathf.Max(0.05f, ease));

        // A new patch at `at` of `radius` m that lasts `seconds`; false when dead or off.
        internal bool BloomLull(Vector3 at, float radius, float seconds)
        {
            var P = Profile;
            if (P == null || !P.BloomLullEnabled || (_body != null && _body.IsDead)) return false;
            _blAt = at; _blRadius = Mathf.Max(0f, radius); _blLeft = Mathf.Max(0f, seconds);
            BloomLulls++;
            return true;
        }

        partial void StepBloomLull(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            if (_blLeft <= 0f && _blAmp <= 0f) { BloomLullRollNow = 0f; BloomLullDroopNow = 0f; return; }
            _blLeft = Mathf.Max(0f, _blLeft - dt);
            bool on = false;
            if (P != null && P.BloomLullEnabled && _blLeft > 0f && (_body == null || !_body.IsDead))
            {
                var d = transform.position - _blAt; d.y = 0f;
                on = BloomLullOn(d.magnitude, _blRadius, P.BloomLullMargin);
            }
            _blAmp = BloomLullStep(_blAmp, on ? 1f : 0f, dt, P != null ? P.BloomLullEase : 0.5f);
            if (_blAmp <= 0f || P == null) { _blAmp = 0f; BloomLullRollNow = 0f; BloomLullDroopNow = 0f; return; }
            _blPhase += dt * Mathf.Max(0f, P.BloomLullSwayHz) * 2f * Mathf.PI;
            if (_blPhase > 2f * Mathf.PI) _blPhase -= 2f * Mathf.PI;
            float a = Mathf.SmoothStep(0f, 1f, _blAmp);
            BloomLullRollNow = P.BloomLullSwayDeg * a * Mathf.Sin(_blPhase);
            BloomLullDroopNow = P.BloomLullDroopDeg * a;
            euler.z += BloomLullRollNow;
            euler.x += BloomLullDroopNow;   // positive tips the face forward and down
        }

        internal void BloomLullClearForTest() { _blLeft = 0f; _blAmp = 0f; _blPhase = 0f; BloomLullRollNow = 0f; BloomLullDroopNow = 0f; }
    }
}
