using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Level awe (MonsterBounce.LevelAwe): her level-up light dazzles creatures close by: they rear back, then shake their heads")]
        public bool LevelAweEnabled = true;
        [Tooltip("Creatures within this distance (m) of her when she levels up are dazzled.")]
        public float LevelAweRadius = 7f;
        [Tooltip("How long the whole reaction lasts (s).")]
        public float LevelAweSeconds = 1.2f;
        [Tooltip("How far it rears its face up (deg) and stretches tall (share).")]
        public float LevelAweRearDeg = 16f;
        public float LevelAweStretch = 0.05f;
        [Tooltip("How far (deg) and how many times it shakes its head clear at the end.")]
        public float LevelAweShakeDeg = 10f;
        public float LevelAweShakes = 3f;
    }
}
