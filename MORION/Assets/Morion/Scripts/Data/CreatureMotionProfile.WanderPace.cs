using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Wander pace (MonsterAI.WanderPace): each stroll has its own pace and slows into its stop")]
        public bool WanderPaceEnabled = true;
        [Tooltip("Each new wander walk goes at a pace picked at random in this range (x the usual wander speed).")]
        public float WanderPaceMin = 0.8f;
        public float WanderPaceMax = 1.2f;
        [Tooltip("Within this distance (m) of its spot it slows down, so it does not stop dead.")]
        public float WanderArriveDist = 1.3f;
        [Tooltip("Speed share it slows to just before stopping.")]
        [Range(0.05f, 1f)] public float WanderArriveMinShare = 0.35f;
    }
}
