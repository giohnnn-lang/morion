using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_STARGAZE: when her star staff throws stardust up over her head (PlayerController.StarStaff), creatures
    // close by stop to watch: they tip their faces up and stretch a little tall while the dust hangs in the air, then
    // follow it down with a small dip as it lands round her feet, and settle. Pure look; position and facing are the
    // AI's. Numbers: CreatureMotionProfile.StarGaze*.
    public partial class MonsterBounce
    {
        float _sgT = -1f, _sgRise = 0.6f;
        public int StarGazes { get; private set; }
        public bool StarGazing => _sgT >= 0f;
        public float StarGazePitchNow { get; private set; }   // + face up, - dipping forward

        // Rule: the gaze over time t (s) for dust that lands after `rise` s and a settle of `settle` s: up share
        // (eases up, held, then drops as it lands) and down share (a small dip after it lands); both 0 at both ends.
        public static float StarGazeUp(float t, float rise)
        {
            if (t <= 0f || rise <= 0f || t >= rise) return 0f;
            float inT = Mathf.Min(0.25f, rise * 0.4f);
            return t < inT ? Mathf.SmoothStep(0f, 1f, t / inT) : 1f;
        }
        public static float StarGazeDown(float t, float rise, float settle)
        {
            float u = t - Mathf.Max(0f, rise);
            if (u <= 0f || settle <= 0f || u >= settle) return 0f;
            return Mathf.Sin(Mathf.PI * u / settle);
        }

        // Watch dust thrown up at `at` that lands after `rise` s; false when out of reach, dead or off.
        internal bool StarGaze(Vector3 at, float rise)
        {
            var P = Profile;
            if (P == null || !P.StarGazeEnabled || (_body != null && _body.IsDead)) return false;
            var d = at - transform.position; d.y = 0f;
            if (d.magnitude > Mathf.Max(0f, P.StarGazeRadius)) return false;
            _sgT = 0f;
            _sgRise = Mathf.Max(0.05f, rise);
            StarGazes++;
            return true;
        }

        partial void StepStarGaze(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_sgT < 0f) { StarGazePitchNow = 0f; return; }
            var P = Profile;
            _sgT += dt;
            float settle = P != null ? Mathf.Max(0.05f, P.StarGazeSettle) : 0.4f;
            if (P == null || _sgT >= _sgRise + settle) { _sgT = -1f; StarGazePitchNow = 0f; return; }
            float up = StarGazeUp(_sgT, _sgRise), down = StarGazeDown(_sgT, _sgRise, settle);
            StarGazePitchNow = P.StarGazeUpDeg * up - P.StarGazeDownDeg * down;
            euler.x -= StarGazePitchNow;   // a positive pitch tips the face forward, so face up is negative
            float st = Mathf.Max(0f, P.StarGazeStretch) * up;
            scale.y *= 1f + st;
            float side = 1f / Mathf.Sqrt(1f + st);   // keep its volume
            scale.x *= side; scale.z *= side;
        }

        internal void StarGazeClearForTest() { _sgT = -1f; StarGazePitchNow = 0f; }
    }
}
