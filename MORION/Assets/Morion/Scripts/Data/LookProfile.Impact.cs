using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Hit impact: a short star flash at the point of contact and sparks sprayed in the direction of the blow")]
        public bool ImpactEnabled = true;
        [Tooltip("Star size (m) for a normal hit, a critical and a killing blow.")]
        public float ImpactStarSize = 0.55f;
        public float ImpactStarCritSize = 0.85f;
        public float ImpactStarKillSize = 1.1f;
        [Tooltip("How long the star shows (s, real time, so it reads during the hit stop) and how many points it has (normal / critical or kill).")]
        public float ImpactStarLife = 0.11f;
        public int ImpactStarPoints = 4;
        public int ImpactStarCritPoints = 6;
        [Tooltip("Short points as a fraction of the long ones (thinner star = smaller).")]
        [Range(0.05f, 0.6f)] public float ImpactStarInner = 0.16f;
        [Tooltip("Star brightness (additive; above 1 catches the bloom). The colour comes from the hit feel data's spark / crit / kill colours.")]
        public float ImpactStarBrightness = 1.15f;
        [Tooltip("How far the star's colour is lifted toward white (0 = pure spark/crit/kill colour)."), Range(0f, 1f)]
        public float ImpactStarWhite = 0.2f;
        [Tooltip("Sparks sprayed along the blow: count per tier, speed (m/s), cone half-angle (deg) and how much they lift.")]
        public int ImpactSprayNormal = 6;
        public int ImpactSprayCrit = 10;
        public int ImpactSprayKill = 14;
        public float ImpactSpraySpeed = 7f;
        public float ImpactSprayCone = 32f;
        public float ImpactSprayLift = 0.25f;
        [Tooltip("Hits on the heroine: no star, a smaller spray (fraction of the normal count).")]
        [Range(0f, 1f)] public float ImpactHeroineSpray = 0.5f;
        public Color ImpactHeroineColor = new Color(1f, 0.58f, 0.52f);
    }
}
