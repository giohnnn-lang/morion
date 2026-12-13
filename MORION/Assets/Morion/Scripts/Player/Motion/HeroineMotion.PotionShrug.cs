using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_POTIONSHRUG: when she reaches for a potion she cannot drink (PlayerController.PotionRefused), she shows
    // it: with none left she shakes her head, lets it droop a little and shrugs her shoulders, a small "oh no"; when
    // she is already full it is a lighter shake and shrug with no droop, a "no need". Game time. Bones only, no blend
    // shapes. Numbers: HeroineMotionProfile.PotionShrug*.
    public partial class HeroineMotion
    {
        float _shrugT = -1f;
        bool _shrugHooked, _shrugEmpty;
        public int PotionShrugs { get; private set; }
        public bool PotionShrugging => _shrugT >= 0f;
        public float PotionShrugYawNow { get; private set; }       // head turn (deg, both ways)
        public float PotionShrugShoulderNow { get; private set; }  // shoulders up (deg)
        public float PotionShrugDroopNow { get; private set; }     // head down (deg)

        // Rules over the shrug's progress k (0..1): the head shake (`shakes` swings in a 0..1..0 envelope) and the
        // shoulder lift (up by 0.25, held, down by 0.9); both 0 at both ends.
        public static float PotionShrugShake(float k, float shakes)
        {
            if (k <= 0f || k >= 1f) return 0f;
            return Mathf.Sin(Mathf.PI * k) * Mathf.Sin(2f * Mathf.PI * Mathf.Max(0f, shakes) * k);
        }
        public static float PotionShrugLift(float k)
        {
            if (k <= 0f || k >= 0.9f) return 0f;
            if (k < 0.25f) return Mathf.SmoothStep(0f, 1f, k / 0.25f);
            if (k < 0.6f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.6f) / 0.3f);
        }

        void OnPotionRefused(PlayerController who, bool red, bool empty)
        {
            if (this == null) { PlayerController.PotionRefused -= OnPotionRefused; return; }
            if (who == null || who != _ctl) return;
            var P = Profile;
            if (P == null || !P.PotionShrugEnabled || (_body != null && _body.IsDead)) return;
            _shrugEmpty = empty;
            _shrugT = 0f;
            PotionShrugs++;
        }

        partial void StepPotionShrug(float dt)
        {
            if (!_shrugHooked) { PlayerController.PotionRefused += OnPotionRefused; _shrugHooked = true; }
            if (_shrugT < 0f) { PotionShrugYawNow = 0f; PotionShrugShoulderNow = 0f; PotionShrugDroopNow = 0f; return; }
            var P = Profile;
            float len = Mathf.Max(0.1f, P.PotionShrugSeconds);
            _shrugT += dt;
            float k = _shrugT / len;
            if (!P.PotionShrugEnabled || k >= 1f) { PotionShrugClearForTest(); return; }
            float share = _shrugEmpty ? 1f : Mathf.Clamp01(P.PotionShrugFullShare);
            float lift = PotionShrugLift(k);
            PotionShrugYawNow = P.PotionShrugShakeDeg * share * PotionShrugShake(k, P.PotionShrugShakes);
            PotionShrugShoulderNow = P.PotionShrugShoulderDeg * share * lift;
            PotionShrugDroopNow = _shrugEmpty ? P.PotionShrugDroopDeg * lift : 0f;
            Vector3 right = Right, up = Vector3.up;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(PotionShrugShoulderNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(PotionShrugShoulderNow, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(PotionShrugDroopNow, right) * _head.rotation;   // about Right, + tips forward
                _head.rotation = Quaternion.AngleAxis(PotionShrugYawNow, up) * _head.rotation;
            }
        }

        internal void PotionShrugForTest(PlayerController who, bool empty) => OnPotionRefused(who, true, empty);
        internal void PotionShrugClearForTest() { _shrugT = -1f; PotionShrugYawNow = 0f; PotionShrugShoulderNow = 0f; PotionShrugDroopNow = 0f; }
    }
}
