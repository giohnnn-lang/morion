using UnityEngine;

namespace Morion.Data
{
    public partial class CreatureMotionProfile
    {
        [Header("Soft contact squish (MonsterBounce.Squish): creatures pressed together flatten where they touch")]
        [Tooltip("Creatures that crowd each other (or her) flatten on the side they touch, bulge out the other way and lean apart, then jiggle back to shape when they part.")]
        public bool SquishEnabled = true;
        [Tooltip("Species (MonsterData.Id, comma separated) that squish fully; others squish by SquishOtherShare.")]
        public string SquishSpecies = "slime";
        [Range(0f, 1f)] public float SquishOtherShare = 0.35f;
        [Tooltip("Most it flattens along the contact (share of its width) at full overlap.")]
        [Range(0f, 0.6f)] public float SquishStrength = 0.24f;
        [Tooltip("Centre distance (m) at which another creature, or she, starts to press on it.")]
        public float SquishReach = 1.1f;
        public float SquishHeroReach = 0.85f;
        [Tooltip("How much it bulges sideways and rises for the width it loses (shares), and how far it leans away (degrees at full squish).")]
        public float SquishBulge = 0.6f;
        public float SquishRise = 0.25f;
        public float SquishLeanDeg = 9f;
        [Tooltip("Spring stiffness and damping of the squish: low damping jiggles more when they part.")]
        public float SquishSpring = 140f;
        public float SquishDamping = 9f;
    }
}
