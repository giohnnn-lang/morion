using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Skill cast pose: she gathers, then puts her body into the release (upper body, HeroineMotion.CastPose)")]
        [Tooltip("While a skill winds up she draws back a little; when it goes off she leans into it (attacks) or lifts her chest and chin (heal, shield).")]
        public bool CastPoseEnabled = true;
        [Tooltip("Draw back during the wind-up (deg, peak).")]
        public float CastGatherDeg = 5f;
        [Tooltip("Lean into an attack skill on release (deg, peak).")]
        public float CastReleaseDeg = 8f;
        [Tooltip("Chest and chin lift on a heal or shield release (deg, peak).")]
        public float CastLiftDeg = 6f;
        [Tooltip("Spring of the pose: frequency (Hz) and damping (0..1).")]
        public float CastHz = 2.4f;
        [Range(0.05f, 0.95f)] public float CastDamping = 0.5f;
        [Tooltip("How much the head undoes the body's lean so her eyes stay on the target (0..1).")]
        [Range(0f, 1f)] public float CastHeadCounter = 0.5f;
    }
}
