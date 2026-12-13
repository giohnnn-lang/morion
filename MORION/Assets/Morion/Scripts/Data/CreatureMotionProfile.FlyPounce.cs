using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Fly pounce (MonsterBounce.FlyPounce): a butterfly it is watching (WatchFly) drifts right over its head, and it springs up at it")]
        public bool FlyPounceEnabled = true;
        [Tooltip("How close along the ground (m) the butterfly must be, and how high its eyes are (m; the butterfly must be above them).")]
        public float FlyPounceRange = 0.9f;
        public float FlyPounceEyeHeight = 0.5f;
        [Tooltip("Only while standing about: its gait energy (0..1) must be at most this.")]
        public float FlyPounceMaxEnergy = 0.35f;
        [Tooltip("How high it springs (m), how long the hop lasts (s), how much it stretches (share) and how far its face snaps forward at the top (deg).")]
        public float FlyPounceHeight = 0.25f;
        public float FlyPounceSeconds = 0.45f;
        public float FlyPounceStretch = 0.08f;
        public float FlyPounceSnapDeg = 12f;
        [Tooltip("How long (s) before it tries again.")]
        public float FlyPounceCooldown = 5f;
    }
}
