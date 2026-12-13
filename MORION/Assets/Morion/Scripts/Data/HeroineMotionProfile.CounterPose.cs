using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Counter pose (HeroineMotion.CounterPose): she drives through a blow that lands as a counter")]
        public bool CounterPoseEnabled = true;
        [Tooltip("How long the drive lasts (s), and the share of it spent snapping in.")]
        public float CounterPoseSeconds = 0.42f;
        [Range(0.05f, 0.9f)] public float CounterPoseRise = 0.2f;
        [Tooltip("At its peak: chest pitch in (deg), chest turn on through the swing (deg), sword shoulder roll (deg).")]
        public float CounterLeanDeg = 10f;
        public float CounterTwistDeg = 14f;
        public float CounterShoulderDeg = 9f;
        [Tooltip("Share of the chest turn her head takes back, keeping her eyes on the creature.")]
        [Range(0f, 1f)] public float CounterHeadHold = 0.6f;
    }
}
