using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Potion sip (HeroineMotion.PotionSip): drinking a potion, she tips her head back for the swig, then gives a satisfied little nod")]
        public bool PotionSipEnabled = true;
        [Tooltip("How long the whole sip lasts (s).")]
        public float PotionSipSeconds = 0.8f;
        [Tooltip("How far her head tips back (deg) and her chest arches back with it (deg) at the swig.")]
        public float PotionSipHeadDeg = 18f;
        public float PotionSipChestDeg = 5f;
        [Tooltip("The satisfied nod at the end (deg forward).")]
        public float PotionSipNodDeg = 7f;
    }
}
