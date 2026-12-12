using UnityEngine;
using Morion.Data;

namespace Morion.Player
{
    // Caught in a mushroom's spore cloud (PlayerController.Slowed), she turns her face aside and a little down away
    // from the spores, hunches her shoulders, and gives a short cough every SporeCoughEvery seconds: a quick jerk of
    // chest and head forward that eases back. It fades out once she is out of the cloud. Eyes are left alone.
    // Numbers: HeroineMotionProfile.SporeCough.
    public partial class HeroineMotion
    {
        float _sporeW, _coughClock = -1f;
        [System.NonSerialized] public bool? SlowedOverride;   // self-tests: pretend she is (not) in a spore cloud

        public float SporeCoughWeight => _sporeW;   // 0..1 this frame
        public float CoughNow { get; private set; } // 0..1 cough jerk this frame
        public int Coughs { get; private set; }

        // A cough's jerk at s seconds into it: snaps up over the first quarter, eases back over the rest.
        public static float CoughPulse(float s, float seconds)
        {
            float d = Mathf.Max(0.02f, seconds);
            if (s < 0f || s >= d) return 0f;
            float k = s / d;
            if (k < 0.25f) return Mathf.SmoothStep(0f, 1f, k / 0.25f);
            float b = (k - 0.25f) / 0.75f;
            return (1f - b) * (1f - b);
        }

        partial void StepSporeCough(float dt)
        {
            var P = Profile;
            bool slowed = SlowedOverride ?? (_ctl != null && _ctl.Slowed);
            float target = P.SporeCoughEnabled && slowed ? 1f : 0f;
            _sporeW = Mathf.MoveTowards(_sporeW, target, dt * Mathf.Max(0.1f, P.SporeCoughRate));
            CoughNow = 0f;
            if (target > 0f && _sporeW > 0.5f)
            {
                if (_coughClock < 0f) { _coughClock = 0f; Coughs++; }   // the first cough as she is caught
                else
                {
                    _coughClock += dt;
                    if (_coughClock >= Mathf.Max(0.1f, P.SporeCoughEvery)) { _coughClock = 0f; Coughs++; }
                }
                CoughNow = CoughPulse(_coughClock, P.SporeCoughSeconds);
            }
            else if (target <= 0f) _coughClock = -1f;
            if (_sporeW <= 1e-3f) return;

            float w = Mathf.SmoothStep(0f, 1f, _sporeW);
            Vector3 up = Vector3.up, right = Right;
            Transform chestBone = _spine2 != null ? _spine2 : _spine1;
            float chest = P.SporeCoughChestDeg * CoughNow * w;
            if (chestBone != null && chest > 1e-3f) chestBone.rotation = Quaternion.AngleAxis(chest, right) * chestBone.rotation;
            if (_head != null)
            {
                _head.rotation = Quaternion.AngleAxis(P.SporeTurnDeg * w, up)
                                 * Quaternion.AngleAxis(P.SporeHeadDownDeg * w + P.SporeCoughHeadDeg * CoughNow * w - chest * 0.5f, right)
                                 * _head.rotation;
            }
            float shoulder = P.SporeShoulderDeg * w;
            if (_lClav != null) _lClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(-right, up)) * _lClav.rotation;
            if (_rClav != null) _rClav.rotation = Quaternion.AngleAxis(shoulder, Vector3.Cross(right, up)) * _rClav.rotation;
        }
    }
}
