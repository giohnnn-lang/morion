using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Landing absorb (HeroineMotion.LandAbsorb): her upper body gives a little on touchdown, the head a beat late")]
        public bool LandAbsorbEnabled = true;
        [Tooltip("She must have been in the air at least this long (s), so bumps and dodge hops do not count.")]
        public float LandAbsorbMinAir = 0.15f;
        [Tooltip("Falling slower than this (m/s) at touchdown gives nothing; at LandAbsorbFullFall the dip is full.")]
        public float LandAbsorbMinFall = 2f;
        public float LandAbsorbFullFall = 8f;
        [Tooltip("Chest pitch forward and the extra head nod at full strength (deg).")]
        public float LandAbsorbChestDeg = 7f;
        public float LandAbsorbHeadDeg = 5f;
        [Tooltip("Time to the deepest point, whole dip length, and how much later the head follows (s).")]
        public float LandAbsorbRise = 0.06f;
        public float LandAbsorbTime = 0.38f;
        public float LandAbsorbHeadLag = 0.05f;
    }
}
