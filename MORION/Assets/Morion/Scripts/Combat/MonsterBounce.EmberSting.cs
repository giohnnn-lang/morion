using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_EMBERSTING: struck by her iron longsword while it holds heat (PlayerController.IronTemper), a creature
    // yelps: it pops up off its feet, scrunches down and shakes side to side to get the sting off, harder the hotter
    // the blade. Pure look; its real position and facing are the AI's. Numbers: CreatureMotionProfile.EmberSting*.
    public partial class MonsterBounce
    {
        float _esT = -1f, _esMul = 1f;
        public int EmberStings { get; private set; }
        public bool EmberStinging => _esT >= 0f;
        public float EmberStingLiftNow { get; private set; }
        public float EmberStingRollNow { get; private set; }

        // Rules: the sting's size at heat share h (0..1), and over its progress k (0..1) the pop-up share (a quick
        // early bump) and the shake share (side to side, dying away), all 0 at both ends.
        public static float EmberStingSize(float heat, float lowShare) => Mathf.Lerp(Mathf.Clamp01(lowShare), 1f, Mathf.Clamp01(heat));
        public static float EmberStingPop(float k) => k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 2.5f)) * (k < 0.4f ? 1f : 0f);
        public static float EmberStingShake(float k, float shakes)
            => k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * 2f * Mathf.Max(0.5f, shakes) * k) * (1f - k);

        internal void EmberSting(float heat)
        {
            var P = Profile;
            if (P == null || !P.EmberStingEnabled || heat <= 0f || (_body != null && _body.IsDead)) return;
            _esT = 0f;
            _esMul = EmberStingSize(heat, P.EmberStingLowShare);
            EmberStings++;
        }

        partial void StepEmberSting(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_esT < 0f) { EmberStingLiftNow = 0f; EmberStingRollNow = 0f; return; }
            var P = Profile;
            float len = P != null ? Mathf.Max(0.05f, P.EmberStingSeconds) : 0.45f;
            _esT += dt;
            float k = _esT / len;
            if (P == null || k >= 1f) { _esT = -1f; EmberStingLiftNow = 0f; EmberStingRollNow = 0f; return; }
            EmberStingLiftNow = P.EmberStingHop * _esMul * EmberStingPop(k);
            float shake = EmberStingShake(k, P.EmberStingShakes);
            EmberStingRollNow = P.EmberStingShakeDeg * _esMul * shake;
            pos.y += EmberStingLiftNow;
            euler.z += EmberStingRollNow;
            float sq = P.EmberStingScrunch * _esMul * Mathf.Abs(shake);
            scale.y *= 1f - sq;
            float side = 1f / Mathf.Sqrt(Mathf.Max(0.1f, 1f - sq));   // keep its volume: wider as it scrunches
            scale.x *= side; scale.z *= side;
        }

        internal void EmberStingClearForTest() { _esT = -1f; }
    }
}
