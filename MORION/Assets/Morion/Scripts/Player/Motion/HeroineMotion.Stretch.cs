using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // Left standing a while with no fight near, she stretches once: chest arches back, head tips back and shoulders
    // rise, holds a moment, lets go with a small drop below rest and settles. Moving, a hop, a hit or a fight fades
    // it out quickly. Numbers: HeroineMotionProfile.Stretch.
    public partial class HeroineMotion
    {
        float _stretchT = -1f, _stretchW, _stretchAt = -1f;
        bool _stretchForce;

        public int Stretches { get; private set; }
        public int StretchCuts { get; private set; }
        public float StretchAmount { get; private set; }   // curve value times the fade, 0 at rest

        public static bool StretchDue(bool enabled, float idleT, float at, float guardW, float maxGuard)
            => enabled && idleT >= at && guardW <= maxGuard;

        // u = 0..1: up to 1 by 0.35, held to 0.6, let go to -0.15 by 0.82, settle at 0.
        public static float StretchCurve(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            if (u < 0.35f) return Mathf.SmoothStep(0f, 1f, u / 0.35f);
            if (u < 0.6f) return 1f;
            if (u < 0.82f) return Mathf.SmoothStep(1f, -0.15f, (u - 0.6f) / 0.22f);
            return Mathf.SmoothStep(-0.15f, 0f, (u - 0.82f) / 0.18f);
        }

        // Self-test: stretch now, and do not let walking cut it.
        // (and, as a natural one does, hold off the next natural stretch for StretchRepeat)
        public void StretchNowForTest()
        {
            _stretchT = 0f; _stretchW = 1f; _stretchForce = true; Stretches++;
            _stretchAt = _idleT + Mathf.Max(Profile.StretchSeconds, Profile.StretchRepeat);
        }

        partial void StepStretch(float dt)
        {
            var P = Profile;
            StretchAmount = 0f;
            if (_idleT <= 0f || _stretchAt < 0f) _stretchAt = P.StretchDelay;   // a new spell of standing
            if (_stretchT < 0f)
            {
                if (!StretchDue(P.StretchEnabled, _idleT, _stretchAt, _guardW, P.StretchMaxGuard)) return;
                _stretchT = 0f; _stretchW = 1f; _stretchForce = false; Stretches++;
                _stretchAt = _idleT + Mathf.Max(P.StretchSeconds, P.StretchRepeat);
            }
            _stretchT += dt;
            float u = _stretchT / Mathf.Max(0.3f, P.StretchSeconds);
            if (u >= 1f) { _stretchT = -1f; _stretchForce = false; return; }
            bool keep = _stretchForce ? !(_ctl != null && _ctl.IsDodging) : _idleT > 0f && _guardW <= P.StretchMaxGuard;
            if (!keep && _stretchW >= 1f) StretchCuts++;
            _stretchW = keep ? _stretchW : Mathf.MoveTowards(_stretchW, 0f, dt * Mathf.Max(0.5f, P.StretchCutRate));
            if (_stretchW <= 0f) { _stretchT = -1f; _stretchForce = false; return; }
            float s = StretchCurve(u) * _stretchW;
            StretchAmount = s;
            Vector3 up = Vector3.up, right = Right;
            float chest = s * P.StretchChestDeg, shoulder = s * P.StretchShoulderDeg;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-chest, right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(-Mathf.Max(0f, s) * P.StretchHeadDeg, right) * _head.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
        }
    }
}
