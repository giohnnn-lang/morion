using UnityEngine;

namespace Morion.Combat
{
    // MMOTION_MANTLEBOW: a slime that knows the slime king's mantle (MonsterAI.KingsMantle), spotting her wearing it,
    // bows to it once its startle hop is over: it dips forward and squashes down a little, holds, and comes back up.
    // Then it comes for her as usual. Pure look. Numbers: CreatureMotionProfile.MantleBow*.
    public partial class MonsterBounce
    {
        float _mbT = -1f, _mbDelay;
        public int MantleBows { get; private set; }
        public bool MantleBowing => _mbT >= 0f;
        public float MantleBowDipNow { get; private set; }

        // Rule over the bow's progress k (0..1): down in the first third, held, back up in the last third; 0 at both ends.
        public static float MantleBowDip(float k)
        {
            if (k <= 0f || k >= 1f) return 0f;
            if (k < 1f / 3f) return Mathf.SmoothStep(0f, 1f, k * 3f);
            if (k < 2f / 3f) return 1f;
            return Mathf.SmoothStep(1f, 0f, (k - 2f / 3f) * 3f);
        }

        internal void MantleBow(float delay)
        {
            var P = Profile;
            if (P == null || !P.MantleBowEnabled || (_body != null && _body.IsDead)) return;
            _mbT = 0f; _mbDelay = Mathf.Max(0f, delay);
            MantleBows++;
        }

        partial void StepMantleBow(float dt, ref Vector3 pos, ref Vector3 euler, ref Vector3 scale)
        {
            if (_mbT < 0f) { MantleBowDipNow = 0f; return; }
            var P = Profile;
            _mbT += dt;
            float len = P != null ? Mathf.Max(0.1f, P.MantleBowSeconds) : 0.7f;
            float k = (_mbT - _mbDelay) / len;
            if (P == null || k >= 1f) { _mbT = -1f; MantleBowDipNow = 0f; return; }
            float d = MantleBowDip(k);
            MantleBowDipNow = P.MantleBowDeg * d;
            euler.x += MantleBowDipNow;   // top dips forward
            float sq = P.MantleBowSquash * d;
            scale.y *= 1f - sq;
            float side = 1f / Mathf.Sqrt(Mathf.Max(0.1f, 1f - sq));
            scale.x *= side; scale.z *= side;
        }

        internal void MantleBowClearForTest() { _mbT = -1f; MantleBowDipNow = 0f; }
    }
}
