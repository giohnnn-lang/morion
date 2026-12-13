using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_BACKJOLT: struck from behind (Combatant.Backstab), a creature gives a start: it jumps straight up,
    // stretches tall at the top of the jump and twists to glance back over its shoulder, the twist wobbling and
    // settling as it lands. A sneak attack on one that had not noticed anyone startles it more (BackJoltUnawareMul).
    // Pure look; its real facing is the AI's. Numbers: CreatureMotionProfile.BackJolt*.
    public partial class MonsterBounce
    {
        float _bjT = -1f, _bjMul = 1f;
        public int BackJolts { get; private set; }
        public bool BackJolting => _bjT >= 0f;
        public float BackJoltLiftNow { get; private set; }
        public float BackJoltYawNow { get; private set; }

        // Rules over the jolt's progress k (0..1): the jump's height share (an arc), and the glance's twist share
        // (a wobble that dies away), both 0 at the start and the end.
        public static float BackJoltArc(float k) => k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * k);
        public static float BackJoltTwist(float k, float wobbles)
            => k <= 0f || k >= 1f ? 0f : Mathf.Sin(Mathf.PI * 2f * Mathf.Max(0.5f, wobbles) * k) * (1f - k) * Mathf.Sin(Mathf.PI * Mathf.Min(1f, k * 4f) * 0.5f);

        internal void BackJolt(bool unaware)
        {
            var P = Profile;
            if (P == null || !P.BackJoltEnabled || (_body != null && _body.IsDead)) return;
            _bjT = 0f;
            _bjMul = unaware ? Mathf.Max(1f, P.BackJoltUnawareMul) : 1f;
            BackJolts++;
        }

        partial void StepBackJolt(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_bjT < 0f) { BackJoltLiftNow = 0f; BackJoltYawNow = 0f; return; }
            var P = Profile;
            float len = P != null ? Mathf.Max(0.05f, P.BackJoltSeconds) : 0.5f;
            _bjT += dt;
            float k = _bjT / len;
            if (P == null || k >= 1f) { _bjT = -1f; BackJoltLiftNow = 0f; BackJoltYawNow = 0f; return; }
            float arc = BackJoltArc(k) * _bjMul;
            BackJoltLiftNow = P.BackJoltHop * arc;
            BackJoltYawNow = P.BackJoltGlanceDeg * _bjMul * BackJoltTwist(k, P.BackJoltWobbles);
            pos.y += BackJoltLiftNow;
            euler.y += BackJoltYawNow;
            float st = P.BackJoltStretch * arc;
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(1f + st);   // keep its volume: thinner as it stretches
            scale.x *= side; scale.z *= side;
        }

        internal void BackJoltClearForTest() { _bjT = -1f; }
    }
}
