using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Sneak (HeroineMotion.Sneak): close behind a creature that has not seen her, she creeps: hips low, chest forward, eyes up")]
        public bool SneakEnabled = true;
        [Tooltip("A creature that has not noticed anyone, within this range (m), with her within this many degrees of straight behind it.")]
        public float SneakRange = 4.5f;
        [Range(0f, 90f)] public float SneakDeg = 70f;
        [Tooltip("How far her hips drop (m), how far her chest leans forward (deg), and how much of that lean her head takes back so her eyes stay up (0..1).")]
        public float SneakDrop = 0.07f;
        public float SneakChestDeg = 11f;
        [Range(0f, 1f)] public float SneakHeadKeep = 0.7f;
        [Tooltip("How quickly she settles into the creep and out of it (weight per s). Her ready stance in a fight takes over.")]
        public float SneakRate = 3f;
    }
}
