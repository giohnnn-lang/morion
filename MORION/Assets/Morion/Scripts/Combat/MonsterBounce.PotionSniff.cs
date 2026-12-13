using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_POTIONSNIFF: when she drinks a potion, the sweet smell drifts out and creatures close by catch it a
    // moment later (the farther, the later): they lift their noses, take a few quick sniffs that swell their bodies a
    // little, and tilt their heads toward the side the smell came from, then settle. Pure look; position and facing
    // are the AI's. Numbers: CreatureMotionProfile.PotionSniff*.
    public partial class MonsterBounce
    {
        float _psT = -1f, _psWait, _psSide;
        public int PotionSniffs { get; private set; }
        public bool PotionSniffNow => _psT >= 0f;
        public bool PotionSniffWaitingNow => _psT >= 0f && _psWait > 0f;
        public float PotionSniffPitchNow { get; private set; }   // + nose up (deg)
        public float PotionSniffPulseNow { get; private set; }   // 0..1, one bump per sniff
        public float PotionSniffTiltNow { get; private set; }    // roll toward the smell (deg)

        // Rules over the reaction's progress k (0..1): the nose lift (up by 0.15, held, down from 0.8) and the sniffs
        // (bumps inside 0.15..0.8 under a soft 0..1..0 envelope); both 0 at both ends.
        public static float PotionSniffLift(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            if (k < 0.15f) return Mathf.SmoothStep(0f, 1f, k / 0.15f);
            if (k < 0.8f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.8f) / 0.2f);
        }
        public static float PotionSniffPulse(float k, float sniffs)
        {
            if (k <= 0.15f || k >= 0.8f) return 0f;
            float u = (k - 0.15f) / 0.65f;
            return Mathf.Sin(Mathf.PI * u) * Mathf.Abs(Mathf.Sin(Mathf.PI * Mathf.Max(0f, sniffs) * u));
        }
        // How long the smell takes to reach a creature `dist` metres away.
        public static float PotionSniffDelay(float dist, float speed, float maxWait)
            => Mathf.Min(Mathf.Max(0f, maxWait), Mathf.Max(0f, dist) / Mathf.Max(0.1f, speed));

        // Caught the smell of a potion drunk at `at`; false when out of reach, dead, off, or already sniffing.
        internal bool PotionSniff(Vector3 at)
        {
            var P = Profile;
            if (P == null || !P.PotionSniffEnabled || (_body != null && _body.IsDead) || _psT >= 0f) return false;
            var d = at - transform.position; d.y = 0f;
            float dist = d.magnitude;
            if (dist > Mathf.Max(0f, P.PotionSniffRadius)) return false;
            _psWait = PotionSniffDelay(dist, P.PotionSniffScentSpeed, P.PotionSniffMaxWait);
            Vector3 right = Vector3.Cross(Vector3.up, HeadingDir());
            float side = dist > 1e-3f ? Vector3.Dot(right, d / dist) : 0f;
            _psSide = Mathf.Abs(side) < 0.15f ? 0f : -Mathf.Sign(side);   // roll toward that side (+z rolls left)
            _psT = 0f;
            PotionSniffs++;
            return true;
        }

        partial void StepPotionSniff(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_psT < 0f) { PotionSniffPitchNow = 0f; PotionSniffPulseNow = 0f; PotionSniffTiltNow = 0f; return; }
            var P = Profile;
            if (P == null || !P.PotionSniffEnabled) { PotionSniffClearForTest(); return; }
            if (_psWait > 0f) { _psWait -= dt; PotionSniffPitchNow = 0f; PotionSniffPulseNow = 0f; PotionSniffTiltNow = 0f; return; }
            float len = Mathf.Max(0.1f, P.PotionSniffSeconds);
            _psT += dt;
            float k = _psT / len;
            if (k >= 1f) { PotionSniffClearForTest(); return; }
            float lift = PotionSniffLift(k);
            float pulse = PotionSniffPulse(k, P.PotionSniffSniffs);
            PotionSniffPulseNow = pulse;
            PotionSniffPitchNow = P.PotionSniffLiftDeg * lift - P.PotionSniffDipDeg * pulse;
            PotionSniffTiltNow = P.PotionSniffTiltDeg * lift * _psSide;
            euler.x -= PotionSniffPitchNow;   // a positive pitch tips the face forward, so nose up is negative
            euler.z += PotionSniffTiltNow;
            float sw = Mathf.Max(0f, P.PotionSniffSwell) * pulse;   // breathing in: a touch wider, a touch lower
            scale.x *= 1f + sw; scale.z *= 1f + sw;
            scale.y *= 1f / (1f + sw);
        }

        // Something startled it (Combatant.SniffCatch): the sniffing stops at once.
        internal void PotionSniffStop() => PotionSniffClearForTest();
        internal Vector3 PotionSniffHeadingForTest => HeadingDir();
        internal void PotionSniffClearForTest() { _psT = -1f; _psWait = 0f; PotionSniffPitchNow = 0f; PotionSniffPulseNow = 0f; PotionSniffTiltNow = 0f; }
    }
}
