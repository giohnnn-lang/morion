using UnityEngine;

namespace Morion.Combat
{
    // A creature that wades out of a pond after a while gives itself a quick shake: a fast side-to-side twist with a
    // little squish, strongest in the middle, as a wet animal does. Numbers: CreatureMotionProfile.ShakeOff.
    public partial class MonsterBounce
    {
        float _wetIn, _shakeT = -1f;
        [System.NonSerialized] public bool? InWaterOverride;   // self-tests: pretend it is (or is not) in water

        public int ShakeOffs { get; private set; }
        public float ShakeYawNow { get; private set; }
        public bool ShakingOff => _shakeT >= 0f;

        public static bool ShakeOffDue(bool enabled, bool wasIn, bool inNow, float secondsIn, float minIn)
            => enabled && wasIn && !inNow && secondsIn >= minIn;

        // Signed twist share at u = 0..1: zero at both ends, peak 1 in the middle.
        public static float ShakeOffCurve(float u, float hz, float seconds)
        {
            if (u <= 0f || u >= 1f) return 0f;
            return Mathf.Sin(u * Mathf.PI) * Mathf.Sin(u * Mathf.Max(0.05f, seconds) * hz * Mathf.PI * 2f);
        }

        partial void StepShakeOff(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            var P = Profile;
            ShakeYawNow = 0f;
            bool inNow = P.ShakeOffEnabled && (InWaterOverride ?? Morion.Systems.Wading.InWater(transform.position));
            if (ShakeOffDue(P.ShakeOffEnabled, _wetIn > 0f, inNow, _wetIn, P.ShakeOffMinSeconds) && _shakeT < 0f) { _shakeT = 0f; ShakeOffs++; }
            _wetIn = inNow ? _wetIn + dt : 0f;
            if (_shakeT < 0f) return;
            _shakeT += dt;
            float u = _shakeT / Mathf.Max(0.1f, P.ShakeOffSeconds);
            if (u >= 1f) { _shakeT = -1f; return; }
            float c = ShakeOffCurve(u, P.ShakeOffHz, P.ShakeOffSeconds);
            ShakeYawNow = c * P.ShakeOffYawDeg;
            euler.y += ShakeYawNow;
            float sq = Mathf.Abs(c) * P.ShakeOffSquish;
            scale = Vector3.Scale(scale, new Vector3(1f + sq, 1f - sq, 1f + sq));
        }
    }
}
