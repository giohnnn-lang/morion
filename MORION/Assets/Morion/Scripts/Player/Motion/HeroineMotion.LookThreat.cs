using UnityEngine;
using Morion.Combat;
using Morion.Data;

namespace Morion.Player
{
    // A monster that is attacking her (wind-up through its recovery) draws her eyes before a nearer idle one,
    // and her head turns to it quicker than to anything else, the way a person tracks the one coming at them.
    // Numbers: HeroineMotionProfile.LookThreat.
    public partial class HeroineMotion
    {
        public static float ThreatScoreOf(float score, bool threat, bool enabled, float mul)
            => enabled && threat ? score * Mathf.Clamp(mul, 0.05f, 1f) : score;

        public static float ThreatSmoothingOf(float smoothing, bool watchingThreat, bool enabled, float snapMul)
            => enabled && watchingThreat ? smoothing * Mathf.Max(1f, snapMul) : smoothing;

        public bool LookingAtThreat
        {
            get
            {
                if (_lookTarget == null || !_lookTarget.gameObject.activeInHierarchy) return false;
                var ai = _lookTarget.GetComponent<MonsterAI>();
                if (ai == null || !ai.Attacking) return false;
                var c = ai.GetComponent<Combatant>();
                return c == null || !c.IsDead;
            }
        }

        public float LookSmoothingNow { get; private set; }

        partial void ThreatScore(MonsterAI m, ref float score)
        {
            var P = Profile;
            score = ThreatScoreOf(score, m != null && m.Attacking, P.LookThreatEnabled, P.LookThreatScoreMul);
        }

        partial void ThreatSmoothing(ref float smoothing)
        {
            var P = Profile;
            smoothing = ThreatSmoothingOf(smoothing, LookingAtThreat, P.LookThreatEnabled, P.LookThreatSnapMul);
            LookSmoothingNow = smoothing;
        }

        // Self-test: run the look scan now; false when a just-fallen target holds it (no scan was made).
        public bool ScanLookForTest()
        {
            if (_head == null) return false;
            bool hold = false;
            HoldKillTarget(ref hold);
            if (hold) return false;
            ScanLookTarget(_head.position);
            return true;
        }
    }
}
