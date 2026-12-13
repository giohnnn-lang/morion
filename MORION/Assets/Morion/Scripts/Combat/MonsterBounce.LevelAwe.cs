using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_LEVELAWE: when she levels up and the column of light rises round her (LevelUpFx), creatures close by are
    // dazzled: they rear back with their faces up and stretch a little tall, hold it, then come down and shake their
    // heads clear. Pure look; position and facing are the AI's. Numbers: CreatureMotionProfile.LevelAwe*.
    public partial class MonsterBounce
    {
        float _laT = -1f;
        public int LevelAwes { get; private set; }
        public bool LevelAweNow => _laT >= 0f;
        public float LevelAwePitchNow { get; private set; }   // + face up (deg)
        public float LevelAweRollNow { get; private set; }

        // Rules over the reaction's progress k (0..1): the rear (up fast, held, down by 0.75) and the head shake after
        // it (a few swings inside a 0..1..0 envelope from 0.7 to the end); both 0 at both ends.
        public static float LevelAweRear(float k)
        {
            if (k <= 0f || k >= 0.75f) return 0f;
            if (k < 0.2f) return Mathf.SmoothStep(0f, 1f, k / 0.2f);
            if (k < 0.5f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.5f) / 0.25f);
        }
        public static float LevelAweShake(float k, float shakes)
        {
            if (k <= 0.7f || k >= 1f) return 0f;
            float u = (k - 0.7f) / 0.3f;
            return Mathf.Sin(Mathf.PI * u) * Mathf.Sin(2f * Mathf.PI * Mathf.Max(0f, shakes) * u);
        }

        // Dazzled by a level-up at `at`; false when out of reach, dead or off.
        internal bool LevelAwe(Vector3 at)
        {
            var P = Profile;
            if (P == null || !P.LevelAweEnabled || (_body != null && _body.IsDead)) return false;
            var d = at - transform.position; d.y = 0f;
            if (d.magnitude > Mathf.Max(0f, P.LevelAweRadius)) return false;
            _laT = 0f;
            LevelAwes++;
            return true;
        }

        partial void StepLevelAwe(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_laT < 0f) { LevelAwePitchNow = 0f; LevelAweRollNow = 0f; return; }
            var P = Profile;
            float len = P != null ? Mathf.Max(0.1f, P.LevelAweSeconds) : 1f;
            _laT += dt;
            float k = _laT / len;
            if (P == null || !P.LevelAweEnabled || k >= 1f) { _laT = -1f; LevelAwePitchNow = 0f; LevelAweRollNow = 0f; return; }
            float rear = LevelAweRear(k);
            LevelAwePitchNow = P.LevelAweRearDeg * rear;
            LevelAweRollNow = P.LevelAweShakeDeg * LevelAweShake(k, P.LevelAweShakes);
            euler.x -= LevelAwePitchNow;   // a positive pitch tips the face forward, so face up is negative
            euler.z += LevelAweRollNow;
            float st = Mathf.Max(0f, P.LevelAweStretch) * rear;
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(1f + st);   // keep its volume
            scale.x *= side; scale.z *= side;
        }

        internal void LevelAweClearForTest() { _laT = -1f; LevelAwePitchNow = 0f; LevelAweRollNow = 0f; }
    }
}
