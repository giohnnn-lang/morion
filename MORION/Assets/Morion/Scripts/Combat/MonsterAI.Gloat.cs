using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // When its bite lands, a monster does a couple of pleased little hops before it is ready again. It reads as
    // character, and it is a short, fair opening for her to hit back. Numbers: CreatureMotionProfile.Gloat.
    public partial class MonsterAI
    {
        float _gloat;

        public int Gloats { get; private set; }
        public bool InGloat => _attackStart >= 0f && _gloat > 0f && Time.time - _attackStart >= Windup + Pounce + Recover;

        // Pose at k = 0..1: GloatHops hops, each a lift with a stretch, a little lower each time; rest at both ends.
        public static void GloatPose(CreatureMotionProfile M, float k, out Vector3 offset, out Vector3 scale)
        {
            k = Mathf.Clamp01(k);
            float hop = Mathf.Abs(Mathf.Sin(k * Mathf.PI * Mathf.Max(1, M.GloatHops))) * (1f - 0.3f * k);
            offset = new Vector3(0f, M.GloatHeight * hop, 0f);
            scale = new Vector3(1f - M.GloatStretch * hop * 0.5f, 1f + M.GloatStretch * hop, 1f - M.GloatStretch * hop * 0.5f);
        }

        void StartGloat()
        {
            if (Motion == null || !Motion.GloatEnabled || Motion.GloatSeconds <= 0f) { _gloat = 0f; return; }
            _gloat = Motion.GloatSeconds;
            Gloats++;
        }

        // Self-test: jump to the end of a landed bite, so the gloat plays now.
        internal void GloatNowForTest()
        {
            _attackStart = Time.time - (Windup + Pounce + Recover);
            _attackLanded = true; _whiff = 0f; _moveVel = Vector3.zero;
            StartGloat();
        }
    }
}
