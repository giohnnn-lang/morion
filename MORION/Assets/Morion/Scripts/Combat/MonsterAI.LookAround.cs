using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // Resting at a wander spot, a monster no longer stands frozen facing the way it walked: every 1.2-2.8 s it
    // turns 30-80 degrees left or right to look somewhere else (at its usual turn rate), so a calm field feels
    // alive (now and then toward a packmate, MonsterAI.PalLook). Numbers: CreatureMotionProfile.LookAround.
    public partial class MonsterAI
    {
        float _lookAroundT = -1f;
        Vector3 _lookAroundDir;

        public int LookArounds { get; private set; }
        partial void PalLook(ref Vector3 dir);

        // Signed turn (deg) from two random 0..1 numbers: r1 picks the size, r2 the side.
        public static float LookAroundTurn(float r1, float r2, float minDeg, float maxDeg)
            => Mathf.Lerp(minDeg, Mathf.Max(minDeg, maxDeg), Mathf.Clamp01(r1)) * (r2 < 0.5f ? -1f : 1f);

        // Self-test: rest where it stands for a few seconds and look around now.
        internal void RestHereForTest(float seconds) { _wanderTarget = transform.position; _wanderTimer = seconds; _lookAroundT = 0f; _drinkSpot = null; }

        Vector3 FacingFlat
        {
            get { Vector3 f = transform.rotation * Quaternion.Inverse(ModelRotation) * Vector3.forward; f.y = 0f; return f.sqrMagnitude > 1e-6f ? f.normalized : Vector3.forward; }
        }

        // Called while it rests at its wander spot (instead of facing the way it walked).
        void StepLookAround()
        {
            var M = Motion;
            if (M == null || !M.LookAroundEnabled) return;
            if (_lookAroundT < 0f) { _lookAroundT = Random.Range(M.LookAroundEveryMin, Mathf.Max(M.LookAroundEveryMin, M.LookAroundEveryMax)); _lookAroundDir = FacingFlat; }
            _lookAroundT -= Time.deltaTime;
            if (_lookAroundT <= 0f)
            {
                float turn = LookAroundTurn(Random.value, Random.value, M.LookAroundMinDeg, M.LookAroundMaxDeg);
                _lookAroundDir = Quaternion.AngleAxis(turn, Vector3.up) * FacingFlat;
                PalLook(ref _lookAroundDir);   // MonsterAI.PalLook: sometimes a calm packmate close by instead
                _lookAroundT = Random.Range(M.LookAroundEveryMin, Mathf.Max(M.LookAroundEveryMin, M.LookAroundEveryMax));
                LookArounds++;
            }
            Face(_lookAroundDir);
        }
    }
}
