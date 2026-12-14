using UnityEngine;

namespace Morion.Player
{
    // HMOTION_COLDSHIVER: standing about on a cold night (the chill that makes her breath mist, raised further by rain)
    // she now and then shivers: shoulders pulled up, head tucked, a quick tremble through her chest, and she ends the
    // bout with a little 'brr' shake of the head. Bouts come oftener the colder it is, at uneven gaps. Never while she is
    // on guard, tapping her toe, stretching or down; moving or raising her guard ends a bout. Presentation only.
    // Numbers: HeroineMotionProfile.ColdShiver*.
    public partial class HeroineMotion
    {
        float _csT = -1f, _csNextAt = -1f, _csCold;
        int _csN;
        [System.NonSerialized] internal bool ColdShiverForceForTest;   // self-tests: let a started bout run whatever bars it

        public int ColdShivers { get; private set; }
        public bool ColdShivering => _csT >= 0f;
        public float ColdShiverTrembleNow { get; private set; }   // chest roll (deg)
        public float ColdShiverShoulderNow { get; private set; } // shoulders up (deg)
        public float ColdShiverShakeNow { get; private set; }    // head 'brr' turn (deg)

        // ---- pure rules ----
        // How cold it feels (0..1): the night chill `fog`, raised by rain `wet` (up to `wetAdd` of itself more).
        public static float ColdShiverCold(float fog, float wet, float wetAdd)
            => Mathf.Clamp01(Mathf.Clamp01(fog) * (1f + Mathf.Max(0f, wetAdd) * Mathf.Clamp01(wet)));
        // Whether she may shiver now.
        public static bool ColdShiverDue(bool enabled, float cold, float from, float idleT, float delay, float guardW, float maxGuard)
            => enabled && cold > 0f && cold >= from && idleT >= Mathf.Max(0f, delay) && guardW <= maxGuard;
        // Gap (s) to the next bout: `every` when just chilly, 60% of it at the coldest, spread 0.75..1.25 by the seed.
        public static float ColdShiverGap(float every, float cold, float seed01)
            => Mathf.Max(0.5f, every) * Mathf.Lerp(1f, 0.6f, Mathf.Clamp01(cold)) * (0.75f + 0.5f * Mathf.Clamp01(seed01));
        // How far into the shiver at u = 0..1: quick in, held, eased out; 0 at both ends.
        public static float ColdShiverEnvelope(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            float a = Mathf.Clamp01(u / 0.12f), b = Mathf.Clamp01((1f - u) / 0.2f);
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(a, b));
        }
        // The 'brr' share at u: 0 before the last `share` of the bout, rising to 1 halfway through it, back to 0 at the end.
        public static float ColdShiverShakePart(float u, float share)
        {
            float s = Mathf.Clamp(share, 0.01f, 0.8f);
            if (u <= 1f - s || u >= 1f) return 0f;
            float v = (u - (1f - s)) / s;
            return Mathf.Sin(v * Mathf.PI);
        }

        float ColdShiverColdNow()
        {
            var P = Profile;
            float fog = BreathFogStrengthNow();
            float wet = BreathFogWetForTest ?? (Morion.Systems.WeatherSystem.Instance != null ? Morion.Systems.WeatherSystem.Instance.Wet : 0f);
            return ColdShiverCold(fog, wet, P.ColdShiverWetAdd);
        }

        partial void StepColdShiver(float dt)
        {
            var P = Profile;
            ColdShiverTrembleNow = 0f; ColdShiverShoulderNow = 0f; ColdShiverShakeNow = 0f;
            if (P == null || !P.ColdShiverEnabled || (_body != null && _body.IsDead)) { _csT = -1f; _csNextAt = -1f; return; }
            bool busy = FootTapWeight > 0.2f || StretchAmount != 0f;
            if (_csT < 0f)
            {
                _csCold = ColdShiverColdNow();
                bool due = !busy && ColdShiverDue(true, _csCold, P.ColdShiverFrom, _idleT, P.ColdShiverDelay, _guardW, P.ColdShiverMaxGuard);
                if (!due) { _csNextAt = -1f; return; }
                if (_csNextAt < 0f) _csNextAt = _idleT + Mathf.Max(0.5f, P.ColdShiverEvery) * 0.3f * Mathf.Repeat(Mathf.Sin(_csN * 12.9898f + 4.1f) * 43758.5453f, 1f);
                if (_idleT < _csNextAt) return;
                ColdShiverBegin();
            }
            else if (!ColdShiverForceForTest && (busy || _idleT <= 0f || _guardW > P.ColdShiverMaxGuard)) { _csT = -1f; _csNextAt = -1f; return; }
            _csT += dt;
            float dur = Mathf.Max(0.3f, P.ColdShiverSeconds);
            if (_csT >= dur) { _csT = -1f; return; }
            float u = _csT / dur;
            float e = ColdShiverEnvelope(u) * Mathf.Lerp(0.6f, 1f, _csCold);
            if (e <= 0f) return;
            float shake = ColdShiverShakePart(u, P.ColdShiverShakeShare);
            float shiver = 1f - shake;   // the tremble gives way to the shake
            ColdShiverTrembleNow = Mathf.Sin(_csT * Mathf.Max(0.1f, P.ColdShiverHz) * Mathf.PI * 2f) * P.ColdShiverTrembleDeg * e * shiver;
            ColdShiverShoulderNow = P.ColdShiverShoulderDeg * e * Mathf.Lerp(1f, 0.5f, shake);
            ColdShiverShakeNow = Mathf.Sin(_csT * Mathf.Max(0.1f, P.ColdShiverShakeHz) * Mathf.PI * 2f) * P.ColdShiverShakeDeg * shake * e;
            Vector3 up = Vector3.up, right = Right, fwd = Fwd;
            Transform chest = _spine2 != null ? _spine2 : _spine1;
            if (chest != null) chest.rotation = Quaternion.AngleAxis(ColdShiverTrembleNow, fwd) * chest.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(P.ColdShiverHeadDeg * e * shiver, right) * _head.rotation;   // tucked down
                _head.rotation = Quaternion.AngleAxis(ColdShiverShakeNow, up) * _head.rotation;                    // 'brr'
            }
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(ColdShiverShoulderNow, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(ColdShiverShoulderNow, Vector3.Cross(right, up)) * _rClav.rotation;
        }

        void ColdShiverBegin()
        {
            var P = Profile;
            _csT = 0f;
            _csN++;
            ColdShivers++;
            float seed = Mathf.Repeat(Mathf.Sin(_csN * 78.233f + 1.7f) * 43758.5453f, 1f);
            _csNextAt = _idleT + Mathf.Max(0.3f, P.ColdShiverSeconds) + ColdShiverGap(P.ColdShiverEvery, _csCold, seed);
        }

        internal void ColdShiverStartForTest(float cold) { _csCold = Mathf.Clamp01(cold); ColdShiverForceForTest = true; ColdShiverBegin(); }
        internal bool ColdShiverBonesForTest => _head != null && (_spine2 != null || _spine1 != null) && _lClav != null && _rClav != null;
        internal void ColdShiverClearForTest() { ColdShiverForceForTest = false; _csT = -1f; _csNextAt = -1f; ColdShiverTrembleNow = 0f; ColdShiverShoulderNow = 0f; ColdShiverShakeNow = 0f; }
    }
}
