using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // HMOTION_ROARBRACE: when the boss roars into its second wind near her (MonsterAI.Roared), she braces against
    // it as if pushed by the sound: her chest leans back away from the boss, her head tucks and turns a little
    // aside, both shoulders hunch, and a small shiver runs through her chest while the roar lasts; then she eases
    // out. Farther roars and a heroine who is down do nothing. Game time. Bones only. Numbers: HeroineMotionProfile.RoarBrace*.
    public partial class HeroineMotion
    {
        float _roarBraceT = -1f, _roarBraceHold, _lastRoarBrace = -99f;
        Vector3 _roarBraceFrom;
        bool _roarBraceHooked;
        public int RoarBraces { get; private set; }
        public bool RoarBracing => _roarBraceT >= 0f;
        public float RoarBraceSide { get; private set; }          // +1 the boss was on her right, -1 on her left
        public float RoarBraceLeanNow { get; private set; }       // chest lean away from the boss (deg)
        public float RoarBraceTuckNow { get; private set; }       // head tucked down (deg)
        public float RoarBraceTurnNow { get; private set; }       // head yaw (deg about up, + to her right)
        public float RoarBraceShoulderNow { get; private set; }   // both shoulders up (deg)
        public float RoarBraceShiverNow { get; private set; }     // chest shiver roll (deg)

        // Rules. Does a roar here make her brace? `dist` is flat from her feet.
        public static bool RoarBraceDue(bool enabled, bool down, float dist, float radius, float sinceLast, float cooldown)
            => enabled && !down && dist <= radius && sinceLast >= cooldown;

        // The brace's strength at time t (s): in over `inSec`, held until `hold`, eased out over `outSec`; 0 outside.
        public static float RoarBraceEnvelope(float t, float inSec, float hold, float outSec)
        {
            if (t <= 0f) return 0f;
            float i = Mathf.Max(0.01f, inSec), h = Mathf.Max(i, hold), o = Mathf.Max(0.01f, outSec);
            if (t < i) return Mathf.SmoothStep(0f, 1f, t / i);
            if (t < h) return 1f;
            if (t >= h + o) return 0f;
            return Mathf.SmoothStep(1f, 0f, (t - h) / o);
        }

        // Shiver only while the roar itself lasts, fading with it.
        public static float RoarBraceShiver(float t, float hold, float deg, float hz)
        {
            if (t <= 0f || t >= hold || hold <= 0f) return 0f;
            return Mathf.Sin(t * Mathf.Max(0.1f, hz) * Mathf.PI * 2f) * deg * (1f - t / hold);
        }

        void OnRoared(Vector3 at, float seconds, bool test)
        {
            if (this == null) { MonsterAI.Roared -= OnRoared; return; }
            if (test || _root == null) return;
            TryRoarBrace(at, seconds);
        }

        bool TryRoarBrace(Vector3 at, float seconds)
        {
            var P = Profile;
            if (P == null || _root == null) return false;
            Vector3 d = at - _root.position; d.y = 0f;
            bool down = _body != null && _body.IsDead;
            if (!RoarBraceDue(P.RoarBraceEnabled, down, d.magnitude, P.RoarBraceRadius, Time.time - _lastRoarBrace, P.RoarBraceCooldown)) return false;
            _roarBraceFrom = at;
            _roarBraceHold = Mathf.Max(0.1f, seconds);
            RoarBraceSide = BeeDuckSideOf(d, Right);
            _roarBraceT = 0f;
            _lastRoarBrace = Time.time;
            RoarBraces++;
            return true;
        }

        partial void StepRoarBrace(float dt)
        {
            if (!_roarBraceHooked) { MonsterAI.Roared += OnRoared; _roarBraceHooked = true; }
            if (_roarBraceT < 0f) { RoarBraceZero(); return; }
            var P = Profile;
            _roarBraceT += dt;
            bool down = _body != null && _body.IsDead;
            if (!P.RoarBraceEnabled || down || _roarBraceT >= _roarBraceHold + Mathf.Max(0.01f, P.RoarBraceOut)) { _roarBraceT = -1f; RoarBraceZero(); return; }
            float e = RoarBraceEnvelope(_roarBraceT, P.RoarBraceIn, _roarBraceHold, P.RoarBraceOut);
            float s = RoarBraceSide;
            RoarBraceLeanNow = P.RoarBraceLeanDeg * e;
            RoarBraceTuckNow = P.RoarBraceTuckDeg * e;
            RoarBraceTurnNow = -P.RoarBraceTurnDeg * s * e;   // boss on her right: she turns her face left, away
            RoarBraceShoulderNow = P.RoarBraceShoulderDeg * e;
            RoarBraceShiverNow = RoarBraceShiver(_roarBraceT, _roarBraceHold, P.RoarBraceShiverDeg, P.RoarBraceShiverHz) * e;

            Vector3 up = Vector3.up, right = Right, fwd = Fwd;
            Vector3 toBoss = _roarBraceFrom - (_root != null ? _root.position : transform.position); toBoss.y = 0f;
            if (toBoss.sqrMagnitude < 1e-4f) toBoss = fwd;
            toBoss.Normalize();
            Vector3 away = Vector3.Cross(toBoss, up);   // + about this tips her top away from the boss
            var chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null)
            {
                chest.rotation = Quaternion.AngleAxis(RoarBraceLeanNow, away) * chest.rotation;
                chest.rotation = Quaternion.AngleAxis(RoarBraceShiverNow, fwd) * chest.rotation;
            }
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(RoarBraceShoulderNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(RoarBraceShoulderNow, Vector3.Cross(right, up)) * _rClav.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(RoarBraceTuckNow, right) * _head.rotation;   // chin down
                _head.rotation = Quaternion.AngleAxis(RoarBraceTurnNow, up) * _head.rotation;
            }
        }

        void RoarBraceZero()
        {
            RoarBraceLeanNow = 0f; RoarBraceTuckNow = 0f; RoarBraceTurnNow = 0f; RoarBraceShoulderNow = 0f; RoarBraceShiverNow = 0f;
        }

        internal bool RoarBraceForTest(Vector3 at, float seconds) => TryRoarBrace(at, seconds);
        internal void RoarBraceClearForTest() { _roarBraceT = -1f; _lastRoarBrace = -99f; RoarBraceZero(); }
        internal Vector3 RoarBraceFeetForTest => _root != null ? _root.position : transform.position;
        internal Vector3 RoarBraceRightForTest => _root != null ? Right : Vector3.right;
    }
}
