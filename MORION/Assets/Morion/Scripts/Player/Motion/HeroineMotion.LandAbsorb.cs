using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // Landing absorb: on a real landing (not a bump or a dodge hop) her chest gives forward a few degrees and the head
    // nods a beat later, then both come back up, on top of the root squash PlayerController already does. Strength
    // follows how fast she came down. Numbers: HeroineMotionProfile.LandAbsorb.
    public partial class HeroineMotion
    {
        float _absorbAirT, _absorbMinVy, _absorbT = -1f, _absorbS;

        public int LandAbsorbs { get; private set; }
        public float LandAbsorbChestNow { get; private set; }   // deg applied to the chest this frame (+ = forward)
        public float LandAbsorbHeadNow { get; private set; }    // extra deg applied to the head this frame (+ = down)
        public float LandAbsorbTimeNow => _absorbT;               // s since the dip started, -1 when none

        // 0..1 strength of a touchdown after this much air at this (lowest) vertical speed.
        public static float LandAbsorbStrength(HeroineMotionProfile P, float airTime, float minVy)
        {
            if (P == null || !P.LandAbsorbEnabled || airTime < P.LandAbsorbMinAir) return 0f;
            float fall = -minVy;
            if (fall < P.LandAbsorbMinFall) return 0f;
            return Mathf.Clamp01(fall / Mathf.Max(0.1f, P.LandAbsorbFullFall));
        }

        // The dip's shape at time t: quick in to 1 at rise, eased back to 0 at total.
        public static float LandAbsorbPulse(float t, float rise, float total)
        {
            if (t < 0f || t >= total) return 0f;
            rise = Mathf.Clamp(rise, 1e-3f, total);
            if (t < rise) return Mathf.SmoothStep(0f, 1f, t / rise);
            return 1f - Mathf.SmoothStep(0f, 1f, (t - rise) / Mathf.Max(1e-3f, total - rise));
        }

        partial void StepLandAbsorb(float dt)
        {
            var P = Profile;
            bool air = _cc != null && !_cc.isGrounded;
            if (air)
            {
                _absorbAirT += dt;
                _absorbMinVy = Mathf.Min(_absorbMinVy, _ctl != null ? _ctl.VerticalSpeed : 0f);
            }
            else
            {
                if (_absorbAirT > 0f)
                {
                    float s = LandAbsorbStrength(P, _absorbAirT, _absorbMinVy);
                    if (s > 0f) LandAbsorbKick(s);
                }
                _absorbAirT = 0f; _absorbMinVy = 0f;
            }

            LandAbsorbChestNow = LandAbsorbHeadNow = 0f;
            if (_absorbT < 0f) return;
            _absorbT += dt;
            float total = Mathf.Max(0.05f, P.LandAbsorbTime);
            if (!P.LandAbsorbEnabled || _absorbT >= total + Mathf.Max(0f, P.LandAbsorbHeadLag)) { _absorbT = -1f; return; }
            LandAbsorbChestNow = P.LandAbsorbChestDeg * _absorbS * LandAbsorbPulse(_absorbT, P.LandAbsorbRise, total);
            LandAbsorbHeadNow = P.LandAbsorbHeadDeg * _absorbS * LandAbsorbPulse(_absorbT - Mathf.Max(0f, P.LandAbsorbHeadLag), P.LandAbsorbRise, total);
            Vector3 right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            if (chestBone != null && LandAbsorbChestNow != 0f) chestBone.rotation = Quaternion.AngleAxis(LandAbsorbChestNow, right) * chestBone.rotation;
            if (_head != null && LandAbsorbHeadNow != 0f) _head.rotation = Quaternion.AngleAxis(LandAbsorbHeadNow, right) * _head.rotation;
        }

        // Start a dip of this strength (0..1); also what the self-test calls.
        public void LandAbsorbKick(float strength)
        {
            _absorbS = Mathf.Clamp01(strength);
            _absorbT = 0f;
            LandAbsorbs++;
        }
    }
}
