using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Thunder startle (HeroineMotion.ThunderStartle): a near thunderclap makes her start, then glance up at the sky")]
        public bool ThunderStartleEnabled = true;
        [Tooltip("Strikes nearer than this (0 = farthest, 1 = nearest) make her start (the start itself is the Startle pose, same guard and cooldown).")]
        [Range(0f, 1f)] public float ThunderStartleMinNear = 0.4f;
        [Tooltip("After any clap at least this near, with no monster to watch, she looks up at the sky: delay after the clap and how long (s).")]
        [Range(0f, 1f)] public float ThunderLookMinNear = 0.2f;
        public float ThunderLookDelay = 0.2f;
        public float ThunderLookSeconds = 1.6f;
        [Tooltip("Where she looks: this far ahead (m), this high above her eyes (m), turned up to this many degrees to a random side.")]
        public float ThunderLookDistance = 6f;
        public float ThunderLookLift = 2.4f;
        public float ThunderLookYaw = 35f;
    }
}
