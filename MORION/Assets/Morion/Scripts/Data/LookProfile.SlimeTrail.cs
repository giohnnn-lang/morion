using UnityEngine;

namespace Morion.Data
{
    public partial class LookProfile
    {
        [Header("Slime trail (Systems/Footprints.Smears): a hopping slime leaves a round wet patch at each touchdown")]
        public bool SlimeTrailEnabled = true;
        [Tooltip("Species ids that leave wet patches, comma separated.")]
        public string SlimeTrailSpecies = "slime, slime_king";
        [Tooltip("Patch size (m) for a creature of scale 1; it grows with the creature's scale, up to SlimeTrailMaxScale times.")]
        public Vector2 SlimeTrailSize = new Vector2(0.24f, 0.28f);
        public float SlimeTrailMaxScale = 3f;
        [Tooltip("Strength next to her prints, and how long a patch stays and fades (s); wet patches dry fast.")]
        [Range(0f, 2f)] public float SlimeTrailStrength = 0.7f;
        public float SlimeTrailStay = 2.5f;
        public float SlimeTrailFade = 2.5f;
        [Tooltip("Most patches at once.")]
        public int SlimeTrailMax = 40;
    }
}
