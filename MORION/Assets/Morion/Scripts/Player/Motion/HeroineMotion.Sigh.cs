using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // When a fight ends (HeroineMotion.Guard lets her off guard) and she stands, she takes one sigh: shoulders
    // and chest lift as she breathes in, then drop a little below rest with a small nod as she lets go, and
    // settle. Numbers: HeroineMotionProfile.Sigh.
    public partial class HeroineMotion
    {
        float _sighT = -1f, _sighAir;

        public int Sighs { get; private set; }
        public int SighCuts { get; private set; }       // cut short by leaving the ground or a roll
        public string LastSighCut { get; private set; } = "";
        public float SighAmount { get; private set; }   // -0.5 (let go) .. 1 (breath in), 0 at rest

        // Due when a fight that put her well on guard ends while she stands.
        public static bool SighDue(float peakGuard, float speed, HeroineMotionProfile P)
            => P.SighEnabled && peakGuard >= P.SighMinGuard && speed <= P.GuardStandSpeed;

        // u = 0..1 through the sigh: in to 1 by 0.3, out to -0.5 by 0.65, back to 0 at the end.
        public static float SighCurve(float u)
        {
            if (u <= 0f || u >= 1f) return 0f;
            if (u < 0.3f) return Mathf.SmoothStep(0f, 1f, u / 0.3f);
            if (u < 0.65f) return Mathf.SmoothStep(1f, -0.5f, (u - 0.3f) / 0.35f);
            return Mathf.SmoothStep(-0.5f, 0f, (u - 0.65f) / 0.35f);
        }

        // Self-test: start a sigh now, whatever the stance was.
        public void SighNowForTest() { _sighT = 0f; _sighAir = 0f; Sighs++; }

        partial void GuardEnded(float peak)
        {
            if (!SighDue(peak, _speed, Profile) || _sighT >= 0f) return;
            _sighT = 0f; _sighAir = 0f;
            Sighs++;
        }

        partial void StepSigh(float dt)
        {
            SighAmount = 0f;
            if (_sighT < 0f) return;
            var P = Profile;
            _sighT += dt;
            float u = _sighT / Mathf.Max(0.2f, P.SighSeconds);
            if (u >= 1f) { _sighT = -1f; return; }
            // The controller's grounded flag flickers on flat ground: only a real hop or fall cuts the sigh.
            _sighAir = _grounded ? 0f : _sighAir + dt;
            if (_sighAir > P.SighAirCut || (_ctl != null && _ctl.IsDodging)) { LastSighCut = _sighAir > P.SighAirCut ? "air" : "roll"; _sighT = -1f; SighCuts++; return; }
            float s = SighCurve(u);
            SighAmount = s;
            Vector3 up = Vector3.up, right = Right;
            float shoulder = s * P.SighShoulderDeg, chest = s * P.SighChestDeg, nod = Mathf.Max(0f, -s) * 2f * P.SighNodDeg;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null) chestBone.rotation = Quaternion.AngleAxis(-chest, right) * chestBone.rotation;
            if (_head != null) _head.rotation = Quaternion.AngleAxis(chest * 0.6f + nod, right) * _head.rotation;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
        }
    }
}
