using UnityEngine;

namespace Morion.Data
{
    public partial class HeroineMotionProfile
    {
        [Header("Spore ring (PlayerController.SporeRing): with a mushroom ring worn, a deep wound looses a puff of healing spores")]
        public bool SporeRingEnabled = true;
        [Tooltip("ItemData.Id of the accessories that grow the healing spores.")]
        public string[] SporeRingItems = { "mushroom_ring" };
        [Tooltip("A blow that leaves her at or below this share of her HP sets the spores off (0..1).")]
        [Range(0f, 1f)] public float SporeRingBelow = 0.35f;
        [Tooltip("The spores heal this share of her max HP in all, in SporeRingTicks even steps over SporeRingSeconds.")]
        public float SporeRingHeal = 0.15f;
        public float SporeRingSeconds = 3f;
        public int SporeRingTicks = 6;
        [Tooltip("Seconds before the ring can puff again.")]
        public float SporeRingCooldown = 30f;
        [Tooltip("Spores puffed around her when it sets off, a few more on each healing step, and their colour.")]
        public int SporeRingPuff = 14;
        public int SporeRingTickPuff = 3;
        public Color SporeRingColor = new Color(0.98f, 0.55f, 0.6f, 1f);
    }
}
