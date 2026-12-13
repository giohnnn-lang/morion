using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_LUCKDAZE: a creature caught by the wooden sword's lucky blow (PlayerController.NoviceLuck) is left
    // seeing stars: its head draws small dizzy circles (a roll and a pitch a quarter turn apart) and it sags a little,
    // easing in fast and dying away over the daze. Pure look; position and facing are the AI's.
    // Numbers: CreatureMotionProfile.LuckDaze*.
    public partial class MonsterBounce
    {
        float _ldT = -1f;
        public int LuckDazes { get; private set; }
        public bool LuckDazed => _ldT >= 0f;
        public float LuckDazeRollNow { get; private set; }
        public float LuckDazePitchNow { get; private set; }

        // Rule: how strong the daze is t s in, for a daze of `dur` s: rises over the first sliver, then dies away
        // linearly; 0 at both ends.
        public static float LuckDazeAmp(float t, float dur)
        {
            if (t <= 0f || dur <= 0f || t >= dur) return 0f;
            float inT = Mathf.Min(0.12f, dur * 0.2f);
            return Mathf.Min(1f, t / inT) * (1f - t / dur);
        }

        // Start (or restart) the daze; false when dead or off.
        internal bool LuckDaze()
        {
            var P = Profile;
            if (P == null || !P.LuckDazeEnabled || (_body != null && _body.IsDead)) return false;
            _ldT = 0f;
            LuckDazes++;
            return true;
        }

        partial void StepLuckDaze(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_ldT < 0f) { LuckDazeRollNow = 0f; LuckDazePitchNow = 0f; return; }
            var P = Profile;
            _ldT += dt;
            float dur = P != null ? Mathf.Max(0.05f, P.LuckDazeDuration) : 1f;
            if (P == null || _ldT >= dur) { _ldT = -1f; LuckDazeRollNow = 0f; LuckDazePitchNow = 0f; return; }
            float a = LuckDazeAmp(_ldT, dur);
            float ph = 2f * Mathf.PI * Mathf.Max(0f, P.LuckDazeTurns) * _ldT;
            LuckDazeRollNow = P.LuckDazeDeg * a * Mathf.Cos(ph);
            LuckDazePitchNow = P.LuckDazeDeg * Mathf.Clamp01(P.LuckDazePitchShare) * a * Mathf.Sin(ph);
            euler.z += LuckDazeRollNow;
            euler.x += LuckDazePitchNow;
            float sag = Mathf.Max(0f, P.LuckDazeSag) * a;
            scale.y *= 1f - sag;
            float side = 1f / Mathf.Sqrt(Mathf.Max(0.05f, 1f - sag));   // keep its volume
            scale.x *= side; scale.z *= side;
        }

        internal void LuckDazeClearForTest() { _ldT = -1f; LuckDazeRollNow = 0f; LuckDazePitchNow = 0f; }
    }
}
