using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // MMOTION_SHADOWREEL: the shadow strike (SkillCaster DashStrike) cuts its X across a light creature and sends it
    // reeling round on the spot, most of a turn away from her side, easing to a stop, and it stays staggered a beat
    // longer so the follow-up lands. Not heavy ones or a boss, not while frozen, launched or knocked down. The spin is
    // only a look; the longer stagger changes the fight, so it runs in play (MonsterAI.AutoRuns) or when a test asks.
    // Numbers: CreatureMotionProfile.ShadowReel*.
    public partial class MonsterAI
    {
        public int ShadowReels { get; private set; }
        internal static bool ShadowReelLiveForTest;
        static bool ShadowReelLive => AutoRuns || ShadowReelLiveForTest;

        public static bool ShadowReelDue(bool enabled, bool alive, bool sturdy, bool held) => enabled && alive && !sturdy && !held;

        // From SkillCaster.ShadowReel when the shadow strike reaches it. True when it reels.
        public bool ShadowReel()
        {
            var M = Motion;
            if (M == null) return false;
            bool alive = _body == null || !_body.IsDead;
            bool sturdy = Heavy || GetComponent<BossPulse>() != null;
            bool held = FrozenNow || FreezeBusy || Launching || KnockedDown;
            if (!ShadowReelDue(M.ShadowReelEnabled, alive, sturdy, held)) return false;
            if (!StartSpin(M.ShadowReelDeg, M.ShadowReelSeconds)) return false;
            if (ShadowReelLive)
            {
                _staggerUntil = Mathf.Max(_staggerUntil, Time.time + Mathf.Max(M.ShadowReelSeconds, M.ShadowReelHold));
                _attackStart = -1f;
            }
            ShadowReels++;
            return true;
        }

        internal void StaggerClearForTest() { _staggerUntil = -99f; }
    }
}
