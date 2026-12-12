using UnityEngine;
using Morion.Data;

namespace Morion.Combat
{
    // A calm stroll no longer runs at one fixed speed and stops dead: each wander walk gets its own pace, and it
    // slows into its stop over the last stretch. Numbers: CreatureMotionProfile.WanderPace.
    public partial class MonsterAI
    {
        const float WanderStopDist = 0.5f;   // MonsterAI stops walking to its wander spot this close
        float _wanderPace = 1f;

        public float WanderPace => _wanderPace;
        public float WanderSpeedNow { get; private set; }

        public static float WanderPaceFor(float r, float min, float max)
            => Mathf.Lerp(Mathf.Max(0.05f, min), Mathf.Max(Mathf.Max(0.05f, min), max), Mathf.Clamp01(r));

        // Speed share for a walker `dist` from its spot: 1 far out, easing down to minShare at the stop distance.
        public static float ArriveShare(float dist, float stopDist, float easeDist, float minShare)
        {
            if (easeDist <= stopDist) return 1f;
            float t = Mathf.Clamp01((dist - stopDist) / (easeDist - stopDist));
            return Mathf.Lerp(Mathf.Clamp01(minShare), 1f, t * t * (3f - 2f * t));
        }

        partial void NewWanderLeg()
        {
            var M = Motion;
            _wanderPace = M != null && M.WanderPaceEnabled ? WanderPaceFor(Random.value, M.WanderPaceMin, M.WanderPaceMax) : 1f;
        }

        partial void WanderPaceSpeed(float dist, ref float speed)
        {
            var M = Motion;
            if (M != null && M.WanderPaceEnabled)
                speed *= _wanderPace * ArriveShare(dist, WanderStopDist, M.WanderArriveDist, M.WanderArriveMinShare);
            WanderSpeedNow = speed;
        }
    }
}
