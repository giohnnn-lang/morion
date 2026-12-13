using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Level-up pose (HeroineMotion.LevelUpPose): as the level-up light rises she gathers in, then opens up into it")]
        public bool LevelUpPoseEnabled = true;
        [Tooltip("Seconds after the level-up before she reacts, and the whole pose's length.")]
        public float LevelUpPoseDelay = 0.1f;
        public float LevelUpPoseSeconds = 1.8f;
        [Tooltip("The gather at the start: chest folds in (deg) and shoulders drop (deg).")]
        public float LevelUpGatherDeg = 6f;
        [Tooltip("Then she opens up: chest arches back, chin lifts to the light, shoulders rise and draw back (deg).")]
        public float LevelUpArchDeg = 10f;
        public float LevelUpChinDeg = 16f;
        public float LevelUpShoulderDeg = 6f;
        [Tooltip("A pleased exhale at the end: shoulders settle a little below rest (deg).")]
        public float LevelUpExhaleDeg = 4f;
        [Tooltip("Moving faster than this (m/s), dodging or leaving the ground cuts the pose short.")]
        public float LevelUpMaxSpeed = 1.6f;
    }
}
