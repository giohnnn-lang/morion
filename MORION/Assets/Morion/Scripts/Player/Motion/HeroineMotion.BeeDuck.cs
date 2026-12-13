using UnityEngine;
using Morion.Data;
using Morion.Systems;

namespace Morion.Player
{
    // HMOTION_BEEDUCK: when she startles a bee off a flower right by her (Systems.FlowerBees.Startled), it zips past
    // and she ducks it: her head tilts and turns away from the bee and pulls back a little, and the shoulder on the
    // bee's side comes up, quickly, then she eases out of it. Not while she is on guard or down. Game time. Bones only.
    // Numbers: HeroineMotionProfile.BeeDuck*.
    public partial class HeroineMotion
    {
        float _beeDuckT = -1f, _lastBeeDuck = -99f;
        bool _beeDuckHooked;
        public int BeeDucks { get; private set; }
        public bool BeeDucking => _beeDuckT >= 0f;
        public float BeeDuckSide { get; private set; }            // +1 the bee was on her right, -1 on her left
        public float BeeDuckTiltNow { get; private set; }         // head roll (deg about Fwd, + tips the top to her left)
        public float BeeDuckTurnNow { get; private set; }         // head yaw (deg about up, + to her right)
        public float BeeDuckBackNow { get; private set; }         // head pulled back (deg)
        public float BeeDuckShoulderNow { get; private set; }     // the bee-side shoulder up (deg)

        // Rules. Does a startled bee here make her duck? `flat` and `height` are from her feet.
        public static bool BeeDuckDue(bool enabled, bool down, float flat, float radius, float height, float maxHeight,
                                      float guard, float maxGuard, float sinceLast, float cooldown)
            => enabled && !down && flat <= radius && height >= -0.3f && height <= maxHeight && guard <= maxGuard && sinceLast >= cooldown;

        // Which side the bee is on: +1 right, -1 left (straight ahead or behind counts as right).
        public static float BeeDuckSideOf(Vector3 toBee, Vector3 right)
        {
            toBee.y = 0f;
            return Vector3.Dot(toBee, right) >= 0f ? 1f : -1f;
        }

        // The duck's envelope over its progress k (0..1): in fast by 0.15, held to 0.35, eased out by 1; 0 at both ends.
        public static float BeeDuckEnvelope(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            if (k < 0.15f) return Mathf.SmoothStep(0f, 1f, k / 0.15f);
            if (k < 0.35f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 0.35f) / 0.65f);
        }

        void OnBeeStartled(Vector3 at, bool test)
        {
            if (this == null) { FlowerBees.Startled -= OnBeeStartled; return; }
            if (test || _root == null) return;   // the bee self-tests' own bees fly around a stand-in, not her
            TryBeeDuck(at);
        }

        bool TryBeeDuck(Vector3 at)
        {
            var P = Profile;
            if (P == null || _root == null) return false;
            Vector3 d = at - _root.position;
            float height = d.y; d.y = 0f;
            bool down = _body != null && _body.IsDead;
            if (BeeDuckBusy || !BeeDuckDue(P.BeeDuckEnabled, down, d.magnitude, P.BeeDuckRadius, height, P.BeeDuckMaxHeight,
                                         GuardWeight, P.BeeDuckMaxGuard, Time.time - _lastBeeDuck, P.BeeDuckCooldown)) return false;
            BeeDuckSide = BeeDuckSideOf(d, Right);
            _beeDuckT = 0f;
            _lastBeeDuck = Time.time;
            BeeDucks++;
            return true;
        }

        bool BeeDuckBusy => _beeDuckT >= 0f;

        partial void StepBeeDuck(float dt)
        {
            if (!_beeDuckHooked) { FlowerBees.Startled += OnBeeStartled; _beeDuckHooked = true; }
            if (_beeDuckT < 0f) { BeeDuckZero(); return; }
            var P = Profile;
            float len = Mathf.Max(0.1f, P.BeeDuckSeconds);
            _beeDuckT += dt;
            float k = _beeDuckT / len;
            if (!P.BeeDuckEnabled || k >= 1f) { _beeDuckT = -1f; BeeDuckZero(); return; }
            float e = BeeDuckEnvelope(k), s = BeeDuckSide;
            BeeDuckTiltNow = P.BeeDuckTiltDeg * s * e;     // bee on the right: the top of her head goes left
            BeeDuckTurnNow = -P.BeeDuckTurnDeg * s * e;    // and her face turns left, away from it
            BeeDuckBackNow = P.BeeDuckBackDeg * e;
            BeeDuckShoulderNow = P.BeeDuckShoulderDeg * e;
            Vector3 right = Right, up = Vector3.up, fwd = Fwd;
            var clav = s > 0f ? _rClav : _lClav;
            if (clav != null) clav.rotation = Quaternion.AngleAxis(BeeDuckShoulderNow, Vector3.Cross(s > 0f ? right : -right, up)) * clav.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(-BeeDuckBackNow, right) * _head.rotation;   // about Right, - tips it back
                _head.rotation = Quaternion.AngleAxis(BeeDuckTiltNow, fwd) * _head.rotation;
                _head.rotation = Quaternion.AngleAxis(BeeDuckTurnNow, up) * _head.rotation;
            }
        }

        void BeeDuckZero() { BeeDuckTiltNow = 0f; BeeDuckTurnNow = 0f; BeeDuckBackNow = 0f; BeeDuckShoulderNow = 0f; }

        internal bool BeeDuckForTest(Vector3 at) => TryBeeDuck(at);
        internal Vector3 BeeDuckRightForTest => _root != null ? Right : Vector3.right;
        internal Vector3 BeeDuckFeetForTest => _root != null ? _root.position : transform.position;
        internal void BeeDuckClearForTest() { _beeDuckT = -1f; _lastBeeDuck = -99f; BeeDuckZero(); }
    }
}
